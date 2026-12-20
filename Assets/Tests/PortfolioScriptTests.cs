using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.EditorTools.Capture;
using LoopBlast.Simulation;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 51: the recorded run behind the portfolio's play shots, on the shipped level 39 with the capture config's
    /// default values. A level or rule change that spoils a shot's moment fails here, before a capture run does.
    /// </summary>
    public sealed class PortfolioScriptTests
    {
        private const string LevelName = "level_039";
        private const int Seed = 97472;
        private const int Percent = 3;
        private const int LevelShotTick = 705;
        private const int FinaleShotTicks = 50;
        private const int SuperBotUseTick = 480;
        private const int SuperBotColor = 1;

        private LevelData level;
        private SimConfigData config;
        private PortfolioScript script;

        [OneTimeSetUp]
        public void SetUp()
        {
            level = SimTestHelpers.ShippedLevel(LevelName);
            config = SimTestHelpers.Config;
            Assert.IsTrue(PortfolioScript.TryRecord(level, config, Seed, Percent, out script, out var error), error);
        }

        [Test]
        public void TryRecord_Twice_SameInputs()
        {
            Assert.IsTrue(PortfolioScript.TryRecord(level, config, Seed, Percent, out var again, out _));
            CollectionAssert.AreEqual(script.Inputs, again.Inputs);
            Assert.AreEqual(script.FinaleTick, again.FinaleTick);
            Assert.AreEqual(script.WonTick, again.WonTick);
        }

        [Test]
        public void LevelShot_MiddleOfPlay()
        {
            var state = StateAt(LevelShotTick);
            var total = new Sim(level, config).State.BoardView.TotalCubeCount;
            Assert.AreEqual(SimPhase.Normal, state.Phase);
            Assert.Less(state.BoardView.TotalCubeCount, total, "partly cleared");
            Assert.Greater(state.BoardView.TotalCubeCount, total / 4, "not nearly empty");
            Assert.GreaterOrEqual(state.TrayCount - state.FreeTrays, 3, "several robots on the track");
            Assert.Less(state.FreeSlots, state.SlotCount, "a Slot is used");
            Assert.Greater(state.FreeSlots, 0, "a Slot is free");
        }

        [Test]
        public void FinaleShot_InTheFinaleWithThePictureStanding()
        {
            var tick = script.FinaleTick + FinaleShotTicks;
            Assert.Less(tick, script.WonTick);
            var state = StateAt(tick);
            Assert.AreEqual(SimPhase.Finale, state.Phase);
            Assert.GreaterOrEqual(state.BoardView.TotalCubeCount, 50);
        }

        [Test]
        public void SuperBotShot_UseIsAccepted()
        {
            var sim = SimAt(SuperBotUseTick);
            var isUsed = false;
            foreach (var simEvent in sim.Step(new[] { SimInput.UseSuperShooter(new ColorId(SuperBotColor)) }))
            {
                isUsed |= simEvent is SuperShooterUsed;
            }

            Assert.IsTrue(isUsed);
        }

        private SimState StateAt(int tick) => SimAt(tick).State;

        private Sim SimAt(int tick)
        {
            var sim = new Sim(level, config);
            var inputs = new List<SimInput>();
            var next = 0;
            while (sim.State.Tick < tick)
            {
                inputs.Clear();
                while (next < script.Inputs.Count && script.Inputs[next].Tick == sim.State.Tick)
                {
                    inputs.Add(script.Inputs[next++].Input);
                }

                sim.Step(inputs);
            }

            return sim;
        }
    }
}
