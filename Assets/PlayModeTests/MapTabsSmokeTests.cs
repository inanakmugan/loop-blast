using System.Collections;
using System.Collections.Generic;
using LoopBlast.Meta;
using LoopBlast.Runtime;
using LoopBlast.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LoopBlast.PlayModeTests
{
    /// <summary>
    /// The Module 36 smoke test: from a fresh save, Dev Set current level 4 opens the Daily rewards card on the map
    /// and then the calendar; claiming pays day 1; the three tabs switch (Shop, Leaderboard with the player's row in
    /// view, the coin "+" to Shop, back to Map); a second map open the same day opens nothing. The saved data keys
    /// are set aside and put back as in MenuSmokeTests. Unity only; not in the CI list.
    /// </summary>
    public sealed class MapTabsSmokeTests
    {
        private const string MenuSceneName = "Menu";
        private const string EmptySceneName = "LoopBlastMapTabsSmokeTestEmpty";
        private const int MaxFrames = 600;
        private const int DailyLevel = 4;
        private const int Day1Coins = 100;

        private readonly PlayerPrefsTextStorage storage = new PlayerPrefsTextStorage();
        private Dictionary<string, string> savedKeys;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SetSaveAside();
            var load = SceneManager.LoadSceneAsync(MenuSceneName, LoadSceneMode.Single);
            Assert.IsNotNull(load, "the Menu scene is in the build list (Loop Blast > Setup Menu Scene)");
            while (!load.isDone)
            {
                yield return null;
            }

            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            var empty = SceneManager.CreateScene(EmptySceneName);
            SceneManager.SetActiveScene(empty);
            var scene = SceneManager.GetSceneByName(MenuSceneName);
            if (scene.IsValid() && scene.isLoaded)
            {
                var unload = SceneManager.UnloadSceneAsync(scene);
                while (unload != null && !unload.isDone)
                {
                    yield return null;
                }
            }

            RestoreSaved();
        }

        [OneTimeTearDown]
        public void OneTimeTearDown() => RestoreSaved();

        [UnityTest]
        public IEnumerator Map_Level4CardCalendarClaim_TabsSwitch_NoSecondCalendar()
        {
            var appRoot = Object.FindAnyObjectByType<AppRoot>();
            Assert.IsNotNull(appRoot, "the Menu scene has its AppRoot");
            Assert.AreEqual(MapTab.Map, appRoot.CurrentTab, "the map opens on the Map tab");
            yield return null;
            Assert.AreEqual(ScreenId.Map, appRoot.TopScreen, "level 1 opens nothing by itself");

            // Exit check 3: the Daily rewards card, then the calendar.
            appRoot.DevSetCurrentLevel(DailyLevel);
            yield return WaitFor(() => appRoot.TopScreen == ScreenId.MapCard);
            Assert.AreEqual(ScreenId.MapCard, appRoot.TopScreen);
            Assert.AreEqual(Feature.DailyRewards, appRoot.ShownMapCard.Feature.Features[0]);
            Assert.AreEqual(IntroCard.NowUnlockedText, appRoot.ShownMapCard.Heading);
            appRoot.CloseMapCardTap();
            yield return WaitFor(() => appRoot.TopScreen == ScreenId.DailyRewards);
            Assert.AreEqual(ScreenId.DailyRewards, appRoot.TopScreen, "the calendar opens by itself after the card");

            // Module 46 (D81): today's day is the yellow toy card, the days ahead the cream one.
            var kit = appRoot.Kit;
            Assert.AreSame(kit.ToyCardOf(ToyCardImage.Yellow).Sprite, appRoot.DailyView.CardSpriteOf(0), "today's day on the yellow card");
            Assert.AreSame(kit.ToyCardOf(ToyCardImage.Cream).Sprite, appRoot.DailyView.CardSpriteOf(1), "a day ahead on the cream card");

            var coins = appRoot.Session.State.Wallet.Coins;
            appRoot.PressDailyClaim();
            Assert.AreEqual(coins + Day1Coins, appRoot.Session.State.Wallet.Coins, "today's reward is credited");
            Assert.IsTrue(appRoot.Session.IsDailyClaimedToday);
            appRoot.PressDailyClose();
            yield return WaitFor(() => appRoot.TopScreen == ScreenId.Map);
            Assert.AreEqual(ScreenId.Map, appRoot.TopScreen);

            // Exit check 2: the three tabs, and the coin "+" to the Shop tab.
            appRoot.PressTab(MapTab.Shop);
            Assert.AreEqual(ScreenId.Shop, appRoot.TopScreen);
            yield return WaitFor(() => !appRoot.IsTabSliding);
            appRoot.PressTab(MapTab.Leaderboard);
            Assert.AreEqual(ScreenId.Leaderboard, appRoot.TopScreen);
            yield return WaitFor(() => !appRoot.IsTabSliding);
            var board = appRoot.Leaderboard;
            Assert.IsTrue(board.IsShown);
            Assert.GreaterOrEqual(board.ShownPlayerRow, 0, "the player's row is on the board");
            Assert.IsTrue(board.IsRowInView(board.ShownPlayerRow), "exit check 4: the player's row is in view");

            // Module 46 (D81): the player's row is yellow, the others cream; every row has the avatar disc.
            Assert.AreSame(kit.ToyCardOf(ToyCardImage.Yellow).Sprite, board.CardSpriteOfRow(board.ShownPlayerRow), "the player's row is yellow");
            var other = board.ShownPlayerRow == 0 ? 1 : 0;
            Assert.AreSame(kit.ToyCardOf(ToyCardImage.Cream).Sprite, board.CardSpriteOfRow(other), "another row is cream");
            Assert.AreSame(kit.ToyAvatarDisc.Sprite, board.AvatarSpriteOfRow(other), "the avatar slot");
            Assert.IsNotEmpty(board.InitialOfRow(other), "the name's initial on the disc");
            appRoot.PressCoinPlus();
            Assert.AreEqual(MapTab.Shop, appRoot.CurrentTab, "the coin + goes to the Shop tab");
            yield return WaitFor(() => !appRoot.IsTabSliding);
            Assert.IsFalse(board.IsShown, "the old page is hidden after the slide");
            appRoot.PressTab(MapTab.Map);
            yield return WaitFor(() => !appRoot.IsTabSliding);
            Assert.AreEqual(ScreenId.Map, appRoot.TopScreen);

            // Reopen the map the same day: no card, no calendar.
            appRoot.DevSetCurrentLevel(DailyLevel);
            for (var i = 0; i < 10; i++)
            {
                yield return null;
            }

            Assert.AreEqual(ScreenId.Map, appRoot.TopScreen, "nothing opens by itself the second time today");
        }

        private static IEnumerator WaitFor(System.Func<bool> condition)
        {
            var frames = 0;
            while (!condition() && frames < MaxFrames)
            {
                frames++;
                yield return null;
            }
        }

        private void SetSaveAside()
        {
            if (savedKeys != null)
            {
                return;
            }

            savedKeys = new Dictionary<string, string>();
            foreach (var key in SaveKeys.All())
            {
                savedKeys[key] = storage.HasKey(key) ? storage.GetString(key) : null;
                storage.DeleteKey(key);
            }

            storage.Flush();
        }

        private void RestoreSaved()
        {
            if (savedKeys == null)
            {
                return;
            }

            foreach (var pair in savedKeys)
            {
                if (pair.Value == null)
                {
                    storage.DeleteKey(pair.Key);
                }
                else
                {
                    storage.SetString(pair.Key, pair.Value);
                }
            }

            storage.Flush();
            savedKeys = null;
        }
    }
}
