using System;
using System.Collections.Generic;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The geometry of a Snake's body strip (D49), plain C# so it can be
    /// tested. From the path's Cell centres (head first) it builds a centreline
    /// once: straight from Cell edge to Cell edge, and in a corner Cell a
    /// quarter turn of radius half a Cell around the corner its entry and exit
    /// edges share, so the bend stays inside that Cell. <see cref="Build"/>
    /// then emits a strip from any distance along the path to the nest, with
    /// texture coordinates running along the centreline from 0 at the head, so
    /// the scales flow around corners and slide toward the nest as the head
    /// retracts. All output goes into lists the caller reuses.
    /// </summary>
    public sealed class SnakeStrip
    {
        // Two samples closer than this (world units) are the same point.
        private const float RepeatTolerance = 1e-5f;

        // R3 (Module 30): geometry, not tuning. The centreline runs through Cell centres and edge midpoints, so a
        // quarter turn bends around the Cell corner shared by its entry and exit edges at half a Cell.
        private const float TurnRadiusCells = 0.5f;

        // On a grid path two unit steps are either the same direction (dot 1) or a quarter turn (dot 0); anything
        // above this midway value counts as straight through.
        private const float StraightDotThreshold = 0.5f;

        private readonly int arcSteps;
        private readonly List<Vector2> points = new List<Vector2>();
        private readonly List<Vector2> tangents = new List<Vector2>();
        private readonly List<float> distances = new List<float>();
        private readonly List<float> cellDistances = new List<float>();

        /// <summary>Creates an empty strip whose corners use <paramref name="arcSteps"/> straight segments per quarter turn.</summary>
        public SnakeStrip(int arcSteps)
        {
            if (arcSteps < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(arcSteps), arcSteps, "A quarter turn needs at least one segment.");
            }

            this.arcSteps = arcSteps;
        }

        /// <summary>Centreline length from the first Cell's centre to the last Cell's centre.</summary>
        public float Length => distances.Count == 0 ? 0f : distances[distances.Count - 1];

        /// <summary>Centreline samples; two strip vertices each.</summary>
        public int SampleCount => points.Count;

        /// <summary>
        /// Lays the centreline through <paramref name="cellCentres"/> (head first,
        /// each orthogonally next to the one before) for Cells of
        /// <paramref name="cellSize"/>.
        /// </summary>
        public void SetPath(IReadOnlyList<Vector2> cellCentres, float cellSize)
        {
            points.Clear();
            tangents.Clear();
            distances.Clear();
            cellDistances.Clear();
            var count = cellCentres.Count;
            if (count == 0)
            {
                return;
            }

            if (count == 1)
            {
                Add(cellCentres[0], Vector2.right);
                cellDistances.Add(0f);
                return;
            }

            var radius = cellSize * TurnRadiusCells;
            Add(cellCentres[0], Direction(cellCentres[0], cellCentres[1]));
            cellDistances.Add(0f);
            for (var i = 1; i < count; i++)
            {
                var into = Direction(cellCentres[i - 1], cellCentres[i]);
                var entry = cellCentres[i] - into * radius;
                Add(entry, into);
                var entryDistance = Length;
                if (i == count - 1)
                {
                    Add(cellCentres[i], into);
                    cellDistances.Add(Length);
                    break;
                }

                var outOf = Direction(cellCentres[i], cellCentres[i + 1]);
                if (Vector2.Dot(into, outOf) > StraightDotThreshold)
                {
                    // Straight through: the exit edge is added as the next Cell's entry.
                    cellDistances.Add(entryDistance + radius);
                    continue;
                }

                // Quarter turn around the Cell corner shared by the entry and exit edges: from -outOf to +into
                // seen from that corner, tangent from into to outOf.
                var corner = entry + outOf * radius;
                for (var step = 1; step < arcSteps; step++)
                {
                    var angle = 0.5f * Mathf.PI * step / arcSteps;
                    var offset = (-outOf * Mathf.Cos(angle) + into * Mathf.Sin(angle)) * radius;
                    var tangent = (outOf * Mathf.Sin(angle) + into * Mathf.Cos(angle)).normalized;
                    Add(corner + offset, tangent);
                }

                // The exit edge is also the next Cell's entry, which Add then skips as a repeat.
                Add(cellCentres[i] + outOf * radius, outOf);
                cellDistances.Add(entryDistance + (Length - entryDistance) * 0.5f);
            }
        }

        /// <summary>Distance along the centreline of Cell <paramref name="index"/>'s centre (its middle, in a corner Cell).</summary>
        public float CellDistance(int index) => cellDistances[index];

        /// <summary>The centreline point at <paramref name="distance"/> (clamped) and the unit direction toward the nest there.</summary>
        public Vector2 PointAt(float distance, out Vector2 tangent)
        {
            if (points.Count == 0)
            {
                tangent = Vector2.right;
                return Vector2.zero;
            }

            var d = Mathf.Clamp(distance, 0f, Length);
            for (var k = 1; k < points.Count; k++)
            {
                if (d > distances[k] && k < points.Count - 1)
                {
                    continue;
                }

                var span = distances[k] - distances[k - 1];
                var t = span > 0f ? Mathf.Clamp01((d - distances[k - 1]) / span) : 0f;
                tangent = Vector2.Lerp(tangents[k - 1], tangents[k], t).normalized;
                return Vector2.Lerp(points[k - 1], points[k], t);
            }

            tangent = tangents[0];
            return points[0];
        }

        /// <summary>
        /// Fills the strip from <paramref name="headDistance"/> to the nest:
        /// two vertices per centreline sample (plus one sample at the head),
        /// <paramref name="thickness"/> apart across the centreline, with u =
        /// (distance - headDistance) / <paramref name="tileLength"/> and v 0 on
        /// the left of travel, 1 on the right. Over the last <paramref name="taperLength"/>
        /// the thickness narrows linearly to <paramref name="taperMinFraction"/> of
        /// itself at the nest, so the body looks like it goes into the hole. Clears
        /// the lists first; leaves them empty when nothing of the body is left.
        /// </summary>
        public void Build(
            float headDistance, float thickness, float tileLength, List<Vector3> vertices, List<Vector2> uvs, List<int> triangles,
            float taperLength = 0f, float taperMinFraction = 1f)
        {
            vertices.Clear();
            uvs.Clear();
            triangles.Clear();
            if (points.Count < 2 || headDistance >= Length || tileLength <= 0f)
            {
                return;
            }

            var half = thickness * 0.5f;
            var start = Mathf.Max(0f, headDistance);
            var startPoint = PointAt(start, out var startTangent);
            AddPair(startPoint, startTangent, 0f, half * TaperAt(start, taperLength, taperMinFraction), vertices, uvs);
            for (var k = 0; k < points.Count; k++)
            {
                if (distances[k] <= start)
                {
                    continue;
                }

                AddPair(points[k], tangents[k], (distances[k] - start) / tileLength, half * TaperAt(distances[k], taperLength, taperMinFraction), vertices, uvs);
            }

            for (var pair = 0; pair + 1 < vertices.Count / 2; pair++)
            {
                var a = pair * 2;
                triangles.Add(a);
                triangles.Add(a + 1);
                triangles.Add(a + 2);
                triangles.Add(a + 1);
                triangles.Add(a + 3);
                triangles.Add(a + 2);
            }
        }

        // The thickness factor at a distance: 1, narrowing linearly over the last taperLength to minFraction at the nest.
        private float TaperAt(float distance, float taperLength, float minFraction)
        {
            if (taperLength <= 0f)
            {
                return 1f;
            }

            var t = Mathf.Clamp01(1f - (Length - distance) / taperLength);
            return Mathf.Lerp(1f, minFraction, t);
        }

        private static void AddPair(Vector2 point, Vector2 tangent, float u, float half, List<Vector3> vertices, List<Vector2> uvs)
        {
            var left = new Vector2(-tangent.y, tangent.x) * half;
            vertices.Add(point + left);
            vertices.Add(point - left);
            uvs.Add(new Vector2(u, 0f));
            uvs.Add(new Vector2(u, 1f));
        }

        private static Vector2 Direction(Vector2 from, Vector2 to) => (to - from).normalized;

        // Appends a sample; a point repeating the last one (a corner's exit, then the next Cell's entry) is skipped.
        private void Add(Vector2 point, Vector2 tangent)
        {
            if (points.Count == 0)
            {
                points.Add(point);
                tangents.Add(tangent);
                distances.Add(0f);
                return;
            }

            var step = Vector2.Distance(points[points.Count - 1], point);
            if (step <= RepeatTolerance)
            {
                return;
            }

            points.Add(point);
            tangents.Add(tangent);
            distances.Add(distances[distances.Count - 1] + step);
        }
    }
}
