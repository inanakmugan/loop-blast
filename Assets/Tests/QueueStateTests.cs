using System;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>Queue cursors, hidden reveal (MECHANICS 5.1) and the link launch rule (5.2).</summary>
    public sealed class QueueStateTests
    {
        private static QueueState DiagonalQueue() => new QueueState(Level(
            new[] { "AAAAAAAAAA", "AAAAAAAAAA", "BBBBBBBBBB", "BBBBBBBBBB" },
            new[] { "A10 B10", "B10 A10" },
            links: new[] { (0, 0), (1, 1) }).Queue);

        [Test]
        public void Constructor_AllColumnsAtRowZero()
        {
            var queue = new QueueState(TwoColorLevel().Queue);

            Assert.AreEqual(2, queue.ColumnCount);
            Assert.AreEqual(4, queue.Remaining);
            Assert.AreEqual(0, queue.FrontIndex(0));
            Assert.IsTrue(queue.IsFront(1, 0));
            Assert.IsFalse(queue.IsFront(1, 1));
            Assert.AreEqual(0, queue.Front(0).Value.Row);
        }

        [Test]
        public void Advance_ColumnShiftsUpByOne()
        {
            var queue = new QueueState(TwoColorLevel().Queue);

            var newFront = queue.Advance(0);

            Assert.AreEqual(1, queue.FrontIndex(0));
            Assert.AreEqual(1, newFront.Value.Row);
            Assert.AreEqual(3, queue.Remaining);
            Assert.IsTrue(queue.IsFront(0, 1));
        }

        [Test]
        public void Advance_LastCell_ColumnBecomesEmpty()
        {
            var queue = new QueueState(TinyLevel().Queue);

            var newFront = queue.Advance(0);

            Assert.IsNull(newFront);
            Assert.IsNull(queue.Front(0));
            CollectionAssert.IsEmpty(queue.FrontGroup(0));
            Assert.IsFalse(queue.IsFrontGroupLaunchable(0));
            Assert.IsFalse(queue.IsFront(0, 1));
        }

        // MECHANICS 5.1: "?" stays hidden until it reaches the front row.
        [Test]
        public void IsRevealed_HiddenCell_FalseUntilFront()
        {
            var queue = new QueueState(Level(new[] { "AAAAAAAAAA", "BBBBBBBBBB" }, new[] { "A10 ?B10" }).Queue);

            Assert.IsTrue(queue.IsRevealed(0, 0));
            Assert.IsFalse(queue.IsRevealed(0, 1));

            queue.Advance(0);

            Assert.IsTrue(queue.IsRevealed(0, 1));
        }

        [Test]
        public void IsRevealed_HiddenFrontRow_TrueAtStart()
        {
            var queue = new QueueState(Level(new[] { "AAAAAAAAAA" }, new[] { "?A10" }).Queue);

            Assert.IsTrue(queue.IsRevealed(0, 0));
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

        // MECHANICS 5.2: a diagonal link is not launchable until the Queue has
        // advanced enough to make it horizontal.
        [Test]
        public void IsFrontGroupLaunchable_DiagonalLink_FalseUntilColumnsAlign()
        {
            var queue = DiagonalQueue();

            Assert.IsFalse(queue.IsFrontGroupLaunchable(0));
            Assert.IsTrue(queue.IsFrontGroupLaunchable(1));

            queue.Advance(1);

            Assert.IsTrue(queue.IsFrontGroupLaunchable(0));
            Assert.IsTrue(queue.IsFrontGroupLaunchable(1));
        }

        [Test]
        public void FrontIndex_ColumnOutOfRange_Throws()
        {
            var queue = new QueueState(TinyLevel().Queue);

            Assert.Throws<ArgumentOutOfRangeException>(() => queue.FrontIndex(1));
        }
    }
}
