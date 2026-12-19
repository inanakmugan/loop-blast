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
    /// Module 49 (D84): the Super bot flight in the real Game scene on level_001 (a direct run, so the D34
    /// development booster counts apply). Super Shooter is used through the view exactly as the booster button and
    /// the colour pick do. Checks: level taps and boosters are refused from the pick until the flight ends and no
    /// tick runs meanwhile; the flight lasts the configured total within one frame; at its end every Cube of the
    /// Color is gone from the Board view and every other Cube is still drawn; the Color's Shooters follow D40; and
    /// every event the scene's simulation produced equals a headless run of the same timed input. Any error log
    /// fails it. Statics it touches are restored. Unity only; not in the CI list.
    /// </summary>
    public sealed class SuperBotSmokeTests
    {
        private const string SceneName = "Game";
        private const string LevelId = "level_001";
        private const string EmptySceneName = "LoopBlastSuperBotTestEmpty";
        private const float FrameSeconds = 1f / 60f;

        // Frames before the pick, so the level has run a little; and safety caps for every wait.
        private const int WarmUpFrames = 10;
        private const int MaxFrames = 600;
        private const int AfterFlightFrames = 10;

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
        public IEnumerator SuperShooter_Level001_FlightHoldsInputClearsTheColorAndKeepsTheEventList()
        {
            var bootstrap = Object.FindAnyObjectByType<GameBootstrap>();
            Assert.IsNotNull(bootstrap, "the Game scene has its GameBootstrap");
            Assert.AreEqual(LevelId, bootstrap.Level.Id);
            bootstrap.Restart();
            var driver = bootstrap.Driver;
            var view = bootstrap.View;
            var recorded = new List<SimEvent>();
            driver.SetRecorder(recorded);
            Time.captureDeltaTime = FrameSeconds;
            var effects = Resources.Load<EffectsConfig>("EffectsConfig");
            Assert.IsNotNull(effects, "Assets/Resources/EffectsConfig.asset");

            for (var i = 0; i < WarmUpFrames; i++)
            {
                yield return null;
            }

            // The booster button opens the colour pick; a tap on a Cube picks its Color and sends the use.
            Assert.IsFalse(view.TryPressBooster(BoosterKind.SuperShooter, out _), "Super Shooter opens a mode and sends nothing yet");
            Assert.AreEqual(BoosterMode.ColorPick, view.Mode);
            var cell = FirstCube(driver.Sim.State.BoardView);
            var color = driver.Sim.State.BoardView[cell.X, cell.Y].Value;
            Assert.IsTrue(view.TryPickCell(cell.X, cell.Y, out var use));
            driver.Enqueue(use);
            Assert.IsTrue(view.IsInputHeld, "input is held from the colour pick");
            Assert.IsFalse(bootstrap.PressGameplayTap(TapKind.Column, 0), "a Queue tap is refused while the pick waits");

            var frames = 0;
            while (!view.IsFlightPlaying && frames < MaxFrames)
            {
                frames++;
                yield return null;
            }

            Assert.IsTrue(view.IsFlightPlaying, "the flight started");
            var useTick = driver.Sim.State.Tick;

            // The flight: no tick runs, every level tap and booster is refused. Module 50 device fixes: the jet plays
            // through it, at full level in the middle of the sweep.
            var sound = bootstrap.Sound;
            var jetCue = Resources.Load<SoundConfig>("SoundConfig").Cue(SoundCue.SuperShooter);
            var midSweep = effects.SuperBotLaunchSeconds + effects.SuperBotSweepSeconds / 2f;
            var isJetHeardMidSweep = false;
            var flightFrames = 0;
            while (view.IsFlightPlaying && flightFrames < MaxFrames)
            {
                Assert.IsTrue(sound.IsJetPlaying, "the jet plays through the flight");
                if (!isJetHeardMidSweep && (flightFrames + 1) * FrameSeconds >= midSweep)
                {
                    isJetHeardMidSweep = true;
                    Assert.AreEqual(jetCue.Volume * sound.EffectsVolume, sound.JetVolume, 1e-4f, "full level mid-sweep");
                }

                Assert.AreEqual(useTick, driver.Sim.State.Tick, "no tick runs during the flight");
                Assert.IsTrue(view.IsInputHeld);
                Assert.IsFalse(bootstrap.PressGameplayTap(TapKind.Column, 0), "a Queue tap is refused during the flight");
                Assert.IsFalse(bootstrap.PressGameplayTap(TapKind.Slot, 0), "a Slot tap is refused during the flight");
                Assert.IsFalse(bootstrap.UseBooster(BoosterKind.AddTray), "a booster is refused during the flight");
                Assert.IsFalse(bootstrap.PressPause(), "pause is refused during the flight");
                flightFrames++;
                yield return null;
            }

            Assert.IsFalse(view.IsFlightPlaying, $"the flight ended within {MaxFrames} frames");
            Assert.IsTrue(isJetHeardMidSweep, "the flight reached the middle of its sweep");
            Assert.IsFalse(sound.IsJetPlaying, "the jet stops with the flight");
            Assert.AreEqual(0f, sound.JetVolume);

            // The launch frame advanced one frame too; the flight lasts the total within one frame.
            var flightSeconds = (flightFrames + 1) * FrameSeconds;
            Assert.GreaterOrEqual(flightSeconds, effects.SuperBotTotalSeconds - 1e-4f);
            Assert.LessOrEqual(flightSeconds, effects.SuperBotTotalSeconds + FrameSeconds + 1e-4f);
            Assert.IsFalse(view.IsInputHeld, "input is back after the flight");

            // The Board: every Cube of the Color is gone and every other Cube is still drawn.
            var board = driver.Sim.State.BoardView;
            for (var x = 0; x < board.Width; x++)
            {
                for (var y = 0; y < board.Height; y++)
                {
                    var held = board[x, y];
                    Assert.IsFalse(held.HasValue && held.Value == color, $"a Cube of the Color is left at ({x}, {y})");
                    Assert.AreEqual(held.HasValue, view.Board.IsCubeShown(x, y), $"Cube drawn at ({x}, {y}) matches the simulation");
                }
            }

            // D40: no Shooter of the Color has Ammo left, and none waits at the front of the Queue.
            var queue = driver.Sim.State.Queue;
            foreach (var entry in queue.Entries)
            {
                if (!entry.IsHammer && entry.Shooter.Color == color)
                {
                    Assert.AreEqual(0, entry.Ammo, $"entry {entry.Id} of the Color keeps 0 Ammo");
                }
            }

            for (var column = 0; column < queue.ColumnCount; column++)
            {
                var front = queue.Front(column);
                Assert.IsTrue(front == null || front.Shooter.Color != color, $"a 0-Ammo front entry of the Color vanished in column {column}");
            }

            // The level runs on.
            for (var i = 0; i < AfterFlightFrames; i++)
            {
                yield return null;
            }

            Assert.Greater(driver.Sim.State.Tick, useTick, "ticks run again after the flight");

            // The same timed input on a headless Sim gives the same events, tick by tick.
            var useEventTick = SuperShooterTick(recorded);
            var expected = Headless(bootstrap.Level, bootstrap.Config, use, useEventTick, driver.Sim.State.Tick);
            Assert.AreEqual(expected.Count, recorded.Count, "the scene routed as many events as the headless run produced");
            for (var i = 0; i < expected.Count; i++)
            {
                Assert.AreEqual(expected[i], recorded[i], $"event {i}");
            }

            driver.SetRecorder(null);
        }

        private static Coord FirstCube(BoardView board)
        {
            for (var y = board.Height - 1; y >= 0; y--)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    if (board[x, y].HasValue && !board.IsHidden(x, y))
                    {
                        return new Coord(x, y);
                    }
                }
            }

            Assert.Fail("level_001 has a Cube");
            return default;
        }

        private static int SuperShooterTick(List<SimEvent> events)
        {
            foreach (var simEvent in events)
            {
                if (simEvent is SuperShooterUsed used)
                {
                    return used.Tick;
                }
            }

            Assert.Fail("the use was accepted");
            return -1;
        }

        // Steps a fresh Sim up to endTick with the use applied on useTick, and returns every event in order.
        private static List<SimEvent> Headless(LevelData level, SimConfigData config, SimInput use, int useTick, int endTick)
        {
            var sim = new Sim(level, config);
            var events = new List<SimEvent>();
            var inputs = new List<SimInput>();
            while (sim.State.Tick < endTick)
            {
                inputs.Clear();
                if (sim.State.Tick == useTick)
                {
                    inputs.Add(use);
                }

                var step = sim.Step(inputs);
                for (var i = 0; i < step.Count; i++)
                {
                    events.Add(step[i]);
                }
            }

            return events;
        }
    }
}
