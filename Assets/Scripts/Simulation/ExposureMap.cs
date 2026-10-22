using System;
using System.Collections.Generic;
using LoopBlast.Core;

namespace LoopBlast.Simulation
{
    /// <summary>
    /// Which Color each ray from each edge would meet first, and the set of
    /// Colors visible from anywhere (E in D15). A snapshot: computed on demand
    /// from the current Board, never updated in place.
    /// </summary>
    public sealed class ExposureMap
    {
        private static readonly Edge[] AllEdges = { Edge.Bottom, Edge.Right, Edge.Top, Edge.Left };

        private readonly ColorId?[][] firstColors;
        private readonly HashSet<ColorId> exposed;

        /// <summary>Colors that at least one ray can currently hit, ascending by id.</summary>
        public IReadOnlyList<ColorId> ExposedColors { get; }

        private ExposureMap(ColorId?[][] firstColors, HashSet<ColorId> exposed)
        {
            this.firstColors = firstColors;
            this.exposed = exposed;
            var sorted = new List<ColorId>(exposed);
            sorted.Sort((a, b) => a.Value.CompareTo(b.Value));
            ExposedColors = sorted.AsReadOnly();
        }

        /// <summary>Scans every column and row from all four edges.</summary>
        public static ExposureMap Compute(BoardView board)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            var firstColors = new ColorId?[AllEdges.Length][];
            var exposed = new HashSet<ColorId>();
            foreach (var edge in AllEdges)
            {
                var count = edge == Edge.Bottom || edge == Edge.Top ? board.Width : board.Height;
                var line = new ColorId?[count];
                for (var i = 0; i < count; i++)
                {
                    var cell = board.FirstCube(edge, i);
                    if (cell.HasValue)
                    {
                        var color = board[cell.Value.X, cell.Value.Y].Value;
                        line[i] = color;
                        exposed.Add(color);
                    }
                }

                firstColors[(int)edge] = line;
            }

            return new ExposureMap(firstColors, exposed);
        }

        /// <summary>
        /// The Color of the first Cube from <paramref name="edge"/> along column or
        /// row <paramref name="index"/>, or null when the line is empty.
        /// </summary>
        public ColorId? FirstColor(Edge edge, int index)
        {
            var line = firstColors[(int)edge];
            if (index < 0 || index >= line.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, $"{edge} edge index must be 0..{line.Length - 1}.");
            }

            return line[index];
        }

        /// <summary>True when some ray can currently hit <paramref name="color"/>.</summary>
        public bool IsExposed(ColorId color) => exposed.Contains(color);
    }
}
