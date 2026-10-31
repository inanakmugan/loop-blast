using LoopBlast.Runtime;
using LoopBlast.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    public sealed class RigidGroupTests
    {
        private const float Gap = 1.7f;

        private static ConveyorVisualPath Visual()
        {
            var lap = new LapGeometry(16, 15, SimConfigData.Default);
            return new ConveyorVisualPath(ConveyorPath.ForLevel(lap), lap, Layout.TrackCenterlineRadius, Layout.ExitStubLength);
        }

        [Test]
        public void FollowerArc_OnAStraight_IsTheGapBehind()
        {
            var lap = new LapGeometry(16, 15, SimConfigData.Default);
            var visual = new ConveyorVisualPath(ConveyorPath.ForLevel(lap), lap, Layout.TrackCenterlineRadius, Layout.ExitStubLength);
            var middleOfBottom = 0;
            foreach (var segment in lap.Segments)
            {
                if (segment.Edge == Edge.Bottom && segment.Index == 8)
                {
                    middleOfBottom = segment.Start;
                }
            }

            var leader = visual.ArcAt(middleOfBottom, true);

            var follower = RigidGroup.FollowerArc(visual, leader, Gap, true);

            Assert.AreEqual(leader - Gap, follower, 1e-3f);
        }

        [TestCase(0.05f)]
        [TestCase(0.15f)]
        [TestCase(0.27f)]
        public void FollowerArc_ThroughACorner_KeepsTheStraightLineGap(float lapFraction)
        {
            var visual = Visual();
            var corners = new[] { 0.25f, 0.5f, 0.75f };
            foreach (var corner in corners)
            {
                var leader = visual.StartArc + (corner + lapFraction - 0.25f) * visual.Length;
                var follower = RigidGroup.FollowerArc(visual, leader, Gap, true);

                var chord = Vector2.Distance(visual.PointAt(leader, true, out _), visual.PointAt(follower, true, out _));
                Assert.AreEqual(Gap, chord, 1e-3f);
                Assert.Less(follower, leader);
            }
        }
    }
}
