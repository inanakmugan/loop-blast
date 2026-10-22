using System;

namespace LoopBlast.Core
{
    /// <summary>
    /// One rule violation found by <see cref="LevelValidator"/>. Code is stable so
    /// tests and the editor can match on it; the location fields that apply are
    /// set so the editor can highlight the offending element.
    /// </summary>
    public sealed class ValidationError
    {
        /// <summary>Stable rule code, one of the LevelValidator constants.</summary>
        public string Code { get; }

        /// <summary>Human-readable description naming the element and the numbers involved.</summary>
        public string Message { get; }

        /// <summary>The Color concerned, when the rule is per color.</summary>
        public ColorId? Color { get; }

        /// <summary>The board cell concerned, when the rule is about a cell.</summary>
        public Coord? Cell { get; }

        /// <summary>The queue column concerned, when the rule is about a queue cell.</summary>
        public int? Column { get; }

        /// <summary>The queue row concerned, when the rule is about a queue cell.</summary>
        public int? Row { get; }

        /// <summary>The link group concerned, when the rule is about a link.</summary>
        public int? LinkId { get; }

        /// <summary>Creates an error; code and message must be non-empty.</summary>
        public ValidationError(
            string code,
            string message,
            ColorId? color = null,
            Coord? cell = null,
            int? column = null,
            int? row = null,
            int? linkId = null)
        {
            if (string.IsNullOrEmpty(code))
            {
                throw new ArgumentException("Validation error code must be non-empty.", nameof(code));
            }

            if (string.IsNullOrEmpty(message))
            {
                throw new ArgumentException($"Validation error {code} must have a message.", nameof(message));
            }

            Code = code;
            Message = message;
            Color = color;
            Cell = cell;
            Column = column;
            Row = row;
            LinkId = linkId;
        }

        /// <summary>Formats as "Code: Message".</summary>
        public override string ToString() => Code + ": " + Message;
    }
}
