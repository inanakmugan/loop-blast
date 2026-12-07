using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 40 (D74): the side buttons' labels, and the columns clear of the path and of each other (Module 43: toy faces
    /// and plates; Module 48, D83: a 200 px disc and one label per button).
    /// </summary>
    public sealed class SideButtonLayoutTests
    {
        private const float Epsilon = 1e-4f;

        // UiConfig's defaults (Module 48: the round blue toy button's 200 px face and the 170 x 57 px navy plate).
        private const float Frame = 3.33f;
        private const float IconFraction = 0.8f;
        private const float IconLift = 0.04f;
        private const float TopBarIconSize = 2f;
        private const float Gap = 1.37f;
        private const float Drop = 0f;
        private const float PillHeight = 0.95f;
        private const float PillMinWidth = 2.83f;
        private const float LargestNodeHalf = 3f * 1.1f * 1.05f / 2f;
        private const float LargestTierPlateHalf = 3.46f * 1.1f * 1.05f / 2f;

        // Module 48: the tab bar and the selected tab's reach (UiConfig defaults).
        private const float TabBar = 3.83f;
        private const float Strip = 2.1f;
        private const float PageLift = 1.82675f;

        private static MenuLayout Menu(float width, float height) =>
            MenuLayout.From(ScreenLayout.Compute(new Vector2(width, height), new Rect(0f, 0f, width, height)), TabBar, Strip, PageLift);

        // Module 43: the icon fills about 0.8 of the face and stays inside it on every side.
        [Test]
        public void Icon_InsideTheFace()
        {
            var side = SideButtonLayout.IconSide(Frame, IconFraction);
            var center = SideButtonLayout.IconCenter(Frame, IconLift);

            Assert.AreEqual(0.8f * Frame, side, Epsilon);
            Assert.Less(SideButtonLayout.IconOverflow(Frame, IconFraction, IconLift), 0f, "under the face's top");
            Assert.Greater(center.y - side / 2f, -Frame / 2f, "inside the face at the bottom");
        }

        // Module 43: the plate's centre on the face's lower edge, as the draft shows.
        [Test]
        public void Plate_CentredOnTheFacesLowerEdge()
        {
            Assert.AreEqual(-Frame / 2f, SideButtonLayout.NumberPill(Frame, Drop).y, Epsilon);
        }

        // The columns' icons clear the label of the button above and the top bar's line of pills.
        [Test]
        public void Icons_ClearOfTheLabelAboveAndTheTopBarPills()
        {
            var layout = Menu(1080f, 1920f);
            var overflow = SideButtonLayout.IconOverflow(Frame, IconFraction, IconLift);
            var pillBottom = layout.SideButton(false, 0, Frame, Gap).y - SideButtonLayout.Reach(Frame, Drop, PillHeight);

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

        // Module 48 (D83): one label per button; the button reaches down to that label's lower edge.
        [Test]
        public void OneLabel_ReachIsTheLabelsLowerEdge()
        {
            var label = SideButtonLayout.NumberPill(Frame, Drop);

            Assert.AreEqual(-label.y + PillHeight / 2f, SideButtonLayout.Reach(Frame, Drop, PillHeight), Epsilon);
            Assert.AreEqual(Frame / 2f + PillHeight / 2f, SideButtonLayout.Reach(Frame, Drop, PillHeight), Epsilon);
        }

        // The Win Streak's label ends above the Pixel Pass frame.
        [Test]
        public void Medallions_LabelClearOfTheNextFrame()
        {
            var layout = Menu(1080f, 1920f);

            var pillBottom = layout.SideButton(false, 0, Frame, Gap).y - SideButtonLayout.Reach(Frame, Drop, PillHeight);
            Assert.Greater(pillBottom, layout.SideButton(false, 1, Frame, Gap).y + Frame / 2f);
        }

        // Module 48: the columns stay clear of the widest node and tier plate at their largest pulse, so nothing on the
        // path is hidden under a side button; both discs and labels stay on screen.
        [Test]
        public void Columns_ClearOfThePath()
        {
            var layout = Menu(1080f, 1920f);

            var pathEdge = UiLayout.PathSwing + Mathf.Max(LargestNodeHalf, LargestTierPlateHalf);
            var half = Frame / 2f;
            Assert.Less(layout.SideButton(false, 0, Frame, Gap).x + half, layout.Column.center.x - pathEdge);
            Assert.Greater(layout.SideButton(true, 0, Frame, Gap).x - half, layout.Column.center.x + pathEdge);
            Assert.Less(layout.SideButton(false, 0, Frame, Gap).x + PillMinWidth / 2f, layout.Column.center.x - pathEdge, "the label too");
            Assert.GreaterOrEqual(layout.SideButton(false, 0, Frame, Gap).x - half, layout.Column.xMin, "the disc stays on screen");
        }

        // Everything in the left column stays inside the viewport at 9:16, the shortest one.
        [Test]
        public void Medallions_InsideTheViewport()
        {
            var layout = Menu(1080f, 1920f);

            var bottom = layout.SideButton(false, 1, Frame, Gap).y - SideButtonLayout.Reach(Frame, Drop, PillHeight);
            Assert.Greater(bottom, layout.Viewport.yMin);
        }
    }
}
