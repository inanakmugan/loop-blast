using System;

namespace LoopBlast.ImageToLevel
{
    /// <summary>
    /// A palette colour as the level file stores it: name, board-text symbol
    /// and "#RRGGBB". Used for the master palette handed in by the Editor and
    /// for the palette of a converted Board. Immutable.
    /// </summary>
    public sealed class NamedColor
    {
        /// <summary>Palette name, e.g. "red".</summary>
        public string Name { get; }

        /// <summary>Board-text symbol, e.g. 'R'.</summary>
        public char Symbol { get; }

        /// <summary>"#RRGGBB".</summary>
        public string Hex { get; }

        /// <summary>The colour in OKLab, from <see cref="Hex"/>.</summary>
        public OkLabColor Lab { get; }

        /// <summary>Creates the colour; throws for an empty name or a hex that is not "#RRGGBB".</summary>
        public NamedColor(string name, char symbol, string hex)
        {
            if (string.IsNullOrEmpty(name))
            {
                throw new ArgumentException("A colour needs a name.", nameof(name));
            }

            Name = name;
            Symbol = symbol;
            ColorSpace.ParseHex(hex, out var r, out var g, out var b);
            Hex = ColorSpace.FormatHex(r, g, b);
            Lab = ColorSpace.ToOkLab(r, g, b);
        }
    }
}
