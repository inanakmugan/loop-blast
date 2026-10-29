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
            queue.Remove(removed, new List<int>(), new List<QueueEntry>(), new List<QueueEntry>());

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

            queue.Remove(new[] { queue.Front(0) }, changed, new List<QueueEntry>(), new List<QueueEntry>());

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

            queue.Remove(new[] { queue.Front(0) }, new List<int>(), revealed, new List<QueueEntry>());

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
            queue.Shuffle(new IdentityRandom(), moves, new List<int>(), new List<QueueEntry>(), new List<QueueEntry>());

            CollectionAssert.AreEqual(
                new[] { new ShuffleMove(0, 0, 0, 1, 0), new ShuffleMove(1, 1, 0, 0, 0) },
                moves);
            Assert.AreEqual(1, queue.Front(0).Id);
        }

        // D40, Q4 of the plan review: an unlinked entry at 0 takes part in Shuffle;
        // landing in the front row it vanishes in the same call.
        [Test]
        public void Shuffle_ZeroEntryLandsInFrontRow_Vanishes()
        {
            var queue = new QueueState(Level(
                new[] { "AAAAAAAAAA", "AAAAAAAAAA", "BBBBBBBBBB" },
                new[] { "A10 B10", "A10" }).Queue);
            var zero = queue.EntryAt(0, 1);
            queue.SetAmmo(zero, 0);
            var changed = new List<int>();
            var vanished = new List<QueueEntry>();

            // Rotation by one over (0,0), (0,1), (1,0): the entry at (0,1) moves to (1,0).
            queue.Shuffle(new IdentityRandom(), new List<ShuffleMove>(), changed, new List<QueueEntry>(), vanished);

            CollectionAssert.AreEqual(new[] { zero }, vanished);
            CollectionAssert.AreEqual(new[] { 1 }, changed);
            Assert.AreEqual(0, queue.RowCount(1));
            Assert.AreEqual(2, queue.Remaining);
        }

        // D40: an unlocked front entry at 0 vanishes when the Queue settles; one
        // behind the front keeps its cell.
        [Test]
        public void Settle_ZeroAtFront_VanishesZeroBehindStays()
        {
            var queue = new QueueState(Level(
                new[] { "AAAAAAAAAA", "AAAAAAAAAA", "BBBBBBBBBB" },
                new[] { "A10 A10", "B10" }).Queue);
            var front = queue.EntryAt(0, 0);
            var back = queue.EntryAt(0, 1);
            queue.SetAmmo(front, 0);
            queue.SetAmmo(back, 0);
            var changed = new List<int>();
            var vanished = new List<QueueEntry>();

            queue.Settle(changed, new List<QueueEntry>(), vanished);

            CollectionAssert.AreEqual(new[] { front, back }, vanished, "the one behind reached the front in turn");
            CollectionAssert.AreEqual(new[] { 0 }, changed);
            Assert.AreEqual(1, queue.RemainingToRide);
        }

        [Test]
        public void Settle_ZeroOnlyBehindFront_NothingChanges()
        {
            var queue = new QueueState(TwoColorLevel().Queue);
            queue.SetAmmo(queue.EntryAt(1, 1), 0);
            var changed = new List<int>();
            var vanished = new List<QueueEntry>();

            queue.Settle(changed, new List<QueueEntry>(), vanished);

            CollectionAssert.IsEmpty(vanished);
            CollectionAssert.IsEmpty(changed);
            Assert.AreEqual(4, queue.Remaining);
            Assert.AreEqual(3, queue.RemainingToRide);
        }

        // D40: a linked entry at 0 at the front keeps its cell and its link while a member has Ammo.
        [Test]
        public void Settle_LinkedZeroAtFrontOfMixedGroup_KeepsCellAndLink()
        {
            var queue = new QueueState(PairLevel(linked: true).Queue);
            var zero = queue.EntryAt(0, 0);
            queue.SetAmmo(zero, 0);
            var changed = new List<int>();
            var vanished = new List<QueueEntry>();

            queue.Settle(changed, new List<QueueEntry>(), vanished);

            CollectionAssert.IsEmpty(vanished);
            CollectionAssert.IsEmpty(changed);
            Assert.AreSame(zero, queue.Front(0));
            Assert.IsNotNull(zero.LinkId);
            Assert.AreEqual(2, queue.GroupOf(zero).Count);
            Assert.IsTrue(queue.IsFrontGroupLaunchable(0));
        }

        // D40: an all-0 diagonal group waits until it is launchable (D20), then vanishes whole.
        [Test]
        public void Settle_AllZeroDiagonalGroup_VanishesOnlyOnceLaunchable()
        {
            var queue = DiagonalQueue();
            var first = queue.EntryAt(0, 0);
            var second = queue.EntryAt(1, 1);
            queue.SetAmmo(first, 0);
            queue.SetAmmo(second, 0);
            var vanished = new List<QueueEntry>();

            queue.Settle(new List<int>(), new List<QueueEntry>(), vanished);
            Assert.IsEmpty(vanished, "diagonal: not launchable yet");

            var changed = new List<int>();
            queue.Remove(new[] { queue.Front(1) }, changed, new List<QueueEntry>(), vanished);

            CollectionAssert.AreEqual(new[] { first, second }, vanished);
            CollectionAssert.AreEqual(new[] { 0, 1 }, changed);
            Assert.AreEqual(1, queue.Remaining);
            Assert.AreEqual(1, queue.RemainingToRide);
        }

        // D40: a linked entry at 0 rides with its group, so it counts while a member has Ammo.
        [Test]
        public void RemainingToRide_LinkedZeroCountsOnlyWhileItsGroupHasAmmo()
        {
            var queue = new QueueState(PairLevel(linked: true).Queue);

            // The linked pair is the front row; one unlinked entry sits behind each.
            queue.SetAmmo(queue.EntryAt(0, 0), 0);
            Assert.AreEqual(4, queue.RemainingToRide);

            queue.SetAmmo(queue.EntryAt(1, 0), 0);
            Assert.AreEqual(2, queue.RemainingToRide);
            Assert.AreEqual(4, queue.Remaining);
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

        // D41: the stall search sees a Tube as one row per Shooter, shown first; the rows behind move back and
        // 0-Ammo cells are reported in those same rows (D45).
        [Test]
        public void ToLayout_Tube_OneRowPerShooterRowsBehindShiftedZeroCellsExpanded()
        {
            var level = Level(
                new[] { "AAAAAAAAAA", "AAAAAAAAAA", "AAAAAAAAAA", "BBBBBBBBBB", "BBBBBBBBBB", "BBBBBBBBBB" },
                new[] { "A10 B10+A10+B10 A10", "B10" });
            var queue = new QueueState(level.Queue);
            queue.SetInsideAmmo(queue.EntryAt(0, 1), 0, 0);
            var zeroCells = new List<(int Column, int Row)>();

            var layout = queue.ToLayout(null, zeroCells);

            Assert.AreEqual(5, layout.RowCount(0));
            Assert.AreEqual(ColorOf(level, 'B'), layout.Get(0, 1).Value.Shooter.Color, "the shown Shooter first");
            Assert.AreEqual(ColorOf(level, 'A'), layout.Get(0, 2).Value.Shooter.Color);
            Assert.AreEqual(ColorOf(level, 'B'), layout.Get(0, 3).Value.Shooter.Color);
            Assert.AreEqual(ColorOf(level, 'A'), layout.Get(0, 4).Value.Shooter.Color, "the entry behind the Tube");
            Assert.IsFalse(layout.Get(0, 2).Value.IsTube);
            CollectionAssert.AreEqual(new[] { (0, 2) }, zeroCells);
        }

        // D41: Shuffle may not move a Tube; once its last Shooter is out it is ordinary and movable again.
        [Test]
        public void MovableCount_Tube_ExcludedUntilEmptied()
        {
            var level = Level(new[] { "AAAAAAAAAA", "AAAAAAAAAA", "BBBBBBBBBB", "BBBBBBBBBB" }, new[] { "A10+B10 A10", "B10" });
            var queue = new QueueState(level.Queue);
            Assert.AreEqual(2, queue.MovableCount);

            var advanced = new List<QueueEntry>();
            queue.Remove(new[] { queue.Front(0) }, new List<int>(), new List<QueueEntry>(), new List<QueueEntry>(), advanced);

            Assert.AreEqual(3, queue.MovableCount);
            CollectionAssert.AreEqual(new[] { queue.Front(0) }, advanced);
            Assert.AreEqual(3, queue.Remaining, "one Shooter left the Tube; no column changed");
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
