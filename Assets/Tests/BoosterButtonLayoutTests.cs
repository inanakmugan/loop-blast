using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>Module 42 (D76): a kit booster button's badge and its locked state's Lock over "Lv N".</summary>
    public sealed class BoosterButtonLayoutTests
    {
        private const float Tolerance = 0.0001f;

        [Test]
        public void BadgeCenter_OverTheTopRight()
        {
            var center = new Vector2(-4.35f, -14.545f);

            var badge = BoosterButtonLayout.BadgeCenter(center, new Vector2(0.74f, 0.66f));

            Assert.Greater(badge.x, center.x);
            Assert.Greater(badge.y, center.y);
        }

        [Test]
        public void BadgeClearsNextButton_DefaultsClear_TooFarReaches()
        {
            Assert.IsTrue(BoosterButtonLayout.BadgeClearsNextButton(Layout.BoosterButtonPitch, Layout.BoosterButtonSize, 0.9f, 0.74f));
            Assert.IsFalse(BoosterButtonLayout.BadgeClearsNextButton(Layout.BoosterButtonPitch, Layout.BoosterButtonSize, 0.9f, 1.5f));
        }

        [Test]
        public void BadgeTop_DefaultsUnderTheBarTop()
        {
            var top = BoosterButtonLayout.BadgeTop(Layout.BoosterBarY, 0.9f, 0.66f);

            Assert.AreEqual(Layout.BoosterBarY + 0.66f + 0.45f, top, Tolerance);
            Assert.Less(top, Layout.BoosterBarTopY);
        }

        [Test]
        public void LockStack_LockOverLabel_CentredOnTheButton()
        {
            const float lockSize = 0.75f;
            const float label = 0.7f;
            const float gap = 0.05f;

            var lockY = BoosterButtonLayout.LockY(lockSize, label, gap);
            var labelY = BoosterButtonLayout.LockLabelY(lockSize, label, gap);

            Assert.AreEqual(lockSize + gap + label, BoosterButtonLayout.LockStackHeight(lockSize, label, gap), Tolerance);
            Assert.Greater(lockY, labelY, "the Lock above \"Lv N\"");
            Assert.AreEqual(lockY - lockSize / 2f - gap, labelY + label / 2f, Tolerance, "one gap between them");
            Assert.AreEqual(0f, (lockY + lockSize / 2f + labelY - label / 2f) / 2f, Tolerance, "the pair centred on the button");
        }
    }
}
