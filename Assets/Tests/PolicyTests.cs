using System;
using System.Collections.Generic;
using LoopBlast.Simulation;
using LoopBlast.Solver;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    public sealed class PolicyTests
    {
        private static readonly string[] PolicyNames = { "FrontFirst", "GreedyExposed", "Patient", "Random" };

        // Random always acts, so an empty decision cannot come from the coin flip.
        private static IPolicy Create(string policyName)
        {
            switch (policyName)
            {
                case "FrontFirst":
                    return new FrontFirstPolicy();
                case "GreedyExposed":
                    return new GreedyExposedPolicy();
                case "Patient":
                    return new PatientPolicy();
                case "Random":
                    return new RandomPolicy(1, 100);
                default:
                    throw new ArgumentException($"Unknown policy '{policyName}'.", nameof(policyName));
            }
        }

        // The Module 02 GreedyFront rule exactly as it was written there, kept as
        // the reference FrontFirstPolicy must reproduce.
        private static IReadOnlyList<SimInput> Module02GreedyFront(SimState state)
        {
            if ((state.Phase != SimPhase.Normal && state.Phase != SimPhase.Finale) || state.FreeTrays == 0)
            {
                return new SimInput[0];
            }

            for (var slot = 0; slot < state.SlotCount; slot++)
            {
                if (state.CanRelaunch(slot))
                {
                    return new[] { SimInput.LaunchFromSlot(slot) };
                }
            }

            for (var column = 0; column < state.Queue.ColumnCount; column++)
            {
                if (state.Queue.IsFrontGroupLaunchable(column) && state.Queue.FrontGroup(column).Count <= state.FreeTrays)
                {
                    return new[] { SimInput.LaunchFromQueue(column) };
                }
            }

            return new SimInput[0];
        }

        // A column of A (10) reachable only from the top and bottom, two C
        // columns (10) walled in by B (30). One Queue column A10 C10 B10 B10 B10:
        // the A10 hits twice per lap and parks with A still exposed, while the
        // new front, C10, is blind. Three Trays and three Slots keep the level out
        // of Finale (five Shooters) and leave two Slots free once A parks.
        // A non-zero park delay set explicitly (the default is 0), for the tests of how policies treat the setting.
        private const double ExplicitParkDelaySeconds = 1.2;

        private static SimConfigData DelayedConfig => ConfigWith(parkDelaySeconds: ExplicitParkDelaySeconds);

        private static Sim WalledWithParkedA(SimConfigData config = null)
        {
            var level = Level(
                new[]
                {
                    "BBABB",
                    "BCACB",
                    "BCACB",
                    "BCACB",
                    "BCACB",
                    "BCACB",
                    "BBABB",
                    "BBABB",
                    "BBABB",
                    "BBABB"
                },
                new[] { "A10 C10 B10 B10 B10" },
                trays: 3);
            var sim = new Sim(level, config ?? Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepUntil(sim, s => s.FreeSlots < s.SlotCount, 1000);
            var parked = sim.State.ParkedAt(0);
            Assert.IsNotNull(parked);
            Assert.Greater(parked.Ammo, 0, "precondition: A30 parks with Ammo");
            Assert.Greater(sim.State.BoardView.CubeCount(ColorOf(level, 'A')), 0, "precondition: A is still on the Board");
            return sim;
        }

        [TestCaseSource(nameof(PolicyNames))]
        public void Decide_Won_ReturnsEmpty(string policyName)
        {
            var sim = new Sim(TinyLevel(), Config);
            Run(sim, GreedyFront, 1000);
            Assert.AreEqual(SimPhase.Won, sim.State.Phase);

            CollectionAssert.IsEmpty(Create(policyName).Decide(sim.State));
        }

        [TestCaseSource(nameof(PolicyNames))]
        public void Decide_Lost_ReturnsEmpty(string policyName)
        {
            var sim = new Sim(RingLevel(trays: 1, slots: 1), Config);
            StepUntil(sim, s => s.Phase == SimPhase.Lost, 1000);

            CollectionAssert.IsEmpty(Create(policyName).Decide(sim.State));
        }

        [TestCaseSource(nameof(PolicyNames))]
        public void Decide_ZeroFreeTrays_ReturnsEmpty(string policyName)
        {
            var sim = new Sim(TwoColorLevel(trays: 1), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            Assert.AreEqual(0, sim.State.FreeTrays);

            CollectionAssert.IsEmpty(Create(policyName).Decide(sim.State));
        }

        [Test]
        public void Names_MatchSpec()
        {
            Assert.AreEqual("FrontFirst", new FrontFirstPolicy().Name);
            Assert.AreEqual("GreedyExposed", new GreedyExposedPolicy().Name);
            Assert.AreEqual("Patient(2,1)", new PatientPolicy().Name);
            Assert.AreEqual("Patient(3,0)", new PatientPolicy(3, 0).Name);
            Assert.AreEqual("Random(7,50%)", new RandomPolicy(7).Name);
            Assert.AreEqual("Random(7,25%)", new RandomPolicy(7, 25).Name, "the act probability is in the name");
        }

        [Test]
        public void FrontFirst_TwoColorLevel_ReproducesModule02GreedyFrontInputs()
        {
            var expected = SimTestHelpers.Run(new Sim(TwoColorLevel(), Config), Module02GreedyFront, LevelSolver.DefaultMaxTicks(SimConfigData.Default));

            var actual = SimTestHelpers.Run(new Sim(TwoColorLevel(), Config), new FrontFirstPolicy().Decide, LevelSolver.DefaultMaxTicks(SimConfigData.Default));

            Assert.AreEqual(expected.Ticks, actual.Ticks);
            for (var tick = 0; tick < expected.Ticks; tick++)
            {
                CollectionAssert.AreEqual(expected.Inputs[tick], actual.Inputs[tick], $"tick {tick}");
            }

            CollectionAssert.AreEqual(expected.Events, actual.Events);
        }

        [Test]
        public void GreedyExposed_ExposedParkedAndBlindFront_RelaunchesParked()
        {
            var sim = WalledWithParkedA();
            StepUntil(sim, s => s.CanRelaunch(0), 1000);

            var inputs = new GreedyExposedPolicy().Decide(sim.State);

            CollectionAssert.AreEqual(new[] { SimInput.LaunchFromSlot(0) }, inputs);
        }

        [Test]
        public void GreedyExposed_OnlyBlindFrontAndOneFreeSlot_ReturnsEmpty()
        {
            // RingLevel: the only candidate is B10, hidden behind the A ring.
            var sim = new Sim(RingLevel(trays: 5, slots: 1), Config);

            CollectionAssert.IsEmpty(new GreedyExposedPolicy().Decide(sim.State));
        }

        [Test]
        public void GreedyExposed_OnlyBlindFrontAndTwoFreeSlots_LaunchesIt()
        {
            var sim = new Sim(RingLevel(trays: 5, slots: 2), Config);

            CollectionAssert.AreEqual(new[] { SimInput.LaunchFromQueue(0) }, new GreedyExposedPolicy().Decide(sim.State));
        }

        [Test]
        public void GreedyExposed_BlindLinkedPair_NeedsOneFreeSlotPerMember()
        {
            // B is hidden; the front row is a linked B10 pair and a single blind
            // B10, which is launched first and parks with its Ammo. Then one free
            // Slot is not enough for the pair; two are. (A group larger than the
            // Slot count is LinkGroupLargerThanSlots, D63, so a Slot is taken first.)
            var rows = new[]
            {
                "AAAAAAAAAAAA",
                "ABBBBBBBBBBA",
                "ABBBBBBBBBBA",
                "ABBBBBBBBBBA",
                "AAAAAAAAAAAA"
            };
            var queue = new[] { "B10 A10 A10", "B10 A10", "B10" };
            var pair = new[] { (0, 0), (1, 0) };

            var twoSlots = new Sim(Level(rows, queue, 5, 2, pair), Config);
            var threeSlots = new Sim(Level(rows, queue, 5, 3, pair), Config);
            foreach (var sim in new[] { twoSlots, threeSlots })
            {
                StepWith(sim, SimInput.LaunchFromQueue(2));
                StepUntil(sim, s => s.ParkedAt(0) != null, 2000);
            }

            Assert.AreEqual(1, twoSlots.State.FreeSlots);
            CollectionAssert.IsEmpty(new GreedyExposedPolicy().Decide(twoSlots.State));
            CollectionAssert.AreEqual(new[] { SimInput.LaunchFromQueue(0) }, new GreedyExposedPolicy().Decide(threeSlots.State));
        }

        [Test]
        public void GreedyExposed_BlindInFinale_LaunchesDespiteFewSlots()
        {
            // RingLevel with five Trays: five Shooters left, so under the reference
            // Trays rule Finale starts on the first tick and nothing will park. The
            // rule is pinned because the D19 default needs remaining <= Slots.
            var sim = new Sim(RingLevel(trays: 5, slots: 1), ConfigWith(finaleTrigger: FinaleTriggerRule.RemainingAtMostTrays));
            StepIdle(sim, 1);
            Assert.AreEqual(SimPhase.Finale, sim.State.Phase);

            CollectionAssert.AreEqual(new[] { SimInput.LaunchFromQueue(0) }, new GreedyExposedPolicy().Decide(sim.State));
        }

        [Test]
        public void GreedyExposed_ExposedFrontGroups_PicksMostExposedColor()
        {
            // TwoColorLevel: A has 12 exposed Cubes (the top row plus row 1 at each
            // end), B the same from below; the tie goes to the lower column.
            var sim = new Sim(TwoColorLevel(), Config);

            CollectionAssert.AreEqual(new[] { SimInput.LaunchFromQueue(0) }, new GreedyExposedPolicy().Decide(sim.State));
        }

        [Test]
        public void Patient_ExposedParkedAfterParkDelay_RelaunchesIt()
        {
            var sim = WalledWithParkedA(DelayedConfig);
            StepUntil(sim, s => s.CanRelaunch(0), 1000);

            CollectionAssert.AreEqual(new[] { SimInput.LaunchFromSlot(0) }, new PatientPolicy().Decide(sim.State));
        }

        // Default config: no park delay, so the exposed parked Shooter is relaunched right away.
        [Test]
        public void Patient_ExposedParkedWithDefaultNoDelay_RelaunchesAtOnce()
        {
            var sim = WalledWithParkedA();

            Assert.IsTrue(sim.State.CanRelaunch(0));
            CollectionAssert.AreEqual(new[] { SimInput.LaunchFromSlot(0) }, new PatientPolicy().Decide(sim.State));
        }

        [Test]
        public void Patient_BlindWithoutTrayHeadroom_ReturnsEmpty()
        {
            // Three Trays: launching the blind B10 leaves 2 > 1, allowed. Two Trays
            // leave 1, not > 1, refused.
            var withHeadroom = new Sim(RingLevel(trays: 3, slots: 2), Config);
            var withoutHeadroom = new Sim(RingLevel(trays: 2, slots: 2), Config);

            CollectionAssert.AreEqual(new[] { SimInput.LaunchFromQueue(0) }, new PatientPolicy().Decide(withHeadroom.State));
            CollectionAssert.IsEmpty(new PatientPolicy().Decide(withoutHeadroom.State));
        }

        [Test]
        public void Random_SameSeed_SameInputsTwice()
        {
            var level = Level001();

            var first = PlayRunner.Run(level, Config, new RandomPolicy(5), LevelSolver.DefaultMaxTicks(SimConfigData.Default));
            var second = PlayRunner.Run(level, Config, new RandomPolicy(5), LevelSolver.DefaultMaxTicks(SimConfigData.Default));

            CollectionAssert.AreEqual(first.Inputs, second.Inputs);
            CollectionAssert.AreEqual(first.Events, second.Events);
        }

        [Test]
        public void Random_ReusedInstance_ResetReproducesInputs()
        {
            var level = Level001();
            var policy = new RandomPolicy(5);

            var first = PlayRunner.Run(level, Config, policy, LevelSolver.DefaultMaxTicks(SimConfigData.Default));
            var second = PlayRunner.Run(level, Config, policy, LevelSolver.DefaultMaxTicks(SimConfigData.Default));

            CollectionAssert.AreEqual(first.Inputs, second.Inputs);
        }

        [Test]
        public void Random_DifferentSeeds_DifferOnAtLeastOneTick()
        {
            var level = Level001();

            var one = PlayRunner.Run(level, Config, new RandomPolicy(1), LevelSolver.DefaultMaxTicks(SimConfigData.Default));
            var two = PlayRunner.Run(level, Config, new RandomPolicy(2), LevelSolver.DefaultMaxTicks(SimConfigData.Default));

            CollectionAssert.AreNotEqual(one.Inputs, two.Inputs);
        }

        [Test]
        public void Random_ZeroProbability_NeverTaps()
        {
            var result = PlayRunner.Run(TwoColorLevel(), Config, new RandomPolicy(1, 0), 600);

            CollectionAssert.IsEmpty(result.Inputs);
        }

        [Test]
        public void Constructors_OutOfRangeArguments_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new RandomPolicy(1, 101));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RandomPolicy(1, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PatientPolicy(-1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PatientPolicy(2, -1));
        }
    }
}
