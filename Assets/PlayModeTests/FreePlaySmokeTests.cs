using System.Collections;
using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Runtime;
using LoopBlast.Simulation;
using LoopBlast.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LoopBlast.PlayModeTests
{
    /// <summary>
    /// Module 50: Settings > Level Select opens over the map; with no heart left a level past the current one starts in
    /// free play (the "Free play" tag shows), a recorded run wins it and the free play win card shows; Level Select
    /// brings the map back with Level Select open, the map's scroll and marker as they were; a second level past the
    /// current one is filled to "Out of space" and the free play loss card shows at once (no continue offer); Level
    /// Select again. Through all of it the session's state stays the same object and the saved MetaState text is
    /// byte-identical: hearts, coins, progress, events, boosters and the pending attempt never change. A second test
    /// leaves a free play level through Pause > Level Select. The saved keys are set aside and restored as in
    /// MenuSmokeTests. Unity only; not in the CI list.
    /// </summary>
    public sealed class FreePlaySmokeTests
    {
        private const string MenuSceneName = "Menu";
        private const string EmptySceneName = "LoopBlastFreePlaySmokeTestEmpty";
        private const string SimConfigResource = "SimConfig";
        private const int RecordSeconds = 600;
        private const int MaxFrames = 3000;

        // The level a launches-only run fills to "Out of space" (MenuSmokeTests' OverflowLevel).
        private const int OverflowLevel = 6;

        // Levels tried, in order, for one the Auto rule wins headless (every one past the current level 1).
        private const int FirstWinCandidate = 2;
        private const int LastWinCandidate = 15;

        // A level for the pause exit.
        private const int PauseLevel = 3;

        // Frames watched after Next level for a rendering camera and the same Game scene.
        private const int ChangeFrames = 30;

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
        public IEnumerator FreePlay_WinAndLossPastTheCurrentLevel_NothingOfTheCampaignChanges()
        {
            var appRoot = Object.FindAnyObjectByType<AppRoot>();
            Assert.IsNotNull(appRoot, "the Menu scene has its AppRoot");
            var simConfig = Resources.Load<SimConfig>(SimConfigResource);
            Assert.IsNotNull(simConfig, "Assets/Resources/SimConfig.asset");
            var winLevel = FindAutoWin(appRoot, simConfig.ToData());

            // Every tutorial counts as seen, so no card or step holds the runs and no seen flag is saved during them; then
            // every heart is lost: the heart gate must not block free play.
            appRoot.DevSetTutorialsSeen(true);
            appRoot.DismissMapArrivals();
            var session = appRoot.Session;
            while (session.HeartCount > 0)
            {
                Assert.IsTrue(session.TryStartLevel(1));
                session.RecordLoss(1);
            }

            yield return null;
            var state = session.State;
            var saved = storage.GetString(SaveKeys.MetaState);
            var mapScroll = appRoot.Map.ScrollPosition;
            var shownCurrent = appRoot.Map.ShownCurrentLevel;
            Assert.AreEqual(1, session.CurrentLevel);
            Assert.Greater(winLevel, session.CurrentLevel, "a level past the current one");

            yield return OpenLevelSelect(appRoot);
            var frames = 0;
            appRoot.TapLevelSelectNode(winLevel);
            GameBootstrap bootstrap = null;
            yield return WaitForLevel(appRoot, winLevel, b => bootstrap = b);
            Assert.AreEqual(LevelMode.FreePlay, appRoot.Request.Mode);
            Assert.IsTrue(bootstrap.IsFreePlayTagShown, "the level screen says free play");
            Assert.IsTrue(bootstrap.BoosterStrip.IsFreePlay, "the free booster set, not the inventory");
            Assert.AreEqual(0, session.HeartCount, "started with no heart");

            var script = RecordAuto(bootstrap.Level, bootstrap.Config);
            bootstrap.Restart();
            var driver = bootstrap.Driver;
            driver.SetScript(script);
            Time.captureDeltaTime = (float)SimConfig.DefaultMaxStepsPerFrame / bootstrap.Config.TicksPerSecond;
            while (bootstrap.TopDialog != ScreenId.FreePlayWin && frames < MaxFrames)
            {
                frames++;
                yield return null;
            }

            Time.captureDeltaTime = savedCaptureDeltaTime;
            Assert.AreEqual(SimPhase.Won, driver.Sim.State.Phase);
            Assert.AreEqual(ScreenId.FreePlayWin, bootstrap.TopDialog, "the free play win card, not the win screen");
            Assert.AreEqual(FreePlayResultPresenter.CompleteText, bootstrap.FreePlayView.SubtitleText);
            AssertUnchanged(appRoot, state, saved, "after the win");

            bootstrap.PressFreePlayLevelSelect();
            yield return WaitForMap(appRoot);
            Assert.AreEqual(ScreenId.LevelSelect, appRoot.TopScreen, "back on Level Select, not the bare map");
            Assert.AreEqual(mapScroll, appRoot.Map.ScrollPosition, "the map did not re-centre");
            Assert.IsFalse(appRoot.Map.IsMarkerMoving, "the map did not walk");
            Assert.AreEqual(shownCurrent, appRoot.Map.ShownCurrentLevel);
            AssertUnchanged(appRoot, state, saved, "back on Level Select");

            // The loss: launches only until "Out of space", which free play ends with its loss card at once.
            yield return WaitNotBusy(appRoot);
            appRoot.TapLevelSelectNode(OverflowLevel);
            yield return WaitForLevel(appRoot, OverflowLevel, b => bootstrap = b);
            script = RecordOverflow(bootstrap.Level, bootstrap.Config);
            bootstrap.Restart();
            driver = bootstrap.Driver;
            driver.SetScript(script);
            Time.captureDeltaTime = (float)SimConfig.DefaultMaxStepsPerFrame / bootstrap.Config.TicksPerSecond;
            var isOfferSeen = false;
            frames = 0;
            while (bootstrap.TopDialog != ScreenId.FreePlayLoss && frames < MaxFrames)
            {
                frames++;
                isOfferSeen |= bootstrap.TopDialog == ScreenId.ContinueOffer || bootstrap.TopDialog == ScreenId.LossWarning;
                yield return null;
            }

            Time.captureDeltaTime = savedCaptureDeltaTime;
            Assert.AreEqual(ScreenId.FreePlayLoss, bootstrap.TopDialog, "the free play loss card");
            Assert.IsFalse(isOfferSeen, "no continue offer and no loss warning in free play");
            Assert.AreEqual(FreePlayResultPresenter.FailedText, bootstrap.FreePlayView.SubtitleText);
            AssertUnchanged(appRoot, state, saved, "after the loss");

            bootstrap.PressFreePlayLevelSelect();
            yield return WaitForMap(appRoot);
            Assert.AreEqual(ScreenId.LevelSelect, appRoot.TopScreen);
            Assert.AreEqual(mapScroll, appRoot.Map.ScrollPosition);
            AssertUnchanged(appRoot, state, saved, "at the end");
            Assert.AreEqual(0, session.HeartCount);
            Assert.AreEqual(1, session.CurrentLevel);
        }

        // Module 50 follow-up: Next level loads level + 1 in place in the same Game scene, so a camera renders on every
        // frame of the change; the new level runs in free play with its own context; the save is unchanged.
        [UnityTest]
        public IEnumerator FreePlay_NextLevel_InPlaceCameraEveryFrameSaveUnchanged()
        {
            var appRoot = Object.FindAnyObjectByType<AppRoot>();
            Assert.IsNotNull(appRoot);
            var simConfig = Resources.Load<SimConfig>(SimConfigResource);
            var winLevel = FindAutoWin(appRoot, simConfig.ToData());
            appRoot.DevSetTutorialsSeen(true);
            appRoot.DismissMapArrivals();
            yield return null;
            var state = appRoot.Session.State;
            var saved = storage.GetString(SaveKeys.MetaState);

            yield return OpenLevelSelect(appRoot);
            appRoot.TapLevelSelectNode(winLevel);
            GameBootstrap bootstrap = null;
            yield return WaitForLevel(appRoot, winLevel, b => bootstrap = b);
            var script = RecordAuto(bootstrap.Level, bootstrap.Config);
            bootstrap.Restart();
            bootstrap.Driver.SetScript(script);
            Time.captureDeltaTime = (float)SimConfig.DefaultMaxStepsPerFrame / bootstrap.Config.TicksPerSecond;
            var frames = 0;
            while (bootstrap.TopDialog != ScreenId.FreePlayWin && frames < MaxFrames)
            {
                frames++;
                yield return null;
            }

            Time.captureDeltaTime = savedCaptureDeltaTime;
            Assert.AreEqual(ScreenId.FreePlayWin, bootstrap.TopDialog);
            Assert.IsTrue(bootstrap.FreePlayView.IsMainShown, "Next level shows below the last level");
            var next = winLevel + 1;

            bootstrap.PressFreePlayMain();

            Assert.AreEqual(CampaignLevels.IdOf(next), bootstrap.Level.Id, "the next level is loaded at once, in the same Game scene");
            Assert.AreEqual(LevelMode.FreePlay, appRoot.Request.Mode);
            Assert.AreEqual(next, appRoot.Request.Level, "the host runs the next level's request");
            for (var i = 0; i < ChangeFrames; i++)
            {
                Assert.Greater(Camera.allCamerasCount, 0, $"frame {i} of the change: a camera renders");
                Assert.IsTrue(appRoot.IsInLevel, "the Game scene stayed loaded");
                Assert.AreSame(bootstrap, Object.FindAnyObjectByType<GameBootstrap>(), "the same Game scene");
                yield return null;
            }

            Assert.IsTrue(bootstrap.Driver.IsRunning, "the next level plays");
            Assert.IsTrue(bootstrap.IsFreePlayTagShown, "the Free play tag");
            Assert.IsTrue(bootstrap.BoosterStrip.IsFreePlay, "the free booster set at the next level's unlocks");
            Assert.AreEqual(ScreenId.Level, bootstrap.TopDialog, "the win card is gone");
            Assert.AreEqual("Level " + next, bootstrap.Hud.LevelLabelText.text);
            AssertUnchanged(appRoot, state, saved, "after Next level");
        }

        [UnityTest]
        public IEnumerator FreePlay_PauseLevelSelect_BackOnLevelSelectSaveUnchanged()
        {
            var appRoot = Object.FindAnyObjectByType<AppRoot>();
            Assert.IsNotNull(appRoot);
            appRoot.DevSetTutorialsSeen(true);
            appRoot.DismissMapArrivals();
            yield return null;
            var state = appRoot.Session.State;
            var saved = storage.GetString(SaveKeys.MetaState);

            yield return OpenLevelSelect(appRoot);
            appRoot.TapLevelSelectNode(PauseLevel);
            GameBootstrap bootstrap = null;
            yield return WaitForLevel(appRoot, PauseLevel, b => bootstrap = b);
            Assert.IsTrue(bootstrap.PressPause());
            Assert.AreEqual(ScreenId.Pause, bootstrap.TopDialog);
            Assert.AreEqual(PausePresenter.LevelSelectLabel, PausePresenter.ForLevel(LevelRun.FreePlay, "1", 0.05f).ReturnLabel);
            bootstrap.PressPauseReturn();
            Assert.AreNotEqual(ScreenId.LossWarning, bootstrap.TopDialog, "no loss warning: nothing is lost");
            yield return WaitForMap(appRoot);

            Assert.AreEqual(ScreenId.LevelSelect, appRoot.TopScreen);
            AssertUnchanged(appRoot, state, saved, "after Pause > Level Select");
        }

        private void AssertUnchanged(AppRoot appRoot, LoopBlast.Platform.MetaState state, string saved, string when)
        {
            Assert.AreSame(state, appRoot.Session.State, $"{when}: no meta write at all");
            Assert.AreEqual(saved, storage.GetString(SaveKeys.MetaState), $"{when}: the saved MetaState is byte-identical");
            Assert.AreEqual(LoopBlast.Platform.MetaState.NoPendingAttempt, appRoot.Session.State.PendingAttempt, $"{when}: no pending attempt");
        }

        private static IEnumerator OpenLevelSelect(AppRoot appRoot)
        {
            appRoot.PressSettings();
            Assert.AreEqual(ScreenId.Settings, appRoot.TopScreen);
            Assert.IsTrue(appRoot.SettingsView.LevelSelectButton.Root.gameObject.activeSelf, "Level Select shows in Settings");
            yield return null;
            appRoot.PressLevelSelect();
            Assert.AreEqual(ScreenId.LevelSelect, appRoot.TopScreen, "Level Select opens over Settings");
            yield return WaitNotBusy(appRoot);
        }

        private static IEnumerator WaitNotBusy(AppRoot appRoot)
        {
            var frames = 0;
            while (appRoot.LevelSelectView.IsBusy && frames < MaxFrames)
            {
                frames++;
                yield return null;
            }

            Assert.IsFalse(appRoot.LevelSelectView.IsBusy, "Level Select finished coming in");
        }

        private static IEnumerator WaitForLevel(AppRoot appRoot, int level, System.Action<GameBootstrap> found)
        {
            var frames = 0;
            GameBootstrap bootstrap = null;
            while ((bootstrap == null || bootstrap.Driver == null) && frames < MaxFrames)
            {
                frames++;
                yield return null;
                bootstrap = appRoot.IsInLevel ? Object.FindAnyObjectByType<GameBootstrap>() : null;
            }

            Assert.IsNotNull(bootstrap?.Driver, $"free play level {level} started");
            Assert.AreEqual(CampaignLevels.IdOf(level), bootstrap.Level.Id);
            found(bootstrap);
        }

        private static IEnumerator WaitForMap(AppRoot appRoot)
        {
            var frames = 0;
            while (appRoot.IsInLevel && frames < MaxFrames)
            {
                frames++;
                yield return null;
            }

            Assert.IsFalse(appRoot.IsInLevel, "the Game scene unloaded");
            yield return null;
        }

        // The first candidate the Auto rule wins on a headless Sim. A level with forced tutorial steps is skipped: its win
        // saves the steps as done, which free play may do (seen flags), but this test compares the whole save byte for byte.
        private static int FindAutoWin(AppRoot appRoot, SimConfigData config)
        {
            var schedule = appRoot.Session.Schedule;
            var script = TutorialScriptLoader.Load(schedule, appRoot.UiConfig);
            for (var level = FirstWinCandidate; level <= LastWinCandidate; level++)
            {
                if (level == OverflowLevel || script.TutorialAt(schedule, level) != null)
                {
                    continue;
                }

                if (TryRecordAuto(LevelLoader.Load(CampaignLevels.IdOf(level)), config, out _))
                {
                    return level;
                }
            }

            Assert.Fail($"the Auto rule wins none of levels {FirstWinCandidate} to {LastWinCandidate}");
            return 0;
        }

        private static List<(int Tick, SimInput Input)> RecordAuto(LevelData level, SimConfigData config)
        {
            Assert.IsTrue(TryRecordAuto(level, config, out var script), $"the recording wins {level.Id}");
            return script;
        }

        // Plays level on a headless Sim with the Auto rule; true when it is won, with every input and its tick.
        private static bool TryRecordAuto(LevelData level, SimConfigData config, out List<(int Tick, SimInput Input)> script)
        {
            var sim = new Sim(level, config);
            var rule = new AutoplayRule();
            script = new List<(int Tick, SimInput Input)>();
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

            return sim.State.Phase == SimPhase.Won;
        }

        // Plays level on a headless Sim launching from the Queue only until "Out of space".
        private static List<(int Tick, SimInput Input)> RecordOverflow(LevelData level, SimConfigData config)
        {
            var sim = new Sim(level, config);
            var script = new List<(int Tick, SimInput Input)>();
            var inputs = new List<SimInput>();
            var maxTicks = config.TicksPerSecond * RecordSeconds;
            while (sim.State.Phase != SimPhase.Lost && sim.State.Phase != SimPhase.Won && sim.State.Tick < maxTicks)
            {
                inputs.Clear();
                if (sim.State.FreeTrays > 0)
                {
                    for (var column = 0; column < sim.State.Queue.ColumnCount; column++)
                    {
                        if (sim.State.Queue.IsFrontGroupLaunchable(column) && sim.State.Queue.FrontGroup(column).Count <= sim.State.FreeTrays)
                        {
                            var input = SimInput.LaunchFromQueue(column);
                            script.Add((sim.State.Tick, input));
                            inputs.Add(input);
                            break;
                        }
                    }
                }

                sim.Step(inputs);
            }

            Assert.AreEqual(LossReason.SlotOverflow, sim.State.LossReason, $"{level.Id} fills the Slots with launches only");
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
