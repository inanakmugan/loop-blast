using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>I4: same level and same timestamped inputs give the same event list.</summary>
    public sealed class DeterminismTests
    {
        private const int MaxTicks = 60 * 120;

        [Test]
        public void Run_GreedyFrontTwiceFromFreshSims_IdenticalEvents()
        {
            var first = Run(new Sim(TwoColorLevel(), Config), GreedyFront, MaxTicks);
            var second = Run(new Sim(TwoColorLevel(), Config), GreedyFront, MaxTicks);

            Assert.Greater(first.Events.Count, 0);
            CollectionAssert.AreEqual(first.Events, second.Events);
        }

        [Test]
        public void Run_RecordedInputsReplayed_IdenticalEvents()
        {
            var recorded = Run(new Sim(TwoColorLevel(), Config), GreedyFront, MaxTicks);

            var replayed = Run(new Sim(TwoColorLevel(), Config), Replay(recorded.Inputs), recorded.Ticks);

            CollectionAssert.AreEqual(recorded.Events, replayed.Events);
        }

        [Test]
        public void Run_ReplayWithLinksAndHidden_IdenticalEvents()
        {
            var level = Level(
                new[] { "AAAAAAAAAA", "AAAAAAAAAA", "BBBBBBBBBB", "BBBBBBBBBB" },
                new[] { "A10 ?B10", "B10 A10" },
                trays: 3,
                slots: 3,
                links: new[] { (0, 0), (1, 0) });
            var recorded = Run(new Sim(level, Config), GreedyFront, MaxTicks);

            var replayed = Run(new Sim(level, Config), Replay(recorded.Inputs), recorded.Ticks);

            CollectionAssert.AreEqual(recorded.Events, replayed.Events);
        }
    }
}
