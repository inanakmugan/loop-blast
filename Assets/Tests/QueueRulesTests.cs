using System;
using LoopBlast.Core;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>The one linked group launch rule, D20 and MECHANICS 5.2.</summary>
    public sealed class QueueRulesTests
    {
        private static QueueCell Cell(int column, int row, int? linkId = 0) =>
            new QueueCell(column, row, new ShooterDef(new ColorId(0), 10, false), linkId);

        [Test]
        public void IsGroupLaunchable_UnlinkedCellAtFront_True()
        {
            Assert.IsTrue(QueueRules.IsGroupLaunchable(new[] { Cell(1, 2, null) }, new[] { 0, 2 }));
        }

        [Test]
        public void IsGroupLaunchable_UnlinkedCellBehindFront_False()
        {
            Assert.IsFalse(QueueRules.IsGroupLaunchable(new[] { Cell(0, 1, null) }, new[] { 0 }));
        }

        // MECHANICS 5.2: horizontal, launchable when every member is in the front row.
        [Test]
        public void IsGroupLaunchable_HorizontalGroupInFrontRow_True()
        {
            var members = new[] { Cell(0, 0), Cell(1, 0), Cell(2, 0) };

            Assert.IsTrue(QueueRules.IsGroupLaunchable(members, new[] { 0, 0, 0 }));
        }

        // MECHANICS 5.2: vertical pair, the front member in the front row and the
        // other directly behind it.
        [Test]
        public void IsGroupLaunchable_VerticalPair_True()
        {
            var members = new[] { Cell(1, 3), Cell(1, 4) };

            Assert.IsTrue(QueueRules.IsGroupLaunchable(members, new[] { 0, 3 }));
        }

        [Test]
        public void IsGroupLaunchable_VerticalPairWithNonMemberBetween_False()
        {
            var members = new[] { Cell(0, 0), Cell(0, 2) };

            Assert.IsFalse(QueueRules.IsGroupLaunchable(members, new[] { 0 }));
        }

        // MECHANICS 5.2: a diagonal link blocks its column until the other column
        // advances enough to bring all members into a launchable shape.
        [Test]
        public void IsGroupLaunchable_DiagonalPair_FalseThenTrueAfterOtherColumnAdvances()
        {
            var members = new[] { Cell(0, 0), Cell(1, 1) };

            Assert.IsFalse(QueueRules.IsGroupLaunchable(members, new[] { 0, 0 }));
            Assert.IsTrue(QueueRules.IsGroupLaunchable(members, new[] { 0, 1 }));
        }

        // MECHANICS 5.2: a 5-member group, a full front row on a 5-column Queue (Level 99).
        [Test]
        public void IsGroupLaunchable_FiveMemberHorizontalGroup_True()
        {
            var members = new[] { Cell(0, 0), Cell(1, 0), Cell(2, 0), Cell(3, 0), Cell(4, 0) };

            Assert.IsTrue(QueueRules.IsGroupLaunchable(members, new[] { 0, 0, 0, 0, 0 }));
        }

        // MECHANICS 5.2: any member further back in another column blocks the group.
        [Test]
        public void IsGroupLaunchable_MemberTwoRowsBackInOtherColumn_False()
        {
            var members = new[] { Cell(0, 0), Cell(2, 2) };

            Assert.IsFalse(QueueRules.IsGroupLaunchable(members, new[] { 0, 0, 0 }));
            Assert.IsFalse(QueueRules.IsGroupLaunchable(members, new[] { 0, 0, 1 }));
            Assert.IsTrue(QueueRules.IsGroupLaunchable(members, new[] { 0, 0, 2 }));
        }

        [Test]
        public void IsGroupLaunchable_MemberAlreadyPassedByFront_False()
        {
            var members = new[] { Cell(0, 0), Cell(1, 0) };

            Assert.IsFalse(QueueRules.IsGroupLaunchable(members, new[] { 0, 1 }));
        }

        [Test]
        public void IsGroupLaunchable_Empty_False()
        {
            Assert.IsFalse(QueueRules.IsGroupLaunchable(new QueueCell[0], new[] { 0 }));
        }

        [Test]
        public void IsGroupLaunchable_MemberColumnOutsideFrontRows_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => QueueRules.IsGroupLaunchable(new[] { Cell(2, 0) }, new[] { 0, 0 }));
        }

        // D63: two crossed diagonal pairs each wait for the other's column.
        [Test]
        public void FindDeadlockedLinks_InterlockedPairs_BothIds()
        {
            var layout = new QueueLayout(2, new[] { Cell(0, 0, 0), Cell(1, 1, 0), Cell(1, 0, 1), Cell(0, 1, 1) });

            CollectionAssert.AreEqual(new[] { 0, 1 }, QueueRules.FindDeadlockedLinks(layout));
        }

        // D20: a far link opens once the unlinked cells in front of it leave.
        [Test]
        public void FindDeadlockedLinks_FarLinkBehindUnlinked_Empty()
        {
            var layout = new QueueLayout(2, new[] { Cell(0, 0, 0), Cell(1, 0, null), Cell(1, 1, null), Cell(1, 2, 0) });

            CollectionAssert.IsEmpty(QueueRules.FindDeadlockedLinks(layout));
        }

        // D20: a vertical pair and a horizontal pair launch; nothing is left.
        [Test]
        public void FindDeadlockedLinks_VerticalAndHorizontalPairs_Empty()
        {
            var layout = new QueueLayout(2, new[] { Cell(0, 0, 0), Cell(0, 1, 0), Cell(0, 2, 1), Cell(1, 0, 1) });

            CollectionAssert.IsEmpty(QueueRules.FindDeadlockedLinks(layout));
        }

        // D63: every group left waiting at a column front is named, also one that waits on a deadlocked column.
        [Test]
        public void FindDeadlockedLinks_GroupWaitingOnADeadlockedColumn_AlsoNamed()
        {
            var layout = new QueueLayout(3, new[]
            {
                Cell(0, 0, 0), Cell(1, 1, 0), Cell(1, 0, 1), Cell(0, 1, 1), Cell(2, 0, null), Cell(0, 2, 2), Cell(2, 1, 2)
            });

            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, QueueRules.FindDeadlockedLinks(layout));
        }
    }
}
