using System.Collections.Generic;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>The Shuffle booster (MECHANICS 9, D17).</summary>
    public sealed class ShuffleTests
    {
        private static readonly string[] SixColorRows =
        {
            "AAAAAAAAAA", "BBBBBBBBBB", "CCCCCCCCCC", "DDDDDDDDDD", "EEEEEEEEEE", "FFFFFFFFFF"
        };

        // Front row A and D linked; B, C, E, F movable.
        private static Sim LinkedFrontSim() => new Sim(
            Level(SixColorRows, new[] { "A10 B10 C10", "D10 E10 F10" }, links: new[] { (0, 0), (1, 0) }),
            Config);

        private static (int Column, int Row)[] Positions(QueueState queue)
        {
            var positions = new (int, int)[queue.Entries.Count];
            for (var i = 0; i < positions.Length; i++)
            {
                positions[i] = (queue.Entries[i].Column, queue.Entries[i].Row);
            }

            return positions;
        }

        // MECHANICS 9: linked groups keep their cells; D17: the rest are permuted.
        [Test]
        public void UseShuffle_LinkedFront_LinkedStayUnlinkedPermuted()
        {
            var sim = LinkedFrontSim();
            var queue = sim.State.Queue;
            var linkedA = queue.EntryAt(0, 0);
            var linkedD = queue.EntryAt(1, 0);

            var events = StepWith(sim, SimInput.UseShuffle());

            var shuffled = OfType<Shuffled>(events);
            Assert.AreEqual(1, shuffled.Count);
            Assert.AreEqual(4, shuffled[0].Moves.Count);
            var from = new HashSet<(int, int)>();
            var to = new HashSet<(int, int)>();
            var movedCount = 0;
            foreach (var move in shuffled[0].Moves)
            {
                Assert.AreNotEqual(linkedA.Id, move.EntryId);
                Assert.AreNotEqual(linkedD.Id, move.EntryId);
                from.Add((move.FromColumn, move.FromRow));
                to.Add((move.ToColumn, move.ToRow));
                if (move.FromColumn != move.ToColumn || move.FromRow != move.ToRow)
                {
                    movedCount++;
                }
            }

            CollectionAssert.AreEquivalent(new[] { (0, 1), (0, 2), (1, 1), (1, 2) }, from);
            CollectionAssert.AreEquivalent(from, to);
            Assert.Greater(movedCount, 0, "an accepted Shuffle always moves something");
            Assert.AreSame(linkedA, queue.EntryAt(0, 0));
            Assert.AreSame(linkedD, queue.EntryAt(1, 0));
            Assert.AreEqual(3, queue.RowCount(0));
            Assert.AreEqual(3, queue.RowCount(1));
            Assert.AreEqual(1, sim.State.ShufflesUsed);
        }

        // D17: across the whole Queue, all columns and all depths.
        [Test]
        public void UseShuffle_Repeated_MovesAcrossColumnsAndDepths()
        {
            var sim = new Sim(Level(SixColorRows, new[] { "A10 B10 C10", "D10 E10 F10" }), Config);
            var crossedColumn = false;
            var changedDepth = false;

            for (var i = 0; i < 20; i++)
            {
                foreach (var move in OfType<Shuffled>(StepWith(sim, SimInput.UseShuffle()))[0].Moves)
                {
                    crossedColumn |= move.FromColumn != move.ToColumn;
                    changedDepth |= move.FromRow != move.ToRow;
                }
            }

            Assert.IsTrue(crossedColumn);
            Assert.IsTrue(changedDepth);
        }

        // I4: the seed comes from the tick and the Shuffles used, so a replay matches.
        [Test]
        public void UseShuffle_SameTickSameCount_IdenticalResult()
        {
            var first = LinkedFrontSim();
            var second = LinkedFrontSim();
            StepIdle(first, 7);
            StepIdle(second, 7);

            var a = StepWith(first, SimInput.UseShuffle(), SimInput.UseShuffle());
            var b = StepWith(second, SimInput.UseShuffle(), SimInput.UseShuffle());

            CollectionAssert.AreEqual(a, b);
            CollectionAssert.AreEqual(Positions(first.State.Queue), Positions(second.State.Queue));
        }

        [Test]
        public void ShuffleSeed_DependsOnTickAndShufflesUsed()
        {
            Assert.AreEqual(BoosterRules.ShuffleSeed(12, 3), BoosterRules.ShuffleSeed(12, 3));
            Assert.AreNotEqual(BoosterRules.ShuffleSeed(12, 3), BoosterRules.ShuffleSeed(12, 4));
            Assert.AreNotEqual(BoosterRules.ShuffleSeed(12, 3), BoosterRules.ShuffleSeed(13, 3));
        }

        // D17: hidden entries take part and stay hidden; one landing at the front reveals.
        [Test]
        public void UseShuffle_HiddenEntries_StayHiddenUnlessAtFront()
        {
            var level = Level(SixColorRows, new[] { "A10 ?B10 ?C10", "D10 ?E10 ?F10" });
            for (var tick = 0; tick < 10; tick++)
            {
                var sim = new Sim(level, Config);
                StepIdle(sim, tick);

                var events = StepWith(sim, SimInput.UseShuffle());

                var revealedIds = new List<int>();
                foreach (var revealed in OfType<ShooterRevealed>(events))
                {
                    Assert.AreEqual(0, revealed.Row);
                    revealedIds.Add(sim.State.Queue.Front(revealed.Column).Id);
                }

                foreach (var entry in sim.State.Queue.Entries)
                {
                    var wasRevealedAtStart = !entry.Shooter.Hidden;
                    Assert.AreEqual(wasRevealedAtStart || entry.Row == 0, entry.IsRevealed, $"entry {entry.Id} at tick {tick}");
                    Assert.AreEqual(entry.Shooter.Hidden && entry.Row == 0, revealedIds.Contains(entry.Id));
                }
            }
        }

        // Owner's ruling: a "?" already revealed at the front stays revealed when shuffled back.
        [Test]
        public void UseShuffle_RevealedHiddenMovedBack_StaysRevealed()
        {
            var level = Level(SixColorRows, new[] { "?A10 B10 C10", "D10 E10 F10" });
            var movedBack = 0;
            for (var tick = 0; tick < 10; tick++)
            {
                var sim = new Sim(level, Config);
                var hiddenFront = sim.State.Queue.Front(0);
                StepIdle(sim, tick);

                StepWith(sim, SimInput.UseShuffle());

                Assert.IsTrue(hiddenFront.IsRevealed);
                if (hiddenFront.Row > 0)
                {
                    movedBack++;
                }
            }

            Assert.Greater(movedBack, 0, "some seed moves the entry behind the front");
        }

        [Test]
        public void UseShuffle_OneEntry_RejectedNotEnoughMovable()
        {
            var sim = new Sim(TinyLevel(), Config);

            var events = StepWith(sim, SimInput.UseShuffle());

            CollectionAssert.AreEqual(
                new[] { new InputRejected(0, SimInput.UseShuffle(), InputRejectReason.NotEnoughMovable) },
                OfType<InputRejected>(events));
            CollectionAssert.IsEmpty(OfType<Shuffled>(events));
            Assert.AreEqual(0, sim.State.ShufflesUsed);
        }

        [Test]
        public void UseShuffle_OnlyOneUnlinked_RejectedNotEnoughMovable()
        {
            var level = Level(
                new[] { "AAAAAAAAAA", "BBBBBBBBBB", "CCCCCCCCCC" },
                new[] { "A10 B10", "C10" },
                links: new[] { (0, 0), (1, 0) });
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.UseShuffle());

            Assert.AreEqual(InputRejectReason.NotEnoughMovable, OfType<InputRejected>(events)[0].Reason);
        }
    }
}
