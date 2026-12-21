using System;
using System.Collections.Generic;

namespace LoopBlast.Simulation
{
    /// <summary>
    /// The lap as a 1-D integer track, built once per level. The Conveyor is
    /// screen-fixed, so a lap always takes LapTicks; the Board's width and height
    /// only decide how that lap is divided into column, row, corner and gate
    /// segments. All boundaries are integer, so firing does not depend on
    /// frame rate or floating-point rounding.
    /// </summary>
    public sealed class LapGeometry
    {
        /// <summary>Position units a Shooter moves per tick at normal speed; sub-units let non-integer Finale multipliers stay integer.</summary>
        public const int UnitsPerTick = 10;

        // Cell weights are fixed point in thousandths of a cell, so the boundary
        // arithmetic is pure integer.
        private const long WeightScale = 1000;

        private readonly LapSegment[] segments;
        private readonly int[] segmentAt;

        /// <summary>Ticks for one lap at normal speed.</summary>
        public int LapTicks { get; }

        /// <summary>Length of the lap in position units: LapTicks * UnitsPerTick.</summary>
        public int LapUnits { get; }

        /// <summary>Board columns the lap was built for.</summary>
        public int BoardWidth { get; }

        /// <summary>Board rows the lap was built for.</summary>
        public int BoardHeight { get; }

        /// <summary>
        /// Every segment in lap order: bottom columns, corner, right rows, corner,
        /// top columns, corner, left rows, corner, gate. 2W + 2H + 5 entries;
        /// together they cover [0, LapUnits) exactly once.
        /// </summary>
        public IReadOnlyList<LapSegment> Segments { get; }

        /// <summary>Builds the lap for a board of the given size; throws for a non-positive size.</summary>
        public LapGeometry(int boardWidth, int boardHeight, SimConfigData config)
        {
            if (boardWidth < 1 || boardHeight < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(boardWidth), $"Board must be at least 1x1 for a lap, got {boardWidth}x{boardHeight}.");
            }

            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            BoardWidth = boardWidth;
            BoardHeight = boardHeight;
            LapTicks = ComputeLapTicks(config);
            LapUnits = LapTicks * UnitsPerTick;

            var cornerWeight = ToFixedPoint(config.CornerWeightCells);
            var gateWeight = ToFixedPoint(config.GateWeightCells);

            var edges = new List<Edge?>();
            var indices = new List<int>();
            var weights = new List<long>();

            void Add(Edge? edge, int index, long weight)
            {
                edges.Add(edge);
                indices.Add(index);
                weights.Add(weight);
            }

            for (var x = 0; x < boardWidth; x++)
            {
                Add(Edge.Bottom, x, WeightScale);
            }

            Add(null, -1, cornerWeight);
            for (var y = boardHeight - 1; y >= 0; y--)
            {
                Add(Edge.Right, y, WeightScale);
            }

            Add(null, -1, cornerWeight);
            for (var x = boardWidth - 1; x >= 0; x--)
            {
                Add(Edge.Top, x, WeightScale);
            }

            Add(null, -1, cornerWeight);
            for (var y = 0; y < boardHeight; y++)
            {
                Add(Edge.Left, y, WeightScale);
            }

            Add(null, -1, cornerWeight);
            Add(null, -1, gateWeight);

            long totalWeight = 0;
            for (var i = 0; i < weights.Count; i++)
            {
                totalWeight += weights[i];
            }

            segments = new LapSegment[weights.Count];
            segmentAt = new int[LapUnits];
            long cumulative = 0;
            for (var i = 0; i < weights.Count; i++)
            {
                var start = (int)(LapUnits * cumulative / totalWeight);
                cumulative += weights[i];
                var end = (int)(LapUnits * cumulative / totalWeight);
                segments[i] = new LapSegment(edges[i], indices[i], start, end);
                for (var p = start; p < end; p++)
                {
                    segmentAt[p] = i;
                }
            }

            Segments = Array.AsReadOnly(segments);
        }

        /// <summary>
        /// Ticks per lap at normal speed: LapDurationSeconds * TicksPerSecond,
        /// rounded half away from zero. Throws if that rounds to less than 1.
        /// </summary>
        public static int ComputeLapTicks(SimConfigData config)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            var ticks = (int)Math.Round(config.LapDurationSeconds * config.TicksPerSecond, MidpointRounding.AwayFromZero);
            if (ticks < 1)
            {
                throw new ArgumentException(
                    $"{nameof(SimConfigData.LapDurationSeconds)} {config.LapDurationSeconds} at {config.TicksPerSecond} ticks per second is shorter than one tick.",
                    nameof(config));
            }

            return ticks;
        }

        /// <summary>
        /// Index into <see cref="Segments"/> of the segment containing
        /// <paramref name="position"/>; O(1). Never a zero-length segment.
        /// Throws outside [0, LapUnits).
        /// </summary>
        public int SegmentAt(int position)
        {
            if (position < 0 || position >= LapUnits)
            {
                throw new ArgumentOutOfRangeException(nameof(position), position, $"Lap position must be 0..{LapUnits - 1}.");
            }

            return segmentAt[position];
        }

        private static long ToFixedPoint(double cells) => (long)Math.Round(cells * WeightScale, MidpointRounding.AwayFromZero);
    }
}
