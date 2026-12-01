using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>Module 40 (D74): the side buttons' pills, and the columns clear of the path and of each other.</summary>
    public sealed class SideButtonLayoutTests
    {
        private const float Epsilon = 1e-4f;

        // UiConfig's defaults.
        private const float Frame = 2.9f;
        private const float IconFraction = 0.95f;
        private const float IconLift = 0.05f;
        private const float TopBarIconSize = 1.8f;
        private const float Gap = 1.2f;
        private const float Drop = 0.1f;
        private const float PillHeight = 0.85f;
        private const float PillGap = 0.08f;
        private const float LargestNodeHalf = 3.2f * 1.2f * 1.05f / 2f;

        private static MenuLayout Menu(float width, float height) =>
            MenuLayout.From(ScreenLayout.Compute(new Vector2(width, height), new Rect(0f, 0f, width, height)), 3.2f);

        // Module 40: only the very top of the icon (2.5% of the disc) sits above the disc; its sides and bottom stay inside.
        [Test]
        public void Icon_OnlyItsTopAboveTheDisc()
        {
            var side = SideButtonLayout.IconSide(Frame, IconFraction);
            var center = SideButtonLayout.IconCenter(Frame, IconLift);

            Assert.Less(side, Frame, "the disc shows at the sides");
            Assert.AreEqual(0.025f * Frame, SideButtonLayout.IconOverflow(Frame, IconFraction, IconLift), Epsilon);
            Assert.Less(center.y - side / 2f, 0f);
            Assert.Greater(center.y - side / 2f, -Frame / 2f, "inside the disc at the bottom");
        }

        // The columns' icons clear the number pill of the button above and the top bar's line of pills.
        [Test]
        public void Icons_ClearOfThePillAboveAndTheTopBarPills()
        {
            var layout = Menu(1080f, 1920f);
            var overflow = SideButtonLayout.IconOverflow(Frame, IconFraction, IconLift);
            var pillBottom = layout.SideButton(false, 0, Frame, Gap).y - SideButtonLayout.Reach(Frame, Drop, PillHeight, PillGap, 1);

            Assert.GreaterOrEqual(pillBottom, layout.SideButton(false, 1, Frame, Gap).y + Frame / 2f + overflow - Epsilon);
            Assert.Less(layout.SideButton(true, 0, Frame, Gap).y + Frame / 2f + overflow, layout.TopBar.center.y - TopBarIconSize / 2f);
        }

        [Test]
        public void NumberPill_OverTheFramesLowerEdge()
        {
            var center = SideButtonLayout.NumberPill(Frame, Drop);

            Assert.AreEqual(0f, center.x);
            Assert.Greater(center.y + PillHeight / 2f, -Frame / 2f, "overlaps the frame");
            Assert.Less(center.y - PillHeight / 2f, -Frame / 2f, "and reaches below it");
        }

        [Test]
        public void TimePill_UnderTheNumberPill()
        {
            var number = SideButtonLayout.NumberPill(Frame, Drop);
            var time = SideButtonLayout.TimePill(Frame, Drop, PillHeight, PillGap);

            Assert.AreEqual(number.y - PillHeight / 2f - PillGap, time.y + PillHeight / 2f, Epsilon);
            Assert.AreEqual(-time.y + PillHeight / 2f, SideButtonLayout.Reach(Frame, Drop, PillHeight, PillGap, 2), Epsilon);
            Assert.AreEqual(-number.y + PillHeight / 2f, SideButtonLayout.Reach(Frame, Drop, PillHeight, PillGap, 1), Epsilon);
        }

        // The Win Streak's number pill ends above the Pixel Pass frame.
        [Test]
        public void Medallions_NumberPillClearOfTheNextFrame()
        {
            var layout = Menu(1080f, 1920f);

            var pillBottom = layout.SideButton(false, 0, Frame, Gap).y - SideButtonLayout.Reach(Frame, Drop, PillHeight, PillGap, 1);
            Assert.Greater(pillBottom, layout.SideButton(false, 1, Frame, Gap).y + Frame / 2f);
        }

        // The columns stay clear of the widest node at its largest pulse, so no node is hidden under a side button.
        [Test]
        public void Columns_ClearOfThePath()
        {
            var layout = Menu(1080f, 1920f);

            var pathEdge = UiLayout.PathSwing + LargestNodeHalf;
            var half = SideButtonLayout.IconSide(Frame, IconFraction) / 2f;
            Assert.Less(layout.SideButton(false, 0, Frame, Gap).x + half, layout.Column.center.x - pathEdge);
            Assert.Greater(layout.SideButton(true, 0, Frame, Gap).x - half, layout.Column.center.x + pathEdge);
            Assert.GreaterOrEqual(layout.SideButton(false, 0, Frame, Gap).x - half, layout.Column.xMin, "the icon stays on screen");
        }

        // Everything in the left column stays inside the viewport at 9:16, the shortest one.
        [Test]
        public void Medallions_InsideTheViewport()
        {
            var layout = Menu(1080f, 1920f);

            var bottom = layout.SideButton(false, 1,Frame, Gap).y - SideButtonLayout.Reach(Frame, Drop, PillHeight, PillGap, 2);
            Assert.Greater(bottom, layout.Viewport.yMin);
        }
    }
}
