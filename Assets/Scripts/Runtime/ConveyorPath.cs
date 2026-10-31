using System;
using LoopBlast.Simulation;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Maps a lap position to a point on the Conveyor's centreline, so a Bot is
    /// drawn exactly where the simulation fires from. A firing segment spans its
    /// board column or row (a Bot in (Bottom, c) is below column c); corners and
    /// the gate span the stretch between the board's extent and the Conveyor
    /// corner. Pure math: no scene objects.
    /// </summary>
    public sealed class ConveyorPath
    {
        // Every segment is a polyline of two or three points: corners after the
        // Bottom, Right and Top edges turn around the Conveyor corner, the corner
        // after Left runs down to the bottom-left corner, and the gate runs from
        // there to the board's left x, where position 0 starts.
        private const int MaxPointsPerSegment = 3;

        private readonly LapGeometry lap;
        private readonly Vector2[] points;
        private readonly int[] pointCounts;
        private readonly float[] lengths;

        /// <summary>The Conveyor centreline rect the path runs on.</summary>
        public Rect Centerline { get; }

        /// <summary>The world rect the board covers.</summary>
        public Rect BoardExtent { get; }

        /// <summary>World size of one board cell.</summary>
        public float CellSize { get; }

        /// <summary>Length of the lap in position units, from the LapGeometry.</summary>
        public int LapUnits => lap.LapUnits;

        /// <summary>
        /// Builds the path for <paramref name="lap"/> on <paramref name="centerline"/>
        /// around a board covering <paramref name="boardExtent"/>. The board must lie
        /// inside the centreline rect.
        /// </summary>
        public ConveyorPath(LapGeometry lap, Rect centerline, Rect boardExtent)
        {
            this.lap = lap ?? throw new ArgumentNullException(nameof(lap));
            if (boardExtent.xMin <= centerline.xMin || boardExtent.xMax >= centerline.xMax ||
                boardExtent.yMin <= centerline.yMin || boardExtent.yMax >= centerline.yMax)
            {
                throw new ArgumentException(
                    $"Board extent {boardExtent} must lie inside the Conveyor centreline {centerline}.", nameof(boardExtent));
            }

            Centerline = centerline;
            BoardExtent = boardExtent;
            CellSize = boardExtent.width / lap.BoardWidth;

            var segments = lap.Segments;
            points = new Vector2[segments.Count * MaxPointsPerSegment];
            pointCounts = new int[segments.Count];
            lengths = new float[segments.Count];

            var cornerCount = 0;
            for (var i = 0; i < segments.Count; i++)
            {
                var segment = segments[i];
                if (segment.Edge.HasValue)
                {
                    SetFiring(i, segment.Edge.Value, segment.Index);
                }
                else
                {
                    SetCornerOrGate(i, cornerCount);
                    cornerCount++;
                }

                var length = 0f;
                for (var p = 1; p < pointCounts[i]; p++)
                {
                    length += Vector2.Distance(Point(i, p - 1), Point(i, p));
                }

                lengths[i] = length;
            }

        }

        /// <summary>The path for a level's lap with the board placed by <see cref="Layout"/>.</summary>
        public static ConveyorPath ForLevel(LapGeometry lap)
        {
            if (lap == null)
            {
                throw new ArgumentNullException(nameof(lap));
            }

            return new ConveyorPath(lap, Layout.ConveyorCenterline, Layout.BoardExtent(lap.BoardWidth, lap.BoardHeight));
        }

        /// <summary>
        /// The world point at lap <paramref name="position"/> and the unit travel
        /// direction there. Fractional positions interpolate within a segment;
        /// positions outside [0, LapUnits) are clamped.
        /// </summary>
        public Vector2 Evaluate(float position, out Vector2 direction)
        {
            var clamped = Mathf.Clamp(position, 0f, lap.LapUnits - 1);
            var index = lap.SegmentAt((int)clamped);
            var segment = lap.Segments[index];
            var t = (clamped - segment.Start) / (segment.End - segment.Start);
            var remaining = t * lengths[index];

            direction = Vector2.right;
            for (var p = 1; p < pointCounts[index]; p++)
            {
                var from = Point(index, p - 1);
                var to = Point(index, p);
                var leg = Vector2.Distance(from, to);
                if (leg <= 0f)
                {
                    continue;
                }

                direction = (to - from) / leg;
                if (remaining <= leg || p == pointCounts[index] - 1)
                {
                    return from + direction * Mathf.Min(remaining, leg);
                }

                remaining -= leg;
            }

            return Point(index, 0);
        }

        /// <summary>The world point at lap <paramref name="position"/>.</summary>
        public Vector2 Evaluate(float position) => Evaluate(position, out _);

        /// <summary>
        /// The world point of a Normal-phase member that is <paramref name="unitsPastLapEnd"/>
        /// lap units past lap end while its group finishes the lap: a straight
        /// stub from the lap end down toward the Slot row, travelled at the gate
        /// segment's world speed so the hand-off is seamless (the lap's average
        /// speed when the gate has zero length), clamped at
        /// <paramref name="stubLength"/>.
        /// </summary>
        public Vector2 EvaluateExit(float unitsPastLapEnd, float stubLength)
        {
            var gate = lap.Segments.Count - 1;
            var segment = lap.Segments[gate];
            var distance = Mathf.Clamp(unitsPastLapEnd * WorldPerUnit(gate, segment), 0f, stubLength);
            return Point(gate, pointCounts[gate] - 1) + Vector2.down * distance;
        }

        private float WorldPerUnit(int index, LapSegment segment)
        {
            if (segment.End > segment.Start)
            {
                return lengths[index] / (segment.End - segment.Start);
            }

            var total = 0f;
            for (var i = 0; i < lengths.Length; i++)
            {
                total += lengths[i];
            }

            return total / lap.LapUnits;
        }

        private Vector2 Point(int segment, int p) => points[segment * MaxPointsPerSegment + p];

        private void SetFiring(int segment, Edge edge, int index)
        {
            var c = Centerline;
            var b = BoardExtent;
            var s = CellSize;
            switch (edge)
            {
                case Edge.Bottom:
                    SetPoints(segment, new Vector2(b.xMin + index * s, c.yMin), new Vector2(b.xMin + (index + 1) * s, c.yMin));
                    break;
                case Edge.Right:
                    SetPoints(segment, new Vector2(c.xMax, b.yMax - (index + 1) * s), new Vector2(c.xMax, b.yMax - index * s));
                    break;
                case Edge.Top:
                    SetPoints(segment, new Vector2(b.xMin + (index + 1) * s, c.yMax), new Vector2(b.xMin + index * s, c.yMax));
                    break;
                case Edge.Left:
                    SetPoints(segment, new Vector2(c.xMin, b.yMax - index * s), new Vector2(c.xMin, b.yMax - (index + 1) * s));
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(edge), edge, "Unknown edge.");
            }
        }

        // Non-firing segments in lap order: 0 after Bottom, 1 after Right,
        // 2 after Top, 3 after Left, 4 the gate.
        private void SetCornerOrGate(int segment, int cornerIndex)
        {
            var c = Centerline;
            var b = BoardExtent;
            switch (cornerIndex)
            {
                case 0:
                    SetPoints(segment, new Vector2(b.xMax, c.yMin), new Vector2(c.xMax, c.yMin), new Vector2(c.xMax, b.yMin));
                    break;
                case 1:
                    SetPoints(segment, new Vector2(c.xMax, b.yMax), new Vector2(c.xMax, c.yMax), new Vector2(b.xMax, c.yMax));
                    break;
                case 2:
                    SetPoints(segment, new Vector2(b.xMin, c.yMax), new Vector2(c.xMin, c.yMax), new Vector2(c.xMin, b.yMax));
                    break;
                case 3:
                    SetPoints(segment, new Vector2(c.xMin, b.yMin), new Vector2(c.xMin, c.yMin));
                    break;
                case 4:
                    SetPoints(segment, new Vector2(c.xMin, c.yMin), new Vector2(b.xMin, c.yMin));
                    break;
                default:
                    throw new InvalidOperationException(
                        "Lap has more than 5 non-firing segments; ConveyorPath expects 4 corners and a gate.");
            }
        }

        private void SetPoints(int segment, Vector2 a, Vector2 b)
        {
            points[segment * MaxPointsPerSegment] = a;
            points[segment * MaxPointsPerSegment + 1] = b;
            pointCounts[segment] = 2;
        }

        private void SetPoints(int segment, Vector2 a, Vector2 b, Vector2 c)
        {
            points[segment * MaxPointsPerSegment] = a;
            points[segment * MaxPointsPerSegment + 1] = b;
            points[segment * MaxPointsPerSegment + 2] = c;
            pointCounts[segment] = 3;
        }
    }
}
