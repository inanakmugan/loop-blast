using System;
using System.Collections.Generic;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// Text grid and picture imports that fill gaps in the level palette from
    /// the master palette before importing, so a drawing in master colors comes
    /// in without first adding each color by hand. Each method changes the draft
    /// it is given (palette, then board) and is meant to run inside one
    /// <see cref="DraftEditor.Apply"/>, so the added colors and the cells are one
    /// undo step. Anything the master palette does not cover is reported exactly
    /// as the plain imports report it.
    /// </summary>
    public static class MasterImport
    {
        private const string AddedPrefix = "Added from master palette: ";

        /// <summary>
        /// Imports <paramref name="text"/> as the board. Every symbol in the text
        /// that the level palette lacks but the master palette has is resolved in
        /// order of first appearance: when a level color already has that master
        /// color's hex (ignoring case) its cells take that existing color and
        /// nothing is added, because two entries with one hex would look identical
        /// (DuplicatePaletteHex); otherwise the master color is added with its
        /// symbol, name and hex (the next free name when the name is taken).
        /// Symbols in neither palette stay empty and are reported. Throws
        /// ArgumentException when the text cannot be imported at all (for example,
        /// it is empty).
        /// </summary>
        public static MasterTextGridResult ImportTextGrid(LevelDraft draft, string text, IReadOnlyList<DraftColor> master)
        {
            RequireArguments(draft, master);
            var probe = TextGrid.Import(text, draft.Palette);
            if (!probe.Succeeded)
            {
                throw new ArgumentException(probe.Error, nameof(text));
            }

            var added = new List<DraftColor>();
            var mapped = new List<(char Symbol, DraftColor Existing)>();
            var mappedIndex = new Dictionary<char, int>();
            foreach (var unknown in probe.Unknown)
            {
                if (FindSymbol(draft.Palette, unknown.Symbol) >= 0 || mappedIndex.ContainsKey(unknown.Symbol))
                {
                    continue;
                }

                var index = FindSymbol(master, unknown.Symbol);
                if (index < 0)
                {
                    continue;
                }

                var color = master[index];
                var existing = PaletteActions.IndexOfHex(draft.Palette, color.Hex);
                if (existing >= 0)
                {
                    mappedIndex.Add(unknown.Symbol, existing);
                    mapped.Add((unknown.Symbol, draft.Palette[existing]));
                    continue;
                }

                var name = HasName(draft.Palette, color.Name) ? PaletteSuggestions.NextName(draft.Palette) : color.Name;
                PaletteTools.Add(draft, name, color.Symbol, color.Hex);
                added.Add(draft.Palette[draft.Palette.Count - 1]);
            }

            var grid = added.Count > 0 ? TextGrid.Import(text, draft.Palette) : probe;
            var cells = grid.ToGrid();
            var unresolved = new List<UnknownSymbol>();
            foreach (var unknown in grid.Unknown)
            {
                if (mappedIndex.TryGetValue(unknown.Symbol, out var target))
                {
                    cells[unknown.X, unknown.Y] = target;
                }
                else
                {
                    unresolved.Add(unknown);
                }
            }

            BoardTools.SetCells(draft, cells);
            return new MasterTextGridResult(unresolved, added, mapped);
        }

        /// <summary>
        /// Imports an RGBA picture as the board. Every outlier color (near no
        /// level color) that lies within <paramref name="tolerance"/> of a master
        /// color adds its nearest master color (lower master index on ties) to the
        /// level palette, unless a level color already has that hex; the picture
        /// is then matched against the extended palette, so those pixels take the
        /// added colors. The added colors go to <paramref name="added"/>, in
        /// master order. Only pixels near no level and no master color remain
        /// outliers. Throws ArgumentException for a bad size or palette hex.
        /// </summary>
        public static PixelImportResult ImportPixels(
            LevelDraft draft,
            int width,
            int height,
            byte[] rgba,
            IReadOnlyList<DraftColor> master,
            List<DraftColor> added,
            int tolerance = PixelImport.DefaultTolerance)
        {
            RequireArguments(draft, master);
            if (added == null)
            {
                throw new ArgumentNullException(nameof(added));
            }

            var first = PixelImport.Import(width, height, rgba, draft.Palette, tolerance);
            var chosen = new SortedSet<int>();
            foreach (var group in first.Groups)
            {
                var index = NearestMaster(group.Hex, master, tolerance);
                if (index >= 0)
                {
                    chosen.Add(index);
                }
            }

            foreach (var index in chosen)
            {
                var before = draft.Palette.Count;
                var at = PaletteActions.AddOrFind(draft, master[index]);
                if (draft.Palette.Count > before)
                {
                    added.Add(draft.Palette[at]);
                }
            }

            var result = added.Count > 0 ? PixelImport.Import(width, height, rgba, draft.Palette, tolerance) : first;
            BoardTools.SetCells(draft, result.ToGrid());
            return result;
        }

        /// <summary>"Added from master palette: red R, lime L", or null when nothing was added.</summary>
        public static string AddedMessage(IReadOnlyList<DraftColor> added)
        {
            if (added == null || added.Count == 0)
            {
                return null;
            }

            var parts = new string[added.Count];
            for (var i = 0; i < parts.Length; i++)
            {
                parts[i] = added[i].Name + " " + added[i].Symbol;
            }

            return AddedPrefix + string.Join(", ", parts);
        }

        // Nearest master color within tolerance (RGB Euclidean, as PixelImport), lower index on ties; -1 if none.
        private static int NearestMaster(string hex, IReadOnlyList<DraftColor> master, int tolerance)
        {
            if (!PaletteTools.TryParseHex(hex, out var r, out var g, out var b))
            {
                return -1;
            }

            var best = -1;
            var bestSquared = tolerance * tolerance;
            for (var i = 0; i < master.Count; i++)
            {
                if (!PaletteTools.TryParseHex(master[i].Hex, out var mr, out var mg, out var mb))
                {
                    continue;
                }

                var dr = r - mr;
                var dg = g - mg;
                var db = b - mb;
                var squared = dr * dr + dg * dg + db * db;
                if (squared < bestSquared || (best < 0 && squared == bestSquared))
                {
                    best = i;
                    bestSquared = squared;
                }
            }

            return best;
        }

        private static int FindSymbol(IReadOnlyList<DraftColor> palette, char symbol)
        {
            for (var i = 0; i < palette.Count; i++)
            {
                if (palette[i].Symbol == symbol)
                {
                    return i;
                }
            }

            return -1;
        }

        private static bool HasName(IReadOnlyList<DraftColor> palette, string name)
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

        private static void RequireArguments(LevelDraft draft, IReadOnlyList<DraftColor> master)
        {
            if (draft == null)
            {
                throw new ArgumentNullException(nameof(draft));
            }

            if (master == null)
            {
                throw new ArgumentNullException(nameof(master));
            }
        }
    }

    /// <summary>What <see cref="MasterImport.ImportTextGrid"/> did beyond the plain import.</summary>
    public sealed class MasterTextGridResult
    {
        /// <summary>Symbols in neither palette, left empty, by position.</summary>
        public IReadOnlyList<UnknownSymbol> Unknown { get; }

        /// <summary>Master colors added to the level palette, in order of first appearance.</summary>
        public IReadOnlyList<DraftColor> Added { get; }

        /// <summary>Symbols written with an existing level color that already had the master color's hex.</summary>
        public IReadOnlyList<(char Symbol, DraftColor Existing)> Mapped { get; }

        internal MasterTextGridResult(List<UnknownSymbol> unknown, List<DraftColor> added, List<(char Symbol, DraftColor Existing)> mapped)
        {
            Unknown = unknown.AsReadOnly();
            Added = added.AsReadOnly();
            Mapped = mapped.AsReadOnly();
        }

        /// <summary>"Y mapped to existing yellow Q, …", or null when nothing was mapped.</summary>
        public string MappedMessage()
        {
            if (Mapped.Count == 0)
            {
                return null;
            }

            var parts = new string[Mapped.Count];
            for (var i = 0; i < parts.Length; i++)
            {
                parts[i] = $"{Mapped[i].Symbol} mapped to existing {Mapped[i].Existing.Name} {Mapped[i].Existing.Symbol}";
            }

            return string.Join(", ", parts);
        }
    }
}
