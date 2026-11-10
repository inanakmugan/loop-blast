using System.Collections;
using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Runtime;
using LoopBlast.Simulation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LoopBlast.PlayModeTests
{
    /// <summary>
    /// The Module 31 smoke test: the Menu scene starts on the map at level 1,
    /// Play loads the Game scene additively with level_001, a recorded input list
    /// plays it to Won, Continue returns to the map, and level 2 is current with
    /// the win's coins credited. Any logged error fails it (LogScope). The saved
    /// data keys are copied aside before and put back after, in TearDown and,
    /// should TearDown not get to run, in OneTimeTearDown, so the owner's Editor
    /// progress survives a failure or a timeout. Unity only; not in the CI list.
    /// </summary>
    public sealed class MenuSmokeTests
    {
        private const string MenuSceneName = "Menu";
        private const string EmptySceneName = "LoopBlastMenuSmokeTestEmpty";
        private const int RecordSeconds = 600;
        private const int MaxFrames = 3000;
        private const int WinCoins = 40;
        private const int StartingCoins = 500;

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

            appRoot.PressPlay();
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

            while (!bootstrap.IsOverlayVisible && frames < MaxFrames)
            {
                frames++;
                yield return null;
            }

            Assert.IsTrue(bootstrap.IsOverlayVisible, "the win result showed");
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
            appRoot.PressPlay();
            GameBootstrap bootstrap = null;
            var frames = 0;
            while ((bootstrap == null || bootstrap.Driver == null) && frames < MaxFrames)
            {
                frames++;
                yield return null;
                bootstrap = Object.FindAnyObjectByType<GameBootstrap>();
            }

            Assert.IsNotNull(bootstrap?.Driver, "Play loaded the Game scene and started a level");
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
            Assert.IsTrue(bootstrap.PressPause(), "the pause button opens the pause panel");
            yield return null;
            Assert.IsTrue(bootstrap.IsPaused, "the open panel holds the level");
            Assert.AreEqual(LoopBlast.UI.ScreenId.Pause, bootstrap.TopDialog);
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

            Assert.IsFalse(bootstrap.IsPaused);
            Assert.AreEqual(SimPhase.Won, driver.Sim.State.Phase);
            Assert.AreEqual(wonTick, driver.Sim.State.Tick, "the pause moved nothing");
            while (!bootstrap.IsOverlayVisible && frames < MaxFrames)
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
