using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>The map's placement on screens of every aspect (Module 31, D61).</summary>
    public sealed class MenuLayoutTests
    {
        private const float Tolerance = 0.001f;

        private static MenuLayout For(float width, float height, Rect safe) =>
            MenuLayout.From(ScreenLayout.Compute(new Vector2(width, height), safe));

        private static MenuLayout For(float width, float height) => For(width, height, new Rect(0f, 0f, width, height));

        [TestCase(1080f, 1920f)]
        [TestCase(1170f, 2532f)]
        [TestCase(1080f, 2400f)]
        [TestCase(1080f, 2520f)]
        [TestCase(1920f, 1080f)]
        public void Bars_OnTheSafeEdges(float width, float height)
        {
            var layout = For(width, height);

            Assert.AreEqual(layout.Safe.yMax, layout.TopBar.yMax, Tolerance, "top bar on the top safe edge");
            Assert.AreEqual(layout.Safe.yMin, layout.TabBar.yMin, Tolerance, "tab bar on the bottom safe edge");
            Assert.AreEqual(UiLayout.TopBarHeight, layout.TopBar.height, Tolerance);
        }

        [Test]
        public void Viewport_TallScreen_OnlyTheViewportGrows()
        {
            var reference = For(1080f, 1920f);
            var tall = For(1080f, 2520f);

            Assert.Greater(tall.Viewport.height, reference.Viewport.height);
            Assert.AreEqual(tall.Safe.height - UiLayout.TopBarHeight, tall.Viewport.height, Tolerance);
        }

        [Test]
        public void Viewport_ReferenceScreen_BetweenTheBars()
        {
            var layout = For(1080f, 1920f);

            Assert.AreEqual(layout.TopBar.yMin, layout.Viewport.yMax, Tolerance);
            Assert.AreEqual(layout.TabBar.yMax, layout.Viewport.yMin, Tolerance);
            Assert.AreEqual(2f * Layout.ReferenceHalfHeight - UiLayout.TopBarHeight, layout.Viewport.height, Tolerance);
        }

        [Test]
        public void SafeInset_NotchAndHomeBar_BarsMoveInside()
        {
            var full = For(1170f, 2532f);
            var inset = For(1170f, 2532f, new Rect(0f, 102f, 1170f, 2532f - 102f - 141f));

            Assert.Less(inset.TopBar.yMax, inset.Visible.yMax - Tolerance, "under the notch");
            Assert.Greater(inset.TabBar.yMin, inset.Visible.yMin + Tolerance, "above the home bar");
            Assert.AreEqual(full.Visible.width, inset.Visible.width, 1f);
        }

        [Test]
        public void Wide_ContentInTheReferenceColumnWithSideBands()
        {
            var layout = For(1920f, 1080f);

            Assert.AreEqual(2f * Layout.ReferenceHalfWidth, layout.Column.width, Tolerance);
            Assert.AreEqual(layout.Safe.center.x, layout.Column.center.x, Tolerance);
            Assert.Greater(layout.Visible.width, layout.Column.width, "side bands beside the column");
            Assert.AreEqual(layout.Column.width, layout.TopBar.width, Tolerance);
        }

        [Test]
        public void Portrait_ColumnIsTheSafeWidth()
        {
            var layout = For(1080f, 2400f);

            Assert.AreEqual(layout.Safe.width, layout.Column.width, Tolerance);
        }

        [Test]
        public void Dialogs_CentredOnTheSafeRect()
        {
            var layout = For(1170f, 2532f, new Rect(0f, 102f, 1170f, 2289f));

            Assert.AreEqual(layout.Safe.center.x, layout.DialogCenter.x, Tolerance);
            Assert.AreEqual(layout.Safe.center.y, layout.DialogCenter.y, Tolerance);
            Assert.LessOrEqual(UiLayout.HeartRefillSize.x, layout.Safe.width);
        }

        // Module 37, 40: both side columns under the top bar, inside the column, one slot under the other.
        [TestCase(false)]
        [TestCase(true)]
        public void SideButton_ColumnUnderTheTopBar(bool isRight)
        {
            var layout = WithTabs(1080f, 1920f);

            var first = layout.SideButton(isRight, 0, SideSize, SideGap);
            var second = layout.SideButton(isRight, 1, SideSize, SideGap);

            Assert.LessOrEqual(first.y + SideSize / 2f, layout.TopBar.yMin, "under the top bar");
            Assert.GreaterOrEqual(first.x - SideSize / 2f, layout.Column.xMin, "inside the column");
            Assert.LessOrEqual(first.x + SideSize / 2f, layout.Column.xMax, "inside the column");
            Assert.AreEqual(isRight, first.x > layout.Column.center.x);
            Assert.AreEqual(first.x, second.x, Tolerance);
            Assert.AreEqual(SideSize + SideGap, first.y - second.y, Tolerance);
            Assert.GreaterOrEqual(second.y - SideSize / 2f, layout.Viewport.yMin);
        }

        // Module 40: both columns start on one line, keep one spacing and mirror each other.
        [TestCase(0)]
        [TestCase(1)]
        public void SideButton_LeftAndRightAligned(int slot)
        {
            var layout = WithTabs(1080f, 2400f);

            var left = layout.SideButton(false, slot, SideSize, SideGap);
            var right = layout.SideButton(true, slot, SideSize, SideGap);

            Assert.AreEqual(left.y, right.y, Tolerance);
            Assert.AreEqual(layout.Column.center.x - left.x, right.x - layout.Column.center.x, Tolerance);
        }

        // Module 40: the fades cover the screen's width, meet their solid parts and end inside the viewport.
        [TestCase(1080f, 1920f)]
        [TestCase(1080f, 2520f)]
        [TestCase(1920f, 1080f)]
        public void EdgeFades_FromTheBarsIntoTheViewport(float width, float height)
        {
            const float Height = 2f;
            var layout = WithTabs(width, height);
            var top = layout.TopFade(Height);
            var bottom = layout.BottomFade(Height);

            Assert.AreEqual(layout.Visible.width, top.width, Tolerance);
            Assert.AreEqual(layout.Visible.width, bottom.width, Tolerance);
            Assert.AreEqual(layout.Visible.yMax, layout.TopFadeSolid.yMax, Tolerance);
            Assert.AreEqual(layout.TopFadeSolid.yMin, top.yMax, Tolerance);
            Assert.AreEqual(layout.Viewport.yMax - Height, top.yMin, Tolerance);
            Assert.AreEqual(layout.Visible.yMin, layout.BottomFadeSolid.yMin, Tolerance);
            Assert.AreEqual(layout.BottomFadeSolid.yMax, bottom.yMin, Tolerance);
            Assert.AreEqual(layout.Viewport.yMin + Height, bottom.yMax, Tolerance);
        }

        // UiConfig's side buttons (Module 43).
        private const float SideSize = 2.47f;
        private const float SideGap = 1.37f;

        // Module 36 (D61, D70): the tab bar on the bottom safe edge, the viewport shrinks by its height (Module 43: the toy bar).
        private const float TabBar = 2.1f;

        // Module 43: the Play button, the scroll padding, the raised tab and the current node at its largest.
        private static readonly Vector2 PlaySize = new Vector2(8.33f, 2.13f);
        private const float ScrollPadding = 0.3f;
        private const float TabRaise = 0.67f;
        private const float LargestFaceHeight = 2.57f * 1.22f * 1.05f;

        // Module 43 follow-up: the selected tab's icon (UiConfig defaults), the clearance above it and the Play button's lip.
        private const float TabIconSize = 2f;
        private const float TabCurrentIconScale = 1.17f;
        private const float TabIconLift = 1.33f;
        private const float PlayIconClearance = 0.33f;
        private const float PlayLip = 0.23f;

        private static float SelectedIconTop => TabBarLayout.SelectedIconTop(TabBar, TabIconLift, TabIconSize, TabCurrentIconScale);

        private static float PlayFaceLift => MenuLayout.PlayFaceLift(SelectedIconTop, PlayIconClearance, PlayLip);

        [TestCase(1080f, 1920f)]
        [TestCase(1080f, 2520f)]
        [TestCase(1920f, 1080f)]
        public void PlayButton_CentredAboveTheTabBar_ClearOfTheRaisedTab(float width, float height)
        {
            var layout = WithTabs(width, height);

            var play = layout.PlayButton(PlaySize, PlayFaceLift);

            Assert.AreEqual(layout.Column.center.x, play.center.x, Tolerance);
            Assert.AreEqual(layout.TabBar.yMax + PlayFaceLift, play.yMin, Tolerance);
            Assert.AreEqual(PlaySize, play.size);
            Assert.Greater(play.yMin - PlayLip, layout.TabBar.yMax + TabRaise, "the raised plate stays under it");
            Assert.LessOrEqual(play.width, layout.Column.width);
        }

        // Module 43 follow-up: the Play button's face and lip never reach the selected tab's icon, which overflows its
        // plate; measured from the icon as the tab bar draws it, on the reference, tall and notched screens (D61).
        [TestCase(1080f, 1920f, 0f, 0f)]
        [TestCase(1080f, 2400f, 0f, 0f)]
        [TestCase(1080f, 2520f, 0f, 0f)]
        [TestCase(1170f, 2532f, 102f, 141f)]
        [TestCase(1920f, 1080f, 0f, 0f)]
        public void PlayButton_FaceAndLipClearTheSelectedTabIcon(float width, float height, float notch, float homeBar)
        {
            var layout = MenuLayout.From(ScreenLayout.Compute(new Vector2(width, height), new Rect(0f, homeBar, width, height - notch - homeBar)), TabBar);
            var tab = layout.TabButton(1, 3);
            var icon = tab + TabBarLayout.IconCenter(TabIconLift, true);
            var iconTop = icon.y + TabBarLayout.IconSide(TabIconSize, TabCurrentIconScale, true) / 2f;

            var play = layout.PlayButton(PlaySize, PlayFaceLift);

            Assert.AreEqual(layout.TabBar.yMax + SelectedIconTop, iconTop, Tolerance, "the helper measures the drawn icon");
            Assert.GreaterOrEqual(play.yMin - PlayLip, iconTop + PlayIconClearance - Tolerance, "the lip's bottom clears the icon");
            Assert.Greater(play.yMin - PlayLip, iconTop, "no overlap");
            Assert.IsTrue(MenuLayout.PlayClearsSelectedIcon(PlayFaceLift, PlayLip, SelectedIconTop, PlayIconClearance));
        }

        // Module 43 second follow-up: UiConfig's edge fade heights.
        private const float TopFadeHeight = 1.6f;
        private const float BottomFadeHeight = 4.7f;

        // The pick band runs from the Play button's top to the top fade's lower edge, across the column, on every aspect.
        [TestCase(1080f, 1920f, 0f, 0f)]
        [TestCase(1080f, 2400f, 0f, 0f)]
        [TestCase(1080f, 2520f, 0f, 0f)]
        [TestCase(1170f, 2532f, 102f, 141f)]
        public void PickBand_Defaults_FromThePlayButtonToTheTopFade(float width, float height, float notch, float homeBar)
        {
            var layout = MenuLayout.From(ScreenLayout.Compute(new Vector2(width, height), new Rect(0f, homeBar, width, height - notch - homeBar)), TabBar);
            var play = layout.PlayButton(PlaySize, PlayFaceLift);

            var band = layout.PickBand(true, play.yMax, BottomFadeHeight, TopFadeHeight);

            Assert.AreEqual(play.yMax, band.yMin, Tolerance, "from the Play button's top");
            Assert.AreEqual(layout.TopBar.yMin - TopFadeHeight, band.yMax, Tolerance, "to the top fade's lower edge");
            Assert.AreEqual(layout.TopFade(TopFadeHeight).yMin, band.yMax, Tolerance);
            Assert.AreEqual(layout.Column.xMin, band.xMin, Tolerance);
            Assert.AreEqual(layout.Column.xMax, band.xMax, Tolerance);
            var x = layout.Column.center.x;
            Assert.IsFalse(band.Contains(new Vector2(x, band.yMin - 0.01f)), "just below: the bottom fade around the Play button");
            Assert.IsFalse(band.Contains(new Vector2(x, band.yMax + 0.01f)), "just above: the top fade");
            Assert.IsTrue(band.Contains(band.center), "the middle");
            Assert.IsTrue(layout.Viewport.Contains(band.min) && layout.Viewport.Contains(band.max - new Vector2(Tolerance, Tolerance)), "inside the viewport");
        }

        // D61: a taller screen only adds height to the band, at its top.
        [Test]
        public void PickBand_TallScreen_GrowsByTheExtraHeight()
        {
            var reference = WithTabs(1080f, 1920f);
            var tall = WithTabs(1080f, 2520f);

            var referenceBand = reference.PickBand(true, reference.PlayButton(PlaySize, PlayFaceLift).yMax, BottomFadeHeight, TopFadeHeight);
            var tallBand = tall.PickBand(true, tall.PlayButton(PlaySize, PlayFaceLift).yMax, BottomFadeHeight, TopFadeHeight);

            Assert.AreEqual(referenceBand.yMin - reference.TabBar.yMax, tallBand.yMin - tall.TabBar.yMax, Tolerance);
            Assert.AreEqual(tall.Viewport.height - reference.Viewport.height, tallBand.height - referenceBand.height, Tolerance);
        }

        // With the Play button hidden (every level won), the band starts at the bottom fade's top.
        [TestCase(1080f, 1920f)]
        [TestCase(1080f, 2520f)]
        public void PickBand_PlayHidden_FromTheBottomFadesTop(float width, float height)
        {
            var layout = WithTabs(width, height);
            var play = layout.PlayButton(PlaySize, PlayFaceLift);

            var band = layout.PickBand(false, play.yMax, BottomFadeHeight, TopFadeHeight);

            Assert.AreEqual(layout.TabBar.yMax + BottomFadeHeight, band.yMin, Tolerance);
            Assert.AreEqual(layout.BottomFade(BottomFadeHeight).yMax, band.yMin, Tolerance);
            Assert.AreEqual(layout.TopBar.yMin - TopFadeHeight, band.yMax, Tolerance);
            Assert.IsFalse(band.Contains(new Vector2(layout.Column.center.x, band.yMin - 0.01f)));
        }

        // The old place (the face 1.1 above the bar) let the lip reach into the 140 px icon: the check catches it.
        [Test]
        public void PlayClearsSelectedIcon_OldGap_False()
        {
            Assert.IsFalse(MenuLayout.PlayClearsSelectedIcon(1.1f, PlayLip, SelectedIconTop, PlayIconClearance));
            Assert.Greater(SelectedIconTop, 1.1f - PlayLip, "the overlap the capture showed");
        }

        // The node the path centres sits clear of the Play button, at its largest pulse, on every aspect.
        [TestCase(1080f, 1920f)]
        [TestCase(1080f, 2520f)]
        [TestCase(1920f, 1080f)]
        public void PathFocus_BetweenThePlayButtonAndTheTopBar(float width, float height)
        {
            var layout = WithTabs(width, height);
            var play = layout.PlayButton(PlaySize, PlayFaceLift);

            var focus = layout.PathFocusY(play.yMax, ScrollPadding);

            Assert.AreEqual(layout.TopBar.yMin - focus, focus - play.yMax - ScrollPadding, Tolerance, "in the middle of the band");
            Assert.GreaterOrEqual(focus - LargestFaceHeight / 2f, play.yMax + ScrollPadding, "clear of the button");
            Assert.LessOrEqual(focus + LargestFaceHeight / 2f, layout.TopBar.yMin, "under the top bar");
        }

        [Test]
        public void FocusBandHeight_ReferenceScreen_MatchesTheLayout()
        {
            var layout = WithTabs(1080f, 1920f);
            var play = layout.PlayButton(PlaySize, PlayFaceLift);

            var band = MenuLayout.FocusBandHeight(2f * Layout.ReferenceHalfHeight, TabBar, PlayFaceLift + PlaySize.y, ScrollPadding);

            Assert.AreEqual(layout.TopBar.yMin - play.yMax - ScrollPadding, band, Tolerance);
        }

        // Module 43: the toy strip at the bar's height, the solid filling any home bar below it.
        [Test]
        public void TabStripAndFill_SplitTheBand()
        {
            var layout = MenuLayout.From(ScreenLayout.Compute(new Vector2(1170f, 2532f), new Rect(0f, 141f, 1170f, 2532f - 141f)), TabBar);

            Assert.AreEqual(TabBar, layout.TabStrip.height, Tolerance);
            Assert.AreEqual(layout.TabBar.yMax, layout.TabStrip.yMax, Tolerance);
            Assert.AreEqual(layout.TabStrip.yMin, layout.TabFill.yMax, Tolerance);
            Assert.AreEqual(layout.Visible.yMin, layout.TabFill.yMin, Tolerance);
            Assert.Greater(layout.TabFill.height, 0f, "the home bar");
            Assert.AreEqual(layout.Visible.width, layout.TabStrip.width, Tolerance);
        }

        private static MenuLayout WithTabs(float width, float height) =>
            MenuLayout.From(ScreenLayout.Compute(new Vector2(width, height), new Rect(0f, 0f, width, height)), TabBar);

        [TestCase(1080f, 1920f)]
        [TestCase(1080f, 2520f)]
        [TestCase(1920f, 1080f)]
        public void TabBar_OnTheBottomSafeEdge_ViewportOnTop(float width, float height)
        {
            var layout = WithTabs(width, height);

            Assert.AreEqual(layout.Safe.yMin, layout.TabBar.yMin, Tolerance);
            Assert.AreEqual(TabBar, layout.TabBar.height, Tolerance);
            Assert.AreEqual(layout.Column.width, layout.TabBar.width, Tolerance);
            Assert.AreEqual(layout.TabBar.yMax, layout.Viewport.yMin, Tolerance);
        }

        [Test]
        public void Viewport_WithTabs_ShrinksByTheBarHeight()
        {
            var without = For(1080f, 1920f);
            var with = WithTabs(1080f, 1920f);

            Assert.AreEqual(without.Viewport.height - TabBar, with.Viewport.height, Tolerance);
        }

        [Test]
        public void Viewport_WithTabs_TallScreen_OnlyTheViewportGrows()
        {
            var reference = WithTabs(1080f, 1920f);
            var tall = WithTabs(1080f, 2520f);

            Assert.AreEqual(reference.TabBar.height, tall.TabBar.height, Tolerance);
            Assert.AreEqual(tall.Safe.height - UiLayout.TopBarHeight - TabBar,tall.Viewport.height, Tolerance);
        }

        [Test]
        public void PageArea_BetweenTheTabBarAndTheTopBar_HoldsTheShop()
        {
            var layout = WithTabs(1080f, 1920f);

            Assert.AreEqual(layout.TabBar.yMax, layout.PageArea.yMin, Tolerance);
            Assert.AreEqual(layout.TopBar.yMin, layout.PageArea.yMax, Tolerance);
            Assert.LessOrEqual(UiLayout.ShopSize.y, layout.PageArea.height, "the shop page fits between the bars at 9:16");
        }

        [Test]
        public void TabButtons_EvenlyAcrossTheColumn()
        {
            var layout = WithTabs(1080f, 1920f);

            var left = layout.TabButton(0, 3);
            var middle = layout.TabButton(1, 3);
            var right = layout.TabButton(2, 3);

            Assert.AreEqual(layout.Column.center.x, middle.x, Tolerance);
            Assert.AreEqual(middle.x - left.x, right.x - middle.x, Tolerance);
            Assert.AreEqual(layout.TabBar.center.y, left.y, Tolerance);
        }

        [Test]
        public void TabBand_CoversTheScreenBottom()
        {
            var layout = WithTabs(1080f, 2400f);

            Assert.AreEqual(layout.Visible.yMin, layout.TabBand.yMin, Tolerance);
            Assert.AreEqual(layout.TabBar.yMax, layout.TabBand.yMax, Tolerance);
            Assert.AreEqual(layout.Visible.width, layout.TabBand.width, Tolerance);
        }

        [Test]
        public void From_WithoutTabs_TabBarHasNoHeight()
        {
            var layout = For(1080f, 1920f);

            Assert.AreEqual(0f, layout.TabBar.height, Tolerance);
            Assert.AreEqual(layout.Safe.yMin, layout.Viewport.yMin, Tolerance);
        }
    }
}
