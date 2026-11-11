using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Runtime;
using LoopBlast.Simulation;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 32 (D66: any open dialog pauses the level): while SimDriver is paused no tick runs and the frame clock
    /// banks no time, so a run paused anywhere, for any wall time, ends with exactly the event list and the Won tick
    /// of the same run without the pause (I4). Paused here: mid-level, in the Finale, and with a booster mode open
    /// (a Hand pick chosen but not yet sent).
    /// </summary>
    public sealed class SimDriverPauseTests
    {
        private const int MaxTicks = 60 * 600;
        private const int PausedFrames = 300;
        private const double PausedFrameSeconds = 0.1;

        private sealed class EventLog : ISimEventSink
        {
            public readonly List<SimEvent> Events = new List<SimEvent>();

            public void Handle(SimEvent simEvent) => Events.Add(simEvent);
        }

        [Test]
        public void Pause_MidLevel_NoTicksAndTheSameEventsAsWithoutPause()
        {
            var script = Record(SimTestHelpers.Level001(), -1, out var wonTick);
            var plain = Run(script, -1);
            var paused = Run(script, wonTick / 2);

            Assert.AreEqual(SimPhase.Won, plain.Phase);
            Assert.AreEqual(wonTick, plain.EndTick);
            Assert.AreEqual(plain.EndTick, paused.EndTick, "Won on the same tick");
            CollectionAssert.AreEqual(plain.Log.Events, paused.Log.Events, "the same events, in order");
        }

        [Test]
        public void Pause_InTheFinale_TheSameEventsAsWithoutPause()
        {
            var script = Record(SimTestHelpers.Level001(), -1, out _);
            var plain = Run(script, -1);
            var finaleTick = -1;
            foreach (var e in plain.Log.Events)
            {
                if (e is FinaleEntered finale)
                {
                    finaleTick = finale.Tick;
                    break;
                }
            }

            Assert.Greater(finaleTick, 0, "level_001 reaches the Finale");
            var paused = Run(script, finaleTick + 5);

            Assert.AreEqual(plain.EndTick, paused.EndTick);
            CollectionAssert.AreEqual(plain.Log.Events, paused.Log.Events);
        }

        // The view opens Hand (a booster mode) without telling the simulation; the pick is sent later. Pausing while
        // the mode is open must not move the pick's tick or anything after it.
        [Test]
        public void Pause_WithABoosterModeOpen_TheSameEventsAsWithoutPause()
        {
            var level = SimTestHelpers.Level001();
            var handTick = SimTestHelpers.Config.TicksPerSecond * 2;
            var script = Record(level, handTick, out _);
            var plain = Run(script, -1);
            var paused = Run(script, handTick - 3);

            var hasHandEvent = false;
            foreach (var e in plain.Log.Events)
            {
                hasHandEvent |= e.Tick == handTick && (e is HandUsed || e is InputRejected);
            }

            Assert.IsTrue(hasHandEvent, "the Hand pick reached the simulation on its tick");
            Assert.AreEqual(plain.EndTick, paused.EndTick);
            CollectionAssert.AreEqual(plain.Log.Events, paused.Log.Events);
        }

        [Test]
        public void Paused_AdvanceRunsNoTickAndKeepsTheAlpha()
        {
            var level = SimTestHelpers.Level001();
            var config = SimTestHelpers.Config;
            var log = new EventLog();
            var driver = new SimDriver(log, SimConfig.DefaultMaxStepsPerFrame);
            driver.Reset(new Sim(level, config));
            var tickSeconds = 1.0 / config.TicksPerSecond;
            driver.Advance(tickSeconds * 2.5);
            var tick = driver.Sim.State.Tick;
            var alpha = driver.Alpha;
            var events = log.Events.Count;

            driver.SetPaused(true);
            for (var i = 0; i < PausedFrames; i++)
            {
                driver.Advance(PausedFrameSeconds);
            }

            Assert.IsTrue(driver.IsPaused);
            Assert.AreEqual(tick, driver.Sim.State.Tick, "no tick while paused");
            Assert.AreEqual(alpha, driver.Alpha, "the clock banked nothing: Bots keep their pose");
            Assert.AreEqual(events, log.Events.Count);

            driver.SetPaused(false);
            driver.Advance(tickSeconds);
            Assert.AreEqual(tick + 1, driver.Sim.State.Tick, "one frame of a tick after resuming runs one tick, not thirty seconds of them");
        }

        // Module 33: the continue offer's Continue resumes a lost level; the continue lands on the tick after the
        // loss, as in a headless run, and the level plays on.
        [Test]
        public void Continue_AfterOverflowLoss_RunsAgainFromTheNextTick()
        {
            var config = SimTestHelpers.Config;
            var log = new EventLog();
            var driver = new SimDriver(log, SimConfig.DefaultMaxStepsPerFrame);
            driver.Reset(new Sim(ContinueTestHelpers.SixInOneColumn(), config));
            var tickSeconds = 1.0 / config.TicksPerSecond;
            Assert.IsFalse(driver.Continue(), "nothing to continue while running");
            for (var i = 0; i < 5; i++)
            {
                driver.Enqueue(SimInput.LaunchFromQueue(0));
            }

            var isSixthLaunched = false;
            while (driver.IsRunning && driver.Sim.State.Tick < MaxTicks)
            {
                if (!isSixthLaunched && driver.Sim.State.FreeSlots == 0)
                {
                    driver.Enqueue(SimInput.LaunchFromQueue(0));
                    isSixthLaunched = true;
                }

                driver.Advance(tickSeconds);
            }

            Assert.AreEqual(SimPhase.Lost, driver.Sim.State.Phase);
            var continueTick = driver.Sim.State.Tick;
            driver.Advance(tickSeconds * 10);
            Assert.AreEqual(continueTick, driver.Sim.State.Tick, "stopped until the continue");

            Assert.IsTrue(driver.Continue());
            driver.Advance(tickSeconds);

            Assert.IsTrue(driver.IsRunning);
            Assert.AreEqual(continueTick + 1, driver.Sim.State.Tick);
            Assert.IsTrue(log.Events.Exists(e => e is ContinueApplied applied && applied.Tick == continueTick && applied.ContinueNumber == 1));
            Assert.IsTrue(driver.Sim.State.IsTemporaryRowOpen);
            Assert.IsFalse(driver.Continue(), "running again: nothing to continue");
        }

        // A restart keeps the pause state: the dialogs own it, not the driver.
        [Test]
        public void Reset_KeepsThePauseState()
        {
            var driver = new SimDriver(new EventLog(), SimConfig.DefaultMaxStepsPerFrame);
            driver.Reset(new Sim(SimTestHelpers.Level001(), SimTestHelpers.Config));
            driver.SetPaused(true);

            driver.Reset(new Sim(SimTestHelpers.Level001(), SimTestHelpers.Config));

            Assert.IsTrue(driver.IsPaused);
        }

        private readonly struct RunResult
        {
            public RunResult(EventLog log, int endTick, SimPhase phase)
            {
                Log = log;
                EndTick = endTick;
                Phase = phase;
            }

            public EventLog Log { get; }

            public int EndTick { get; }

            public SimPhase Phase { get; }
        }

        // Drives the level frame by frame (one tick per frame), the recorded inputs queued for their ticks; with
        // pauseAtTick >= 0, the driver is paused at that tick for PausedFrames long frames, then resumed.
        private static RunResult Run(List<(int Tick, SimInput Input)> script, int pauseAtTick)
        {
            var config = SimTestHelpers.Config;
            var log = new EventLog();
            var driver = new SimDriver(log, SimConfig.DefaultMaxStepsPerFrame);
            var sim = new Sim(SimTestHelpers.Level001(), config);
            driver.Reset(sim);
            foreach (var e in sim.InitialEvents)
            {
                log.Handle(e);
            }

            var tickSeconds = 1.0 / config.TicksPerSecond;
            var next = 0;
            var hasPaused = false;
            while (driver.IsRunning && driver.Sim.State.Tick < MaxTicks)
            {
                var tick = driver.Sim.State.Tick;
                if (!hasPaused && tick == pauseAtTick)
                {
                    hasPaused = true;
                    driver.SetPaused(true);
                    for (var i = 0; i < PausedFrames; i++)
                    {
                        driver.Advance(PausedFrameSeconds);
                    }

                    Assert.AreEqual(tick, driver.Sim.State.Tick, "no tick while paused");
                    driver.SetPaused(false);
                }

                while (next < script.Count && script[next].Tick == tick)
                {
                    driver.Enqueue(script[next].Input);
                    next++;
                }

                driver.Advance(tickSeconds);
            }

            if (pauseAtTick >= 0)
            {
                Assert.IsTrue(hasPaused, "the run reached the pause tick");
            }

            return new RunResult(log, driver.Sim.State.Tick, driver.Sim.State.Phase);
        }

        // Plays the level headless with the Auto rule until Won; with handTick >= 0 a Hand pick of the second row of
        // column 0 is added on that tick. Returns every input with its tick.
        private static List<(int Tick, SimInput Input)> Record(LevelData level, int handTick, out int wonTick)
        {
            var sim = new Sim(level, SimTestHelpers.Config);
            var rule = new AutoplayRule();
            var script = new List<(int Tick, SimInput Input)>();
            var inputs = new List<SimInput>();
            while (sim.State.Phase != SimPhase.Won && sim.State.Phase != SimPhase.Lost && sim.State.Tick < MaxTicks)
            {
                inputs.Clear();
                if (sim.State.Tick == handTick)
                {
                    var hand = SimInput.UseHand(0, 1);
                    script.Add((sim.State.Tick, hand));
                    inputs.Add(hand);
                }
                else if (rule.TryChoose(sim.State, out var input))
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
