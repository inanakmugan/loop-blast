using System;
using System.Collections.Generic;
using System.Globalization;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// Free names and symbols for colors the window adds (the Add button, and
    /// "Palette from PNG"), so a new entry never collides with an existing one
    /// and the designer renames it afterwards if they like. Pure.
    /// </summary>
    public static class PaletteSuggestions
    {
        /// <summary>Hex of a color added with the Add button: a neutral grey the designer recolours.</summary>
        public const string NewColorHex = "#9E9E9E";

        // Symbols tried in order; the same letters PixelImport starts its proposals with.
        private const string SymbolCandidates = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";

        /// <summary>The first "colorN" (N from 1) that no entry of <paramref name="palette"/> uses.</summary>
        public static string NextName(IReadOnlyList<DraftColor> palette)
        {
            RequirePalette(palette);
            for (var n = 1; ; n++)
            {
                var name = PixelImport.DefaultColorNamePrefix + n.ToString(CultureInfo.InvariantCulture);
                if (!UsesName(palette, name))
                {
                    return name;
                }
            }
        }

        /// <summary>The first of A-Z, a-z, 0-9 that no entry uses; throws when all are taken.</summary>
        public static char NextSymbol(IReadOnlyList<DraftColor> palette)
        {
            RequirePalette(palette);
            foreach (var symbol in SymbolCandidates)
            {
                if (!UsesSymbol(palette, symbol))
                {
                    return symbol;
                }
            }

            throw new InvalidOperationException($"Every symbol of {SymbolCandidates} is already used.");
        }

        /// <summary>The entry the Add button appends: next free name and symbol, <see cref="NewColorHex"/>.</summary>
        public static DraftColor NewColor(IReadOnlyList<DraftColor> palette) =>
            new DraftColor(NextName(palette), NextSymbol(palette), NewColorHex);

        /// <summary>
        /// The colors of <paramref name="proposal"/> whose hex is not already in
        /// <paramref name="palette"/> (compared by RGB value, so case does not
        /// matter), in proposal order, each with the next free name and symbol
        /// after the palette and the earlier additions. Existing entries are
        /// never touched, so no index is renumbered.
        /// </summary>
        public static IReadOnlyList<DraftColor> NewColorsFrom(IReadOnlyList<DraftColor> palette, IReadOnlyList<DraftColor> proposal)
        {
            RequirePalette(palette);
            if (proposal == null)
            {
                throw new ArgumentNullException(nameof(proposal));
            }

            var extended = new List<DraftColor>(palette);
            var additions = new List<DraftColor>();
            foreach (var color in proposal)
            {
                if (UsesHex(extended, color.Hex))
                {
                    continue;
                }

                var added = new DraftColor(NextName(extended), NextSymbol(extended), color.Hex);
                extended.Add(added);
                additions.Add(added);
            }

            return additions.AsReadOnly();
        }

        private static bool UsesName(IReadOnlyList<DraftColor> palette, string name)
        {
            foreach (var entry in palette)
            {
                if (string.Equals(entry.Name, name, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool UsesSymbol(IReadOnlyList<DraftColor> palette, char symbol)
        {
            foreach (var entry in palette)
            {
                if (entry.Symbol == symbol)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool UsesHex(IReadOnlyList<DraftColor> palette, string hex)
        {
            foreach (var entry in palette)
            {
                if (string.Equals(entry.Hex, hex, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static void RequirePalette(IReadOnlyList<DraftColor> palette)
        {
            if (palette == null)
            {
                throw new ArgumentNullException(nameof(palette));
            }
        }
    }
}
