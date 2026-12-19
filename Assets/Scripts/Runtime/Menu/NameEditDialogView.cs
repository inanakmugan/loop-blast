using LoopBlast.UI;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>What a frame of input on the name dialog asked for.</summary>
    public enum NameEditAction
    {
        /// <summary>Nothing.</summary>
        None,

        /// <summary>Save (the yellow button).</summary>
        Save,

        /// <summary>Cancel (the red button) or the close button.</summary>
        Cancel,

        /// <summary>A tap on the name card: on a touchscreen it opens the device keyboard.</summary>
        Field
    }

    /// <summary>
    /// The "Your name" dialog (Module 47 third follow-up) on the D80 recipe: the blue toy panel, the purple title plate and
    /// the red toy close; a cream card with the name being typed in navy cream text and a blinking navy caret after its
    /// last character; a red Cancel and a yellow Save. Laid out by <see cref="NameEditLayout"/>. Built once with the menus;
    /// typing only rewrites the text and moves the caret. The caret shows solid right after a change, then blinks every
    /// <see cref="UiConfig.NameCaretBlinkSeconds"/>. Draws <see cref="NameEditPresenter"/>; the app root acts on
    /// <see cref="Poll"/>.
    /// </summary>
    public sealed class NameEditDialogView : DialogView
    {
        private readonly NameEditLayout layout;
        private readonly TextMeshPro nameText;
        private readonly SpriteRenderer caret;
        private readonly UiButton saveButton;
        private readonly UiButton cancelButton;
        private readonly UiButton fieldButton;
        private readonly UiButton[] dialogButtons;
        private readonly float textMaxWidth;
        private int shownRevision = -1;
        private float blinkElapsed;

        // Module 50 device fixes: the safe rect of the last layout and whether the phone keyboard is open.
        private Rect safe;
        private bool isKeyboardOpen;

        /// <summary>Creates the hidden dialog under <paramref name="parent"/>, sorted from <paramref name="baseOrder"/>.</summary>
        public NameEditDialogView(Transform parent, SpriteLibrary sprites, UiConfig config, int baseOrder)
            : base(parent, "NameEdit", sprites, config, NameEditLayout.From(config.NameEditSizes).Size, NameEditPresenter.Title, baseOrder)
        {
            layout = NameEditLayout.From(config.NameEditSizes);
            var field = layout.FieldRect;
            Card("Field", field);
            textMaxWidth = layout.TextMaxWidth(config.NameCaretGap, config.NameCaretWidth, config.NameFieldPadding);
            nameText = CardText("Name", field.center, config.NameFieldFontSize, config.CardTextColor);
            var caretHeight = UiLayout.LineHeight(config.NameFieldFontSize) * config.NameCaretHeightFraction;
            caret = sprites.MakeSquare(Root, "Caret", config.NameCaretColor, new Vector2(config.NameCaretWidth, caretHeight), baseOrder + UiLayout.DialogLayer.Text);
            caret.transform.localPosition = new Vector2(field.center.x, field.center.y);

            // The card's tap area (no face of its own): a tap opens the device keyboard on a touchscreen.
            fieldButton = UiButton.MakeImage(Root, "FieldTap", sprites, config, null, field.size, 0f, baseOrder);
            fieldButton.SetLocalPosition(field.center);

            var buttonSize = config.NameEditSizes.ButtonSize;
            cancelButton = Button("Cancel", buttonSize, NameEditPresenter.CancelLabel, UiButtonKind.Cancel);
            cancelButton.SetLocalPosition(new Vector2(layout.CancelX, layout.ButtonsY));
            saveButton = Button("Save", buttonSize, NameEditPresenter.SaveLabel, UiButtonKind.Main);
            saveButton.SetLocalPosition(new Vector2(layout.SaveX, layout.ButtonsY));
            dialogButtons = new[] { saveButton, cancelButton, fieldButton, CloseButton };
        }

        /// <summary>Test hook: the dialog's size.</summary>
        internal Vector2 DialogSize => Size;

        /// <summary>Test hook: the text shown in the card.</summary>
        internal string ShownText => nameText.text;

        /// <summary>Test hook: whether the caret shows this frame.</summary>
        internal bool IsCaretShown => caret.gameObject.activeSelf;

        /// <summary>Test hook: the caret's centre in the dialog.</summary>
        internal Vector2 CaretCenter => caret.transform.localPosition;

        /// <summary>Test hook: the world centre of Save's face.</summary>
        internal Vector2 SaveWorldCenter => saveButton.Root.position;

        /// <summary>Test hook: the world centre of Cancel's face.</summary>
        internal Vector2 CancelWorldCenter => cancelButton.Root.position;

        /// <summary>Draws <paramref name="presenter"/>'s text; rewrites and moves the caret only when it changed.</summary>
        public void Refresh(NameEditPresenter presenter)
        {
            if (presenter.Revision == shownRevision)
            {
                return;
            }

            shownRevision = presenter.Revision;
            var text = presenter.Text;
            nameText.fontSize = Config.NameFieldFontSize;
            nameText.SetText(text);
            var width = text.Length == 0 ? 0f : nameText.GetPreferredValues(text).x;
            nameText.fontSize = DialogLayout.FittedFontSize(Config.NameFieldFontSize, width, textMaxWidth);
            var drawn = Mathf.Min(width, textMaxWidth);
            var field = layout.FieldRect;
            caret.transform.localPosition = new Vector2(
                text.Length == 0 ? field.center.x : layout.CaretX(drawn, Config.NameCaretGap, Config.NameCaretWidth, Config.NameFieldPadding), field.center.y);

            // Solid right after a change, then blinking.
            blinkElapsed = 0f;
            SetCaret(true);
        }

        /// <summary>Centres the dialog on <paramref name="layout"/>'s safe rect, or puts it at the top while the keyboard is open.</summary>
        public new void ApplyLayout(in MenuLayout layout)
        {
            safe = layout.Safe;
            Place();
        }

        /// <summary>
        /// Module 50 device fixes: while the phone keyboard is open the dialog sits at the top of the safe rect, above the
        /// keyboard (<see cref="NameEditPlacement"/>); it is centred again once the keyboard closes. Called every frame;
        /// moves only when the state changed.
        /// </summary>
        public void SetKeyboardOpen(bool isOpen)
        {
            if (isOpen == isKeyboardOpen)
            {
                return;
            }

            isKeyboardOpen = isOpen;
            Place();
        }

        private void Place() =>
            Root.localPosition = NameEditPlacement.Center(safe, layout.Height, Config.NameKeyboardTopGap, isKeyboardOpen);

        /// <summary>Forgets what is shown, so the next <see cref="Refresh"/> redraws (a new edit).</summary>
        public void Invalidate() => shownRevision = -1;

        /// <summary>Handles one frame of <paramref name="input"/>; nothing while coming in or going out.</summary>
        public NameEditAction Poll(in UiPointer input)
        {
            if (IsBusy)
            {
                Press.Cancel();
                return NameEditAction.None;
            }

            var tapped = Press.Poll(input, dialogButtons);
            if (tapped == null)
            {
                return NameEditAction.None;
            }

            if (tapped == saveButton)
            {
                return NameEditAction.Save;
            }

            return tapped == fieldButton ? NameEditAction.Field : NameEditAction.Cancel;
        }

        /// <summary>Advances the motion, the press squash and the caret's blink.</summary>
        public void Animate(float deltaSeconds)
        {
            AnimateDialog(deltaSeconds, dialogButtons);
            if (!IsShown)
            {
                return;
            }

            var period = Config.NameCaretBlinkSeconds;
            blinkElapsed = (blinkElapsed + deltaSeconds) % (2f * period);
            var isOn = blinkElapsed < period;
            SetCaret(isOn);
        }

        private void SetCaret(bool isOn)
        {
            if (caret.gameObject.activeSelf != isOn)
            {
                caret.gameObject.SetActive(isOn);
            }
        }
    }
}
