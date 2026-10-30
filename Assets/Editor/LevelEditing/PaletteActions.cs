using System;
using System.Collections.Generic;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// Palette steps built on <see cref="PaletteTools"/> for the window's master
    /// palette and cleanup buttons, each meant to run inside one
    /// <see cref="DraftEditor.Apply"/>. They add no rules of their own: adding
    /// and removing go through PaletteTools, so names, symbols, hexes and
    /// renumbering follow the same checks as every other palette edit.
    /// </summary>
    public static class PaletteActions
    {
        /// <summary>
        /// The index of the palette color whose hex equals <paramref name="master"/>'s
        /// (ignoring case), leaving the draft unchanged; otherwise appends the
        /// master color, keeping its name and symbol unless this level already
        /// uses them, in which case the next free ones are taken, and returns the
        /// new index.
        /// </summary>
        public static int AddOrFind(LevelDraft draft, DraftColor master)
        {
            if (draft == null)
            {
                throw new ArgumentNullException(nameof(draft));
            }

            if (master == null)
            {
                throw new ArgumentNullException(nameof(master));
            }

            var existing = IndexOfHex(draft.Palette, master.Hex);
            if (existing >= 0)
            {
                return existing;
            }

            var name = UsesName(draft.Palette, master.Name) ? PaletteSuggestions.NextName(draft.Palette) : master.Name;
            var symbol = UsesSymbol(draft.Palette, master.Symbol) ? PaletteSuggestions.NextSymbol(draft.Palette) : master.Symbol;
            PaletteTools.Add(draft, name, symbol, master.Hex);
            return draft.Palette.Count - 1;
        }

        /// <summary>Index of the palette entry with <paramref name="hex"/> (ignoring case), or -1.</summary>
        public static int IndexOfHex(IReadOnlyList<DraftColor> palette, string hex)
        {
            if (palette == null)
            {
                throw new ArgumentNullException(nameof(palette));
            }

            for (var i = 0; i < palette.Count; i++)
            {
                if (string.Equals(palette[i].Hex, hex, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>
        /// Removes every palette color that no board cell, element and Shooter uses,
        /// through <see cref="PaletteTools.Remove"/> from the highest index down,
        /// so the remaining indices are renumbered consistently. Returns how many
        /// were removed.
        /// </summary>
        public static int RemoveUnused(LevelDraft draft)
        {
            if (draft == null)
            {
                throw new ArgumentNullException(nameof(draft));
            }

            var used = new bool[draft.Palette.Count];
            for (var y = 0; y < draft.Height; y++)
            {
                for (var x = 0; x < draft.Width; x++)
                {
                    Mark(used, draft[x, y]);
                }
            }

            for (var c = 0; c < draft.ColumnCount; c++)
            {
                foreach (var shooter in draft.Column(c))
                {
                    Mark(used, shooter.ColorIndex);
                    foreach (var member in shooter.TubeMembers)
                    {
                        Mark(used, member.ColorIndex);
                    }
                }
            }

            foreach (var element in draft.Elements)
            {
                Mark(used, element.ColorIndex);
                foreach (var stage in element.Stages)
                {
                    Mark(used, stage.ColorIndex);
                }
            }

            var removed = 0;
            for (var i = used.Length - 1; i >= 0; i--)
            {
                if (!used[i])
                {
                    PaletteTools.Remove(draft, i);
                    removed++;
                }
            }

            return removed;
        }

        private static void Mark(bool[] used, int index)
        {
            if (index >= 0 && index < used.Length)
            {
                used[index] = true;
            }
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
    }
}
