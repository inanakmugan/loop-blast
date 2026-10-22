using System;
using LoopBlast.Runtime;
using LoopBlast.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    public sealed class ConveyorPathTests
    {
        private const float Tolerance = 1e-4f;

        private static LapGeometry Lap(int width, int height) => new LapGeometry(width, height, SimConfigData.Default);

        private static LapSegment Find(LapGeometry lap, Edge edge, int index)
        {
            foreach (var segment in lap.Segments)
            {
                if (segment.Edge == edge && segment.Index == index)
                {
                    return segment;
                }
            }

            throw new ArgumentException($"No segment {edge} {index}.");
        }

        [Test]
        public void Evaluate_BottomColumnZeroStart_IsBoardLeftOnBottomCenterline()
        {
            var lap = Lap(16, 15);
            var path = ConveyorPath.ForLevel(lap);

            var point = path.Evaluate(Find(lap, Edge.Bottom, 0).Start);

            Assert.AreEqual(path.BoardExtent.xMin, point.x, Tolerance);
            Assert.AreEqual(path.Centerline.yMin, point.y, Tolerance);
        }

        [Test]
        public void Evaluate_TopLastColumnStart_IsBoardRightOnTopCenterline()
        {
            var lap = Lap(16, 15);
            var path = ConveyorPath.ForLevel(lap);

            var point = path.Evaluate(Find(lap, Edge.Top, 15).Start);

            Assert.AreEqual(path.BoardExtent.xMax, point.x, Tolerance);
            Assert.AreEqual(path.Centerline.yMax, point.y, Tolerance);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Evaluate_LapEnds_AreOnGateSide(int fromEnd)
        {
            var lap = Lap(16, 15);
            var path = ConveyorPath.ForLevel(lap);
            var position = fromEnd < 0 ? lap.LapUnits + fromEnd : 0;

            var point = path.Evaluate(position);

            // The gate stretch runs along the bottom from the Conveyor corner to the board's left x.
            Assert.AreEqual(path.Centerline.yMin, point.y, Tolerance);
            Assert.GreaterOrEqual(point.x, path.Centerline.xMin - Tolerance);
            Assert.LessOrEqual(point.x, path.BoardExtent.xMin + Tolerance);
        }

        [TestCase(16, 15)]
        [TestCase(5, 3)]
        [TestCase(1, 1)]
        public void Evaluate_ConsecutivePositions_AreCloserThanOneCell(int width, int height)
        {
            var lap = Lap(width, height);
            var path = ConveyorPath.ForLevel(lap);

            for (var p = 0; p < lap.LapUnits; p++)
            {
                var next = (p + 1) % lap.LapUnits;
                var distance = Vector2.Distance(path.Evaluate(p), path.Evaluate(next));
                Assert.Less(distance, path.CellSize, $"jump between positions {p} and {next}");
            }
        }

        [Test]
        public void Evaluate_FiringSegmentMidpoint_IsLevelWithItsColumnOrRow()
        {
            const int width = 16;
            const int height = 15;
            var lap = Lap(width, height);
            var path = ConveyorPath.ForLevel(lap);
            var board = path.BoardExtent;
            var cell = path.CellSize;

            foreach (var segment in lap.Segments)
            {
                if (!segment.IsFiring)
                {
                    continue;
                }

                var point = path.Evaluate((segment.Start + segment.End) / 2f);
                switch (segment.Edge.Value)
                {
                    case Edge.Bottom:
                    case Edge.Top:
                        Assert.AreEqual(board.xMin + (segment.Index + 0.5f) * cell, point.x, 1e-3f, segment.ToString());
                        break;
                    default:
                        Assert.AreEqual(board.yMax - (segment.Index + 0.5f) * cell, point.y, 1e-3f, segment.ToString());
                        break;
                }
            }
        }

        [Test]
        public void Evaluate_EdgeDirections_FollowTheLap()
        {
            var lap = Lap(16, 15);
            var path = ConveyorPath.ForLevel(lap);

            path.Evaluate(Find(lap, Edge.Bottom, 3).Start, out var bottom);
            path.Evaluate(Find(lap, Edge.Right, 3).Start, out var right);
            path.Evaluate(Find(lap, Edge.Top, 3).Start, out var top);
            path.Evaluate(Find(lap, Edge.Left, 3).Start, out var left);

            Assert.AreEqual(Vector2.right, bottom);
            Assert.AreEqual(Vector2.up, right);
            Assert.AreEqual(Vector2.left, top);
            Assert.AreEqual(Vector2.down, left);
        }

        [Test]
        public void Constructor_BoardOutsideCenterline_Throws()
        {
            var lap = Lap(4, 4);
            var centerline = new Rect(0f, 0f, 10f, 10f);
            var board = new Rect(-1f, 1f, 8f, 8f);

            Assert.Throws<ArgumentException>(() => new ConveyorPath(lap, centerline, board));
        }
    }
}
