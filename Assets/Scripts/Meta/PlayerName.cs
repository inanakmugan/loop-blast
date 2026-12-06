using System;
using System.Globalization;
using System.Text;

namespace LoopBlast.Meta
{
    /// <summary>
    /// The player name rules (Module 47, D82): letters of any script, digits and single spaces, trimmed, 1 to
    /// <see cref="MetaConfig.PlayerNameMaxLength"/> characters; anything else is removed rather than refused, so whatever
    /// a saved or typed name holds becomes a usable name or keeps the old one. A combining mark (the vowel signs of
    /// Devanagari, Thai and the like, or a decomposed accent) stays when it follows a kept letter, and the length counts
    /// text elements, so a letter with its marks or a surrogate pair is one character. Pure; the save, the profile and
    /// the tests share it.
    /// </summary>
    public static class PlayerName
    {
        private const char Space = ' ';

        /// <summary>
        /// <paramref name="raw"/> under the rules: whitespace becomes a space; every character that is not a letter, a
        /// digit, a space or a combining mark after a kept letter is removed; runs of spaces become one; the result is
        /// trimmed, cut to <paramref name="maxLength"/> text elements and trimmed again. "" when nothing is left (null
        /// reads as ""). Throws when <paramref name="maxLength"/> is below 1.
        /// </summary>
        public static string Clean(string raw, int maxLength)
        {
            if (maxLength < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxLength), maxLength, "A name holds at least one character.");
            }

            if (string.IsNullOrEmpty(raw))
            {
                return string.Empty;
            }

            var kept = new StringBuilder(raw.Length);
            var isAfterLetter = false;
            for (var i = 0; i < raw.Length; i++)
            {
                var c = raw[i];
                if (char.IsWhiteSpace(c))
                {
                    if (kept.Length > 0 && kept[kept.Length - 1] != Space)
                    {
                        kept.Append(Space);
                    }

                    isAfterLetter = false;
                    continue;
                }

                // A surrogate pair is one letter or none: both halves are kept or dropped together.
                var length = char.IsHighSurrogate(c) && i + 1 < raw.Length && char.IsLowSurrogate(raw[i + 1]) ? 2 : 1;
                var category = CharUnicodeInfo.GetUnicodeCategory(raw, i);
                if (IsLetterOrDigit(category))
                {
                    kept.Append(raw, i, length);
                    isAfterLetter = true;
                }
                else if (isAfterLetter && IsMark(category))
                {
                    kept.Append(raw, i, length);
                }
                else
                {
                    isAfterLetter = false;
                }

                i += length - 1;
            }

            return Cut(kept.ToString().Trim(Space), maxLength).Trim(Space);
        }

        /// <summary>
        /// The name after the name dialog's Save with <paramref name="answer"/>: <paramref name="current"/> when the answer
        /// is null or cleans to nothing (an empty field), otherwise the cleaned answer.
        /// </summary>
        public static string Apply(string current, string answer, int maxLength)
        {
            if (answer == null)
            {
                return current;
            }

            var cleaned = Clean(answer, maxLength);
            return cleaned.Length == 0 ? current : cleaned;
        }

        /// <summary>The saved <paramref name="name"/> cleaned, or <paramref name="fallback"/> when nothing of it is left (a missing or hand-edited save).</summary>
        public static string OrDefault(string name, string fallback, int maxLength)
        {
            var cleaned = Clean(name, maxLength);
            return cleaned.Length == 0 ? fallback : cleaned;
        }

        /// <summary>Whether <paramref name="name"/> is already a clean name (non-empty and unchanged by <see cref="Clean"/>).</summary>
        public static bool IsValid(string name, int maxLength) =>
            !string.IsNullOrEmpty(name) && string.Equals(Clean(name, maxLength), name, StringComparison.Ordinal);

        /// <summary>
        /// The typing rule (Module 47 third follow-up): whether <paramref name="piece"/>, one character or one surrogate pair
        /// as typed, may follow <paramref name="text"/>, and the text with it. Accepted: a letter or digit while the name has
        /// fewer than <paramref name="maxLength"/> text elements; a combining mark directly after a letter (it joins that
        /// letter, so it fits even at the limit); a space when the text is not empty, does not end with a space and is
        /// below the limit.
        /// Everything else (symbols, punctuation, emoji, control characters, a leading or a double space) is refused, and
        /// <paramref name="result"/> is then <paramref name="text"/> unchanged. Text built only through this rule is a clean
        /// name once a trailing space is trimmed.
        /// </summary>
        public static bool TryAppend(string text, string piece, int maxLength, out string result)
        {
            if (maxLength < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxLength), maxLength, "A name holds at least one character.");
            }

            var current = text ?? string.Empty;
            result = current;
            if (string.IsNullOrEmpty(piece) || piece.Length > 2 || (piece.Length == 2 && !char.IsSurrogatePair(piece[0], piece[1])))
            {
                return false;
            }

            var category = CharUnicodeInfo.GetUnicodeCategory(piece, 0);
            if (piece.Length == 1 && piece[0] == Space)
            {
                // A space takes a place too: at the limit nothing could follow it.
                if (current.Length == 0 || current[current.Length - 1] == Space || LengthOf(current) >= maxLength)
                {
                    return false;
                }

                result = current + piece;
                return true;
            }

            if (IsMark(category))
            {
                if (!EndsWithLetter(current))
                {
                    return false;
                }

                result = current + piece;
                return true;
            }

            if (!IsLetterOrDigit(category) || LengthOf(current) >= maxLength)
            {
                return false;
            }

            result = current + piece;
            return true;
        }

        /// <summary>
        /// <paramref name="text"/> without its last text element (Module 47 third follow-up: Backspace): a surrogate pair, or
        /// a letter with its combining marks, goes in one step. "" stays "" (null reads as "").
        /// </summary>
        public static string RemoveLast(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            var info = new StringInfo(text);
            var keep = info.LengthInTextElements - 1;
            return keep < 1 ? string.Empty : info.SubstringByTextElements(0, keep);
        }

        // Whether the last code point of text is a letter or digit, or a mark that follows one (marks are only ever typed
        // after a letter or digit, so the last one already carries that check), as Clean keeps marks.
        private static bool EndsWithLetter(string text)
        {
            if (text.Length == 0)
            {
                return false;
            }

            var last = text.Length - 1;
            if (char.IsLowSurrogate(text[last]) && last > 0 && char.IsHighSurrogate(text[last - 1]))
            {
                last--;
            }

            var category = CharUnicodeInfo.GetUnicodeCategory(text, last);
            return IsLetterOrDigit(category) || IsMark(category);
        }

        /// <summary>The number of text elements (user-perceived characters) in <paramref name="name"/>.</summary>
        public static int LengthOf(string name) => string.IsNullOrEmpty(name) ? 0 : new StringInfo(name).LengthInTextElements;

        private static string Cut(string text, int maxLength)
        {
            var info = new StringInfo(text);
            return info.LengthInTextElements <= maxLength ? text : info.SubstringByTextElements(0, maxLength);
        }

        private static bool IsLetterOrDigit(UnicodeCategory category)
        {
            switch (category)
            {
                case UnicodeCategory.UppercaseLetter:
                case UnicodeCategory.LowercaseLetter:
                case UnicodeCategory.TitlecaseLetter:
                case UnicodeCategory.ModifierLetter:
                case UnicodeCategory.OtherLetter:
                case UnicodeCategory.DecimalDigitNumber:
                    return true;
                default:
                    return false;
            }
        }

        private static bool IsMark(UnicodeCategory category) =>
            category == UnicodeCategory.NonSpacingMark || category == UnicodeCategory.SpacingCombiningMark
            || category == UnicodeCategory.EnclosingMark;
    }
}
