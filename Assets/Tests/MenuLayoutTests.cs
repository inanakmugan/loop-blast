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

        // UiConfig's side buttons (Module 40).
        private const float SideSize = 2.9f;
        private const float SideGap = 1.2f;

        // Module 36 (D61, D70): the tab bar on the bottom safe edge, the viewport shrinks by its height (Module 40: no Play band).
        private const float TabBar = 3.2f;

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
