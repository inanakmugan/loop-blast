using System;
using System.Collections.Generic;
using System.Globalization;
using LoopBlast.Core;
using LoopBlast.Serialization;
using LoopBlast.Simulation;
using LoopBlast.Solver;
using NUnit.Framework;
using UnityEngine;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    public sealed class LookaheadPolicyTests
    {
        private const int CampaignLevels = 40;

        private static IEnumerable<string> CampaignIds()
        {
            for (var i = 1; i <= CampaignLevels; i++)
            {
                yield return "level_" + i.ToString("000", CultureInfo.InvariantCulture);
            }
        }

        private static LevelData LoadLevel(string id)
        {
            var asset = Resources.Load<TextAsset>("Levels/" + id);
            Assert.IsNotNull(asset, $"Resources/Levels/{id}.json not found.");
            return LevelMapper.ToModel(LevelJson.Read(asset.text));
        }

        private static PlayResult Play(LevelData level, LookaheadPolicy policy) =>
            PlayRunner.Run(level, Config, policy, LevelSolver.DefaultMaxTicks);

        // Ring of A around B, three "B10 A10" columns, 2 Trays, 1 Slot: a blind B
        // launched at the wrong time holds the only Slot (see DifficultyMeasureTests).
        internal static LevelData TrapLevel() => Level(
            new[] { "AAAAAAAAAAAA", "ABBBBBBBBBBA", "ABBBBBBBBBBA", "ABBBBBBBBBBA", "AAAAAAAAAAAA" },
            new[] { "B10 A10", "B10 A10", "B10 A10" },
            2,
            1);

        // Acceptance: the careful player wins every campaign level without boosters (D23), within its budget.
        [TestCaseSource(nameof(CampaignIds))]
        public void Run_CampaignLevel_WonWithinBudgetWithoutBoosters(string id)
        {
            var level = LoadLevel(id);
            var policy = new LookaheadPolicy(level, Config);

            var result = Play(level, policy);

            Assert.AreEqual(PlayOutcome.Won, result.Outcome, $"{id}: {result.LossReason}");
            Assert.IsTrue(result.HitDemandMatches, id);
            Assert.IsFalse(policy.IsBudgetExhausted, $"{id}: {policy.SimulatedTicks} simulated ticks");
            foreach (var (_, input) in result.Inputs)
            {
                Assert.That(input.Kind, Is.EqualTo(InputKind.LaunchFromQueue).Or.EqualTo(InputKind.LaunchFromSlot), id);
            }
        }

        [Test]
        public void Run_Level001_Won()
        {
            Assert.AreEqual(PlayOutcome.Won, Play(Level001(), new LookaheadPolicy(Level001(), Config)).Outcome);
        }

        // Determinism (I4): same level and settings give the same taps, on a fresh instance and after Reset.
        [Test]
        public void Run_TwiceAndFreshInstance_SameInputs()
        {
            var level = LoadLevel("level_040");
            var policy = new LookaheadPolicy(level, Config);

            var first = Play(level, policy);
            var again = Play(level, policy);
            var fresh = Play(level, new LookaheadPolicy(level, Config));

            CollectionAssert.AreEqual(first.Inputs, again.Inputs);
            CollectionAssert.AreEqual(first.Inputs, fresh.Inputs);
        }

        [Test]
        public void Run_SameSlipSeed_SameInputs_DifferentSeedsDiffer()
        {
            var level = LoadLevel("level_040");
            LookaheadPolicy Slipping(int seed) => new LookaheadPolicy(level, Config, LookaheadSettings.Default.WithSlips(30, seed));

            var a = Play(level, Slipping(1));
            var b = Play(level, Slipping(1));
            var c = Play(level, Slipping(2));

            CollectionAssert.AreEqual(a.Inputs, b.Inputs);
            CollectionAssert.AreNotEqual(a.Inputs, c.Inputs);
        }

        // The tick budget bounds the work per level; past it the policy finishes as GreedyExposed.
        [Test]
        public void Run_TinyBudget_OneDecisionThenGreedyFallbackStillWins()
        {
            var level = Level001();
            var policy = new LookaheadPolicy(level, Config, new LookaheadSettings(maxSimulatedTicks: 1));

            var result = Play(level, policy);

            Assert.AreEqual(PlayOutcome.Won, result.Outcome);
            Assert.IsTrue(policy.IsBudgetExhausted);
            Assert.AreEqual(1, policy.Decisions.Count);
        }

        [Test]
        public void Run_DefaultBudget_SimulatedTicksBelowCap()
        {
            var level = LoadLevel("level_040");
            var policy = new LookaheadPolicy(level, Config);

            Play(level, policy);

            Assert.Less(policy.SimulatedTicks, LookaheadSettings.DefaultMaxSimulatedTicks);
        }

        [Test]
        public void Run_TrapLevel_LookaheadWinsWhereGreedyCannot()
        {
            var level = TrapLevel();

            var lookahead = Play(level, new LookaheadPolicy(level, Config));
            var greedy = PlayRunner.Run(level, Config, new GreedyExposedPolicy(), LevelSolver.DefaultMaxTicks);

            Assert.AreEqual(PlayOutcome.Won, lookahead.Outcome);
            Assert.AreNotEqual(PlayOutcome.Won, greedy.Outcome);
        }

        [Test]
        public void Decisions_NoSlips_AlwaysBest_FullSlips_NeverBestWhenThereIsChoice()
        {
            var level = TrapLevel();
            var clean = new LookaheadPolicy(level, Config);
            var slipping = new LookaheadPolicy(level, Config, LookaheadSettings.Default.WithSlips(100, 1));

            Play(level, clean);
            Play(level, slipping);

            Assert.IsNotEmpty(clean.Decisions);
            foreach (var d in clean.Decisions)
            {
                Assert.IsFalse(d.IsSlip);
                Assert.AreEqual(d.BestIndex, d.ChosenIndex);
                Assert.GreaterOrEqual(d.BestScore, d.SecondScore);
            }

            foreach (var d in slipping.Decisions)
            {
                Assert.AreEqual(d.OptionCount > 1, d.IsSlip);
            }
        }

        [Test]
        public void Decide_WonOrLost_ReturnsEmpty()
        {
            var level = Level001();
            var policy = new LookaheadPolicy(level, Config);
            var result = Play(level, policy);
            var sim = new Sim(level, Config);
            foreach (var (tick, input) in result.Inputs)
            {
                while (sim.State.Tick < tick)
                {
                    sim.Step(null);
                }

                sim.Step(new[] { input });
            }

            while (sim.State.Phase != SimPhase.Won)
            {
                sim.Step(null);
            }

            CollectionAssert.IsEmpty(policy.Decide(sim.State));
        }

        // The copy of the game is a replay of this policy's own inputs, so a foreign state is refused, not silently misread.
        [Test]
        public void Decide_StateFromAnotherRun_Throws()
        {
            var level = Level001();
            var policy = new LookaheadPolicy(level, Config);
            var other = new Sim(level, Config);
            other.Step(new[] { SimInput.LaunchFromQueue(0) });

            Assert.Throws<InvalidOperationException>(() => policy.Decide(other.State));
        }

        [Test]
        public void Name_ShowsHorizonAndSlips()
        {
            var level = Level001();

            Assert.AreEqual("Lookahead(h4)", new LookaheadPolicy(level, Config).Name);
            Assert.AreEqual("Lookahead(h4 slip30@7)", new LookaheadPolicy(level, Config, LookaheadSettings.Default.WithSlips(30, 7)).Name);
        }

        [Test]
        public void Settings_OutOfRange_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new LookaheadSettings(horizonLaps: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LookaheadSettings(maxSimulatedTicks: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LookaheadSettings(slipPercent: 101));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LookaheadSettings(hitWeight: -1));
        }
    }
}
