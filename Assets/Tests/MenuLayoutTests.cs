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

        // UiConfig's side buttons (Module 48: the 200 px disc).
        private const float SideSize = 3.33f;
        private const float SideGap = 1.37f;

        // Module 36 (D61, D70): the tab bar on the bottom safe edge, the viewport shrinks by its height (Module 48: 230 px,
        // the toy strip at its drawn 126 px at the top).
        private const float TabBar = 3.83f;
        private const float Strip = 2.1f;

        // Module 43: the Play button, the raised tab and the current node at its largest (Module 48 follow-up sizes), and the
        // gap the current node rests above the Play button.
        private static readonly Vector2 PlaySize = new Vector2(8f, 2.77f);
        private const float RestGap = 0.6f;
        private const float TabRaise = 0.67f;
        private const float LargestFaceHeight = 2.82f * 1.1f * 1.05f;

        // Module 43 follow-up: the selected tab's icon (UiConfig defaults), the clearance above it and the Play button's lip.
        private const float TabIconSize = 2.55f;
        private const float TabCurrentIconScale = 1.17f;
        private const float TabIconLift = 2.25f;
        private const float PlayIconClearance = 0.33f;
        private const float PlayLip = 0.3f;

        // Module 48: the Shop and Leaderboard panel and how far its title plate reaches above it.
        private const float TitleReach = 1.467f / 2f;

        private static float SelectedIconTop => TabBarLayout.SelectedIconTop(TabBar, TabIconLift, TabIconSize, TabCurrentIconScale);

        private static MenuLayout Tabs(float width, float height, Rect safe) =>
            MenuLayout.From(ScreenLayout.Compute(new Vector2(width, height), safe), TabBar, Strip, SelectedIconTop);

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
            var layout = Tabs(width, height, new Rect(0f, homeBar, width, height - notch - homeBar));
            var tab = layout.TabButton(1, 3);
            var icon = tab + TabBarLayout.IconCenter(TabIconLift, true);
            var iconTop = icon.y + TabBarLayout.IconSide(TabIconSize, TabCurrentIconScale, true) / 2f;

            var play = layout.PlayButton(PlaySize, PlayFaceLift);

            Assert.AreEqual(layout.TabBar.yMax + SelectedIconTop, iconTop, Tolerance, "the helper measures the drawn icon");
            Assert.GreaterOrEqual(play.yMin - PlayLip, iconTop + PlayIconClearance - Tolerance, "the lip's bottom clears the icon");
            Assert.Greater(play.yMin - PlayLip, iconTop, "no overlap");
            Assert.IsTrue(MenuLayout.PlayClearsSelectedIcon(PlayFaceLift, PlayLip, SelectedIconTop, PlayIconClearance));
        }

        // Module 43 second follow-up: UiConfig's edge fade heights (Module 48: the bottom one up behind the taller Play button).
        private const float TopFadeHeight = 1.6f;
        private const float BottomFadeHeight = 5.8f;

        // The pick band runs from the Play button's top to the top fade's lower edge, across the column, on every aspect.
        [TestCase(1080f, 1920f, 0f, 0f)]
        [TestCase(1080f, 2400f, 0f, 0f)]
        [TestCase(1080f, 2520f, 0f, 0f)]
        [TestCase(1170f, 2532f, 102f, 141f)]
        public void PickBand_Defaults_FromThePlayButtonToTheTopFade(float width, float height, float notch, float homeBar)
        {
            var layout = Tabs(width, height, new Rect(0f, homeBar, width, height - notch - homeBar));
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

        // Module 48 follow-up: the current node rests low, its face's lower edge at its largest pulse one rest gap above the
        // Play button's top, on every aspect; the same height above the tab bar everywhere.
        [TestCase(1080f, 1920f)]
        [TestCase(1080f, 2520f)]
        [TestCase(1920f, 1080f)]
        public void RestFocus_OneGapAboveThePlayButton(float width, float height)
        {
            var layout = WithTabs(width, height);
            var play = layout.PlayButton(PlaySize, PlayFaceLift);

            var focus = MenuLayout.RestFocusY(play.yMax, RestGap, LargestFaceHeight / 2f);

            Assert.AreEqual(play.yMax + RestGap, focus - LargestFaceHeight / 2f, Tolerance, "one gap above the button");
            Assert.LessOrEqual(focus + LargestFaceHeight / 2f, layout.TopBar.yMin, "under the top bar");
            Assert.AreEqual(PlayFaceLift + PlaySize.y + RestGap + LargestFaceHeight / 2f, focus - layout.TabBar.yMax, Tolerance);
        }

        [Test]
        public void BandAbovePlay_ReferenceScreen_MatchesTheLayout()
        {
            var layout = WithTabs(1080f, 1920f);
            var play = layout.PlayButton(PlaySize, PlayFaceLift);

            var band = MenuLayout.BandAbovePlay(2f * Layout.ReferenceHalfHeight, TabBar, PlayFaceLift + PlaySize.y);

            Assert.AreEqual(layout.TopBar.yMin - play.yMax, band, Tolerance);
        }

        // Module 43: the toy strip at the bar's top, the solid below it; Module 48: the strip at its drawn height, the solid
        // filling the rest of the taller bar and any home bar.
        [TestCase(0f)]
        [TestCase(141f)]
        public void TabStripAndFill_SplitTheBand(float homeBar)
        {
            var layout = Tabs(1170f, 2532f, new Rect(0f, homeBar, 1170f, 2532f - homeBar));

            Assert.AreEqual(Strip, layout.TabStrip.height, Tolerance, "the strip's drawn height");
            Assert.AreEqual(layout.TabBar.yMax, layout.TabStrip.yMax, Tolerance);
            Assert.AreEqual(layout.TabStrip.yMin, layout.TabFill.yMax, Tolerance);
            Assert.AreEqual(layout.Visible.yMin, layout.TabFill.yMin, Tolerance);
            Assert.AreEqual(TabBar - Strip + (layout.Safe.yMin - layout.Visible.yMin), layout.TabFill.height, Tolerance, "the rest of the bar and the home bar");
            Assert.AreEqual(layout.Visible.width, layout.TabStrip.width, Tolerance);
        }

        // A strip taller than the bar is drawn at the bar's height.
        [Test]
        public void TabStrip_TallerThanTheBar_Clamped()
        {
            var layout = MenuLayout.From(ScreenLayout.Compute(new Vector2(1080f, 1920f), new Rect(0f, 0f, 1080f, 1920f)), 1f, 2f, 0f);

            Assert.AreEqual(1f, layout.TabStrip.height, Tolerance);
            Assert.AreEqual(0f, layout.TabFill.height, Tolerance);
        }

        private static MenuLayout WithTabs(float width, float height) => Tabs(width, height, new Rect(0f, 0f, width, height));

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

        // Module 48: the page area starts above the selected tab's icon, so the Shop and Leaderboard panel never covers it,
        // and still holds the panel with its title plate at 9:16, the shortest aspect.
        [Test]
        public void PageArea_AboveTheSelectedTab_HoldsTheShop()
        {
            var layout = WithTabs(1080f, 1920f);

            Assert.AreEqual(layout.TabBar.yMax + SelectedIconTop, layout.PageArea.yMin, Tolerance);
            Assert.AreEqual(layout.TopBar.yMin, layout.PageArea.yMax, Tolerance);
            Assert.LessOrEqual(UiLayout.ShopSize.y + 2f * TitleReach, layout.PageArea.height + Tolerance, "the shop page fits between the bars at 9:16");
            Assert.Greater(UiLayout.ShopSize.y + 2f * TitleReach + 0.05f, layout.PageArea.height, "the tallest that fits");
        }

        // A lift past the top bar leaves an empty page area, never an inverted one.
        [Test]
        public void PageArea_LiftPastTheTopBar_Empty()
        {
            var layout = MenuLayout.From(ScreenLayout.Compute(new Vector2(1080f, 1920f), new Rect(0f, 0f, 1080f, 1920f)), TabBar, Strip, 40f);

            Assert.AreEqual(0f, layout.PageArea.height, Tolerance);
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
