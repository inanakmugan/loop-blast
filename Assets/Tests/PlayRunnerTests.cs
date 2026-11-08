using System;
using System.Collections.Generic;
using LoopBlast.Simulation;
using LoopBlast.Solver;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    public sealed class PlayRunnerTests
    {
        private static IEnumerable<string> DefaultPolicyNames()
        {
            foreach (var policy in LevelSolver.DefaultPolicies())
            {
                yield return policy.Name;
            }
        }

        private static IPolicy DefaultPolicyNamed(string policyName)
        {
            foreach (var policy in LevelSolver.DefaultPolicies())
            {
                if (policy.Name == policyName)
                {
                    return policy;
                }
            }

            throw new ArgumentException($"No default policy '{policyName}'.", nameof(policyName));
        }

        // Taps the given inputs at the given ticks; idle otherwise.
        private sealed class ScriptedPolicy : IPolicy
        {
            private readonly IReadOnlyList<(int Tick, SimInput Input)> taps;

            public ScriptedPolicy(IReadOnlyList<(int Tick, SimInput Input)> taps) => this.taps = taps;

            public ScriptedPolicy(params (int Tick, SimInput Input)[] taps) => this.taps = taps;

            public string Name => "Scripted";

            public void Reset()
            {
            }

            public IReadOnlyList<SimInput> Decide(SimState state)
            {
                var inputs = new List<SimInput>();
                foreach (var tap in taps)
                {
                    if (tap.Tick == state.Tick)
                    {
                        inputs.Add(tap.Input);
                    }
                }

                return inputs;
            }
        }

        private sealed class NullPolicy : IPolicy
        {
            public string Name => "Null";

            public void Reset()
            {
            }

            public IReadOnlyList<SimInput> Decide(SimState state) => null;
        }

        // Locks the Level 1 numbers. Module 02 recorded won 573, Finale 331, 2 parks,
        // 2 relaunches; Shooters now vanish the moment their Ammo reaches 0, which
        // frees Trays mid-lap, so FrontFirst never parks.
        [Test]
        public void Run_Level001FrontFirst_WonAtRecordedTicks()
        {
            var result = PlayRunner.Run(Level001(), Config, new FrontFirstPolicy(), LevelSolver.DefaultMaxTicks(SimConfigData.Default));

            Assert.AreEqual(PlayOutcome.Won, result.Outcome);
            Assert.AreEqual(415, result.WonTick);
            Assert.AreEqual(207, result.FinaleTick);
            Assert.AreEqual(0, result.Parks);
            Assert.AreEqual(416, result.Ticks);
            Assert.AreEqual(6, result.Launches);
            Assert.AreEqual(0, result.Relaunches);
            Assert.IsNull(result.LossReason);
            Assert.AreEqual("FrontFirst", result.PolicyName);
        }

        [Test]
        public void Run_TinyMaxTicks_Timeout()
        {
            var result = PlayRunner.Run(Level001(), Config, new FrontFirstPolicy(), 10);

            Assert.AreEqual(PlayOutcome.Timeout, result.Outcome);
            Assert.AreEqual(10, result.Ticks);
            Assert.IsNull(result.LossReason);
            Assert.IsNull(result.WonTick);
        }

        // D15: with one Tray and one Slot the ring can never be opened, whatever is tapped.
        [TestCaseSource(nameof(DefaultPolicyNames))]
        public void Run_RingOneTrayOneSlot_LostStall(string policyName)
        {
            var policy = DefaultPolicyNamed(policyName);

            var result = PlayRunner.Run(RingLevel(trays: 1, slots: 1), Config, policy, LevelSolver.DefaultMaxTicks(SimConfigData.Default));

            Assert.AreEqual(PlayOutcome.Lost, result.Outcome);
            Assert.AreEqual(LossReason.Stall, result.LossReason);
            Assert.GreaterOrEqual(result.StallChecks, 1);
        }

        [Test]
        public void Run_TinyLevelOneTray_TraysAtZeroEveryTick()
        {
            // The A10 takes the only Tray at tick 0 and clears all ten Cubes before
            // its lap ends, so every tick ends with no free Tray and no Slot used,
            // except the last: the hit that empties it also returns its Tray.
            var result = PlayRunner.Run(TinyLevel(trays: 1), Config, new FrontFirstPolicy(), 1000);

            Assert.AreEqual(PlayOutcome.Won, result.Outcome);
            Assert.AreEqual(0, result.MinFreeTrays);
            Assert.AreEqual(result.Ticks - 1, result.TicksAtZeroTrays);
            Assert.AreEqual(0, result.MaxSlotsUsed);
            Assert.AreEqual(0, result.TicksSlotsFull);
            Assert.AreEqual(1, result.Launches);
        }

        // D21: PlayRunner counts CubeDestroyed events and cross-checks them.
        [Test]
        public void Run_TinyLevelWon_HitsEqualHitDemand()
        {
            var result = PlayRunner.Run(TinyLevel(), Config, new FrontFirstPolicy(), 1000);

            Assert.AreEqual(PlayOutcome.Won, result.Outcome);
            Assert.AreEqual(10, result.Hits);
            Assert.IsTrue(result.HitDemandMatches);
        }

        // A run that is not won never fails the cross-check, whatever it hit.
        [Test]
        public void Run_Timeout_HitDemandMatchesTrue()
        {
            var result = PlayRunner.Run(TinyLevel(), Config, new FrontFirstPolicy(), 5);

            Assert.AreEqual(PlayOutcome.Timeout, result.Outcome);
            Assert.Less(result.Hits, 10);
            Assert.IsTrue(result.HitDemandMatches);
        }

        [Test]
        public void Run_TinyLevelFiveTrays_OneTrayUsed()
        {
            var result = PlayRunner.Run(TinyLevel(), Config, new FrontFirstPolicy(), 1000);

            Assert.AreEqual(PlayOutcome.Won, result.Outcome);
            Assert.AreEqual(4, result.MinFreeTrays);
            Assert.AreEqual(0, result.TicksAtZeroTrays);
        }

        [Test]
        public void Run_ColumnLevelParkInOnlySlot_CountsParkAndFullSlots()
        {
            // ColumnLevel: an A10 hits twice per lap and parks with 8. One Tray keeps
            // the level out of Finale; with one Slot, every tick from the park on
            // ends with the Slots full.
            var level = ColumnLevel(trays: 1, slots: 1);
            var policy = new ScriptedPolicy((0, SimInput.LaunchFromQueue(0)));
            var probe = new Sim(level, Config);
            StepWith(probe, SimInput.LaunchFromQueue(0));
            StepUntil(probe, s => s.FreeSlots == 0, 1000);
            var parkTick = probe.State.Tick - 1;

            var result = PlayRunner.Run(level, Config, policy, parkTick + 10);

            Assert.AreEqual(1, result.Parks);
            Assert.AreEqual(1, result.MaxSlotsUsed);
            Assert.AreEqual(10, result.TicksSlotsFull);
            Assert.AreEqual(0, result.MinFreeTrays);
        }

        [Test]
        public void Run_SecondTapWithoutTray_CountsRejectionByReason()
        {
            var policy = new ScriptedPolicy((0, SimInput.LaunchFromQueue(0)), (0, SimInput.LaunchFromQueue(1)));

            var result = PlayRunner.Run(TwoColorLevel(trays: 1), Config, policy, 5);

            Assert.AreEqual(1, result.InputsRejected.Count);
            Assert.AreEqual(1, result.InputsRejected[InputRejectReason.NotEnoughTrays]);
            Assert.AreEqual(2, result.Inputs.Count);
            Assert.AreEqual((0, SimInput.LaunchFromQueue(1)), result.Inputs[1]);
        }

        [Test]
        public void Run_ReplayOfRecordedInputs_SameEvents()
        {
            var level = Level001();
            var original = PlayRunner.Run(level, Config, new GreedyExposedPolicy(), LevelSolver.DefaultMaxTicks(SimConfigData.Default));

            var replay = PlayRunner.Run(level, Config, new ScriptedPolicy(original.Inputs), LevelSolver.DefaultMaxTicks(SimConfigData.Default));

            Assert.AreEqual(original.Outcome, replay.Outcome);
            CollectionAssert.AreEqual(original.Events, replay.Events);
        }

        [Test]
        public void Run_Events_StartWithInitialEventsAndEndWithWon()
        {
            var level = Level(new[] { "AAAAA", "AAAAA" }, new[] { "?A10" });

            var result = PlayRunner.Run(level, Config, new FrontFirstPolicy(), 1000);

            Assert.IsInstanceOf<ShooterRevealed>(result.Events[0]);
            Assert.IsInstanceOf<Won>(result.Events[result.Events.Count - 1]);
        }

        [Test]
        public void Run_PolicyReturnsNull_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => PlayRunner.Run(TinyLevel(), Config, new NullPolicy(), 10));
        }
    }
}
