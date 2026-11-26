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
            Assert.AreEqual(layout.Safe.yMin, layout.BottomBar.yMin, Tolerance, "Play's band on the bottom safe edge");
            Assert.AreEqual(UiLayout.TopBarHeight, layout.TopBar.height, Tolerance);
            Assert.AreEqual(UiLayout.BottomBarHeight, layout.BottomBar.height, Tolerance);
        }

        [Test]
        public void Viewport_TallScreen_OnlyTheViewportGrows()
        {
            var reference = For(1080f, 1920f);
            var tall = For(1080f, 2520f);

            Assert.Greater(tall.Viewport.height, reference.Viewport.height);
            Assert.AreEqual(tall.Safe.height - UiLayout.TopBarHeight - UiLayout.BottomBarHeight, tall.Viewport.height, Tolerance);
        }

        [Test]
        public void Viewport_ReferenceScreen_BetweenTheBars()
        {
            var layout = For(1080f, 1920f);

            Assert.AreEqual(layout.TopBar.yMin, layout.Viewport.yMax, Tolerance);
            Assert.AreEqual(layout.BottomBar.yMax, layout.Viewport.yMin, Tolerance);
            Assert.AreEqual(2f * Layout.ReferenceHalfHeight - UiLayout.TopBarHeight - UiLayout.BottomBarHeight, layout.Viewport.height, Tolerance);
        }

        [Test]
        public void SafeInset_NotchAndHomeBar_BarsMoveInside()
        {
            var full = For(1170f, 2532f);
            var inset = For(1170f, 2532f, new Rect(0f, 102f, 1170f, 2532f - 102f - 141f));

            Assert.Less(inset.TopBar.yMax, inset.Visible.yMax - Tolerance, "under the notch");
            Assert.Greater(inset.BottomBar.yMin, inset.Visible.yMin + Tolerance, "above the home bar");
            Assert.AreEqual(full.Visible.width, inset.Visible.width, 1f);
        }

        [Test]
        public void Bands_CoverTheScreenEdges()
        {
            var layout = For(1080f, 2400f);

            Assert.AreEqual(layout.Visible.yMax, layout.TopBand.yMax, Tolerance);
            Assert.AreEqual(layout.Visible.yMin, layout.BottomBand.yMin, Tolerance);
            Assert.AreEqual(layout.Visible.width, layout.TopBand.width, Tolerance);
        }

        [Test]
        public void Wide_ContentInTheReferenceColumnWithSideBands()
        {
            var layout = For(1920f, 1080f);

            Assert.AreEqual(2f * Layout.ReferenceHalfWidth, layout.Column.width, Tolerance);
            Assert.AreEqual(layout.Safe.center.x, layout.Column.center.x, Tolerance);
            Assert.Greater(layout.Visible.width, layout.Column.width, "side bands beside the column");
            Assert.That(layout.HeartsIcon.x, Is.GreaterThan(layout.Column.xMin));
            Assert.That(layout.CoinsIcon.x, Is.LessThan(layout.Column.xMax));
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

        [TestCase(1.2f)]
        [TestCase(2.6f)]
        [TestCase(4f)]
        public void HeartPlus_RightAfterTheDrawnText(float textWidth)
        {
            var layout = For(1080f, 1920f);
            var left = layout.HeartTextLeft;

            var center = MenuLayout.HeartPlusCenterX(left, textWidth);

            Assert.AreEqual(left + textWidth + UiLayout.PlusBadgeGap, center - UiLayout.PlusBadgeSize / 2f, Tolerance, "badge starts one gap after the text");
        }

        [Test]
        public void HeartPlus_WiderText_MovesRightByTheDifference()
        {
            var left = For(1080f, 1920f).HeartTextLeft;

            // "4" against "13:59": the badge follows the text, it is not parked at a fixed box width.
            Assert.AreEqual(1.5f, MenuLayout.HeartPlusCenterX(left, 2.5f) - MenuLayout.HeartPlusCenterX(left, 1f), Tolerance);
        }

        [Test]
        public void HeartPlus_LongestCountdown_StaysInTheHeartHalfOfTheBar()
        {
            var layout = For(1080f, 1920f);
            var right = MenuLayout.HeartPlusCenterX(layout.HeartTextLeft, UiLayout.TimerTextWidth) + UiLayout.PlusBadgeSize / 2f;

            Assert.Less(right, layout.CoinsIcon.x - UiLayout.TopBarIconSize / 2f, "clear of the coin group");
        }

        [Test]
        public void HeartTextLeft_JustRightOfTheHeartIcon()
        {
            var layout = For(1080f, 1920f);

            Assert.AreEqual(layout.HeartsIcon.x + UiLayout.TopBarIconSize / 2f + UiLayout.TopBarTextGap, layout.HeartTextLeft, Tolerance);
        }

        // Module 37: the Dev button moved to the right, under the daily rewards button, so the medallions own the left.
        [Test]
        public void DevButton_UnderTheDailyButtonOnTheRight()
        {
            var layout = WithTabs(1080f, 1920f);
            const float daily = 2f;
            var dev = new Rect(layout.DevButton(daily) - UiLayout.DevButtonSize / 2f, UiLayout.DevButtonSize);
            var dailyCenter = layout.DailyButton(daily);

            Assert.LessOrEqual(dev.yMax, dailyCenter.y - daily / 2f, "under the daily button");
            Assert.LessOrEqual(dev.xMax, layout.Column.xMax);
            Assert.Greater(dev.xMin, layout.Column.center.x, "on the right half");
            Assert.GreaterOrEqual(dev.yMin, layout.Viewport.yMin);
        }

        // Module 37: the medallion column under the top bar on the left, one slot under the other, clear of the Dev button.
        [Test]
        public void Medallion_ColumnUnderTheTopBarOnTheLeft()
        {
            var layout = WithTabs(1080f, 1920f);
            const float size = 2f;
            const float gap = 0.5f;

            var first = layout.Medallion(0, size, gap);
            var second = layout.Medallion(1, size, gap);
            var dev = layout.DevButton(size);

            Assert.LessOrEqual(first.y + size / 2f, layout.TopBar.yMin, "under the top bar");
            Assert.GreaterOrEqual(first.x - size / 2f, layout.Column.xMin, "inside the column");
            Assert.Less(first.x, layout.Column.center.x, "on the left half");
            Assert.AreEqual(first.x, second.x, Tolerance);
            Assert.AreEqual(size + gap, first.y - second.y, Tolerance);
            Assert.Less(first.x + size / 2f, dev.x - UiLayout.DevButtonSize.x / 2f, "clear of the Dev button");
        }

        // Module 32 (D66): the gear right of the coins, inside the column, on the bar's line.
        [TestCase(1080f, 1920f)]
        [TestCase(1080f, 2400f)]
        [TestCase(1920f, 1080f)]
        public void SettingsButton_RightOfTheCoinsInsideTheColumn(float width, float height)
        {
            var layout = For(width, height);
            var gear = layout.SettingsButton;

            Assert.Greater(gear.x - UiLayout.PlusButtonSize / 2f, layout.CoinsIcon.x + UiLayout.TopBarIconSize / 2f);
            Assert.LessOrEqual(gear.x + UiLayout.PlusButtonSize / 2f, layout.Column.xMax + Tolerance);
            Assert.AreEqual(layout.TopBar.center.y, gear.y, Tolerance);
        }

        // Module 36 (D61, D70): the tab bar on the bottom safe edge, Play's band on it, the viewport shrinks by its height.
        private const float TabBar = 3.2f;

        private static MenuLayout WithTabs(float width, float height) =>
            MenuLayout.From(ScreenLayout.Compute(new Vector2(width, height), new Rect(0f, 0f, width, height)), TabBar);

        [TestCase(1080f, 1920f)]
        [TestCase(1080f, 2520f)]
        [TestCase(1920f, 1080f)]
        public void TabBar_OnTheBottomSafeEdge_PlayBandOnTop(float width, float height)
        {
            var layout = WithTabs(width, height);

            Assert.AreEqual(layout.Safe.yMin, layout.TabBar.yMin, Tolerance);
            Assert.AreEqual(TabBar, layout.TabBar.height, Tolerance);
            Assert.AreEqual(layout.Column.width, layout.TabBar.width, Tolerance);
            Assert.AreEqual(layout.TabBar.yMax, layout.BottomBar.yMin, Tolerance);
            Assert.AreEqual(layout.BottomBar.yMax, layout.Viewport.yMin, Tolerance);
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
            Assert.AreEqual(tall.Safe.height - UiLayout.TopBarHeight - UiLayout.BottomBarHeight - TabBar, tall.Viewport.height, Tolerance);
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
        public void DailyButton_UnderTheTopBarOnTheRight()
        {
            var layout = WithTabs(1080f, 1920f);
            const float size = 2f;

            var center = layout.DailyButton(size);

            Assert.LessOrEqual(center.y + size / 2f, layout.TopBar.yMin);
            Assert.LessOrEqual(center.x + size / 2f, layout.Column.xMax);
            Assert.Greater(center.x, layout.Column.center.x);
        }

        [Test]
        public void From_WithoutTabs_TabBarHasNoHeight()
        {
            var layout = For(1080f, 1920f);

            Assert.AreEqual(0f, layout.TabBar.height, Tolerance);
            Assert.AreEqual(layout.Safe.yMin, layout.BottomBar.yMin, Tolerance);
        }

        [Test]
        public void CoinTextLeft_JustRightOfTheCoinIcon()
        {
            var layout = For(1080f, 1920f);

            Assert.AreEqual(layout.CoinsIcon.x + UiLayout.TopBarIconSize / 2f + UiLayout.TopBarTextGap, layout.CoinTextLeft, Tolerance);
        }
    }
}
