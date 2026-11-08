using System.Collections;
using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Runtime;
using LoopBlast.Simulation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace LoopBlast.PlayModeTests
{
    /// <summary>
    /// The Play Mode smoke test (ARCHITECTURE 9, Module 30): the real Game scene
    /// starts level_001 and plays a recorded input list to Won in accelerated
    /// time. Any Debug.LogError, LogException or unhandled exception during the
    /// test fails it (the Test Framework's LogScope; nothing ignores failing
    /// messages). The input list is recorded at setup by running a headless Sim
    /// of the same level and configuration with the dev Auto rule
    /// (<see cref="AutoplayRule"/>), then replayed through the scene's driver
    /// tick by tick (SimDriver.SetScript), so the scene must reach Won on the
    /// same tick. Every static it touches (Time.captureDeltaTime, the Editor's
    /// level selection in SessionState) is restored, so it passes when run again
    /// in the same session. Unity only; not in the CI list.
    /// </summary>
    public sealed class GameSmokeTests
    {
        private const string SceneName = "Game";
        private const string LevelId = "level_001";
        private const string EmptySceneName = "LoopBlastSmokeTestEmpty";

        // Headless recording budget: ten minutes of game time, the solver's tick budget.
        private const int RecordSeconds = 600;

        // Frames the scene may take: 105 are needed at 4 ticks a frame; the rest is a safety margin.
        private const int MaxFrames = 3000;

        private float savedCaptureDeltaTime;
#if UNITY_EDITOR
        private string savedOverride;
        private bool savedPicker;
#endif

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            savedCaptureDeltaTime = Time.captureDeltaTime;
#if UNITY_EDITOR
            // Loop Blast > Dev > Play Level... may have left an override or the level list flag: the scene must start
            // its own level_001.
            savedOverride = SessionState.GetString(LevelSelection.EditorOverrideKey, string.Empty);
            savedPicker = SessionState.GetBool(LevelSelection.EditorPickerKey, false);
            SessionState.EraseString(LevelSelection.EditorOverrideKey);
            SessionState.EraseBool(LevelSelection.EditorPickerKey);
#endif
            var load = SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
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
#if UNITY_EDITOR
            if (string.IsNullOrEmpty(savedOverride))
            {
                SessionState.EraseString(LevelSelection.EditorOverrideKey);
            }
            else
            {
                SessionState.SetString(LevelSelection.EditorOverrideKey, savedOverride);
            }

            if (savedPicker)
            {
                SessionState.SetBool(LevelSelection.EditorPickerKey, true);
            }
            else
            {
                SessionState.EraseBool(LevelSelection.EditorPickerKey);
            }
#endif

            // Unloading the Game scene destroys GameBootstrap: its OnDestroy disposes the view, the sound and the
            // SpriteLibrary, so a second run starts clean.
            var game = SceneManager.GetSceneByName(SceneName);
            if (game.IsValid() && game.isLoaded)
            {
                var empty = SceneManager.CreateScene(EmptySceneName);
                SceneManager.SetActiveScene(empty);
                var unload = SceneManager.UnloadSceneAsync(game);
                while (unload != null && !unload.isDone)
                {
                    yield return null;
                }
            }
        }

        [UnityTest]
        public IEnumerator Level001_RecordedInputs_ReachesWonOnTheRecordedTickWithoutErrors()
        {
            var bootstrap = Object.FindAnyObjectByType<GameBootstrap>();
            Assert.IsNotNull(bootstrap, "the Game scene has its GameBootstrap");
            Assert.IsNotNull(bootstrap.Driver, "a level started");
            Assert.AreEqual(LevelId, bootstrap.Level.Id);

            var script = Record(bootstrap.Level, bootstrap.Config, out var wonTick);
            bootstrap.Restart();
            var driver = bootstrap.Driver;
            driver.SetScript(script);

            // Every frame is MaxStepsPerFrame ticks of game time, so nothing is dropped and frames run as fast as the
            // Editor draws them.
            Time.captureDeltaTime = (float)SimConfig.DefaultMaxStepsPerFrame / bootstrap.Config.TicksPerSecond;
            var frames = 0;
            while (driver.IsRunning && frames < MaxFrames)
            {
                frames++;
                yield return null;
            }

            Assert.IsFalse(driver.IsRunning, $"level_001 still running after {frames} frames");
            Assert.AreEqual(SimPhase.Won, driver.Sim.State.Phase);
            Assert.AreEqual(wonTick, driver.Sim.State.Tick, "the scene reached Won on the recorded tick");

            // The result overlay waits for the last shots; it must show without an error.
            while (!bootstrap.IsOverlayVisible && frames < MaxFrames)
            {
                frames++;
                yield return null;
            }

            Assert.IsTrue(bootstrap.IsOverlayVisible, "the Won overlay showed");
        }

        // Plays level on a headless Sim with the Auto rule until Won and returns every input with its tick; wonTick is
        // the tick count after the winning tick.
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
