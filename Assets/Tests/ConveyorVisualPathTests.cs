using System;
using LoopBlast.Runtime;
using LoopBlast.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    public sealed class ConveyorVisualPathTests
    {
        private const float Tolerance = 2e-3f;

        private static LapGeometry Lap(int width, int height) => new LapGeometry(width, height, SimConfigData.Default);

        private static ConveyorVisualPath Visual(LapGeometry lap) =>
            new ConveyorVisualPath(ConveyorPath.ForLevel(lap), lap, Layout.TrackCenterlineRadius, Layout.ExitStubLength);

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

        // Every column and row boundary keeps its coordinate along the edge, so a Bot stays beside its column or row.
        [TestCase(Edge.Bottom, 0)]
        [TestCase(Edge.Bottom, 15)]
        [TestCase(Edge.Right, 0)]
        [TestCase(Edge.Top, 7)]
        [TestCase(Edge.Left, 14)]
        public void PointAt_FiringSegmentStart_KeepsTheSharpCoordinateAlongTheEdge(Edge edge, int index)
        {
            var lap = Lap(16, 15);
            var sharp = ConveyorPath.ForLevel(lap);
            var visual = Visual(lap);
            var start = Find(lap, edge, index).Start;

            var expected = sharp.Evaluate(start);
            var point = visual.PointAt(visual.ArcAt(start, true), true, out _);

            var isHorizontal = edge == Edge.Bottom || edge == Edge.Top;
            Assert.AreEqual(isHorizontal ? expected.x : expected.y, isHorizontal ? point.x : point.y, Tolerance);
        }

        [Test]
        public void ArcAt_AcrossTheLap_OnlyGrows()
        {
            var lap = Lap(16, 15);
            var visual = Visual(lap);

            var previous = visual.ArcAt(0f, true);
            for (var position = 1; position < lap.LapUnits; position += 7)
            {
                var arc = visual.ArcAt(position, true);
                Assert.GreaterOrEqual(arc, previous - 1e-4f, $"Arc went back at lap position {position}.");
                previous = arc;
            }

            Assert.LessOrEqual(previous, visual.StartArc + visual.Length);
        }

        [Test]
        public void Length_RoundedSquare_IsFourStraightsAndOneFullCircle()
        {
            var visual = Visual(Lap(16, 15));
            var side = Layout.ConveyorOuterSize - Layout.ConveyorWidth;
            var r = Layout.TrackCenterlineRadius;

            Assert.AreEqual(4f * (side - 2f * r) + 2f * Mathf.PI * r, visual.Length, Tolerance);
        }

        [Test]
        public void PointAt_MiddleOfACornerArc_LiesOnTheArcAndTurnsDiagonally()
        {
            var visual = Visual(Lap(16, 15));
            var side = Layout.ConveyorOuterSize - Layout.ConveyorWidth;
            var r = Layout.TrackCenterlineRadius;
            var straight = side - 2f * r;
            var centerline = Layout.ConveyorCenterline;
            var cornerCenter = new Vector2(centerline.xMax - r, centerline.yMin + r);

            // The bottom-right arc starts where the bottom straight ends; arc length counts from the straight's start.
            var arcStartOfStraight = visual.StartArc - Mathf.Repeat(visual.StartArc, visual.Length);
            var point = visual.PointAt(arcStartOfStraight + straight + 0.25f * Mathf.PI * r, true, out var tangent);

            Assert.AreEqual(r, Vector2.Distance(point, cornerCenter), Tolerance);
            Assert.Greater(tangent.x, 0.6f);
            Assert.Greater(tangent.y, 0.6f);
        }

        [Test]
        public void PointAt_PastLapEndInNormalPhase_FollowsTheExitStubDown()
        {
            var lap = Lap(16, 15);
            var visual = Visual(lap);
            var end = visual.PointAt(visual.StartArc + visual.Length, false, out _);

            var point = visual.PointAt(visual.ArcAt(lap.LapUnits + 40f, false), false, out var tangent);

            Assert.AreEqual(end.x, point.x, Tolerance);
            Assert.Less(point.y, end.y);
            Assert.AreEqual(-1f, tangent.y, Tolerance);
        }
    }
}
