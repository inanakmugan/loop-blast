using System;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    // Module 50: Level Select's grid geometry: centred columns, rows from the list's top, whole rows drawn only.
    public sealed class LevelSelectLayoutTests
    {
        private const float Tolerance = 1e-4f;

        [Test]
        public void ColumnX_FiveColumns_CentredOnZero()
        {
            var expected = new[] { -4f, -2f, 0f, 2f, 4f };
            for (var column = 0; column < expected.Length; column++)
            {
                Assert.AreEqual(expected[column], LevelSelectLayout.ColumnX(column, 5, 2f), Tolerance);
            }
        }

        [Test]
        public void RowCenterY_FirstRowsTopOnTheListTop_ScrollMovesUp()
        {
            Assert.AreEqual(9f, LevelSelectLayout.RowCenterY(0, 10f, 3f, 1f, 0f), Tolerance);
            Assert.AreEqual(6f, LevelSelectLayout.RowCenterY(1, 10f, 3f, 1f, 0f), Tolerance);
            Assert.AreEqual(9f, LevelSelectLayout.RowCenterY(1, 10f, 3f, 1f, 3f), Tolerance);
        }

        [Test]
        public void IsRowShown_OnlyWhollyInside()
        {
            Assert.IsTrue(LevelSelectLayout.IsRowShown(9f, 0f, 10f, 1f, 1f), "top edge on the list top");
            Assert.IsFalse(LevelSelectLayout.IsRowShown(9.1f, 0f, 10f, 1f, 1f));
            Assert.IsTrue(LevelSelectLayout.IsRowShown(1f, 0f, 10f, 1f, 1f), "bottom edge on the list bottom");
            Assert.IsFalse(LevelSelectLayout.IsRowShown(0.9f, 0f, 10f, 1f, 1f));
        }

        [Test]
        public void MaxScroll_LastRowsBottomOnTheListBottom()
        {
            // Ten rows 3 apart reaching 1 above and below: 29 tall in a list 12 tall.
            Assert.AreEqual(17f, LevelSelectLayout.MaxScroll(10, 3f, 1f, 1f, 12f), Tolerance);
            Assert.AreEqual(0f, LevelSelectLayout.MaxScroll(2, 3f, 1f, 1f, 12f), "rows that fit do not scroll");
        }

        [Test]
        public void WholeRowsShown_FromTheListHeight()
        {
            Assert.AreEqual(4, LevelSelectLayout.WholeRowsShown(3f, 1f, 1f, 12f));
            Assert.AreEqual(1, LevelSelectLayout.WholeRowsShown(3f, 1f, 1f, 1f));
        }

        [Test]
        public void ScrollFor_WholeRowsClampedToTheEnds()
        {
            Assert.AreEqual(0f, LevelSelectLayout.ScrollFor(0, 10, 3f, 1f, 1f, 12f), Tolerance, "the first row at the top");
            Assert.AreEqual(0f, LevelSelectLayout.ScrollFor(1, 10, 3f, 1f, 1f, 12f), Tolerance, "near the top stays at the top");
            Assert.AreEqual(12f, LevelSelectLayout.ScrollFor(5, 10, 3f, 1f, 1f, 12f), Tolerance, "row 5 with one row above it");
            Assert.AreEqual(17f, LevelSelectLayout.ScrollFor(9, 10, 3f, 1f, 1f, 12f), Tolerance, "the last row clamps to the end");
            Assert.Throws<ArgumentOutOfRangeException>(() => LevelSelectLayout.ScrollFor(0, 10, 0f, 1f, 1f, 12f));
        }

        // Whatever row is asked for, it is drawn at the scroll ScrollFor gives.
        [Test]
        public void ScrollFor_EveryRowIsShownThere()
        {
            for (var row = 0; row < 10; row++)
            {
                var scroll = LevelSelectLayout.ScrollFor(row, 10, 3f, 1f, 1f, 12f);
                var y = LevelSelectLayout.RowCenterY(row, 12f, 3f, 1f, scroll);
                Assert.IsTrue(LevelSelectLayout.IsRowShown(y, 0f, 12f, 1f, 1f), $"row {row}");
            }
        }

        [Test]
        public void FitsWidth_ColumnsAndTheWidestNode()
        {
            Assert.IsTrue(LevelSelectLayout.FitsWidth(5, 2.9f, 2.76f, 14.8f));
            Assert.IsFalse(LevelSelectLayout.FitsWidth(5, 3.2f, 2.76f, 14.8f));
        }
    }
}
