using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    public sealed class LevelListLayoutTests
    {
        private const float Delta = 1e-4f;

        private static Vector2 RowPoint(int index, float scroll) => new Vector2(0f, LevelListLayout.RowCenterY(index, scroll));

        [Test]
        public void RowCenterY_FirstRowAtTopScrollZero_TouchesBandTop()
        {
            var center = LevelListLayout.RowCenterY(0, 0f);

            Assert.AreEqual(Layout.PickerListTopY - Layout.PickerRowHeight / 2f, center, Delta);
        }

        [Test]
        public void RowAt_RowCentre_ReturnsThatRow()
        {
            Assert.AreEqual(0, LevelListLayout.RowAt(RowPoint(0, 0f), 0f, 5));
            Assert.AreEqual(2, LevelListLayout.RowAt(RowPoint(2, 0f), 0f, 5));
        }

        [Test]
        public void RowAt_GapBetweenRows_ReturnsNone()
        {
            var gap = new Vector2(0f, Layout.PickerListTopY - Layout.PickerRowHeight - Layout.PickerRowGap / 2f);

            Assert.AreEqual(-1, LevelListLayout.RowAt(gap, 0f, 5));
        }

        [Test]
        public void RowAt_PastLastRow_ReturnsNone()
        {
            Assert.AreEqual(-1, LevelListLayout.RowAt(RowPoint(3, 0f), 0f, 3));
        }

        [Test]
        public void RowAt_BesideRow_ReturnsNone()
        {
            var beside = new Vector2(Layout.PickerRowWidth / 2f + 0.5f, LevelListLayout.RowCenterY(0, 0f));

            Assert.AreEqual(-1, LevelListLayout.RowAt(beside, 0f, 5));
        }

        [Test]
        public void RowAt_AboveBand_ReturnsNone()
        {
            // The title area: never a row, even when scrolled rows sit behind it.
            var title = new Vector2(0f, Layout.PickerListTopY + 0.5f);

            Assert.AreEqual(-1, LevelListLayout.RowAt(title, LevelListLayout.RowPitch, 5));
        }

        [Test]
        public void RowAt_Scrolled_ReturnsRowNowAtThatPoint()
        {
            var firstRowPlace = RowPoint(0, 0f);

            Assert.AreEqual(1, LevelListLayout.RowAt(firstRowPlace, LevelListLayout.RowPitch, 5));
        }

        [Test]
        public void RowAt_RowPartlyBelowBand_ReturnsNone()
        {
            // With 30 rows the 18th is cut by the band's bottom edge: hidden, so not tappable.
            var hiddenIndex = FirstHiddenRow(0f);
            var insideBand = new Vector2(0f, Layout.PickerListBottomY + 0.05f);

            Assert.IsFalse(LevelListLayout.IsRowVisible(hiddenIndex, 0f));
            Assert.AreEqual(-1, LevelListLayout.RowAt(insideBand, 0f, 30));
        }

        [Test]
        public void ClampScroll_ShortList_AlwaysZero()
        {
            Assert.AreEqual(0f, LevelListLayout.ClampScroll(5f, 5), Delta);
            Assert.AreEqual(0f, LevelListLayout.ClampScroll(-5f, 5), Delta);
        }

        [Test]
        public void ClampScroll_LongList_StopsWithLastRowAtBottom()
        {
            const int rowCount = 30;
            var max = rowCount * LevelListLayout.RowPitch - Layout.PickerRowGap - LevelListLayout.ViewportHeight;

            Assert.AreEqual(max, LevelListLayout.ClampScroll(100f, rowCount), Delta);
            Assert.AreEqual(10f, LevelListLayout.ClampScroll(10f, rowCount), Delta);
            Assert.AreEqual(0f, LevelListLayout.ClampScroll(-1f, rowCount), Delta);
            Assert.IsTrue(LevelListLayout.IsRowVisible(rowCount - 1, max));
        }

        private static int FirstHiddenRow(float scroll)
        {
            var index = 0;
            while (LevelListLayout.IsRowVisible(index, scroll))
            {
                index++;
            }

            return index;
        }
    }
}
