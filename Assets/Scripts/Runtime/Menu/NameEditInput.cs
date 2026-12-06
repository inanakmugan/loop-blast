using System;
using LoopBlast.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LoopBlast.Runtime
{
    /// <summary>What a frame of keys asked of the name dialog.</summary>
    public enum NameEditKey
    {
        /// <summary>Nothing.</summary>
        None,

        /// <summary>Backspace: remove the last text element.</summary>
        Backspace,

        /// <summary>Enter (main or numpad): Save.</summary>
        Enter
    }

    /// <summary>
    /// The keyboard of the "Your name" dialog (Module 47 third follow-up), on the Input System package the project already
    /// uses. Desktop browsers and the Editor: characters come through <see cref="Keyboard.onTextInput"/>, so the OS layout
    /// (a Turkish one gives ş, ğ, İ) decides what is typed; Backspace and Enter are read as keys, and control characters in
    /// the text stream are ignored so no platform deletes twice. Mobile browsers: a tap on the field opens the device
    /// keyboard through <see cref="TouchScreenKeyboard"/> (the Input System has no on-screen keyboard; on the Web, Unity's
    /// MobileKeyboard.js raises it through an HTML text field), whose whole text is filtered by the presenter every frame
    /// and written back when the rules changed it. Attached only while the dialog is open; every subscription is removed
    /// from the keyboard it was made on.
    /// </summary>
    public sealed class NameEditInput
    {
        private readonly NameEditPresenter presenter;
        private readonly Action<char> onText;
        private Keyboard keyboard;
        private TouchScreenKeyboard screenKeyboard;
        private string lastScreenText;

        /// <summary>Creates the input for <paramref name="presenter"/>; the handler is made once here.</summary>
        public NameEditInput(NameEditPresenter presenter)
        {
            this.presenter = presenter ?? throw new ArgumentNullException(nameof(presenter));
            onText = OnText;
        }

        /// <summary>Whether text events are being received (the dialog is open).</summary>
        public bool IsAttached => keyboard != null;

        /// <summary>Whether the device keyboard is open for the field.</summary>
        public bool IsScreenKeyboardOpen => screenKeyboard != null;

        /// <summary>Whether the last pointer used was a touchscreen: a tap on the field then opens the device keyboard.</summary>
        public static bool IsTouchPointer => Pointer.current is Touchscreen;

        /// <summary>Starts receiving typed characters from the current keyboard (none on a device without one).</summary>
        public void Attach()
        {
            Detach();
            keyboard = Keyboard.current;
            if (keyboard != null)
            {
                keyboard.onTextInput += onText;
            }
        }

        /// <summary>Stops receiving characters, from the keyboard it subscribed to, and closes the device keyboard.</summary>
        public void Detach()
        {
            if (keyboard != null)
            {
                keyboard.onTextInput -= onText;
                keyboard = null;
            }

            CloseScreenKeyboard();
        }

        /// <summary>Backspace or Enter pressed this frame; call only while the dialog is on top.</summary>
        public NameEditKey PollKeys()
        {
            var current = Keyboard.current;
            if (current == null)
            {
                return NameEditKey.None;
            }

            if (current.enterKey.wasPressedThisFrame || current.numpadEnterKey.wasPressedThisFrame)
            {
                return NameEditKey.Enter;
            }

            return current.backspaceKey.wasPressedThisFrame ? NameEditKey.Backspace : NameEditKey.None;
        }

        /// <summary>Opens the device keyboard with <paramref name="text"/> (a tap on the field from a touchscreen).</summary>
        public void OpenScreenKeyboard(string text)
        {
            CloseScreenKeyboard();
            screenKeyboard = TouchScreenKeyboard.Open(text ?? string.Empty, TouchScreenKeyboardType.Default, false, false, false, false);
            lastScreenText = text;
        }

        /// <summary>
        /// One frame of the device keyboard: its text, when it changed, goes through the presenter's filter and is written
        /// back when the rules changed it. Once the keyboard closes (OK, done or focus lost) its last text stays in the field
        /// and polling stops. Returns whether the text changed.
        /// </summary>
        public bool PollScreenKeyboard()
        {
            if (screenKeyboard == null)
            {
                return false;
            }

            var typed = screenKeyboard.text;
            var changed = false;
            if (!string.Equals(typed, lastScreenText, StringComparison.Ordinal))
            {
                var filtered = presenter.ReplaceAll(typed);
                if (!string.Equals(filtered, typed, StringComparison.Ordinal) && screenKeyboard.status == TouchScreenKeyboard.Status.Visible)
                {
                    screenKeyboard.text = filtered;
                }

                lastScreenText = filtered;
                changed = true;
            }

            if (screenKeyboard.status != TouchScreenKeyboard.Status.Visible)
            {
                screenKeyboard = null;
            }

            return changed;
        }

        /// <summary>Closes the device keyboard if it is open.</summary>
        public void CloseScreenKeyboard()
        {
            if (screenKeyboard == null)
            {
                return;
            }

            screenKeyboard.active = false;
            screenKeyboard = null;
        }

        // Control characters ('\b', '\r', '\n', '\t'...) are keys, read by PollKeys; everything else goes to the typing rule.
        private void OnText(char character)
        {
            if (char.IsControl(character))
            {
                return;
            }

            presenter.Type(character);
        }
    }
}
