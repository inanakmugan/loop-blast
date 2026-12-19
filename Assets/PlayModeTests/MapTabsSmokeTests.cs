using System.Collections;
using System.Collections.Generic;
using LoopBlast.Meta;
using LoopBlast.Runtime;
using LoopBlast.TestSupport;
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
            SpriteAssert.SameAsset(kit.ToyCardOf(ToyCardImage.Yellow).Sprite, appRoot.DailyView.CardSpriteOf(0), "today's day on the yellow card");
            SpriteAssert.SameAsset(kit.ToyCardOf(ToyCardImage.Cream).Sprite, appRoot.DailyView.CardSpriteOf(1), "a day ahead on the cream card");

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
            SpriteAssert.SameAsset(kit.ToyCardOf(ToyCardImage.Yellow).Sprite, board.CardSpriteOfRow(board.ShownPlayerRow), "the player's row is yellow");
            var other = board.ShownPlayerRow == 0 ? 1 : 0;
            SpriteAssert.SameAsset(kit.ToyCardOf(ToyCardImage.Cream).Sprite, board.CardSpriteOfRow(other), "another row is cream");
            // Module 47 (D82): every row's slot shows a kit avatar: the name's on the others, the player's on the player's row.
            SpriteAssert.SameAsset(kit.AvatarOf(board.AvatarIndexOfRow(other)), board.AvatarSpriteOfRow(other), "an avatar in the slot");
            Assert.AreEqual(AvatarBadge.AvatarIndex(LeaderboardRowName(appRoot, other), UiKitSet.AvatarCount), board.AvatarIndexOfRow(other),
                "the name's avatar");
            SpriteAssert.SameAsset(kit.AvatarOf(appRoot.PlayerAvatarIndex), board.AvatarSpriteOfRow(board.ShownPlayerRow), "the player's avatar");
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

        // Module 47 (D82): the top bar's avatar opens the profile; a picked avatar shows on the top bar while the dialog is
        // still open and is saved; the Leaderboard's player row shows it, and a tap on that row opens the profile again.
        [UnityTest]
        public IEnumerator Profile_FromTopBar_PickShowsOnTopBarAndLeaderboard()
        {
            var appRoot = Object.FindAnyObjectByType<AppRoot>();
            Assert.IsNotNull(appRoot, "the Menu scene has its AppRoot");
            yield return null;
            appRoot.DismissMapArrivals();
            Assert.AreEqual(ScreenId.Map, appRoot.TopScreen);
            var kit = appRoot.Kit;
            var topBarAvatar = appRoot.Map.TopBar.Avatar;
            SpriteAssert.SameAsset(kit.AvatarOf(appRoot.PlayerAvatarIndex), topBarAvatar.PictureSprite, "a new player shows the name's avatar");

            appRoot.PressTopBarAvatar();
            Assert.AreEqual(ScreenId.Profile, appRoot.TopScreen, "the avatar opens the profile");
            var profile = appRoot.ProfileView;
            yield return WaitFor(() => !profile.IsBusy);
            Assert.AreEqual("Player", profile.ShownName);
            Assert.AreEqual(appRoot.PlayerAvatarIndex, profile.MarkedIndex, "the current avatar is marked");

            var picked = (appRoot.PlayerAvatarIndex + 1) % UiKitSet.AvatarCount;
            appRoot.TapProfileAvatar(picked);
            Assert.AreEqual(picked, appRoot.Session.Profile.AvatarChoice, "the pick is saved");
            Assert.AreEqual(ScreenId.Profile, appRoot.TopScreen, "the dialog stays open");
            SpriteAssert.SameAsset(kit.AvatarOf(picked), topBarAvatar.PictureSprite, "the top bar shows the pick at once");
            SpriteAssert.SameAsset(kit.AvatarOf(picked), profile.ShownAvatarSprite, "the large avatar too");
            Assert.AreEqual(picked, profile.MarkedIndex, "the mark moves");

            appRoot.PressBack();
            yield return WaitFor(() => appRoot.TopScreen == ScreenId.Map && !profile.IsShown);
            appRoot.PressTab(MapTab.Leaderboard);
            yield return WaitFor(() => !appRoot.IsTabSliding);
            var board = appRoot.Leaderboard;
            SpriteAssert.SameAsset(kit.AvatarOf(picked), board.AvatarSpriteOfRow(board.ShownPlayerRow), "the player's row shows the pick");
            Assert.AreEqual("Player", LeaderboardRowName(appRoot, board.ShownPlayerRow), "the profile name in place of \"You\"");

            Assert.IsTrue(appRoot.TapLeaderboardPlayerRow(), "the player's row is drawn");
            Assert.AreEqual(ScreenId.Profile, appRoot.TopScreen, "a tap on the player's row opens the profile");
            appRoot.PressBack();
            yield return WaitFor(() => appRoot.TopScreen == ScreenId.Leaderboard && !profile.IsShown);
        }

        // Module 47 third follow-up: Edit on the profile opens the "Your name" dialog over it (the profile hidden); typing
        // follows the name rules (a symbol refused, Backspace), Save stores the name, and the profile and the Leaderboard
        // show it. Cancel keeps the name.
        [UnityTest]
        public IEnumerator Profile_EditTypeSave_NewNameOnProfileAndLeaderboard()
        {
            var appRoot = Object.FindAnyObjectByType<AppRoot>();
            Assert.IsNotNull(appRoot, "the Menu scene has its AppRoot");
            yield return null;
            appRoot.DismissMapArrivals();
            appRoot.PressTopBarAvatar();
            var profile = appRoot.ProfileView;
            yield return WaitFor(() => !profile.IsBusy);

            appRoot.TapProfileEdit();
            Assert.AreEqual(ScreenId.NameEdit, appRoot.TopScreen, "Edit opens the name dialog");
            var nameView = appRoot.NameView;
            yield return WaitFor(() => !nameView.IsBusy);
            Assert.IsTrue(profile.IsCovered, "the profile is hidden under it");
            Assert.AreEqual("Player", nameView.ShownText, "the field starts with the current name");

            // Cancel keeps the name.
            appRoot.TypeName("X");
            appRoot.TapNameCancel();
            yield return WaitFor(() => appRoot.TopScreen == ScreenId.Profile && !nameView.IsShown);
            Assert.AreEqual("Player", appRoot.Session.Profile.Name, "Cancel saves nothing");

            yield return WaitFor(() => !profile.IsBusy);
            appRoot.TapProfileEdit();
            yield return WaitFor(() => !nameView.IsBusy);
            for (var i = 0; i < "Player".Length; i++)
            {
                appRoot.PressNameBackspace();
            }

            appRoot.TypeName("Ada!  Ş");
            yield return null;
            Assert.AreEqual("Ada Ş", nameView.ShownText, "the symbol and the double space are refused");
            appRoot.TapNameSave();
            yield return WaitFor(() => appRoot.TopScreen == ScreenId.Profile && !nameView.IsShown);
            Assert.AreEqual("Ada Ş", appRoot.Session.Profile.Name, "saved");
            yield return WaitFor(() => !profile.IsBusy);
            Assert.AreEqual("Ada Ş", profile.ShownName, "the profile shows the new name");

            appRoot.PressBack();
            yield return WaitFor(() => appRoot.TopScreen == ScreenId.Map && !profile.IsShown);
            appRoot.PressTab(MapTab.Leaderboard);
            yield return WaitFor(() => !appRoot.IsTabSliding);
            Assert.AreEqual("Ada Ş", LeaderboardRowName(appRoot, appRoot.Leaderboard.ShownPlayerRow), "the Leaderboard row shows it");
        }

        // The name the Leaderboard presenter gives row <paramref name="index"/> (the view draws exactly these rows).
        private static string LeaderboardRowName(AppRoot appRoot, int index) => appRoot.LeaderboardRows()[index].Entry.Name;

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
