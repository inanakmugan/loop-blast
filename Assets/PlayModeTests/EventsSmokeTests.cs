using System.Collections;
using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Meta;
using LoopBlast.Runtime;
using LoopBlast.Simulation;
using LoopBlast.TestSupport;
using LoopBlast.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LoopBlast.PlayModeTests
{
    /// <summary>
    /// The Module 37 smoke tests: from a fresh save, Dev Set current level 15 shows both event medallions on the Map
    /// tab; each opens its screen and Back returns to the map; two Dev stars reach the first Pixel Pass tier and the
    /// Demo unlock pays its paid rewards in the "Pass unlocked" dialog; then a replay of level_001 (recorded inputs,
    /// as in MenuSmokeTests), a level below both unlock levels (D71: unlocks follow the highest level reached), shows
    /// the coin card, then the Win Streak and Pixel Pass cards together, "+1 star", on a screen as tall as its rows.
    /// A second test replays level_001 with only the Win Streak unlocked: one card, and a shorter screen. The saved
    /// data keys are set aside and put back as in MenuSmokeTests. Unity only; not in the CI list.
    /// </summary>
    public sealed class EventsSmokeTests
    {
        private const string MenuSceneName = "Menu";
        private const string EmptySceneName = "LoopBlastEventsSmokeTestEmpty";
        private const int MaxFrames = 3000;
        private const int RecordSeconds = 600;
        private const int PassLevel = 15;
        private const int StreakLevel = 9;
        private const int ReplayLevel = 1;
        private const int HardReplayLevel = 14;
        private const float HeightTolerance = 1e-3f;

        private readonly PlayerPrefsTextStorage storage = new PlayerPrefsTextStorage();
        private Dictionary<string, string> savedKeys;
        private float savedCaptureDeltaTime;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            savedCaptureDeltaTime = Time.captureDeltaTime;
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
            Time.captureDeltaTime = savedCaptureDeltaTime;
            var empty = SceneManager.CreateScene(EmptySceneName);
            SceneManager.SetActiveScene(empty);
            foreach (var name in new[] { AppRoot.GameSceneName, MenuSceneName })
            {
                var scene = SceneManager.GetSceneByName(name);
                if (scene.IsValid() && scene.isLoaded)
                {
                    var unload = SceneManager.UnloadSceneAsync(scene);
                    while (unload != null && !unload.isDone)
                    {
                        yield return null;
                    }
                }
            }

            RestoreSaved();
        }

        [OneTimeTearDown]
        public void OneTimeTearDown() => RestoreSaved();

        [UnityTest]
        public IEnumerator Level15_MedallionsScreensUnlock_ThenAWinShowsBothEventCards()
        {
            var appRoot = Object.FindAnyObjectByType<AppRoot>();
            Assert.IsNotNull(appRoot, "the Menu scene has its AppRoot");
            appRoot.DevSetCurrentLevel(PassLevel);
            appRoot.DismissMapArrivals();
            yield return null;
            yield return null;
            Assert.AreEqual(ScreenId.Map, appRoot.TopScreen);

            // Exit check 2: both medallions on the Map tab; each opens its screen.
            Assert.IsTrue(appRoot.Map.Medallions.Streak.IsVisible, "the Win Streak medallion from level 9");
            Assert.IsTrue(appRoot.Map.Medallions.Pass.IsVisible, "the Pixel Pass medallion from level 15");
            Assert.IsFalse(string.IsNullOrEmpty(appRoot.Map.Medallions.TimeLeftShown), "the time left shows");
            var medallions = appRoot.Map.Medallions;
            Assert.AreEqual(medallions.TimeLeftFontSize, medallions.StreakFontSize, "Module 39 follow-up: both labels the same size");
            Assert.AreEqual(medallions.TimeLeftScale, medallions.StreakScale, 1e-4f, "and drawn at the same scale");
            Assert.AreEqual(SideButtonLayout.NumberPill(appRoot.UiConfig.MedallionSize, appRoot.UiConfig.SidePillDrop), medallions.TimeLeftCenter,
                "Module 48: the Pixel Pass's one label on the disc's lower edge");

            appRoot.PressWinStreakMedallion();
            Assert.AreEqual(ScreenId.WinStreak, appRoot.TopScreen);
            Assert.AreEqual(3, appRoot.WinStreakView.ChestsShown, "checkpoints 3, 6 and 10");
            Assert.AreEqual("Streak 0", appRoot.WinStreakView.StreakShown);
            SpriteAssert.SameAsset(appRoot.Kit.ToyPanelOf(DifficultyTier.Normal).Sprite, appRoot.WinStreakView.FrameSprite, "Module 45: the blue toy panel");
            SpriteAssert.SameAsset(appRoot.Icons.Streak, appRoot.WinStreakView.StreakIcon.sprite, "Module 39 follow-up: the flame on the streak line");
            yield return WaitFor(() => !appRoot.WinStreakView.IsBusy);
            appRoot.PressBack();
            Assert.AreEqual(ScreenId.Map, appRoot.TopScreen, "Back returns to the Map tab");

            appRoot.DevAddStar();
            appRoot.DevAddStar();
            appRoot.PressPixelPassMedallion();
            Assert.AreEqual(ScreenId.PixelPass, appRoot.TopScreen);
            Assert.AreEqual(10, appRoot.PixelPassView.RowsShown);
            Assert.IsTrue(appRoot.PixelPassView.IsUnlockShown);
            yield return WaitFor(() => !appRoot.PixelPassView.IsBusy);

            // Exit check 6: Unlock pays the reached paid rewards (tier 1: 100 coins and an Add Tray).
            var coins = appRoot.Session.State.Wallet.Coins;
            var addTrays = appRoot.Session.State.Boosters.Count(BoosterId.AddTray);
            appRoot.PressPassUnlock();
            Assert.AreEqual(ScreenId.EventRewards, appRoot.TopScreen, "the Pass unlocked dialog");
            Assert.AreEqual(2, appRoot.EventRewardsView.RewardsShown);
            Assert.AreEqual(coins + 100, appRoot.Session.State.Wallet.Coins);
            Assert.AreEqual(addTrays + 1, appRoot.Session.State.Boosters.Count(BoosterId.AddTray));
            Assert.IsFalse(appRoot.PixelPassView.IsUnlockShown, "unlocked once");
            yield return WaitFor(() => !appRoot.EventRewardsView.IsBusy);
            appRoot.PressBack();
            Assert.AreEqual(ScreenId.PixelPass, appRoot.TopScreen);
            appRoot.PressBack();
            Assert.AreEqual(ScreenId.Map, appRoot.TopScreen);
            yield return WaitFor(() => !appRoot.PixelPassView.IsShown);

            // A replay below both unlock levels counts (D71): win level_001 and see the coin card, then both event cards.
            var stars = appRoot.Session.ProgressOf(appRoot.Session.ActiveEventOf(EventKind.PixelPass)).Points;
            var won = new GameBootstrap[1];
            yield return WinReplay(appRoot, won);
            var bootstrap = won[0];
            var view = bootstrap.WinView;
            yield return WaitFor(() => view.EventCardsShown > 0);
            Assert.AreEqual(2, view.EventCardsShown, "D71: both event cards come in together, no empty slot while one waits");
            Assert.AreEqual(EventTexts.WinStreakName, view.EventCardTitle(0), "the Win Streak card first");
            Assert.AreEqual(EventTexts.PixelPassName, view.EventCardTitle(1));
            Assert.AreEqual("+1", view.EventCardGain(1), "level 1 is Normal: +1 star, as a gain badge (Module 41 follow-up)");
            Assert.AreEqual(stars + 1, appRoot.Session.ProgressOf(appRoot.Session.ActiveEventOf(EventKind.PixelPass)).Points);
            Assert.AreEqual(EventCardLayout.ScreenHeight(2, view.EventCardHeight, view.MaxHeight), view.Height,
                HeightTolerance, "the screen is as tall as its cards: no tier reward row under them");

            // Module 39 (D73): the flame and the star left of the event cards' titles.
            SpriteAssert.SameAsset(appRoot.Icons.Streak, view.EventCard(0).TitleIcon.sprite, "the Win Streak card shows the flame");
            SpriteAssert.SameAsset(appRoot.Icons.Star, view.EventCard(1).TitleIcon.sprite, "the Pixel Pass card shows the star");

            // Module 45 (D80): the event cards cream with navy text, their toy bars in the event's colour.
            SpriteAssert.SameAsset(appRoot.Kit.ToyCardCream.Sprite, view.EventCard(0).CardSprite, "the Win Streak card");
            SpriteAssert.SameAsset(appRoot.Kit.ToyFill.Sprite, view.EventCard(1).BarFill.sprite, "the Pixel Pass bar");
            Assert.AreEqual(appRoot.UiConfig.CardTextColor, view.EventCard(0).TitleColor, "the title navy on cream");
            Assert.AreEqual(appRoot.UiConfig.CardTextColor, view.EventCard(1).GainColor, "the gain navy on cream");
            Assert.AreEqual(appRoot.UiConfig.StreakColor, view.EventCard(0).BarFill.color, "orange");
            Assert.AreEqual(appRoot.UiConfig.PassColor, view.EventCard(1).BarFill.color, "purple");

            bootstrap.PressResultButton();
            yield return WaitFor(() => !appRoot.IsInLevel);
            Assert.IsFalse(appRoot.IsInLevel, "Continue returned to the map");
        }

        // D71 (item 4 of the owner's first Editor test): one event card, a screen fitted to it.
        [UnityTest]
        public IEnumerator Level9_ReplayOfLevel1_OneCardOnAShorterScreen()
        {
            var appRoot = Object.FindAnyObjectByType<AppRoot>();
            Assert.IsNotNull(appRoot, "the Menu scene has its AppRoot");
            appRoot.DevSetCurrentLevel(StreakLevel);
            appRoot.DismissMapArrivals();
            yield return null;

            var won = new GameBootstrap[1];
            yield return WinReplay(appRoot, won);
            var view = won[0].WinView;
            yield return WaitFor(() => view.EventCardsShown > 0);

            Assert.AreEqual(1, view.EventCardsShown, "only the Win Streak counts below level 15");
            Assert.AreEqual(EventTexts.WinStreakName, view.EventCardTitle(0));
            Assert.AreEqual(EventCardLayout.ScreenHeight(1, view.EventCardHeight, view.MaxHeight), view.Height,
                HeightTolerance, "no empty space under the single card");
            Assert.AreEqual("+1", view.EventCardGain(0), "Module 41 follow-up: the gain badge");
            StringAssert.Contains("/", view.EventCard(0).GoalShown, "Module 41 follow-up: the streak against its next checkpoint");
            Assert.Less(view.Height, view.MaxHeight);

            won[0].PressResultButton();
            yield return WaitFor(() => !appRoot.IsInLevel);
        }

        // D71 on the real Game-scene path: after reaching 15, a replay of a Hard level below 15 (level 14; the autoplay
        // rule cannot win level 10, so level 14 stands in for it) shows both cards, "+2 stars", and the map's medallion
        // shows the 2 stars afterwards.
        [UnityTest]
        public IEnumerator Level15_ReplayOfHardLevel14_BothCardsTwoStarsAndTheMedallion()
        {
            var appRoot = Object.FindAnyObjectByType<AppRoot>();
            Assert.IsNotNull(appRoot, "the Menu scene has its AppRoot");
            appRoot.Session.DevResetEvents();
            appRoot.DevSetCurrentLevel(PassLevel);
            appRoot.DismissMapArrivals();
            yield return null;
            Assert.AreEqual(DifficultyTier.Hard, appRoot.Session.Tiers.TierOf(HardReplayLevel));

            var won = new GameBootstrap[1];
            yield return WinReplay(appRoot, won, HardReplayLevel);
            var view = won[0].WinView;
            yield return WaitFor(() => view.EventCardsShown > 0);

            SpriteAssert.SameAsset(appRoot.Kit.ToyPanelOf(DifficultyTier.Hard).Sprite, view.FrameSprite, "Module 45: the red Hard panel (D67, D80)");
            SpriteAssert.SameAsset(appRoot.Kit.ToyTitlePlateOf(DifficultyTier.Hard).Sprite, view.TitlePlateSprite, "Module 45: the red Hard title plate");
            SpriteAssert.SameAsset(appRoot.Kit.ToyButtonYellow.Sprite, view.ContinueSprite, "Module 45: Continue stays yellow on Hard");
            Assert.AreEqual(2, view.EventCardsShown, "both events count on a replay below their unlock levels");
            Assert.AreEqual(EventTexts.PixelPassName, view.EventCardTitle(1));
            Assert.AreEqual("+2", view.EventCardGain(1), "a Hard level: +2 stars");
            Assert.AreEqual(2, appRoot.Session.ProgressOf(appRoot.Session.ActiveEventOf(EventKind.PixelPass)).Points);

            // Module 41 follow-up: a tier reached shows its reward on the Pixel Pass card, each with its icon.
            var pass = view.EventCard(1);
            for (var i = 0; i < pass.RewardsShown; i++)
            {
                Assert.IsNotNull(pass.RewardIcon(i).sprite, $"reward {i}'s icon");
                StringAssert.StartsWith("+", pass.RewardText(i), $"reward {i}'s gain");
            }

            won[0].PressResultButton();
            yield return WaitFor(() => !appRoot.IsInLevel);
            appRoot.DismissMapArrivals();
            // Module 48 (D83): the medallions show one label each; the streak redraws after the win, the stars are on the page.
            var streak = appRoot.Session.ProgressOf(appRoot.Session.ActiveEventOf(EventKind.WinStreak)).Points
                .ToString(System.Globalization.CultureInfo.InvariantCulture);
            yield return WaitFor(() => appRoot.Map.Medallions.StreakShown == streak);
            Assert.AreEqual(streak, appRoot.Map.Medallions.StreakShown, "the Win Streak medallion shows the new streak");
            Assert.IsFalse(string.IsNullOrEmpty(appRoot.Map.Medallions.TimeLeftShown), "the Pixel Pass medallion still shows the time left");
        }

        // Plays level_001 from its map node with a recorded winning run and waits for the win screen; the Game scene's
        // bootstrap is put in won[0].
        private static IEnumerator WinReplay(AppRoot appRoot, GameBootstrap[] won) => WinReplay(appRoot, won, ReplayLevel);

        // Plays <paramref name="level"/> from its map node with a recorded winning run (the autoplay rule on a headless
        // Sim) and waits for the win screen; the Game scene's bootstrap is put in won[0].
        private static IEnumerator WinReplay(AppRoot appRoot, GameBootstrap[] won, int level)
        {
            appRoot.DevSetTutorialsSeen(true);
            appRoot.PressNode(level);
            GameBootstrap bootstrap = null;
            var frames = 0;
            while ((bootstrap == null || bootstrap.Driver == null) && frames < MaxFrames)
            {
                frames++;
                yield return null;
                bootstrap = Object.FindAnyObjectByType<GameBootstrap>();
            }

            Assert.IsNotNull(bootstrap?.Driver, "the node loaded the Game scene");
            Assert.AreEqual(CampaignLevels.IdOf(level), bootstrap.Level.Id);
            var script = Record(bootstrap.Level, bootstrap.Config);
            bootstrap.Restart();
            var driver = bootstrap.Driver;
            driver.SetScript(script);
            Time.captureDeltaTime = (float)SimConfig.DefaultMaxStepsPerFrame / bootstrap.Config.TicksPerSecond;
            while (driver.IsRunning && frames < MaxFrames)
            {
                frames++;
                yield return null;
            }

            Assert.AreEqual(SimPhase.Won, driver.Sim.State.Phase);
            yield return WaitFor(() => bootstrap.TopDialog == ScreenId.WinResult);
            Assert.AreEqual(ScreenId.WinResult, bootstrap.TopDialog);
            won[0] = bootstrap;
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

        // The recorded run of MenuSmokeTests: the autoplay rule on a headless Sim until Won.
        private static List<(int Tick, SimInput Input)> Record(LevelData level, SimConfigData config)
        {
            var sim = new Sim(level, config);
            var rule = new AutoplayRule();
            var script = new List<(int Tick, SimInput Input)>();
            var inputs = new List<SimInput>();
            var maxTicks = config.TicksPerSecond * RecordSeconds;
            while (sim.State.Phase != SimPhase.Won && sim.State.Phase != SimPhase.Lost && sim.State.Tick < maxTicks)
            {
                inputs.Clear();
                if (rule.TryChoose(sim.State, out var input))
                {
                    script.Add((sim.State.Tick, input));
                    inputs.Add(input);
                }

                sim.Step(inputs);
            }

            Assert.AreEqual(SimPhase.Won, sim.State.Phase, $"the recording wins {level.Id}");
            return script;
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
