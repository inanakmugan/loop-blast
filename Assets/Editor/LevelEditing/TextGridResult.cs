using System;
using System.Collections.Generic;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>Outcome of <see cref="TextGrid.Import"/>: a grid plus unknown symbols, or why there is no grid.</summary>
    public sealed class TextGridResult
    {
        private readonly int[,] cells;

        /// <summary>Board columns; 0 on failure.</summary>
        public int Width => cells.GetLength(0);

        /// <summary>Board rows; 0 on failure.</summary>
        public int Height => cells.GetLength(1);

        /// <summary>Characters that matched no palette symbol, row-major from the top-left.</summary>
        public IReadOnlyList<UnknownSymbol> Unknown { get; }

        /// <summary>Why the text gave no grid; null on success.</summary>
        public string Error { get; }

        /// <summary>True when a grid was read (unknown symbols may still be reported).</summary>
        public bool Succeeded => Error == null;

        /// <summary>Palette index or <see cref="LevelDraft.EmptyCell"/> at (x, y), row 0 at the top.</summary>
        public int this[int x, int y] => cells[x, y];

        private TextGridResult(int[,] cells, IReadOnlyList<UnknownSymbol> unknown, string error)
        {
            this.cells = cells;
            Unknown = unknown;
            Error = error;
        }

        /// <summary>A copy of the grid, indexed [x, y], for <see cref="BoardTools.SetCells"/>.</summary>
        public int[,] ToGrid() => (int[,])cells.Clone();

        internal static TextGridResult Success(int[,] cells, List<UnknownSymbol> unknown) =>
            new TextGridResult(cells, unknown.AsReadOnly(), null);

        internal static TextGridResult Failure(string error) =>
            new TextGridResult(new int[0, 0], Array.Empty<UnknownSymbol>(), error);
    }
}
