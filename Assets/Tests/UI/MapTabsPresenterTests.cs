using System;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>Module 36 (D70): the map's bottom tabs, their slide direction and the coin "+".</summary>
    public sealed class MapTabsPresenterTests
    {
        [Test]
        public void New_StartsOnMap()
        {
            Assert.AreEqual(MapTab.Map, new MapTabsPresenter().Current);
        }

        [Test]
        public void Select_Shop_LeftOfMap_DirectionMinusOne()
        {
            var tabs = new MapTabsPresenter();

            Assert.IsTrue(tabs.Select(MapTab.Shop, out var direction));
            Assert.AreEqual(-1, direction);
            Assert.AreEqual(MapTab.Shop, tabs.Current);
        }

        [Test]
        public void Select_Leaderboard_RightOfMap_DirectionPlusOne()
        {
            var tabs = new MapTabsPresenter();

            Assert.IsTrue(tabs.Select(MapTab.Leaderboard, out var direction));
            Assert.AreEqual(1, direction);
        }

        [Test]
        public void Select_ShopToLeaderboard_DirectionPlusOne()
        {
            var tabs = new MapTabsPresenter();
            tabs.Select(MapTab.Shop, out _);

            Assert.IsTrue(tabs.Select(MapTab.Leaderboard, out var direction));
            Assert.AreEqual(1, direction);
        }

        [Test]
        public void Select_SameTab_NoChange()
        {
            var tabs = new MapTabsPresenter();

            Assert.IsFalse(tabs.Select(MapTab.Map, out var direction));
            Assert.AreEqual(0, direction);
        }

        [Test]
        public void Select_NotATab_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new MapTabsPresenter().Select((MapTab)7, out _));
        }

        // Plan review answer 1: the coin "+" switches to the Shop tab; one shop.
        [Test]
        public void CoinPlus_FromLeaderboard_GoesToShop()
        {
            var tabs = new MapTabsPresenter();
            tabs.Select(MapTab.Leaderboard, out _);

            Assert.IsTrue(tabs.SelectShopFromCoinPlus(out var direction));
            Assert.AreEqual(MapTab.Shop, tabs.Current);
            Assert.AreEqual(-1, direction);
        }

        [Test]
        public void CoinPlus_OnShop_NoChange()
        {
            var tabs = new MapTabsPresenter();
            tabs.Select(MapTab.Shop, out _);

            Assert.IsFalse(tabs.SelectShopFromCoinPlus(out _));
        }

        [Test]
        public void Back_FromShop_ToMap()
        {
            var tabs = new MapTabsPresenter();
            tabs.Select(MapTab.Shop, out _);

            Assert.IsTrue(tabs.Back(out var direction));
            Assert.AreEqual(MapTab.Map, tabs.Current);
            Assert.AreEqual(1, direction);
            Assert.IsFalse(tabs.Back(out _), "Back on the Map tab does nothing");
        }

        [Test]
        public void Reset_FromLeaderboard_MapAtOnce()
        {
            var tabs = new MapTabsPresenter();
            tabs.Select(MapTab.Leaderboard, out _);

            Assert.IsTrue(tabs.Reset());
            Assert.AreEqual(MapTab.Map, tabs.Current);
            Assert.IsFalse(tabs.Reset());
        }

        [Test]
        public void ScreenOf_EachTab_ItsFullScreen()
        {
            Assert.AreEqual(ScreenId.Shop, MapTabsPresenter.ScreenOf(MapTab.Shop));
            Assert.AreEqual(ScreenId.Map, MapTabsPresenter.ScreenOf(MapTab.Map));
            Assert.AreEqual(ScreenId.Leaderboard, MapTabsPresenter.ScreenOf(MapTab.Leaderboard));
        }

        [Test]
        public void LabelOf_EachTab()
        {
            Assert.AreEqual("Shop", MapTabsPresenter.LabelOf(MapTab.Shop));
            Assert.AreEqual("Map", MapTabsPresenter.LabelOf(MapTab.Map));
            Assert.AreEqual("Leaderboard", MapTabsPresenter.LabelOf(MapTab.Leaderboard));
        }

        [Test]
        public void ScreenStack_TabsAsFullScreens_DialogsCloseOnSwitch()
        {
            var stack = new ScreenStack();
            stack.ShowFull(ScreenId.Map);
            stack.Push(ScreenId.DailyRewards);

            stack.ShowFull(MapTabsPresenter.ScreenOf(MapTab.Shop));

            Assert.AreEqual(ScreenId.Shop, stack.Top);
            Assert.IsFalse(stack.IsDialogOpen);
            Assert.IsTrue(stack.Push(ScreenId.Settings), "settings open over the Shop tab");
        }
    }
}
