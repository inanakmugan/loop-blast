using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    public sealed class ProjectilePathTests
    {
        private const float Tolerance = 1e-4f;
        private static readonly Vector2 From = new Vector2(-2f, -6f);
        private static readonly Vector2 To = new Vector2(1f, 0f);

        [Test]
        public void Position_StartAndEnd_AreTheBotFrontAndTheCell()
        {
            Assert.AreEqual(From, ProjectilePath.Position(From, To, 0f));
            Assert.AreEqual(To, ProjectilePath.Position(From, To, 1f));
        }

        [Test]
        public void Position_Halfway_IsTheMidpoint()
        {
            var middle = ProjectilePath.Position(From, To, 0.5f);

            Assert.AreEqual(-0.5f, middle.x, Tolerance);
            Assert.AreEqual(-3f, middle.y, Tolerance);
        }

        [Test]
        public void Position_BeyondTheEnd_StaysOnTheCell()
        {
            Assert.AreEqual(To, ProjectilePath.Position(From, To, 1.5f));
        }

        // MECHANICS 11: the projectile is visual and lands after exactly its flight time.
        [TestCase(0f, 0f)]
        [TestCase(0.06f, 0.5f)]
        [TestCase(0.12f, 1f)]
        [TestCase(0.5f, 1f)]
        public void Progress_OverFlight_RunsZeroToOne(float elapsed, float expected)
        {
            Assert.AreEqual(expected, ProjectilePath.Progress(elapsed, 0.12f), Tolerance);
        }

        [Test]
        public void TrailPoint_MidFlight_IsBehindTheHeadAlongThePath()
        {
            var from = new Vector2(0f, 0f);
            var to = new Vector2(0f, 4f);

            var point = ProjectilePath.TrailPoint(from, to, 0.5f, 0.6f);

            Assert.AreEqual(0f, point.x, Tolerance);
            Assert.AreEqual(1.4f, point.y, Tolerance);
        }

        // A fresh projectile's trail grows out of the Bot's front; it never reaches behind it.
        [Test]
        public void TrailPoint_JustFired_StaysOnTheBotFront()
        {
            Assert.AreEqual(From, ProjectilePath.TrailPoint(From, To, 0.05f, 2f));
        }

        [Test]
        public void TrailPoint_ZeroLengthPath_IsTheStart()
        {
            Assert.AreEqual(From, ProjectilePath.TrailPoint(From, From, 0.5f, 0.6f));
        }

        [Test]
        public void Progress_ZeroLengthFlight_LandsAtOnce()
        {
            Assert.AreEqual(1f, ProjectilePath.Progress(0f, 0f), Tolerance);
        }
    }
}
