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

        // Module 09: every booster in the log, including two Shuffles (seeded by
        // tick and Shuffles used) and a Hand pick of a hidden entry.
        [Test]
        public void Run_ReplayWithEveryBooster_IdenticalEvents()
        {
            var level = Level(
                new[]
                {
                    "AAAAAAAAAA", "AAAAAAAAAA", "AAAAAAAAAA", "BBBBBBBBBB", "BBBBBBBBBB", "BBBBBBBBBB",
                    "CCCCCCCCCC", "CCCCCCCCCC", "CCCCCCCCCC"
                },
                new[] { "A10 ?B10 C10", "B10 C10 ?A10", "C10 A10 B10" },
                links: new[] { (0, 0), (1, 0) });
            var c = ColorOf(level, 'C');
            var boosters = At(
                (0, SimInput.UseAddTray()),
                (1, SimInput.UseShuffle()),
                (2, SimInput.UseHand(2, 1)),
                (40, SimInput.UseShuffle()),
                (40, SimInput.UseShuffle()),
                (90, SimInput.UseSuperShooter(c)));
            Policy policy = state =>
            {
                var inputs = new System.Collections.Generic.List<SimInput>(boosters(state));
                inputs.AddRange(GreedyFront(state));
                return inputs;
            };
            var recorded = Run(new Sim(level, Config), policy, MaxTicks);

            var replayed = Run(new Sim(level, Config), Replay(recorded.Inputs), recorded.Ticks);

            Assert.AreEqual(1, OfType<TraysAdded>(recorded.Events).Count);
            Assert.AreEqual(3, OfType<Shuffled>(recorded.Events).Count);
            Assert.AreEqual(1, OfType<HandUsed>(recorded.Events).Count);
            Assert.AreEqual(1, OfType<SuperShooterUsed>(recorded.Events).Count);
            CollectionAssert.IsNotEmpty(OfType<ShooterAmmoChanged>(recorded.Events), "D40: the sweep took Ammo");
            CollectionAssert.AreEqual(recorded.Events, replayed.Events);
        }
    }
}
