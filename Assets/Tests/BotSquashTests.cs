using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    public sealed class BotSquashTests
    {
        private const float Tolerance = 1e-4f;
        private static readonly Vector2 Stretch = new Vector2(0.9f, 1.15f);

        // Bottom edge (facing up) and top edge (facing down): the Bot's axes are the world's.
        [TestCase(0f)]
        [TestCase(180f)]
        public void WorldAxisScale_FacingUpOrDown_IsUnchanged(float angle)
        {
            AssertNear(Stretch, BotSquash.WorldAxisScale(angle, Stretch));
        }

        // Side edges: the Bot faces across the screen, so its stretch toward the Board runs along world x.
        [TestCase(90f)]
        [TestCase(-90f)]
        public void WorldAxisScale_FacingSideways_SwapsTheAxes(float angle)
        {
            AssertNear(new Vector2(1.15f, 0.9f), BotSquash.WorldAxisScale(angle, Stretch));
        }

        [Test]
        public void WorldAxisScale_Corner_IsNearlyUniform()
        {
            var scale = BotSquash.WorldAxisScale(45f, Stretch);

            Assert.AreEqual(scale.x, scale.y, Tolerance);
        }

        [Test]
        public void WorldOffset_RecoilOnRightEdge_PointsAwayFromTheBoard()
        {
            // On the right edge the Bot faces left (90 degrees); a recoil is -y in its own axes, so +x on screen.
            AssertNear(new Vector2(0.08f, 0f), BotSquash.WorldOffset(90f, new Vector2(0f, -0.08f)));
        }

        [Test]
        public void WorldOffset_Unturned_IsUnchanged()
        {
            AssertNear(new Vector2(0f, -0.08f), BotSquash.WorldOffset(0f, new Vector2(0f, -0.08f)));
        }

        private static void AssertNear(Vector2 expected, Vector2 actual)
        {
            Assert.AreEqual(expected.x, actual.x, Tolerance);
            Assert.AreEqual(expected.y, actual.y, Tolerance);
        }
    }
}
