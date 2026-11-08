using LoopBlast.Core;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The level palette as drawing colours (R7, Module 30): parsed once per
    /// level by GameView.Build and handed to every view that tints by Colour,
    /// so no per-frame or per-shot path parses a hex string. Pure functions.
    /// </summary>
    public static class PaletteColors
    {
        /// <summary>
        /// One colour per entry of <paramref name="palette"/>, indexed by
        /// ColorId value; an unparsable hex shows as <see cref="Layout.InvalidPaletteColor"/>.
        /// </summary>
        public static Color[] Parse(Palette palette)
        {
            var colors = new Color[palette.Count];
            for (var i = 0; i < colors.Length; i++)
            {
                colors[i] = ParseHex(palette[new ColorId(i)].Hex);
            }

            return colors;
        }

        /// <summary>Parses a palette hex such as "#F063B0"; a bad value shows as <see cref="Layout.InvalidPaletteColor"/>.</summary>
        public static Color ParseHex(string hex) =>
            ColorUtility.TryParseHtmlString(hex, out var color) ? color : Layout.InvalidPaletteColor;
    }
}
