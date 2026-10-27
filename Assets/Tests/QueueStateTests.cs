using System;
using System.Collections.Generic;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>Queue entries per column, hidden reveal (MECHANICS 5.1) and the link launch rule (5.2).</summary>
    public sealed class QueueStateTests
    {
        private static QueueState DiagonalQueue() => new QueueState(Level(
            new[] { "AAAAAAAAAA", "AAAAAAAAAA", "BBBBBBBBBB", "BBBBBBBBBB" },
            new[] { "A10 B10", "B10 A10" },
            links: new[] { (0, 0), (1, 1) }).Queue);

        private static void Remove(QueueState queue, params QueueEntry[] removed) =>
            queue.Remove(removed, new List<int>(), new List<QueueEntry>());

        [Test]
        public void Constructor_EntriesAtLayoutPositions()
        {
            var queue = new QueueState(TwoColorLevel().Queue);

            Assert.AreEqual(2, queue.ColumnCount);
            Assert.AreEqual(4, queue.Remaining);
            Assert.AreEqual(2, queue.RowCount(0));
            Assert.AreEqual(0, queue.Front(0).Row);
            Assert.AreEqual(2, queue.EntryAt(1, 0).Id);
            Assert.AreEqual(1, queue.EntryAt(1, 1).Row);
            Assert.IsNull(queue.EntryAt(1, 2));
            Assert.IsNull(queue.EntryAt(-1, 0));
        }

        [Test]
        public void Remove_Front_ColumnClosesUp()
        {
            var queue = new QueueState(TwoColorLevel().Queue);
            var second = queue.EntryAt(0, 1);
            var changed = new List<int>();

            queue.Remove(new[] { queue.Front(0) }, changed, new List<QueueEntry>());

            Assert.AreSame(second, queue.Front(0));
            Assert.AreEqual(0, second.Row);
            Assert.AreEqual(3, queue.Remaining);
            CollectionAssert.AreEqual(new[] { 0 }, changed);
        }

        [Test]
        public void Remove_LastEntry_ColumnBecomesEmpty()
        {
            var queue = new QueueState(TinyLevel().Queue);

            Remove(queue, queue.Front(0));

            Assert.IsNull(queue.Front(0));
            CollectionAssert.IsEmpty(queue.FrontGroup(0));
            Assert.IsFalse(queue.IsFrontGroupLaunchable(0));
            Assert.AreEqual(0, queue.RowCount(0));
        }

        // Hand (D29) takes an entry from the middle; the ones behind close up.
        [Test]
        public void Remove_MiddleEntry_EntriesBehindCloseUp()
        {
            var queue = new QueueState(Level(new[] { "AAAAAAAAAA", "AAAAAAAAAA", "AAAAAAAAAA" }, new[] { "A10 A10 A10" }).Queue);
            var front = queue.EntryAt(0, 0);
            var back = queue.EntryAt(0, 2);

            Remove(queue, queue.EntryAt(0, 1));

            Assert.AreSame(front, queue.Front(0));
            Assert.AreSame(back, queue.EntryAt(0, 1));
            Assert.AreEqual(1, back.Row);
            Assert.AreEqual(2, queue.RowCount(0));
        }

        // Links refer to entries: after a column closes up, the diagonal pair is
        // horizontal and launchable (MECHANICS 5.2).
        [Test]
        public void Remove_ColumnClosesUp_LinkFollowsEntries()
        {
            var queue = DiagonalQueue();
            Assert.IsFalse(queue.IsFrontGroupLaunchable(0));
            Assert.IsTrue(queue.IsFrontGroupLaunchable(1));

            Remove(queue, queue.Front(1));

            Assert.IsTrue(queue.IsFrontGroupLaunchable(0));
            var group = queue.FrontGroup(0);
            Assert.AreEqual(2, group.Count);
            Assert.AreEqual(0, group[0].Row);
            Assert.AreEqual(1, group[1].Column);
            Assert.AreEqual(0, group[1].Row);
        }

        [Test]
        public void Remove_OneOfTwoLinkMembers_OtherBecomesUnlinked()
        {
            var queue = new QueueState(PairLevel(linked: true).Queue);
            var survivor = queue.EntryAt(1, 0);

            Remove(queue, queue.EntryAt(0, 0));

            Assert.IsNull(survivor.LinkId);
            Assert.AreEqual(1, queue.GroupOf(survivor).Count);
            Assert.AreEqual(1, queue.FrontGroup(1).Count);
        }

        // MECHANICS 5.1: "?" stays hidden until it reaches the front row.
        [Test]
        public void Remove_HiddenReachesFront_RevealedAndReported()
        {
            var queue = new QueueState(Level(new[] { "AAAAAAAAAA", "BBBBBBBBBB" }, new[] { "A10 ?B10" }).Queue);
            var hidden = queue.EntryAt(0, 1);
            Assert.IsFalse(hidden.IsRevealed);
            var revealed = new List<QueueEntry>();

            queue.Remove(new[] { queue.Front(0) }, new List<int>(), revealed);

            Assert.IsTrue(hidden.IsRevealed);
            CollectionAssert.AreEqual(new[] { hidden }, revealed);
        }

        [Test]
        public void Constructor_HiddenFrontRow_RevealedAtStart()
        {
            var queue = new QueueState(Level(new[] { "AAAAAAAAAA" }, new[] { "?A10" }).Queue);

            Assert.IsTrue(queue.Front(0).IsRevealed);
        }

        [Test]
        public void FrontGroup_LinkedFront_ReturnsMembersLeftToRight()
        {
            var queue = new QueueState(PairLevel(linked: true).Queue);

            var group = queue.FrontGroup(1);

            Assert.AreEqual(2, group.Count);
            Assert.AreEqual(0, group[0].Column);
            Assert.AreEqual(1, group[1].Column);
            Assert.IsTrue(queue.IsFrontGroupLaunchable(0));
            Assert.IsTrue(queue.IsFrontGroupLaunchable(1));
        }

        [Test]
        public void GroupOf_ReturnsCopy_UnaffectedByLaterRemoval()
        {
            var queue = new QueueState(PairLevel(linked: true).Queue);
            var group = queue.GroupOf(queue.Front(0));

            Remove(queue, group[0], group[1]);

            Assert.AreEqual(2, group.Count);
        }

        [Test]
        public void Shuffle_IdentityDraw_RotatesByOne()
        {
            var queue = new QueueState(Level(new[] { "AAAAAAAAAA", "BBBBBBBBBB" }, new[] { "A10", "B10" }).Queue);
            var moves = new List<ShuffleMove>();

            // A generator that always returns its upper bound minus one draws the identity.
            queue.Shuffle(new IdentityRandom(), moves, new List<QueueEntry>());

            CollectionAssert.AreEqual(
                new[] { new ShuffleMove(0, 0, 0, 1, 0), new ShuffleMove(1, 1, 0, 0, 0) },
                moves);
            Assert.AreEqual(1, queue.Front(0).Id);
        }

        [Test]
        public void ToLayout_CurrentPositionsAndLinks()
        {
            var queue = DiagonalQueue();
            Remove(queue, queue.Front(1));

            var layout = queue.ToLayout();

            Assert.AreEqual(3, layout.Cells.Count);
            Assert.AreEqual(2, layout.RowCount(0));
            Assert.AreEqual(1, layout.RowCount(1));
            Assert.AreEqual(2, layout.Links[0].Count);
            Assert.AreEqual(0, layout.Get(1, 0).Value.LinkId);
        }

        [Test]
        public void RowCount_ColumnOutOfRange_Throws()
        {
            var queue = new QueueState(TinyLevel().Queue);

            Assert.Throws<ArgumentOutOfRangeException>(() => queue.RowCount(1));
        }

        private sealed class IdentityRandom : Random
        {
            public override int Next(int maxValue) => maxValue - 1;
        }
    }
}
