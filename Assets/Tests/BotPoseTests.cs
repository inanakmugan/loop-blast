using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    public sealed class BotPoseTests
    {
        private const float Tolerance = 1e-4f;

        // The lap runs counter-clockwise, so the Board is left of travel; the image faces up.
        [TestCase(1f, 0f, 0f)]
        [TestCase(0f, 1f, 90f)]
        [TestCase(-1f, 0f, 180f)]
        [TestCase(0f, -1f, -90f)]
        public void FacingBoardAngle_EachEdge_FacesTheBoard(float x, float y, float expected)
        {
            Assert.AreEqual(expected, BotPose.FacingBoardAngle(new Vector2(x, y)), Tolerance);
        }

        [TestCase(0f)]
        [TestCase(180f)]
        public void ScreenFitScale_Unturned_IsFullSize(float angle)
        {
            Assert.AreEqual(1f, BotPose.ScreenFitScale(angle, 235f, 212f), Tolerance);
        }

        [Test]
        public void ScreenFitScale_QuarterTurnOfWideScreen_IsHeightOverWidth()
        {
            Assert.AreEqual(212f / 235f, BotPose.ScreenFitScale(90f, 235f, 212f), Tolerance);
        }

        [Test]
        public void ScreenFitScale_EighthTurnOfSquareScreen_IsOneOverRootTwo()
        {
            Assert.AreEqual(1f / Mathf.Sqrt(2f), BotPose.ScreenFitScale(45f, 100f, 100f), Tolerance);
        }
    }
}
