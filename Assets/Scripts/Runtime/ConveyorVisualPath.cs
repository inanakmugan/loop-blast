using System;
using LoopBlast.Simulation;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The path Bots, Trays and chevrons are drawn on: the lane's centreline
    /// as a rounded square (the drawn track's corners), parameterised by arc
    /// length, with the simulation's lap mapped onto it. View only; the
    /// simulation, firing and events still use the lap as <see cref="ConveyorPath"/>
    /// draws it.
    /// <para>
    /// Mapping: every boundary of a firing segment (a board column or row) maps
    /// to the point on the rounded path with the same coordinate along that
    /// edge (same x on the bottom and top, same y on the sides), so a Bot is
    /// always exactly beside the column or row it fires along; only the outer
    /// columns, which lie on the start of a curve, sit slightly off the
    /// straight. Boundaries of corner and gate segments fill the arcs between,
    /// in proportion to their lap units. Inside a segment the lap fraction is
    /// interpolated linearly between its two anchors.
    /// </para>
    /// Arc lengths are unwrapped: lap position 0 maps to <see cref="StartArc"/>
    /// and the lap end to StartArc + <see cref="Length"/>; past that, a
    /// Normal-phase Bot follows the exit stub straight down.
    /// </summary>
    public sealed class ConveyorVisualPath
    {
        // Pieces of the rounded square in arc order from the start of the bottom straight, counter-clockwise:
        // bottom straight, bottom-right arc, right straight, top-right arc, top straight, top-left arc,
        // left straight, bottom-left arc.
        private const int PieceCount = 8;
        private const int ProjectionSteps = 48;

        private readonly LapGeometry lap;
        private readonly Rect centerline;
        private readonly float radius;
        private readonly float straight;
        private readonly float quarter;
        private readonly float[] anchors;
        private readonly float stubLength;
        private readonly float exitArcPerUnit;

        /// <summary>Length of the rounded lap in world units.</summary>
        public float Length { get; }

        /// <summary>Arc length where lap position 0 lies (the first column's start on the bottom edge).</summary>
        public float StartArc => anchors[0];

        /// <summary>World length per lap unit along the firing edges, averaged: the Bots' world speed there per unit of lap speed.</summary>
        public float WorldPerUnitOnEdges { get; }

        /// <summary>
        /// Builds the rounded path on <paramref name="sharp"/>'s centreline with corner
        /// radius <paramref name="cornerRadius"/> (the lane centreline's), and maps
        /// <paramref name="lapGeometry"/> onto it. <paramref name="exitStubLength"/> is
        /// how far the exit stub runs down from the lap end.
        /// </summary>
        public ConveyorVisualPath(ConveyorPath sharp, LapGeometry lapGeometry, float cornerRadius, float exitStubLength)
        {
            if (sharp == null)
            {
                throw new ArgumentNullException(nameof(sharp));
            }

            lap = lapGeometry ?? throw new ArgumentNullException(nameof(lapGeometry));
            centerline = sharp.Centerline;
            radius = Mathf.Clamp(cornerRadius, 0f, Mathf.Min(centerline.width, centerline.height) * 0.5f);
            straight = centerline.width - 2f * radius;
            quarter = 0.5f * Mathf.PI * radius;
            Length = 4f * straight + 4f * quarter;
            stubLength = exitStubLength;

            var segments = lap.Segments;
            var count = segments.Count;
            anchors = new float[count + 1];
            var isKnown = new bool[count + 1];
            var firingArc = 0f;
            var firingUnits = 0;
            for (var i = 0; i < count; i++)
            {
                var segment = segments[i];
                if (!segment.Edge.HasValue)
                {
                    continue;
                }

                var edge = segment.Edge.Value;
                anchors[i] = Project(edge, sharp.Evaluate(segment.Start));
                anchors[i + 1] = Project(edge, EndPoint(sharp, i, segment));
                isKnown[i] = true;
                isKnown[i + 1] = true;
            }

            // Unwrap so arc length grows with lap position, then close the loop at the lap end.
            for (var k = 1; k <= count; k++)
            {
                if (!isKnown[k])
                {
                    continue;
                }

                var previous = PreviousKnown(isKnown, k);
                while (anchors[k] < anchors[previous])
                {
                    anchors[k] += Length;
                }
            }

            anchors[count] = anchors[0] + Length;
            isKnown[count] = true;

            // Corner and gate boundaries: in proportion to lap units between the known neighbours.
            for (var k = 1; k < count; k++)
            {
                if (isKnown[k])
                {
                    continue;
                }

                var before = PreviousKnown(isKnown, k);
                var after = k + 1;
                while (!isKnown[after])
                {
                    after++;
                }

                var unitsBefore = BoundaryUnits(before);
                var span = BoundaryUnits(after) - unitsBefore;
                var t = span > 0 ? (float)(BoundaryUnits(k) - unitsBefore) / span : 0f;
                anchors[k] = Mathf.Lerp(anchors[before], anchors[after], t);
            }

            for (var i = 0; i < count; i++)
            {
                if (segments[i].Edge.HasValue)
                {
                    firingArc += anchors[i + 1] - anchors[i];
                    firingUnits += segments[i].End - segments[i].Start;
                }
            }

            WorldPerUnitOnEdges = firingUnits > 0 ? firingArc / firingUnits : Length / lap.LapUnits;
            var gate = segments[count - 1];
            var gateUnits = gate.End - gate.Start;
            exitArcPerUnit = gateUnits > 0 ? (anchors[count] - anchors[count - 1]) / gateUnits : Length / lap.LapUnits;
        }

        /// <summary>
        /// The arc length for lap <paramref name="lapPosition"/> (fractional). Past the
        /// lap end it wraps when <paramref name="wrapLap"/>, else it runs on into the
        /// exit stub beyond StartArc + Length.
        /// </summary>
        public float ArcAt(float lapPosition, bool wrapLap)
        {
            var units = lap.LapUnits;
            if (lapPosition >= units)
            {
                if (!wrapLap)
                {
                    return anchors[anchors.Length - 1] + (lapPosition - units) * exitArcPerUnit;
                }

                lapPosition %= units;
            }

            var clamped = Mathf.Max(0f, lapPosition);
            var index = lap.SegmentAt(Mathf.Min(units - 1, (int)clamped));
            var segment = lap.Segments[index];
            var span = segment.End - segment.Start;
            var t = span > 0 ? (clamped - segment.Start) / span : 0f;
            return Mathf.Lerp(anchors[index], anchors[index + 1], t);
        }

        /// <summary>
        /// The world point at arc length <paramref name="arc"/> and the unit direction of
        /// travel there. Arcs wrap around the lap, except that with
        /// <paramref name="wrapLap"/> false an arc past the lap end lies on the exit stub.
        /// </summary>
        public Vector2 PointAt(float arc, bool wrapLap, out Vector2 tangent)
        {
            var end = anchors[anchors.Length - 1];
            if (!wrapLap && arc > end)
            {
                var start = PointOnLoop(end, out _);
                tangent = Vector2.down;
                return start + Vector2.down * Mathf.Min(arc - end, stubLength);
            }

            return PointOnLoop(arc, out tangent);
        }

        // The point at any arc length on the closed rounded square.
        private Vector2 PointOnLoop(float arc, out Vector2 tangent)
        {
            var s = Mathf.Repeat(arc, Length);
            var c = centerline;
            for (var piece = 0; piece < PieceCount; piece++)
            {
                var pieceLength = piece % 2 == 0 ? straight : quarter;
                if (s > pieceLength && piece < PieceCount - 1)
                {
                    s -= pieceLength;
                    continue;
                }

                switch (piece)
                {
                    case 0:
                        tangent = Vector2.right;
                        return new Vector2(c.xMin + radius + s, c.yMin);
                    case 2:
                        tangent = Vector2.up;
                        return new Vector2(c.xMax, c.yMin + radius + s);
                    case 4:
                        tangent = Vector2.left;
                        return new Vector2(c.xMax - radius - s, c.yMax);
                    case 6:
                        tangent = Vector2.down;
                        return new Vector2(c.xMin, c.yMax - radius - s);
                    default:
                        // Arcs start at -90, 0, 90 and 180 degrees around their corner's centre.
                        var corner = piece / 2;
                        var center = Corner(corner);
                        var angle = (corner - 1) * 0.5f * Mathf.PI + (radius > 0f ? s / radius : 0f);
                        tangent = new Vector2(-Mathf.Sin(angle), Mathf.Cos(angle));
                        return center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                }
            }

            tangent = Vector2.right;
            return new Vector2(c.xMin + radius, c.yMin);
        }

        // Centre of corner arc 0 (bottom-right), 1 (top-right), 2 (top-left) or 3 (bottom-left).
        private Vector2 Corner(int corner)
        {
            var c = centerline;
            switch (corner)
            {
                case 0:
                    return new Vector2(c.xMax - radius, c.yMin + radius);
                case 1:
                    return new Vector2(c.xMax - radius, c.yMax - radius);
                case 2:
                    return new Vector2(c.xMin + radius, c.yMax - radius);
                default:
                    return new Vector2(c.xMin + radius, c.yMin + radius);
            }
        }

        // The arc length, within the stretch around an edge where its along-edge coordinate only grows or only
        // shrinks (the arc before, the straight and the arc after), whose point matches the sharp point's coordinate.
        private float Project(Edge edge, Vector2 sharpPoint)
        {
            float from, to;
            switch (edge)
            {
                case Edge.Bottom:
                    from = -quarter;
                    to = straight + quarter;
                    break;
                case Edge.Right:
                    from = straight;
                    to = 2f * straight + 2f * quarter;
                    break;
                case Edge.Top:
                    from = 2f * straight + quarter;
                    to = 3f * straight + 3f * quarter;
                    break;
                default:
                    from = 3f * straight + 2f * quarter;
                    to = Length;
                    break;
            }

            var target = Along(edge, sharpPoint);
            for (var step = 0; step < ProjectionSteps; step++)
            {
                var middle = (from + to) * 0.5f;
                if (Along(edge, PointOnLoop(middle, out _)) < target)
                {
                    from = middle;
                }
                else
                {
                    to = middle;
                }
            }

            return Mathf.Repeat((from + to) * 0.5f, Length);
        }

        // The coordinate along an edge in its direction of travel, so it always grows along the edge.
        private static float Along(Edge edge, Vector2 point)
        {
            switch (edge)
            {
                case Edge.Bottom:
                    return point.x;
                case Edge.Right:
                    return point.y;
                case Edge.Top:
                    return -point.x;
                default:
                    return -point.y;
            }
        }

        // The end of firing segment i on the sharp path: the next segment's start, or the lap end for the last one.
        private Vector2 EndPoint(ConveyorPath sharp, int i, LapSegment segment)
        {
            var segments = lap.Segments;
            return i + 1 < segments.Count ? sharp.Evaluate(segments[i + 1].Start) : sharp.Evaluate(segment.End - 1);
        }

        private int BoundaryUnits(int boundary) =>
            boundary < lap.Segments.Count ? lap.Segments[boundary].Start : lap.LapUnits;

        private static int PreviousKnown(bool[] isKnown, int k)
        {
            var previous = k - 1;
            while (previous > 0 && !isKnown[previous])
            {
                previous--;
            }

            return previous;
        }
    }
}
