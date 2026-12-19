using System.Collections;
using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Meta;
using LoopBlast.Runtime;
using LoopBlast.Simulation;
using LoopBlast.TestSupport;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LoopBlast.PlayModeTests
{
    /// <summary>
    /// The Module 31 smoke test: the Menu scene starts on the map at level 1,
    /// a tap on its node loads the Game scene additively with level_001, a recorded input list
    /// plays it to Won, Continue returns to the map, and level 2 is current with
    /// the win's coins credited. Any logged error fails it (LogScope). The saved
    /// data keys are copied aside before and put back after, in TearDown and,
    /// should TearDown not get to run, in OneTimeTearDown, so the owner's Editor
    /// progress survives a failure or a timeout. Unity only; not in the CI list.
    /// Module 43: the Play button starts the current level as the node tap does.
    /// </summary>
    public sealed class MenuSmokeTests
    {
        private const string MenuSceneName = "Menu";
        private const string EmptySceneName = "LoopBlastMenuSmokeTestEmpty";
        private const int RecordSeconds = 600;
        private const int MaxFrames = 3000;
        private const int WinCoins = 40;
        private const int StartingCoins = 500;

        // Module 33: the campaign level that a launches-only policy fills to "Out of space" (headless check) and that
        // one continue then lets win; reached through the Dev panel's Set current level.
        private const int OverflowLevel = 6;
        private const string OverflowLevelId = "level_006";

        // Ticks of frame time for the first frame after the continue.
        private const float ContinueFrameTicks = 1.5f;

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

            // After the scenes are gone, so nothing saves over the restored keys.
            RestoreSaved();
        }

        [OneTimeTearDown]
        public void OneTimeTearDown() => RestoreSaved();

        [UnityTest]
        public IEnumerator Menu_PlayLevel001ToWon_BackOnMapWithLevel2AndCoins()
        {
            var appRoot = Object.FindAnyObjectByType<AppRoot>();
            Assert.IsNotNull(appRoot, "the Menu scene has its AppRoot");
            Assert.AreEqual(1, appRoot.Session.CurrentLevel, "a new player starts on level 1");
            Assert.AreEqual(1, appRoot.Map.ShownCurrentLevel, "the map shows level 1 as current");
            Assert.AreEqual(StartingCoins, appRoot.Session.State.Wallet.Coins);

            // Module 39 (D73): the image icons on the top bar and the tab bar.
            var icons = appRoot.Icons;
            Assert.IsNotNull(icons, "AppRoot has the UI icon set");
            SpriteAssert.SameAsset(icons.Coin, appRoot.Map.TopBar.CoinIcon.sprite, "the top bar coin");
            SpriteAssert.SameAsset(icons.Heart, appRoot.Map.TopBar.HeartIcon.sprite, "the top bar heart");
            SpriteAssert.SameAsset(icons.TabShop, appRoot.TabBar.IconOf(LoopBlast.UI.MapTab.Shop).sprite, "the Shop tab icon");
            SpriteAssert.SameAsset(icons.TabMap, appRoot.TabBar.IconOf(LoopBlast.UI.MapTab.Map).sprite, "the Map tab icon");
            SpriteAssert.SameAsset(icons.TabLeaderboard, appRoot.TabBar.IconOf(LoopBlast.UI.MapTab.Leaderboard).sprite, "the Leaderboard tab icon");
            Assert.Greater(appRoot.TabBar.IconOf(LoopBlast.UI.MapTab.Map).transform.localScale.x,
                appRoot.TabBar.IconOf(LoopBlast.UI.MapTab.Shop).transform.localScale.x, "the current tab's icon is larger");

            // Module 40 (D74), Module 43 (D78): the map, its bars and the background are drawn with the toy kit.
            var kit = appRoot.Kit;
            Assert.IsNotNull(kit, "AppRoot has the UI kit");
            CollectionAssert.IsEmpty(kit.MissingEntries());
            SpriteAssert.SameAsset(kit.ToyBackground.Sprite, appRoot.Background.sprite, "the toy background");
            SpriteAssert.SameAsset(kit.ToyNodeOf(LoopBlast.UI.MapNodeState.Current, DifficultyTier.Normal).Sprite, appRoot.Map.NodeSprite(1), "the current node");
            SpriteAssert.SameAsset(kit.ToyNodeOf(LoopBlast.UI.MapNodeState.Locked, DifficultyTier.Normal).Sprite, appRoot.Map.NodeSprite(2), "a locked node");
            Assert.IsFalse(appRoot.Map.IsNodeCheckShown(1));
            SpriteAssert.SameAsset(kit.ToyPathCream.Sprite, appRoot.Map.PathPiece(1).sprite, "cream ahead of the current node");
            Assert.AreEqual(1, appRoot.Map.GlowLevel, "the glow behind the current node");
            SpriteAssert.SameAsset(kit.ToyGlow.Sprite, appRoot.Map.GlowSprite);
            Assert.IsTrue(appRoot.Map.IsPlayButtonShown, "the Play button");
            SpriteAssert.SameAsset(kit.ToyButtonYellow.Sprite, appRoot.Map.PlayButtonSprite, "the yellow Play button");
            Assert.AreEqual(appRoot.UiConfig.EdgeFadeTopColor, appRoot.Map.EdgeFades.TopRamp.color, "the fade under the top bar");
            Assert.AreEqual(appRoot.UiConfig.EdgeFadeBottomColor, appRoot.Map.EdgeFades.BottomRamp.color, "the fade above the tab bar");
            foreach (var tier in new[] { DifficultyTier.Hard, DifficultyTier.VeryHard })
            {
                var level = FirstLevelOf(appRoot, tier);
                SpriteAssert.SameAsset(kit.ToyNodeOf(LoopBlast.UI.MapNodeState.Locked, tier).Sprite, appRoot.Map.NodeSprite(level), $"locked {tier} level {level}");
            }

            SpriteAssert.SameAsset(kit.ToyButtonRoundBlue.Sprite, appRoot.Map.Medallions.Streak.FaceSprite, "the Win Streak button");
            SpriteAssert.SameAsset(kit.ToyButtonRoundBlue.Sprite, appRoot.Map.Medallions.Pass.FaceSprite, "the Pixel Pass button");
            SpriteAssert.SameAsset(kit.ToyPlate.Sprite, appRoot.Map.Medallions.StreakPlateSprite, "the Win Streak plate");
            SpriteAssert.SameAsset(kit.ToyButtonRoundBlue.Sprite, appRoot.Map.DailyButtonSprite, "the Daily button");
            SpriteAssert.SameAsset(kit.ToyPlate.Sprite, appRoot.Map.DailyPlate.sprite, "the Daily plate");
            SpriteAssert.SameAsset(kit.ToyBadge.Sprite, appRoot.Map.DailyBadgeFace.sprite, "the Daily badge");
            SpriteAssert.SameAsset(kit.ToyPill.Sprite, appRoot.Map.TopBar.HeartPill.sprite, "the heart pill");
            SpriteAssert.SameAsset(kit.ToyPill.Sprite, appRoot.Map.TopBar.CoinPill.sprite, "the coin pill");
            SpriteAssert.SameAsset(kit.ToyButtonRoundNavy.Sprite, appRoot.Map.TopBar.Settings.FaceSprite, "the settings button");
            SpriteAssert.SameAsset(kit.ToyButtonSquareOrange.Sprite, appRoot.Map.TopBar.CoinPlus.FaceSprite, "the coin +");
            SpriteAssert.SameAsset(kit.ToyButtonSquareOrange.Sprite, appRoot.Map.TopBar.Plus.FaceSprite, "the hearts +");
            SpriteAssert.SameAsset(kit.ToyTabBar.Sprite, appRoot.TabBar.Bar.sprite, "the tab bar");
            SpriteAssert.SameAsset(kit.ToyTabSelected.Sprite, appRoot.TabBar.Selected.sprite, "the selected tab");
            Assert.IsTrue(appRoot.TabBar.IsLabelShown(LoopBlast.UI.MapTab.Map), "the selected tab has its label");
            Assert.IsFalse(appRoot.TabBar.IsLabelShown(LoopBlast.UI.MapTab.Shop), "the others show their icon only");

            // Module 35: the recorded run is played without the level 1 tutorial holding it (TutorialSmokeTests plays that).
            appRoot.DevSetTutorialsSeen(true);
            appRoot.TapCurrentNode();
            GameBootstrap bootstrap = null;
            var frames = 0;
            while ((bootstrap == null || bootstrap.Driver == null) && frames < MaxFrames)
            {
                frames++;
                yield return null;
                bootstrap = Object.FindAnyObjectByType<GameBootstrap>();
            }

            Assert.IsNotNull(bootstrap?.Driver, "the node loaded the Game scene and started a level");
            Assert.AreEqual("level_001", bootstrap.Level.Id);
            Assert.AreEqual(1, appRoot.Session.State.PendingAttempt, "the attempt is pending while the level runs");

            var script = Record(bootstrap.Level, bootstrap.Config, out var wonTick);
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
            Assert.AreEqual(wonTick, driver.Sim.State.Tick);
            yield return null;
            Assert.AreEqual(2, appRoot.Session.CurrentLevel, "the win is recorded at the Won event");
            Assert.AreEqual(StartingCoins + WinCoins, appRoot.Session.State.Wallet.Coins, "40 coins, no x2");

            while (!bootstrap.IsResultShown && frames < MaxFrames)
            {
                frames++;
                yield return null;
            }

            Assert.IsTrue(bootstrap.IsResultShown, "the win result showed");
            Assert.AreEqual(LoopBlast.UI.ScreenId.WinResult, bootstrap.TopDialog, "Module 33: the win screen");
            SpriteAssert.SameAsset(icons.Coin, bootstrap.WinView.CoinCardIcon.sprite, "Module 39: the coin image on the win screen's coin card");
            Assert.IsTrue(bootstrap.WinView.CoinCardGlow.gameObject.activeInHierarchy, "Module 39 follow-up: the coin sits on its glow");

            // Module 45 (D80): the win screen on the toy kit.
            SpriteAssert.SameAsset(kit.ToyPanelOf(DifficultyTier.Normal).Sprite, bootstrap.WinView.FrameSprite, "Module 45: the blue toy panel");
            SpriteAssert.SameAsset(kit.ToyTitlePlateOf(DifficultyTier.Normal).Sprite, bootstrap.WinView.TitlePlateSprite, "Module 45: the purple title plate");
            SpriteAssert.SameAsset(kit.ToyButtonYellow.Sprite, bootstrap.WinView.ContinueSprite, "Module 45: Continue is yellow");
            SpriteAssert.SameAsset(kit.ToyCardCream.Sprite, bootstrap.WinView.EventCard(0).CardSprite, "Module 45: the event card is cream");
            SpriteAssert.SameAsset(kit.ToyTrack.Sprite, bootstrap.WinView.EventCard(0).BarTrackSprite, "Module 45: the toy bar");
            bootstrap.PressResultButton();
            while (appRoot.IsInLevel && frames < MaxFrames)
            {
                frames++;
                yield return null;
            }

            Assert.IsFalse(appRoot.IsInLevel, "Continue returned to the map");
            Assert.IsFalse(SceneManager.GetSceneByName(AppRoot.GameSceneName).isLoaded, "the Game scene unloaded");
            Assert.AreEqual(2, appRoot.Session.CurrentLevel);
            Assert.AreEqual(StartingCoins + WinCoins, appRoot.Session.State.Wallet.Coins, "Continue credits nothing more");
            Assert.AreEqual(2, appRoot.Map.ShownCurrentLevel, "level 2 is current on the map");
            yield return null;
            SpriteAssert.SameAsset(kit.ToyNodeOf(LoopBlast.UI.MapNodeState.Won, DifficultyTier.Normal).Sprite, appRoot.Map.NodeSprite(1), "Module 43: the won node");
            Assert.IsTrue(appRoot.Map.IsNodeCheckShown(1), "Module 40: with its check");
            SpriteAssert.SameAsset(kit.ToyNodeOf(LoopBlast.UI.MapNodeState.Current, DifficultyTier.Normal).Sprite, appRoot.Map.NodeSprite(2), "Module 43: the new current node");
            Assert.AreEqual(2, appRoot.Map.GlowLevel, "Module 43: the glow moved to it");
            SpriteAssert.SameAsset(kit.ToyPathGold.Sprite, appRoot.Map.PathPiece(1).sprite, "Module 43: the path up to it is gold");
            SpriteAssert.SameAsset(kit.ToyPathCream.Sprite, appRoot.Map.PathPiece(2).sprite, "Module 43: cream beyond it");

            // Module 48: after the marker's 415 px move the new current node is in view, inside the pick band.
            while (appRoot.Map.IsMarkerMoving && frames < MaxFrames)
            {
                frames++;
                yield return null;
            }

            Assert.IsTrue(appRoot.Map.PickBand.Contains(appRoot.Map.NodeWorldCenter(2)), "the new current node in view after the win");
        }

        // Module 48 (D83): opening the map shows the current node in view, inside the pick band, above the Play button.
        [UnityTest]
        public IEnumerator Menu_MapOpened_CurrentNodeInView()
        {
            var appRoot = Object.FindAnyObjectByType<AppRoot>();
            Assert.IsNotNull(appRoot, "the Menu scene has its AppRoot");
            yield return null;

            var current = appRoot.Map.ShownCurrentLevel;
            Assert.Greater(current, 0, "a current node");
            var center = appRoot.Map.NodeWorldCenter(current);
            Assert.IsTrue(appRoot.Map.PickBand.Contains(center), "the current node inside the pick band");
            Assert.Greater(center.y, appRoot.Map.PlayButtonWorldCenter.y, "above the Play button");
        }

        // Module 48 follow-up: after opening the map the current node rests low, its lowest point (face or tier plate, at
        // its largest pulse) one rest gap (one dialog stack gap) above the Play button's top edge.
        [UnityTest]
        public IEnumerator Menu_MapOpened_CurrentNodeRestsOneStackGapAbovePlay()
        {
            var appRoot = Object.FindAnyObjectByType<AppRoot>();
            Assert.IsNotNull(appRoot, "the Menu scene has its AppRoot");
            var frames = 0;
            do
            {
                frames++;
                yield return null;
            }
            while (appRoot.Map.IsMarkerMoving && frames < MaxFrames);

            var current = appRoot.Map.ShownCurrentLevel;
            Assert.Greater(current, 0, "a current node");
            var lowest = appRoot.Map.NodeWorldCenter(current).y - appRoot.Map.ReachBelowOf(current);
            Assert.AreEqual(appRoot.UiConfig.DialogStackGap, appRoot.UiConfig.CurrentNodeRestGap, "the rest gap is one stack gap");
            Assert.AreEqual(appRoot.Map.PlayTopWorld + appRoot.UiConfig.CurrentNodeRestGap, lowest, 1e-3f, "one stack gap above Play");
        }

        // Module 43 (D78): a press on the Play button starts the current level, as a tap on the current node does.
        [UnityTest]
        public IEnumerator Menu_PlayButton_StartsTheCurrentLevel()
        {
            var appRoot = Object.FindAnyObjectByType<AppRoot>();
            Assert.IsNotNull(appRoot, "the Menu scene has its AppRoot");
            Assert.AreEqual(1, appRoot.Map.ShownCurrentLevel);
            Assert.IsTrue(appRoot.Map.IsPlayButtonShown, "a new player has a current level");
            appRoot.DevSetTutorialsSeen(true);

            appRoot.PressPlayButton();
            GameBootstrap bootstrap = null;
            var frames = 0;
            while ((bootstrap == null || bootstrap.Driver == null) && frames < MaxFrames)
            {
                frames++;
                yield return null;
                bootstrap = Object.FindAnyObjectByType<GameBootstrap>();
            }

            Assert.IsNotNull(bootstrap?.Driver, "Play loaded the Game scene and started a level");
            Assert.AreEqual("level_001", bootstrap.Level.Id);
            Assert.AreEqual(1, appRoot.Session.State.PendingAttempt, "the attempt is pending, as after a node tap");
        }

        // Module 43 second follow-up: the current node scrolled down under the Play button, into the bottom fade, still
        // shows but a tap on it opens nothing. Module 48 follow-up: level 2 resting just above the Play button puts the
        // passed level 1 there, one 300 px step lower.
        [UnityTest]
        public IEnumerator Menu_FadedNodeBelowThePlayButton_TapOpensNothing()
        {
            const int CenterLevel = 2;
            const int WaitFrames = 30;
            var appRoot = Object.FindAnyObjectByType<AppRoot>();
            Assert.IsNotNull(appRoot, "the Menu scene has its AppRoot");
            Assert.AreEqual(1, appRoot.Map.ShownCurrentLevel);
            appRoot.DevSetTutorialsSeen(true);

            appRoot.TapNodeWhileCenteredOn(1, CenterLevel);
            Assert.Less(appRoot.Map.NodeWorldCenter(1).y, appRoot.Map.PickBand.yMin, "level 1 sits below the pick band");
            Assert.Greater(appRoot.Map.NodeWorldCenter(1).y, appRoot.Map.EdgeFades.BottomRamp.transform.position.y
                - appRoot.Map.EdgeFades.BottomRamp.bounds.extents.y, "and still inside the faded edge, so it shows");
            for (var frame = 0; frame < WaitFrames; frame++)
            {
                yield return null;
            }

            Assert.IsFalse(appRoot.IsInLevel, "no level opened");
            Assert.IsNull(Object.FindAnyObjectByType<GameBootstrap>());
        }

        private static int FirstLevelOf(AppRoot appRoot, DifficultyTier tier)
        {
            var tiers = appRoot.Session.Tiers;
            for (var level = 1; level <= tiers.LevelCount; level++)
            {
                if (tiers.TierOf(level) == tier)
                {
                    return level;
                }
            }

            Assert.Fail($"the campaign has a {tier} level");
            return 0;
        }

        // Module 32: the pause panel holds the level (no tick while it shows) and Resume lets it finish on the
        // recorded tick, as if it had never paused (D66, I4).
        [UnityTest]
        public IEnumerator Menu_PauseInLevel_HoldsThenResumesAndFinishes()
        {
            const int FramesBeforePause = 60;
            const int PausedFrames = 30;

            var appRoot = Object.FindAnyObjectByType<AppRoot>();
            Assert.IsNotNull(appRoot, "the Menu scene has its AppRoot");
            appRoot.DevSetTutorialsSeen(true);
            appRoot.TapCurrentNode();
            GameBootstrap bootstrap = null;
            var frames = 0;
            while ((bootstrap == null || bootstrap.Driver == null) && frames < MaxFrames)
            {
                frames++;
                yield return null;
                bootstrap = Object.FindAnyObjectByType<GameBootstrap>();
            }

            Assert.IsNotNull(bootstrap?.Driver, "the node loaded the Game scene and started a level");
            var script = Record(bootstrap.Level, bootstrap.Config, out var wonTick);
            bootstrap.Restart();
            var driver = bootstrap.Driver;
            driver.SetScript(script);
            Time.captureDeltaTime = (float)SimConfig.DefaultMaxStepsPerFrame / bootstrap.Config.TicksPerSecond;
            for (var i = 0; i < FramesBeforePause; i++)
            {
                frames++;
                yield return null;
            }

            Assert.IsTrue(driver.IsRunning, "still playing when the pause comes");

            // Module 44 (D79): the level screen on the toy kit; the fps readout stays hidden by default.
            var kitSet = appRoot.Kit;
            var view = bootstrap.View;
            SpriteAssert.SameAsset(kitSet.ToyButtonPause.Sprite, view.PauseButton.Face.sprite, "the toy pause button");
            SpriteAssert.SameAsset(kitSet.ToyTitlePlateOf(DifficultyTier.Normal).Sprite, view.Hud.Plate.sprite, "the purple title plate");
            Assert.AreSame(kitSet.DisplayFont, view.Hud.LevelLabelText.font, "Level N in the display font");
            Assert.AreEqual(Color.white, view.Hud.LevelLabelText.color, "white text");
            SpriteAssert.SameAsset(kitSet.ToySlot.Sprite, view.Slots.FrameSpriteOf(0), "the Slots are toy wells");
            // D79 as updated: the band and its edge shown, each booster's icon on a disc, the disc face the tap area.
            Assert.IsTrue(view.BoosterBar.Band.gameObject.activeInHierarchy, "the dark band behind the row");
            Assert.IsTrue(view.BoosterBar.BandEdge.gameObject.activeInHierarchy, "the band's light edge");
            for (var i = 0; i < BoosterKinds.Count; i++)
            {
                var kind = (BoosterKind)i;
                SpriteAssert.SameAsset(kitSet.ToyDisc.Sprite, view.BoosterBar.DiscOf(kind).sprite, kind + " on its disc");
                Assert.AreEqual(1f, view.BoosterBar.DiscOf(kind).color.a, 0.0001f, kind + ": the disc is opaque in every state");
                var face = view.BoosterBar.DiscFaceRect(kind);
                Assert.AreEqual(face.center.y, view.BoosterBar.Band.bounds.max.y, 0.001f, "the band starts at the discs' centre line");
                Assert.AreEqual(kind, view.BoosterBar.HitTest(face.center), "the disc face is the tap area");
                Assert.IsNull(view.BoosterBar.HitTest(face.max - new Vector2(0.01f, 0.01f)), "the corner of its square is off the disc");
            }

            Assert.IsTrue(view.PauseButton.HitTest(view.PauseButton.FaceRect.center), "the pause face is its tap area");
            Assert.IsFalse(bootstrap.IsFpsReadoutShown, "no fps readout unless the Dev panel asks");
            Assert.IsTrue(bootstrap.PressPause(), "the pause button opens the pause panel");
            yield return null;
            Assert.IsTrue(bootstrap.IsPaused, "the open panel holds the level");
            Assert.AreEqual(LoopBlast.UI.ScreenId.Pause, bootstrap.TopDialog);

            // Module 45 (D80): the pause panel on the toy kit, with the kit the Game scene was given.
            var kit = appRoot.Kit;
            var pause = bootstrap.PauseView;
            SpriteAssert.SameAsset(kit.ToyPanelOf(DifficultyTier.Normal).Sprite, pause.FrameSprite, "the blue toy panel");
            SpriteAssert.SameAsset(kit.ToyTitlePlateOf(DifficultyTier.Normal).Sprite, pause.TitlePlateSprite, "the purple title plate");
            SpriteAssert.SameAsset(kit.ToyButtonClose.Sprite, pause.CloseSprite, "the toy close button");
            SpriteAssert.SameAsset(kit.ToyButtonYellow.Sprite, pause.ResumeSprite, "Resume is yellow");
            SpriteAssert.SameAsset(kit.ToyKnob.Sprite, pause.Music.KnobSprite, "the slider's toy knob");
            Assert.AreEqual(appRoot.UiConfig.CardIconColor, pause.MusicIconRenderer.color, "a row icon is navy on the cream card");
            Assert.IsTrue(pause.SoundIcon == kit.IconSound || pause.SoundIcon == kit.IconSoundOff, "the Sound toggle shows a speaker");
            SpriteAssert.SameAsset(kit.IconEffects, pause.EffectsIcon, "Module 42: the Effects row's sparkle");
            var pausedTick = driver.Sim.State.Tick;
            for (var i = 0; i < PausedFrames; i++)
            {
                frames++;
                yield return null;
            }

            Assert.AreEqual(pausedTick, driver.Sim.State.Tick, "no tick while paused");
            bootstrap.PressResume();
            while (driver.IsRunning && frames < MaxFrames)
            {
                frames++;
                yield return null;
            }

            // Module 33: the win screen is a dialog of the level too, so only the pause panel is checked here.
            Assert.AreNotEqual(LoopBlast.UI.ScreenId.Pause, bootstrap.TopDialog, "Resume closed the pause panel");
            Assert.AreEqual(SimPhase.Won, driver.Sim.State.Phase);
            Assert.AreEqual(wonTick, driver.Sim.State.Tick, "the pause moved nothing");
            while (!bootstrap.IsResultShown && frames < MaxFrames)
            {
                frames++;
                yield return null;
            }

            bootstrap.PressResultButton();
            while (appRoot.IsInLevel && frames < MaxFrames)
            {
                frames++;
                yield return null;
            }

            Assert.IsFalse(appRoot.IsInLevel, "Continue returned to the map");
            Assert.AreEqual(2, appRoot.Session.CurrentLevel);
        }

        // Module 33: level_006 played with launches only fills the Slots ("Out of space", found with the headless
        // Sim); the free first continue opens the temporary Slot row, the level is played on to the win, and the win
        // screen's Continue returns to the map.
        // Module 41 follow-up: Restart from the pause panel on a level that costs a heart opens the warning with the panel
        // hidden under it; "Keep playing" closes both and the level runs on.
        [UnityTest]
        public IEnumerator Menu_PauseRestartWarning_PauseHidden_KeepPlayingResumes()
        {
            var appRoot = Object.FindAnyObjectByType<AppRoot>();
            Assert.IsNotNull(appRoot, "the Menu scene has its AppRoot");
            appRoot.DevSetCurrentLevel(OverflowLevel);
            appRoot.DevSetTutorialsSeen(true);
            appRoot.DismissMapArrivals();
            appRoot.TapCurrentNode();
            GameBootstrap bootstrap = null;
            var frames = 0;
            while ((bootstrap == null || bootstrap.Driver == null) && frames < MaxFrames)
            {
                frames++;
                yield return null;
                bootstrap = Object.FindAnyObjectByType<GameBootstrap>();
            }

            Assert.IsNotNull(bootstrap?.Driver, "the node loaded the Game scene and started a level");
            Assert.IsTrue(bootstrap.PressPause(), "the pause button opens the pause panel");
            yield return null;
            Assert.IsTrue(bootstrap.PressPauseRestart());
            yield return null;

            Assert.AreEqual(LoopBlast.UI.ScreenId.LossWarning, bootstrap.TopDialog, "level 6 costs a heart: the warning");
            Assert.IsTrue(bootstrap.PauseView.IsCovered, "the pause panel is hidden, not drawn behind the warning");
            Assert.IsFalse(bootstrap.PauseView.Root.gameObject.activeSelf);
            Assert.AreEqual(0f, bootstrap.PauseView.Alpha, "one dim, the warning's");
            Assert.IsTrue(bootstrap.IsPaused);

            bootstrap.PressKeepPlaying();
            yield return null;
            Assert.AreEqual(LoopBlast.UI.ScreenId.Level, bootstrap.TopDialog, "Keep playing closed the warning and the pause panel");
            Assert.IsFalse(bootstrap.PauseView.IsShown);
            var tick = bootstrap.Driver.Sim.State.Tick;
            for (var i = 0; i < 10; i++)
            {
                yield return null;
            }

            Assert.Greater(bootstrap.Driver.Sim.State.Tick, tick, "the level runs on");
        }

        [UnityTest]
        public IEnumerator Menu_OutOfSpaceContinueTemporaryRowThenWon()
        {
            var appRoot = Object.FindAnyObjectByType<AppRoot>();
            Assert.IsNotNull(appRoot, "the Menu scene has its AppRoot");
            appRoot.DevSetCurrentLevel(OverflowLevel);

            // Module 35: after the jump (which counts only the levels below as seen), so level 6's Hand card does not open.
            appRoot.DevSetTutorialsSeen(true);

            // Module 36: level 6 is past the daily rewards unlock; the calendar would open over the map.
            appRoot.DismissMapArrivals();
            var coins = appRoot.Session.State.Wallet.Coins;
            appRoot.TapCurrentNode();
            var frames = 0;
            GameBootstrap bootstrap = null;
            while ((bootstrap == null || bootstrap.Driver == null) && frames < MaxFrames)
            {
                frames++;
                yield return null;
                bootstrap = Object.FindAnyObjectByType<GameBootstrap>();
            }

            Assert.IsNotNull(bootstrap?.Driver, "the node loaded the Game scene and started a level");
            Assert.AreEqual(OverflowLevelId, bootstrap.Level.Id);
            var script = RecordOverflow(bootstrap.Level, bootstrap.Config, true, out var lossTick, out var wonTick);
            bootstrap.Restart();
            var driver = bootstrap.Driver;
            driver.SetScript(script);
            Time.captureDeltaTime = (float)SimConfig.DefaultMaxStepsPerFrame / bootstrap.Config.TicksPerSecond;
            while (driver.IsRunning && frames < MaxFrames)
            {
                frames++;
                yield return null;
            }

            Assert.AreEqual(SimPhase.Lost, driver.Sim.State.Phase);
            Assert.AreEqual(LossReason.SlotOverflow, driver.Sim.State.LossReason);
            Assert.AreEqual(lossTick, driver.Sim.State.Tick);
            while (bootstrap.TopDialog != LoopBlast.UI.ScreenId.ContinueOffer && frames < MaxFrames)
            {
                frames++;
                yield return null;
            }

            Assert.AreEqual(LoopBlast.UI.ScreenId.ContinueOffer, bootstrap.TopDialog, "the continue offer showed");
            SpriteAssert.SameAsset(appRoot.Kit.ToyButtonYellow.Sprite, bootstrap.ContinueView.ContinueSprite, "Module 45: a free continue is yellow");
            SpriteAssert.SameAsset(appRoot.Kit.ToySlot.Sprite, bootstrap.ContinueView.IconSprite, "Module 44: \"Out of space\" shows the toy Slot well");
            Assert.IsTrue(bootstrap.PressContinueOffer(), "the first continue in the game is free");

            // One short frame (at most two ticks: the continue and one relaunch from the row), so the row's two
            // Shooters cannot both leave before it is checked.
            var fastFrame = Time.captureDeltaTime;
            Time.captureDeltaTime = ContinueFrameTicks / bootstrap.Config.TicksPerSecond;
            frames++;
            yield return null;
            Assert.IsTrue(driver.Sim.State.IsTemporaryRowOpen, "the continue opened the temporary row");
            Assert.That(bootstrap.TemporaryCellsShown, Is.GreaterThan(0), "SlotsView draws the temporary row");
            Time.captureDeltaTime = fastFrame;
            while (driver.IsRunning && frames < MaxFrames)
            {
                frames++;
                yield return null;
            }

            Assert.AreEqual(SimPhase.Won, driver.Sim.State.Phase);
            Assert.AreEqual(wonTick, driver.Sim.State.Tick, "the continued level ends as recorded");
            Assert.AreEqual(coins + WinCoins, appRoot.Session.State.Wallet.Coins, "the continue was free, the win paid 40");
            while (bootstrap.TopDialog != LoopBlast.UI.ScreenId.WinResult && frames < MaxFrames)
            {
                frames++;
                yield return null;
            }

            Assert.AreEqual(LoopBlast.UI.ScreenId.WinResult, bootstrap.TopDialog);
            bootstrap.PressResultButton();
            while (appRoot.IsInLevel && frames < MaxFrames)
            {
                frames++;
                yield return null;
            }

            Assert.IsFalse(appRoot.IsInLevel, "Continue returned to the map");
            Assert.AreEqual(OverflowLevel + 1, appRoot.Session.CurrentLevel);
        }

        // Module 33: the same loss declined: the loss warning lists the heart, Give up shows the Defeated card, and Map
        // returns to the map with one heart less and the heart countdown running.
        [UnityTest]
        public IEnumerator Menu_DeclineContinue_DefeatedThenMapOneHeartLess()
        {
            var appRoot = Object.FindAnyObjectByType<AppRoot>();
            Assert.IsNotNull(appRoot, "the Menu scene has its AppRoot");
            appRoot.DevSetCurrentLevel(OverflowLevel);
            appRoot.DevSetTutorialsSeen(true);
            appRoot.DismissMapArrivals();
            var hearts = appRoot.Session.HeartCount;
            appRoot.TapCurrentNode();
            var frames = 0;
            GameBootstrap bootstrap = null;
            while ((bootstrap == null || bootstrap.Driver == null) && frames < MaxFrames)
            {
                frames++;
                yield return null;
                bootstrap = Object.FindAnyObjectByType<GameBootstrap>();
            }

            Assert.IsNotNull(bootstrap?.Driver, "the node loaded the Game scene and started a level");
            var script = RecordOverflow(bootstrap.Level, bootstrap.Config, false, out _, out _);
            bootstrap.Restart();
            var driver = bootstrap.Driver;
            driver.SetScript(script);
            Time.captureDeltaTime = (float)SimConfig.DefaultMaxStepsPerFrame / bootstrap.Config.TicksPerSecond;
            while (bootstrap.TopDialog != LoopBlast.UI.ScreenId.ContinueOffer && frames < MaxFrames)
            {
                frames++;
                yield return null;
            }

            Assert.AreEqual(LoopBlast.UI.ScreenId.ContinueOffer, bootstrap.TopDialog, "the continue offer showed");
            bootstrap.DeclineContinueOffer();
            Assert.AreEqual(LoopBlast.UI.ScreenId.LossWarning, bootstrap.TopDialog, "level 6 costs a heart: the warning shows");
            Assert.AreEqual(hearts, appRoot.Session.HeartCount, "nothing is lost before Give up");
            bootstrap.ConfirmLossWarning();
            Assert.AreEqual(LoopBlast.UI.ScreenId.Defeated, bootstrap.TopDialog);
            Assert.AreEqual(hearts - 1, appRoot.Session.HeartCount, "Give up recorded the loss once");
            bootstrap.PressDefeatedMap();
            while (appRoot.IsInLevel && frames < MaxFrames)
            {
                frames++;
                yield return null;
            }

            Assert.IsFalse(appRoot.IsInLevel, "Map returned to the map");
            Assert.AreEqual(hearts - 1, appRoot.Session.HeartCount, "one heart less, not two");
            Assert.AreEqual(OverflowLevel, appRoot.Session.CurrentLevel);
            var status = LoopBlast.UI.TopBarPresenter.StatusOf(appRoot.Session, System.DateTime.UtcNow);
            Assert.IsFalse(status.IsFull, "below the cap the top bar shows the countdown");
            Assert.AreNotEqual(LoopBlast.UI.TopBarPresenter.MaxText, status.TimerText);
        }

        // The saved data keys are copied aside and removed, so the test starts as a new player.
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

        // Puts every key back as it was (or absent); runs once however the test ended.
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

        // Plays level on a headless Sim launching from the Queue only, never from the Slots, until "Out of space"
        // (lossTick is the tick after the loss, where the continue lands). With isPlayedOn, then continues and plays on
        // (temporary row first, then the Slots, then the Queue) until Won. Returns every input but the continue,
        // which the test sends through the continue offer, with its tick.
        private static List<(int Tick, SimInput Input)> RecordOverflow(LevelData level, SimConfigData config, bool isPlayedOn,
            out int lossTick, out int wonTick)
        {
            var sim = new Sim(level, config);
            var script = new List<(int Tick, SimInput Input)>();
            var inputs = new List<SimInput>();
            var maxTicks = config.TicksPerSecond * RecordSeconds;
            while (sim.State.Phase != SimPhase.Lost && sim.State.Phase != SimPhase.Won && sim.State.Tick < maxTicks)
            {
                inputs.Clear();
                if (TryLaunchFromQueue(sim.State, out var input))
                {
                    script.Add((sim.State.Tick, input));
                    inputs.Add(input);
                }

                sim.Step(inputs);
            }

            Assert.AreEqual(LossReason.SlotOverflow, sim.State.LossReason, $"{level.Id} fills the Slots with launches only");
            lossTick = sim.State.Tick;
            wonTick = -1;
            if (!isPlayedOn)
            {
                return script;
            }

            inputs.Clear();
            inputs.Add(SimInput.Continue());
            sim.Step(inputs);
            while (sim.State.Phase != SimPhase.Won && sim.State.Phase != SimPhase.Lost && sim.State.Tick < maxTicks)
            {
                inputs.Clear();
                if (TryPlayOn(sim.State, out var input))
                {
                    script.Add((sim.State.Tick, input));
                    inputs.Add(input);
                }

                sim.Step(inputs);
            }

            Assert.AreEqual(SimPhase.Won, sim.State.Phase, $"{level.Id} is won after one continue");
            wonTick = sim.State.Tick;
            return script;
        }

        private static bool TryLaunchFromQueue(SimState state, out SimInput input)
        {
            input = default;
            if (state.FreeTrays <= 0)
            {
                return false;
            }

            for (var column = 0; column < state.Queue.ColumnCount; column++)
            {
                if (state.Queue.IsFrontGroupLaunchable(column) && state.Queue.FrontGroup(column).Count <= state.FreeTrays)
                {
                    input = SimInput.LaunchFromQueue(column);
                    return true;
                }
            }

            return false;
        }

        private static bool TryPlayOn(SimState state, out SimInput input)
        {
            input = default;
            if (state.FreeTrays <= 0)
            {
                return false;
            }

            for (var cell = 0; cell < state.TemporaryRowLength; cell++)
            {
                if (state.CanRelaunchFromTemporaryRow(cell))
                {
                    input = SimInput.LaunchFromTemporarySlot(cell);
                    return true;
                }
            }

            for (var slot = 0; slot < state.SlotCount; slot++)
            {
                if (state.CanRelaunch(slot))
                {
                    input = SimInput.LaunchFromSlot(slot);
                    return true;
                }
            }

            return TryLaunchFromQueue(state, out input);
        }

        // Plays level on a headless Sim with the Auto rule until Won and returns every input with its tick.
        private static List<(int Tick, SimInput Input)> Record(LevelData level, SimConfigData config, out int wonTick)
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

            Assert.AreEqual(SimPhase.Won, sim.State.Phase, "the recording wins level_001");
            wonTick = sim.State.Tick;
            return script;
        }
    }
}
