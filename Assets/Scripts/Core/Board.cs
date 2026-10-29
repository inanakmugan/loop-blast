using System;
using System.Collections.Generic;

namespace LoopBlast.Core
{
    /// <summary>
    /// The pixel-art picture as an immutable grid of Cubes. x is the column from
    /// the left, y the row from the top, (0, 0) is the top-left cell; a null cell
    /// is empty. Cube counts are computed once so the validator and simulation
    /// can read them without rescanning. Each Cell also carries a Surprise flag
    /// (D39), meaningful only on a Cube.
    /// </summary>
    public sealed class Board
    {
        /// <summary>The board-text character for an empty cell.</summary>
        public const char EmptySymbol = '.';

        private readonly ColorId?[,] cells;
        private readonly bool[,] surprise;
        private readonly Dictionary<ColorId, int> cubeCounts;

        /// <summary>Number of columns. At least 1.</summary>
        public int Width { get; }

        /// <summary>Number of rows. At least 1.</summary>
        public int Height { get; }

        /// <summary>Number of non-empty cells.</summary>
        public int TotalCubeCount { get; }

        /// <summary>
        /// Number of Cells with the Surprise flag (D39). A flag on a Cell without
        /// a Cube is constructible so the validator can report SurpriseOnEmpty.
        /// </summary>
        public int SurpriseCount { get; }

        /// <summary>Every coordinate on the board, row by row from the top, left to right.</summary>
        public IEnumerable<Coord> Cells => EnumerateCells();

        /// <summary>The Cube at <paramref name="cell"/>, or null if empty; throws outside the board.</summary>
        public ColorId? this[Coord cell] => this[cell.X, cell.Y];

        /// <summary>The Cube at (x, y), or null if empty; throws outside the board.</summary>
        public ColorId? this[int x, int y]
        {
            get
            {
                if (x < 0 || x >= Width || y < 0 || y >= Height)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(x), $"Cell {new Coord(x, y)} is outside the {Width}x{Height} board.");
                }

                return cells[x, y];
            }
        }

        /// <summary>
        /// Creates a board from an array indexed [x, y] (GetLength(0) is the width).
        /// The array is copied, so later changes to it do not affect the board.
        /// </summary>
        public Board(ColorId?[,] cells)
            : this(cells, null)
        {
        }

        /// <summary>
        /// Creates a board from an array indexed [x, y] (GetLength(0) is the width)
        /// and Surprise flags of the same size (D39); null means no flags. Both
        /// arrays are copied. Throws when the flag array's size differs.
        /// </summary>
        public Board(ColorId?[,] cells, bool[,] surprise)
        {
            if (cells == null)
            {
                throw new ArgumentNullException(nameof(cells));
            }

            Width = cells.GetLength(0);
            Height = cells.GetLength(1);
            if (Width == 0 || Height == 0)
            {
                throw new ArgumentException($"Board must be at least 1x1, got {Width}x{Height}.", nameof(cells));
            }

            if (surprise != null && (surprise.GetLength(0) != Width || surprise.GetLength(1) != Height))
            {
                throw new ArgumentException(
                    $"Surprise flags are {surprise.GetLength(0)}x{surprise.GetLength(1)}; the board is {Width}x{Height}.", nameof(surprise));
            }

            this.cells = (ColorId?[,])cells.Clone();
            this.surprise = surprise == null ? new bool[Width, Height] : (bool[,])surprise.Clone();
            cubeCounts = new Dictionary<ColorId, int>();
            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    if (this.surprise[x, y])
                    {
                        SurpriseCount++;
                    }

                    var color = this.cells[x, y];
                    if (!color.HasValue)
                    {
                        continue;
                    }

                    cubeCounts.TryGetValue(color.Value, out var count);
                    cubeCounts[color.Value] = count + 1;
                    TotalCubeCount++;
                }
            }
        }

        /// <summary>
        /// Builds a board from text rows, top to bottom, one palette symbol per
        /// cell and <see cref="EmptySymbol"/> for empty. Throws ArgumentException
        /// naming the row for ragged rows and the symbol and cell for unknown symbols.
        /// </summary>
        public static Board FromRows(IReadOnlyList<string> rows, Palette palette)
        {
            if (rows == null)
            {
                throw new ArgumentNullException(nameof(rows));
            }

            if (palette == null)
            {
                throw new ArgumentNullException(nameof(palette));
            }

            if (rows.Count == 0 || rows[0] == null || rows[0].Length == 0)
            {
                throw new ArgumentException("Board rows must contain at least one non-empty row.", nameof(rows));
            }

            var width = rows[0].Length;
            var height = rows.Count;
            var grid = new ColorId?[width, height];
            for (var y = 0; y < height; y++)
            {
                var row = rows[y];
                if (row == null || row.Length != width)
                {
                    throw new ArgumentException(
                        $"Board row {y} has length {row?.Length ?? 0}, expected {width} like row 0.", nameof(rows));
                }

                for (var x = 0; x < width; x++)
                {
                    var symbol = row[x];
                    if (symbol == EmptySymbol)
                    {
                        continue;
                    }

                    if (!palette.TryGetBySymbol(symbol, out var entry))
                    {
                        throw new ArgumentException(
                            $"Unknown board symbol '{symbol}' at {new Coord(x, y)}; it is not in the palette.", nameof(rows));
                    }

                    grid[x, y] = entry.Id;
                }
            }

            return new Board(grid);
        }

        /// <summary>Number of Cubes of <paramref name="color"/>; 0 if the color does not appear.</summary>
        public int CubeCount(ColorId color) => cubeCounts.TryGetValue(color, out var count) ? count : 0;

        /// <summary>True when <paramref name="cell"/> lies on the board.</summary>
        public bool IsInside(Coord cell) => cell.X >= 0 && cell.X < Width && cell.Y >= 0 && cell.Y < Height;

        /// <summary>
        /// True when (x, y) carries the Surprise flag (D39): the Cube there is a
        /// normal Cube everywhere in the model, and only the view hides its Color
        /// until the simulation reveals it. Throws outside the board.
        /// </summary>
        public bool IsSurprise(int x, int y)
        {
            if (x < 0 || x >= Width || y < 0 || y >= Height)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(x), $"Cell {new Coord(x, y)} is outside the {Width}x{Height} board.");
            }

            return surprise[x, y];
        }

        /// <summary>
        /// A copy of this board whose Surprise flags are exactly
        /// <paramref name="surpriseCells"/>. Throws ArgumentException naming the
        /// cell for a cell outside the board or listed twice.
        /// </summary>
        public Board WithSurprise(IReadOnlyList<Coord> surpriseCells)
        {
            if (surpriseCells == null)
            {
                throw new ArgumentNullException(nameof(surpriseCells));
            }

            var flags = new bool[Width, Height];
            for (var i = 0; i < surpriseCells.Count; i++)
            {
                var cell = surpriseCells[i];
                if (!IsInside(cell))
                {
                    throw new ArgumentException($"Surprise cell {cell} is outside the {Width}x{Height} board.", nameof(surpriseCells));
                }

                if (flags[cell.X, cell.Y])
                {
                    throw new ArgumentException($"Surprise cell {cell} is listed twice.", nameof(surpriseCells));
                }

                flags[cell.X, cell.Y] = true;
            }

            return new Board(cells, flags);
        }

        private IEnumerable<Coord> EnumerateCells()
        {
            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    yield return new Coord(x, y);
                }
            }
        }
    }
}
