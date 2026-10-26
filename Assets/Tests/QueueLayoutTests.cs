using System;
using LoopBlast.Core;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class QueueLayoutTests
    {
        private static QueueCell Cell(int column, int row, int? linkId = null) =>
            new QueueCell(column, row, new ShooterDef(new ColorId(0), 10, false), linkId);

        [Test]
        public void Constructor_DuplicateCell_Throws()
        {
            var cells = new[] { Cell(0, 0), Cell(0, 0) };

            var exception = Assert.Throws<ArgumentException>(() => new QueueLayout(2, cells));

            StringAssert.Contains("column 0, row 0", exception.Message);
        }

        [Test]
        public void Constructor_NonContiguousRows_Throws()
        {
            var cells = new[] { Cell(0, 0), Cell(0, 2) };

            var exception = Assert.Throws<ArgumentException>(() => new QueueLayout(1, cells));

            StringAssert.Contains("column 0", exception.Message);
        }

        [Test]
        public void Constructor_LinkWithOneMember_Throws()
        {
            var cells = new[] { Cell(0, 0, linkId: 7), Cell(1, 0) };

            var exception = Assert.Throws<ArgumentException>(() => new QueueLayout(2, cells));

            StringAssert.Contains("Link 7", exception.Message);
        }

        [Test]
        public void Constructor_ColumnOutsideLayout_Throws()
        {
            var cells = new[] { Cell(0, 0), Cell(2, 0) };

            Assert.Throws<ArgumentException>(() => new QueueLayout(2, cells));
        }

        // D20: the column limit is above 4; 6 leaves room over the 5 seen.
        [Test]
        public void Constructor_SixColumns_Accepted()
        {
            var cells = new[] { Cell(0, 0), Cell(1, 0), Cell(2, 0), Cell(3, 0), Cell(4, 0), Cell(5, 0) };

            var queue = new QueueLayout(6, cells);

            Assert.AreEqual(QueueLayout.MaxColumnCount, queue.ColumnCount);
            Assert.AreEqual(6, queue.FrontRow.Count);
        }

        [Test]
        public void Constructor_SevenColumns_Throws()
        {
            var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new QueueLayout(7, new[] { Cell(0, 0) }));

            StringAssert.Contains("1..6", exception.Message);
        }

        // D20: links may join any cells; the layout only groups them.
        [Test]
        public void Links_NonAdjacentMembers_Accepted()
        {
            var cells = new[] { Cell(0, 0, 3), Cell(0, 1), Cell(2, 0), Cell(2, 1), Cell(2, 2, 3) };

            var queue = new QueueLayout(3, cells);

            Assert.AreEqual(2, queue.Links[3].Count);
            Assert.AreEqual(2, queue.Links[3][1].Column);
            Assert.AreEqual(2, queue.Links[3][1].Row);
        }

        [Test]
        public void FrontRow_EmptyColumnInBetween_OneCellPerNonEmptyColumnInColumnOrder()
        {
            var cells = new[] { Cell(2, 1), Cell(2, 0), Cell(0, 0) };
            var queue = new QueueLayout(3, cells);

            var front = queue.FrontRow;

            Assert.AreEqual(2, front.Count);
            Assert.AreEqual(0, front[0].Column);
            Assert.AreEqual(2, front[1].Column);
            Assert.AreEqual(0, front[1].Row);
        }

        [Test]
        public void Links_TwoGroups_GroupsMembersById()
        {
            var cells = new[] { Cell(0, 0, 1), Cell(1, 0, 1), Cell(0, 1, 2), Cell(1, 1, 2), Cell(1, 2) };
            var queue = new QueueLayout(2, cells);

            Assert.AreEqual(2, queue.Links.Count);
            Assert.AreEqual(2, queue.Links[1].Count);
            Assert.AreEqual(1, queue.Links[2][0].Row);
            Assert.AreEqual(1, queue.Links[2][1].Row);
        }

        [Test]
        public void Get_RowBeyondColumn_ReturnsNull()
        {
            var queue = new QueueLayout(2, new[] { Cell(0, 0), Cell(0, 1), Cell(1, 0) });

            Assert.IsNull(queue.Get(1, 1));
            Assert.AreEqual(1, queue.Get(0, 1)?.Row);
        }

        [Test]
        public void RowCount_PerColumn_CountsShooters()
        {
            var queue = new QueueLayout(3, new[] { Cell(0, 0), Cell(0, 1), Cell(1, 0) });

            Assert.AreEqual(2, queue.RowCount(0));
            Assert.AreEqual(1, queue.RowCount(1));
            Assert.AreEqual(0, queue.RowCount(2));
            Assert.Throws<ArgumentOutOfRangeException>(() => queue.RowCount(3));
        }
    }
}
