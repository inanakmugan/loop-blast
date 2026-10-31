using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    public sealed class SuperFlyoverTests
    {
        private const float Tolerance = 1e-4f;
        private static readonly Vector2 Launcher = new Vector2(0f, -10f);

        // A Board 8 wide and 6 high centred on the origin; the arc rises 2 above its top.
        private static readonly Rect Board = new Rect(-4f, -3f, 8f, 6f);

        private static SuperFlyover Flyover() => new SuperFlyover(Launcher, Board, 2f, 0.3f, 1.6f, 0.25f);

        [Test]
        public void Position_AtTheStart_IsTheLauncher()
        {
            AssertNear(Launcher, Flyover().Position(0f));
        }

        [Test]
        public void Position_AfterTheApproach_IsTheBoardsLeftEdgeAtMidHeight()
        {
            AssertNear(new Vector2(-4f, 0f), Flyover().Position(0.3f));
        }

        // The arc's control point lies over the centre, so x moves linearly: the Bot is over column x when it pops.
        [Test]
        public void Position_AcrossTheBoard_XIsLinearInTime()
        {
            var flyover = Flyover();

            Assert.AreEqual(-2f, flyover.Position(0.3f + 0.4f).x, Tolerance);
            Assert.AreEqual(0f, flyover.Position(0.3f + 0.8f).x, Tolerance);
            Assert.AreEqual(2f, flyover.Position(0.3f + 1.2f).x, Tolerance);
        }

        [Test]
        public void Position_MidFlight_IsAboveTheBoardsMiddle()
        {
            // A quadratic arc reaches half its control height at the middle: (0 + 2 x 5 + 0) / 4 = 2.5.
            Assert.AreEqual(2.5f, Flyover().Position(0.3f + 0.8f).y, Tolerance);
        }

        [Test]
        public void Position_EndOfTheCrossing_IsTheRightEdge()
        {
            AssertNear(new Vector2(4f, 0f), Flyover().Position(1.9f - 1e-4f));
        }

        [Test]
        public void Position_DuringTheExit_KeepsGoingPastTheRightEdge()
        {
            var flyover = Flyover();

            Assert.Greater(flyover.Position(2.0f).x, 4f);
            Assert.Less(flyover.Position(2.0f).y, 0f, "the arc's end direction points down and right");
        }

        [Test]
        public void ExitFade_FullUntilTheExitThenFadesOut()
        {
            var flyover = Flyover();

            Assert.AreEqual(1f, flyover.ExitFade(1.9f), Tolerance);
            Assert.AreEqual(0.5f, flyover.ExitFade(1.9f + 0.125f), Tolerance);
            Assert.AreEqual(0f, flyover.ExitFade(2.15f), Tolerance);
        }

        [Test]
        public void Heading_MidCrossing_IsLevelAndRightward()
        {
            var heading = Flyover().Heading(0.3f + 0.8f);

            Assert.Greater(heading.x, 0f);
            Assert.AreEqual(0f, heading.y, Tolerance);
        }

        [Test]
        public void Seconds_IsApproachPlusCrossingPlusExit()
        {
            Assert.AreEqual(2.15f, Flyover().Seconds, Tolerance);
        }

        private static void AssertNear(Vector2 expected, Vector2 actual)
        {
            Assert.AreEqual(expected.x, actual.x, 1e-3f);
            Assert.AreEqual(expected.y, actual.y, 1e-3f);
        }
    }
}
