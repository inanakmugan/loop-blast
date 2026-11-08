using LoopBlast.Simulation;
using LoopBlast.Solver;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>RandomPolicy (Module 03): seeded, so a seed is a replayable player.</summary>
    public sealed class RandomPolicyTests
    {
        private const int MaxTicks = 20000;

        [Test]
        public void Run_SameSeed_SameEventList()
        {
            var level = DevLinks();

            var first = PlayRunner.Run(level, Config, new RandomPolicy(7), MaxTicks);
            var second = PlayRunner.Run(level, Config, new RandomPolicy(7), MaxTicks);

            CollectionAssert.AreEqual(first.Events, second.Events);
        }

        // Reset re-seeds, so one instance replays itself.
        [Test]
        public void Run_SameInstanceTwice_SameEventList()
        {
            var level = DevLinks();
            var policy = new RandomPolicy(3);

            var first = PlayRunner.Run(level, Config, policy, MaxTicks);
            var second = PlayRunner.Run(level, Config, policy, MaxTicks);

            CollectionAssert.AreEqual(first.Events, second.Events);
        }

        // dev_links offers choices from the first tick (several launchable fronts), so seeds differ.
        [Test]
        public void Run_DifferentSeeds_DifferentEventLists()
        {
            var level = DevLinks();

            var first = PlayRunner.Run(level, Config, new RandomPolicy(1), MaxTicks);
            var second = PlayRunner.Run(level, Config, new RandomPolicy(2), MaxTicks);

            CollectionAssert.AreNotEqual(first.Events, second.Events);
        }

        // At 0% the policy never taps.
        [Test]
        public void Decide_ZeroPercent_NeverTaps()
        {
            var sim = new Sim(DevLinks(), Config);
            var policy = new RandomPolicy(1, 0);

            for (var i = 0; i < 50; i++)
            {
                CollectionAssert.IsEmpty(policy.Decide(sim.State));
                sim.Step(null);
            }
        }

        // At 100% it taps on every accepting tick that has a candidate.
        [Test]
        public void Decide_HundredPercent_TapsWhenACandidateExists()
        {
            var sim = new Sim(DevLinks(), Config);

            Assert.AreEqual(1, new RandomPolicy(1, 100).Decide(sim.State).Count);
        }

        [Test]
        public void Name_IncludesSeedAndActProbability()
        {
            Assert.AreEqual("Random(4,30%)", new RandomPolicy(4, 30).Name);
        }
    }
}
