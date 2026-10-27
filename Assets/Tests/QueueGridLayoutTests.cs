using System;
using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    // Grid at (10, 20), columns of 2, 0 and 3 Shooters, 38-pixel cells, 4-pixel gaps (pitch 42), 18-pixel header.
    // Rows start at y 38; row r spans y 38 + 42r .. 76 + 42r with its centre at 57 + 42r.
    public sealed class QueueGridLayoutTests
    {
        [Test]
        public void Size_ColumnsAndLongestColumnWithPlaceholder()
        {
            var layout = Layout();

            Assert.AreEqual(126f, layout.Width);
            Assert.AreEqual(18f + 4 * 42f, layout.Height);
            Assert.AreEqual(new Rect(52f, 38f, 38f, 38f), layout.CellRect(1, 0));
        }

        [Test]
        public void TryCellAt_ShooterAndPlaceholder_FoundWithTheirRow()
        {
            var layout = Layout();

            Assert.IsTrue(layout.TryCellAt(new Vector2(29f, 99f), out var c, out var r));
            Assert.AreEqual((0, 1), (c, r));
            Assert.IsTrue(layout.TryCellAt(new Vector2(71f, 57f), out c, out r));
            Assert.AreEqual((1, 0), (c, r));
            Assert.AreEqual(layout.Length(1), r);
        }

        [Test]
        public void TryCellAt_GapHeaderOrBelowPlaceholder_NoCell()
        {
            var layout = Layout();

            Assert.IsFalse(layout.TryCellAt(new Vector2(50f, 57f), out _, out _));
            Assert.IsFalse(layout.TryCellAt(new Vector2(29f, 25f), out _, out _));
            Assert.IsFalse(layout.TryCellAt(new Vector2(71f, 120f), out _, out _));
        }

        [TestCase(85f, 1)]
        [TestCase(110f, 2)]
        [TestCase(25f, 0)]
        [TestCase(170f, 2)]
        public void TryDropAt_ColumnZero_UpperHalfBeforeLowerHalfAfterHeaderFrontBelowAppends(float y, int expected)
        {
            var layout = Layout();

            Assert.IsTrue(layout.TryDropAt(new Vector2(29f, y), out var column, out var insertRow));
            Assert.AreEqual(0, column);
            Assert.AreEqual(expected, insertRow);
        }

        [Test]
        public void TryDropAt_EmptyColumnOrPastItsLast_Appends()
        {
            var layout = Layout();

            Assert.IsTrue(layout.TryDropAt(new Vector2(71f, 150f), out var column, out var insertRow));
            Assert.AreEqual((1, 0), (column, insertRow));
            Assert.IsTrue(layout.TryDropAt(new Vector2(113f, 170f), out column, out insertRow));
            Assert.AreEqual((2, 3), (column, insertRow));
        }

        [Test]
        public void TryDropAt_OutsideTheGrid_NoTarget()
        {
            var layout = Layout();

            Assert.IsFalse(layout.TryDropAt(new Vector2(200f, 57f), out _, out _));
            Assert.IsFalse(layout.TryDropAt(new Vector2(5f, 57f), out _, out _));
            Assert.IsFalse(layout.TryDropAt(new Vector2(29f, 10f), out _, out _));
            Assert.IsFalse(layout.TryDropAt(new Vector2(29f, 20f + layout.Height + 1f), out _, out _));
        }

        [Test]
        public void IndicatorRect_InsertRowOne_CentredInTheGapAboveRowOne()
        {
            var rect = Layout().IndicatorRect(0, 1, 3f);

            Assert.AreEqual(new Rect(10f, 76.5f, 38f, 3f), rect);
        }

        [TestCase(1, 1)]
        [TestCase(1, 2)]
        public void MoveTarget_OwnPositionOrRightAfterIt_NoMove(int fromRow, int insertRow)
        {
            Assert.IsFalse(QueueGridLayout.MoveTarget(0, fromRow, 0, insertRow, out _));
        }

        [TestCase(2, 0, 0)]
        [TestCase(0, 3, 2)]
        [TestCase(1, 3, 2)]
        public void MoveTarget_SameColumn_RowAfterTheShooterLeft(int fromRow, int insertRow, int expected)
        {
            Assert.IsTrue(QueueGridLayout.MoveTarget(2, fromRow, 2, insertRow, out var toRow));
            Assert.AreEqual(expected, toRow);
        }

        [Test]
        public void MoveTarget_OtherColumn_InsertRowUnchanged()
        {
            Assert.IsTrue(QueueGridLayout.MoveTarget(0, 1, 2, 3, out var toRow));
            Assert.AreEqual(3, toRow);
        }

        [Test]
        public void MoveTarget_AppliedWithQueueTools_ShooterLandsAtTheDropAndKeepsItsLink()
        {
            var draft = DraftFixtures.Draft("A").WithQueue("A10 B20 A30", "B10");
            QueueTools.Link(draft, new[] { (0, 1), (1, 0) });

            Assert.IsTrue(QueueGridLayout.MoveTarget(0, 1, 0, 3, out var toRow));
            QueueTools.Move(draft, 0, 1, 0, toRow);

            Assert.AreEqual("A10 A30 B20#0", DraftFixtures.ColumnText(draft, 0));
            Assert.AreEqual("B10#0", DraftFixtures.ColumnText(draft, 1));
        }

        [Test]
        public void Constructor_NegativeColumnLength_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new QueueGridLayout(Vector2.zero, new[] { 1, -1 }, 38f, 4f, 18f));
        }

        [Test]
        public void AddColumnRect_RightOfLastColumnAlignedWithHeader_OutsideTheDropBounds()
        {
            var layout = Layout();

            Assert.AreEqual(new Rect(136f, 20f, 38f, 38f), layout.AddColumnRect);
            Assert.AreEqual(126f + 38f, layout.WidthWithAddColumn);
            Assert.IsFalse(layout.TryCellAt(new Vector2(150f, 40f), out _, out _));
            Assert.IsFalse(layout.TryDropAt(new Vector2(150f, 40f), out _, out _));
        }

        [Test]
        public void TryHeaderAt_HeaderLabel_ItsColumnElsewhereNone()
        {
            var layout = Layout();

            Assert.IsTrue(layout.TryHeaderAt(new Vector2(71f, 25f), out var column));
            Assert.AreEqual(1, column);
            Assert.IsFalse(layout.TryHeaderAt(new Vector2(71f, 57f), out _), "a cell is not the header");
            Assert.IsFalse(layout.TryHeaderAt(new Vector2(50f, 25f), out _), "the gap between headers");
            Assert.IsFalse(layout.TryHeaderAt(new Vector2(150f, 25f), out _), "the add-column cell");
        }

        [Test]
        public void WidthWithAddColumnFor_MaxColumns_SixColumnsAndPlusCellFit()
        {
            var width = QueueGridLayout.WidthWithAddColumnFor(LoopBlast.Core.QueueLayout.MaxColumnCount, 38f, 4f);
            var full = new QueueGridLayout(Vector2.zero, new int[LoopBlast.Core.QueueLayout.MaxColumnCount], 38f, 4f, 18f);

            Assert.AreEqual(full.WidthWithAddColumn, width);
            Assert.LessOrEqual(full.AddColumnRect.xMax, width);
            Assert.LessOrEqual(full.CellRect(LoopBlast.Core.QueueLayout.MaxColumnCount - 1, 0).xMax, width);
        }

        private static QueueGridLayout Layout() => new QueueGridLayout(new Vector2(10f, 20f), new[] { 2, 0, 3 }, 38f, 4f, 18f);
    }
}
