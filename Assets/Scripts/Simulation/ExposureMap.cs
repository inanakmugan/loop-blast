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

        private const int NoOverlay = -1;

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
        public static ExposureMap Compute(BoardView board) => Compute(board, NoOverlay);

        // As Compute, with overlay openedOverlay (the Plank) treated as broken:
        // the stall check's exposure once every Hammer has landed (D56).
        internal static ExposureMap Compute(BoardView board, int openedOverlay)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            var firstColors = new ColorId?[AllEdges.Length][];
            var exposed = new HashSet<ColorId>();
            foreach (var edge in AllEdges)
            {
                var count = RayGeometry.RayCount(edge, board.Width, board.Height);
                var line = new ColorId?[count];
                for (var i = 0; i < count; i++)
                {
                    var cell = board.FirstOccupied(edge, i, openedOverlay);
                    var color = cell.HasValue ? HittableColor(board, cell.Value, openedOverlay) : null;
                    if (color.HasValue)
                    {
                        line[i] = color;
                        exposed.Add(color.Value);
                    }
                }

                firstColors[(int)edge] = line;
            }

            return new ExposureMap(firstColors, exposed);
        }

        /// <summary>
        /// The Color a Shooter needs to hit the first occupied Cell from
        /// <paramref name="edge"/> along column or row <paramref name="index"/>:
        /// a Cube's Color, or the Color of an element that accepts its own Color.
        /// Null when the line is clear or its first Cell accepts no Color.
        /// </summary>
        /// <remarks>Exposure of an element is "first occupied Cell of some ray", as for a Cube.</remarks>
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

        /// <summary>
        /// The Color a shot must have to hit occupied <paramref name="cell"/>, or
        /// null when nothing can hit it. Shared with the solver's exposed counts.
        /// </summary>
        public static ColorId? HittableColor(BoardView board, Coord cell) => HittableColor(board, cell, NoOverlay);

        private static ColorId? HittableColor(BoardView board, Coord cell, int openedOverlay)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            var occupant = board.Occupant(cell.X, cell.Y, openedOverlay);
            switch (occupant.Kind)
            {
                case OccupantKind.Cube:
                    return occupant.Color;
                case OccupantKind.Element:
                    var element = board.Elements[occupant.ElementId];
                    // A Key stops the ray but has no Color, and a Pipe accepts none (D38), so neither adds to the exposed set.
                    return element.Color.HasValue && ElementRules.Accepts(element, element.Color.Value) ? element.Color : null;
                default:
                    return null;
            }
        }
    }
}
