using System;
using System.Collections.Generic;

namespace LoopBlast.ImageToLevel
{
    /// <summary>
    /// A converted Board before it has a Queue: its palette and the palette
    /// index of every cell (-1 empty), row 0 at the top. Cubes only (D68).
    /// Every colour has at least one cell and a multiple of 10 cells. Immutable.
    /// </summary>
    public sealed class CubeBoard
    {
        private readonly int[,] cells;
        private readonly int[] counts;

        /// <summary>Cells across.</summary>
        public int Width => cells.GetLength(0);

        /// <summary>Cells down.</summary>
        public int Height => cells.GetLength(1);

        /// <summary>Palette in index order.</summary>
        public IReadOnlyList<NamedColor> Palette { get; }

        /// <summary>Cubes on the Board.</summary>
        public int CubeCount { get; }

        /// <summary>Copies the grid; throws when a cell holds an index outside the palette.</summary>
        public CubeBoard(int[,] cells, IReadOnlyList<NamedColor> palette)
        {
            if (cells == null || palette == null)
            {
                throw new ArgumentNullException(cells == null ? nameof(cells) : nameof(palette));
            }

            this.cells = (int[,])cells.Clone();
            Palette = new List<NamedColor>(palette).AsReadOnly();
            counts = new int[palette.Count];
            foreach (var value in this.cells)
            {
                if (value == LabelGrid.Background)
                {
                    continue;
                }

                if (value < 0 || value >= palette.Count)
                {
                    throw new ArgumentException($"Cell value {value} is outside the {palette.Count}-colour palette.", nameof(cells));
                }

                counts[value]++;
                CubeCount++;
            }
        }

        /// <summary>Palette index at (x, y), or -1 for an empty cell.</summary>
        public int this[int x, int y] => cells[x, y];

        /// <summary>Cubes of colour <paramref name="color"/>.</summary>
        public int CountOf(int color) => counts[color];

        /// <summary>A copy of the grid, [x, y].</summary>
        public int[,] ToGrid() => (int[,])cells.Clone();

        /// <summary>True when both have the same palette (name, symbol, hex) and cells.</summary>
        public bool ContentEquals(CubeBoard other)
        {
            if (other == null || other.Width != Width || other.Height != Height || other.Palette.Count != Palette.Count)
            {
                return false;
            }

            for (var i = 0; i < Palette.Count; i++)
            {
                if (Palette[i].Name != other.Palette[i].Name || Palette[i].Symbol != other.Palette[i].Symbol || Palette[i].Hex != other.Palette[i].Hex)
                {
                    return false;
                }
            }

            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    if (cells[x, y] != other.cells[x, y])
                    {
                        return false;
                    }
                }
            }

            return true;
        }
    }
}
