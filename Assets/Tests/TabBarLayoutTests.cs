using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>Module 40 (D74): the selected tab rises above the bar with a larger icon over its label; the others show their icon only.</summary>
    public sealed class TabBarLayoutTests
    {
        private const float Epsilon = 1e-4f;

        // UiConfig's defaults.
        private const float BarHeight = 3.2f;
        private const float IconSize = 2.2f;
        private const float CurrentScale = 1.2f;
        private const float Lift = 0.8f;
        private const float Drop = 1.05f;
        private const float FontSize = 6f;
        private const float Raise = 0.8f;
        private const float SelectedWidth = 5.4f;

        [Test]
        public void IconSide_CurrentLarger()
        {
            Assert.AreEqual(IconSize, TabBarLayout.IconSide(IconSize, CurrentScale, false), Epsilon);
            Assert.AreEqual(IconSize * CurrentScale, TabBarLayout.IconSide(IconSize, CurrentScale, true), Epsilon);
        }

        [Test]
        public void IconCenter_FlatOnTheLine_CurrentLifted()
        {
            Assert.AreEqual(Vector2.zero, TabBarLayout.IconCenter(Lift, false));
            Assert.AreEqual(new Vector2(0f, Lift), TabBarLayout.IconCenter(Lift, true));
        }

        [Test]
        public void Label_UnderTheCurrentIcon()
        {
            Assert.IsTrue(TabBarLayout.LabelClearsIcon(IconSize, CurrentScale, Lift, Drop, FontSize));
            Assert.LessOrEqual(TabBarLayout.LabelTop(Drop, FontSize), Lift - IconSize * CurrentScale / 2f);
        }

        [Test]
        public void LabelClearsIcon_LabelTooHigh_False()
        {
            Assert.IsFalse(TabBarLayout.LabelClearsIcon(IconSize, CurrentScale, Lift, 0f, FontSize));
        }

        // The icon and the label of the defaults stay inside the raised tab and above the safe edge.
        [Test]
        public void SelectedContent_InsideTheRaisedTab()
        {
            Assert.LessOrEqual(Lift + IconSize * CurrentScale / 2f, BarHeight / 2f + Raise);
            Assert.GreaterOrEqual(-Drop - UiLayout.LineHeight(FontSize) / 2f, -BarHeight / 2f);
            Assert.LessOrEqual(IconSize, BarHeight, "a flat icon inside the bar");
        }

        [Test]
        public void TabWidth_EvenShare()
        {
            Assert.AreEqual(6f, TabBarLayout.TabWidth(new Rect(-9f, 0f, 18f, BarHeight), 3), Epsilon);
            Assert.LessOrEqual(SelectedWidth, 6f, "the selected tab inside its share");
        }

        // Raised above the bar, its lower rim below the screen's bottom, whatever the home bar adds.
        [TestCase(0f)]
        [TestCase(1.4f)]
        public void SelectedFace_RisesAboveTheBand_RimOffScreen(float homeBar)
        {
            const float Overrun = 0.2f;
            var band = Rect.MinMaxRect(-9f, -16f - homeBar, 9f, -16f + BarHeight);

            var face = TabBarLayout.SelectedFace(band, 6f, SelectedWidth, Raise, Overrun);

            Assert.AreEqual(band.yMax + Raise, face.yMax, Epsilon);
            Assert.AreEqual(band.yMin - Overrun, face.yMin, Epsilon);
            Assert.AreEqual(6f, face.center.x, Epsilon);
            Assert.AreEqual(SelectedWidth, face.width, Epsilon);
        }
    }
}
