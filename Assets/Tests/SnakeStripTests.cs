using System.Collections.Generic;
using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    public sealed class SnakeStripTests
    {
        private const float Tolerance = 1e-4f;
        private const int ArcSteps = 6;
        private const float Thickness = 0.7f;
        private const float Tile = 2f;

        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<int> triangles = new List<int>();

        // Cell centres one unit apart, head first; y grows upward like world space.
        private static List<Vector2> Path(params (int X, int Y)[] cells)
        {
            var path = new List<Vector2>();
            foreach (var (x, y) in cells)
            {
                path.Add(new Vector2(x, y));
            }

            return path;
        }

        // Right along the bottom, up, then right again: bends in Cells 2 and 4.
        private static List<Vector2> TwoBends() => Path((0, 0), (1, 0), (2, 0), (2, 1), (2, 2), (3, 2));

        private static SnakeStrip Strip(List<Vector2> path)
        {
            var strip = new SnakeStrip(ArcSteps);
            strip.SetPath(path, 1f);
            return strip;
        }

        private void Build(SnakeStrip strip, float headDistance) => strip.Build(headDistance, Thickness, Tile, vertices, uvs, triangles);

        [Test]
        public void SetPath_StraightThreeCells_LengthIsCentreToCentre()
        {
            var strip = Strip(Path((0, 0), (1, 0), (2, 0)));

            Assert.AreEqual(2f, strip.Length, Tolerance);
            Assert.AreEqual(1f, strip.CellDistance(1), Tolerance);
        }

        [Test]
        public void Build_StraightPath_TwoVerticesPerSampleAndTwoTrianglesBetween()
        {
            var strip = Strip(Path((0, 0), (1, 0), (2, 0)));

            Build(strip, 0f);

            // Head centre, two Cell edges, nest centre.
            Assert.AreEqual(8, vertices.Count);
            Assert.AreEqual(8, uvs.Count);
            Assert.AreEqual(18, triangles.Count);
        }

        [Test]
        public void Build_TwoBends_EachBendAddsItsArcSteps()
        {
            var strip = Strip(TwoBends());

            Build(strip, 0f);

            // Head, five Cell edges, (ArcSteps - 1) inner samples per bend, nest.
            var samples = 1 + 5 + 2 * (ArcSteps - 1) + 1;
            Assert.AreEqual(samples, strip.SampleCount);
            Assert.AreEqual(2 * samples, vertices.Count);
        }

        [Test]
        public void Build_TwoBends_TextureCoordinateRunsContinuouslyAlongThePath()
        {
            var strip = Strip(TwoBends());

            Build(strip, 0f);

            Assert.AreEqual(0f, uvs[0].x, Tolerance);
            for (var pair = 1; pair < vertices.Count / 2; pair++)
            {
                var previous = (vertices[2 * pair - 2] + vertices[2 * pair - 1]) / 2f;
                var current = (vertices[2 * pair] + vertices[2 * pair + 1]) / 2f;
                var expected = uvs[2 * pair - 2].x + Vector3.Distance(previous, current) / Tile;
                Assert.AreEqual(uvs[2 * pair].x, uvs[2 * pair + 1].x, Tolerance, "Both sides of a sample share u.");
                Assert.AreEqual(expected, uvs[2 * pair].x, Tolerance, $"u jumps at sample {pair}.");
            }

            Assert.AreEqual(strip.Length / Tile, uvs[uvs.Count - 1].x, Tolerance);
        }

        [Test]
        public void Build_Bend_StaysInsideItsCornerCell()
        {
            var strip = Strip(TwoBends());

            Build(strip, 0f);

            // Every vertex lies inside one of the path's Cells, so the bend never leaves its Cell.
            var path = TwoBends();
            foreach (var vertex in vertices)
            {
                var isInsideACell = false;
                foreach (var centre in path)
                {
                    if (Mathf.Abs(vertex.x - centre.x) <= 0.5f + Tolerance && Mathf.Abs(vertex.y - centre.y) <= 0.5f + Tolerance)
                    {
                        isInsideACell = true;
                    }
                }

                Assert.IsTrue(isInsideACell, $"Vertex {vertex} is outside the path.");
            }
        }

        [Test]
        public void Build_AfterOneRetractionStepOnStraight_StripIsOneCellShorter()
        {
            var strip = Strip(Path((0, 0), (1, 0), (2, 0), (3, 0)));

            Build(strip, strip.CellDistance(1));

            var head = (vertices[0] + vertices[1]) / 2f;
            Assert.AreEqual(1f, head.x, Tolerance);
            Assert.AreEqual(0f, uvs[0].x, Tolerance);
            Assert.AreEqual((strip.Length - 1f) / Tile, uvs[uvs.Count - 1].x, Tolerance);
        }

        [Test]
        public void CellDistance_CornerCell_IsHalfWayAlongItsArc()
        {
            var strip = Strip(TwoBends());

            var toMiddle = strip.CellDistance(2) - strip.CellDistance(1);

            // Half a Cell to the bend Cell's edge, then half of a quarter turn of radius 0.5 (pi / 8),
            // a little less because the turn is drawn as ArcSteps straight segments.
            Assert.Greater(toMiddle, 0.5f + Mathf.PI / 8f * 0.99f);
            Assert.LessOrEqual(toMiddle, 0.5f + Mathf.PI / 8f + Tolerance);
        }

        [Test]
        public void Build_WithTaper_NarrowsOverTheLastStretchToTheMinimumAtTheNest()
        {
            var strip = Strip(Path((0, 0), (1, 0), (2, 0), (3, 0)));

            strip.Build(0f, Thickness, Tile, vertices, uvs, triangles, 0.5f, 0.5f);

            var first = Vector3.Distance(vertices[0], vertices[1]);
            var last = Vector3.Distance(vertices[vertices.Count - 2], vertices[vertices.Count - 1]);
            var beforeTaper = Vector3.Distance(vertices[vertices.Count - 4], vertices[vertices.Count - 3]);
            Assert.AreEqual(Thickness, first, Tolerance);
            Assert.AreEqual(Thickness, beforeTaper, Tolerance, "The taper starts half a Cell before the nest.");
            Assert.AreEqual(Thickness * 0.5f, last, Tolerance);
        }

        [Test]
        public void Build_HeadAtTheNest_LeavesNothingToDraw()
        {
            var strip = Strip(Path((0, 0), (1, 0), (2, 0)));

            Build(strip, strip.Length);

            Assert.AreEqual(0, vertices.Count);
            Assert.AreEqual(0, triangles.Count);
        }

        [Test]
        public void PointAt_InsideBend_TangentTurnsBetweenItsEdges()
        {
            var strip = Strip(TwoBends());

            strip.PointAt(strip.CellDistance(2), out var tangent);

            // Entering right, leaving up: half way the direction is diagonal.
            Assert.Greater(tangent.x, 0.5f);
            Assert.Greater(tangent.y, 0.5f);
        }
    }
}
