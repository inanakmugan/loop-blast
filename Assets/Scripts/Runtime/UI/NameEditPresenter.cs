using System;
using LoopBlast.Meta;

namespace LoopBlast.UI
{
    /// <summary>
    /// The name being typed in the "Your name" dialog (Module 47 third follow-up, D82): it starts from the current name and
    /// takes characters one at a time under the Meta typing rule (<see cref="PlayerName.TryAppend"/>), so a character the
    /// name rules would remove is never shown, there is no leading or double space, and the name stays within its length.
    /// A surrogate pair typed as two characters is judged once both halves have arrived. The mobile keyboard hands over its
    /// whole text instead (<see cref="ReplaceAll"/>), which is filtered the same way. Save goes through
    /// <see cref="ProfilePresenter.Rename"/>; the presenter itself never saves.
    /// </summary>
    public sealed class NameEditPresenter
    {
        /// <summary>The dialog's title.</summary>
        public const string Title = "Your name";

        /// <summary>The Save button's label.</summary>
        public const string SaveLabel = "Save";

        /// <summary>The Cancel button's label.</summary>
        public const string CancelLabel = "Cancel";

        private readonly int maxLength;
        private char pendingHigh;

        /// <summary>Creates the presenter for names of at most <paramref name="maxLength"/> text elements; throws below 1.</summary>
        public NameEditPresenter(int maxLength)
        {
            if (maxLength < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxLength), maxLength, "A name holds at least one character.");
            }

            this.maxLength = maxLength;
            Text = string.Empty;
        }

        /// <summary>The text typed so far.</summary>
        public string Text { get; private set; }

        /// <summary>Counts every change to <see cref="Text"/>, so the view redraws only when it moved.</summary>
        public int Revision { get; private set; }

        /// <summary>Starts editing from <paramref name="current"/> (the player's name), cleaned under the rules.</summary>
        public void Begin(string current)
        {
            pendingHigh = default;
            SetText(PlayerName.Clean(current, maxLength));
        }

        /// <summary>
        /// One typed character: accepted when the typing rule allows it. A high surrogate waits for its low surrogate; a
        /// low surrogate alone, or a high one followed by anything else, is dropped. Returns whether the text changed.
        /// </summary>
        public bool Type(char character)
        {
            if (char.IsHighSurrogate(character))
            {
                pendingHigh = character;
                return false;
            }

            string piece;
            if (char.IsLowSurrogate(character))
            {
                if (pendingHigh == default)
                {
                    return false;
                }

                piece = new string(new[] { pendingHigh, character });
            }
            else
            {
                piece = character.ToString();
            }

            pendingHigh = default;
            if (!PlayerName.TryAppend(Text, piece, maxLength, out var result))
            {
                return false;
            }

            SetText(result);
            return true;
        }

        /// <summary>Backspace: removes the last text element (a surrogate pair, or a letter with its marks, in one step).</summary>
        public bool Backspace()
        {
            pendingHigh = default;
            if (Text.Length == 0)
            {
                return false;
            }

            SetText(PlayerName.RemoveLast(Text));
            return true;
        }

        /// <summary>
        /// The mobile keyboard's whole <paramref name="typed"/> text, rebuilt character by character under the typing rule
        /// (symbols dropped, double spaces collapsed, cut at the length). Returns the filtered text, which the view writes
        /// back to the keyboard when it differs from what was typed.
        /// </summary>
        public string ReplaceAll(string typed)
        {
            pendingHigh = default;
            var source = typed ?? string.Empty;
            var text = string.Empty;
            for (var i = 0; i < source.Length; i++)
            {
                var length = char.IsHighSurrogate(source[i]) && i + 1 < source.Length && char.IsLowSurrogate(source[i + 1]) ? 2 : 1;
                if (PlayerName.TryAppend(text, source.Substring(i, length), maxLength, out var result))
                {
                    text = result;
                }

                i += length - 1;
            }

            SetText(text);
            return text;
        }

        private void SetText(string value)
        {
            if (string.Equals(value, Text, StringComparison.Ordinal))
            {
                return;
            }

            Text = value;
            Revision++;
        }
    }
}
