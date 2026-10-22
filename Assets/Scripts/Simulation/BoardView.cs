using System;
using System.Collections.Generic;
using LoopBlast.Core;

namespace LoopBlast.Simulation
{
    /// <summary>
    /// The Board as the simulation sees it during play: a copy of the level's
    /// Board from which Cubes are destroyed. Public members only read; only the
    /// simulation removes Cubes. Coordinates match <see cref="Board"/>: x from
    /// the left, y from the top.
    /// </summary>
    public sealed class BoardView
    {
        private readonly ColorId?[,] cells;
        private readonly Dictionary<ColorId, int> cubeCounts;

        /// <summary>Number of columns.</summary>
        public int Width { get; }

        /// <summary>Number of rows.</summary>
        public int Height { get; }

        /// <summary>Cubes still on the Board; 0 means the level is won.</summary>
        public int TotalCubeCount { get; private set; }

        /// <summary>The Cube at (x, y), or null if empty or destroyed; throws outside the board.</summary>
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

        /// <summary>Copies <paramref name="source"/>; the source Board is never changed.</summary>
        public BoardView(Board source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            Width = source.Width;
            Height = source.Height;
            cells = new ColorId?[Width, Height];
            cubeCounts = new Dictionary<ColorId, int>();
            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    var color = source[x, y];
                    cells[x, y] = color;
                    if (color.HasValue)
                    {
                        cubeCounts.TryGetValue(color.Value, out var count);
                        cubeCounts[color.Value] = count + 1;
                        TotalCubeCount++;
                    }
                }
            }
        }

        /// <summary>Cubes of <paramref name="color"/> still on the Board.</summary>
        public int CubeCount(ColorId color) => cubeCounts.TryGetValue(color, out var count) ? count : 0;

        /// <summary>
        /// The first Cube a ray from <paramref name="edge"/> meets in column or row
        /// <paramref name="index"/> (column for Bottom and Top, row for Right and
        /// Left), or null when the line is empty. This is the only Cube a shot
        /// along that line can hit (MECHANICS section 4).
        /// </summary>
        public Coord? FirstCube(Edge edge, int index)
        {
            switch (edge)
            {
                case Edge.Bottom:
                    RequireIndex(index, Width, edge);
                    for (var y = Height - 1; y >= 0; y--)
                    {
                        if (cells[index, y].HasValue)
                        {
                            return new Coord(index, y);
                        }
                    }

                    return null;
                case Edge.Right:
                    RequireIndex(index, Height, edge);
                    for (var x = Width - 1; x >= 0; x--)
                    {
                        if (cells[x, index].HasValue)
                        {
                            return new Coord(x, index);
                        }
                    }

                    return null;
                case Edge.Top:
                    RequireIndex(index, Width, edge);
                    for (var y = 0; y < Height; y++)
                    {
                        if (cells[index, y].HasValue)
                        {
                            return new Coord(index, y);
                        }
                    }

                    return null;
                case Edge.Left:
                    RequireIndex(index, Height, edge);
                    for (var x = 0; x < Width; x++)
                    {
                        if (cells[x, index].HasValue)
                        {
                            return new Coord(x, index);
                        }
                    }

                    return null;
                default:
                    throw new ArgumentOutOfRangeException(nameof(edge), edge, "Unknown edge.");
            }
        }

        // Removes the Cube at cell; the caller has checked that it exists.
        internal void Destroy(Coord cell)
        {
            var color = cells[cell.X, cell.Y].Value;
            cells[cell.X, cell.Y] = null;
            cubeCounts[color]--;
            TotalCubeCount--;
        }

        private static void RequireIndex(int index, int count, Edge edge)
        {
            if (index < 0 || index >= count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, $"{edge} edge index must be 0..{count - 1}.");
            }
        }
    }
}
