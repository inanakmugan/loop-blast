using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>Module 40 (D74): the selected tab rises above the bar with a larger icon over its label; the others show their icon only. Module 43: the toy plate's face. Module 48: the taller bar and the plate's bottom margin.</summary>
    public sealed class TabBarLayoutTests
    {
        private const float Epsilon = 1e-4f;

        // UiConfig's defaults (Module 48, D83: a 230 px bar with 140 px icons).
        private const float BarHeight = 3.83f;
        private const float IconSize = 2.55f;
        private const float CurrentScale = 1.17f;
        private const float Lift = 2.25f;
        private const float Drop = 0f;
        private const float FontSize = 9f;
        private const float Raise = 0.67f;
        private const float SelectedWidth = 5.3f;
        private const float SelectedHeight = 3.2f;
        private const float LowerReach = 0.2533f;
        private const float BottomMargin = 0.4f;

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
            Assert.IsFalse(TabBarLayout.LabelClearsIcon(IconSize, CurrentScale, Lift, -0.5f, FontSize));
        }

        // Module 43: the selected icon overflows the plate's top, as the draft shows; its label sits on the plate.
        [Test]
        public void SelectedContent_IconOverflowsThePlate_LabelOnIt()
        {
            Assert.Greater(Lift + IconSize * CurrentScale / 2f, BarHeight / 2f + Raise, "the icon reaches over the plate's top");
            Assert.IsTrue(TabBarLayout.LabelOnPlate(BarHeight, Drop, Raise, SelectedHeight));
            Assert.LessOrEqual(IconSize, BarHeight, "a flat icon inside the bar");
        }

        // Module 43 follow-up: the selected icon reaches above the plate (Module 48: 1.827 above the bar's top, 110 px).
        [Test]
        public void SelectedIconTop_AboveThePlate()
        {
            var top = TabBarLayout.SelectedIconTop(BarHeight, Lift, IconSize, CurrentScale);

            Assert.AreEqual(-BarHeight / 2f + Lift + IconSize * CurrentScale / 2f, top, Epsilon);
            Assert.AreEqual(1.82675f, top, 1e-3f);
            Assert.Greater(top, Raise, "the icon overflows the plate");
        }

        [Test]
        public void LabelOnPlate_LabelBelowThePlate_False()
        {
            Assert.IsFalse(TabBarLayout.LabelOnPlate(BarHeight, 1f, Raise, SelectedHeight));
        }

        // Module 48: the selected plate's lowest drawn point (its lip and shadow under the face) stays 24 px above the
        // bar's bottom, the bottom safe edge.
        [Test]
        public void SelectedShapeBottom_AboveTheBottomMargin()
        {
            var bar = new Rect(-9f, 0f, 18f, BarHeight);
            var face = TabBarLayout.SelectedFace(bar, 0f, new Vector2(SelectedWidth, SelectedHeight), Raise);

            var bottom = TabBarLayout.SelectedShapeBottom(face, LowerReach);

            Assert.AreEqual(face.yMin - SelectedHeight * LowerReach, bottom, Epsilon);
            Assert.GreaterOrEqual(bottom, bar.yMin + BottomMargin, "24 px clear");
            Assert.AreEqual(0.489f, bottom, 1e-3f, "29 px");
        }

        // The old 150 px plate on a 230 px bar would float; a plate as tall as the bar plus its raise would reach the edge.
        [Test]
        public void SelectedShapeBottom_TooTallPlate_BelowTheMargin()
        {
            var bar = new Rect(-9f, 0f, 18f, BarHeight);
            var face = TabBarLayout.SelectedFace(bar, 0f, new Vector2(SelectedWidth, BarHeight), Raise);

            Assert.Less(TabBarLayout.SelectedShapeBottom(face, LowerReach), bar.yMin + BottomMargin);
        }

        [Test]
        public void TabWidth_EvenShare()
        {
            Assert.AreEqual(6f, TabBarLayout.TabWidth(new Rect(-9f, 0f, 18f, BarHeight), 3), Epsilon);
            Assert.LessOrEqual(SelectedWidth, 6f, "the selected tab inside its share");
        }

        // Module 43: the face rises the raise above the bar's top at its configured size, whatever the home bar adds below.
        [TestCase(0f)]
        [TestCase(1.4f)]
        public void SelectedFace_RaisedAboveTheBar_AtItsSize(float homeBar)
        {
            var bar = new Rect(-9f, -16f + homeBar, 18f, BarHeight);

            var face = TabBarLayout.SelectedFace(bar, 6f, new Vector2(SelectedWidth, SelectedHeight), Raise);

            Assert.AreEqual(bar.yMax + Raise, face.yMax, Epsilon);
            Assert.AreEqual(SelectedHeight, face.height, Epsilon);
            Assert.AreEqual(SelectedWidth, face.width, Epsilon);
            Assert.AreEqual(6f, face.center.x, Epsilon);
            Assert.Greater(face.yMin, bar.yMin, "the face ends inside the bar; its lip and shadow go over the bar");
        }
    }
}
