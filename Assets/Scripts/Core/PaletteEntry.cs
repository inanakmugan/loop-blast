using System;

namespace LoopBlast.Core
{
    /// <summary>
    /// One Color of a level palette: its index, a designer-facing name, the
    /// one-character symbol used in board text, and a display color. Hex is
    /// format-checked only; it carries no gameplay meaning.
    /// </summary>
    public sealed class PaletteEntry
    {
        /// <summary>Index of this entry in its palette.</summary>
        public ColorId Id { get; }

        /// <summary>Designer-facing name, non-empty, unique within the palette.</summary>
        public string Name { get; }

        /// <summary>Board-text code; never <see cref="Board.EmptySymbol"/> or whitespace.</summary>
        public char Symbol { get; }

        /// <summary>Display color as "#RRGGBB" (either case, stored as given).</summary>
        public string Hex { get; }

        /// <summary>Creates a validated entry; throws ArgumentException naming the entry.</summary>
        public PaletteEntry(ColorId id, string name, char symbol, string hex)
        {
            if (string.IsNullOrEmpty(name))
            {
                throw new ArgumentException($"Palette entry {id} must have a non-empty name.", nameof(name));
            }

            if (symbol == Board.EmptySymbol || char.IsWhiteSpace(symbol))
            {
                throw new ArgumentException(
                    $"Palette entry {id} ('{name}') cannot use symbol '{symbol}'; it is reserved for empty cells or is whitespace.",
                    nameof(symbol));
            }

            if (!IsHexColor(hex))
            {
                throw new ArgumentException(
                    $"Palette entry {id} ('{name}') has hex '{hex}', expected the form #RRGGBB.", nameof(hex));
            }

            Id = id;
            Name = name;
            Symbol = symbol;
            Hex = hex;
        }

        private static bool IsHexColor(string hex)
        {
            if (hex == null || hex.Length != 7 || hex[0] != '#')
            {
                return false;
            }

            for (var i = 1; i < hex.Length; i++)
            {
                var c = hex[i];
                var isHexDigit = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
                if (!isHexDigit)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
