using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 46 follow-up: the Pixel Pass list by the stack gap rule: the labels, one gap, whole rows, the padding; the
    /// screen sized to its rows so no empty panel is left under the last one; a row drawn only while wholly in the list.
    /// </summary>
    public sealed class PixelPassLayoutTests
    {
        private const float Tolerance = 1e-4f;
        private const float Pitch = 3f;
        private const float Lip = 0.1f;
        private const float Gap = 0.6f;
        private const float Padding = 0.6f;
        private const float LabelLine = 6.67f / 6f;
        private const float MaxHeight = 26f;

        private const float PlateReach = 0.167f + 1.467f / 2f;
        private const float ShadowDrop = 0.22f;

        private static float ListTop()
        {
            var info = PixelPassLayout.InfoDrop(PlateReach, Gap, LabelLine);
            var unlock = PixelPassLayout.UnlockDrop(info, LabelLine, Gap);
            var labels = PixelPassLayout.LabelsDrop(unlock, ShadowDrop, Gap, LabelLine);
            return PixelPassLayout.ListTopDrop(labels, LabelLine, Gap);
        }

        // Second follow-up: the header by the stack gap rule: the plate's face and lip, then one gap before "Ends in", Unlock
        // (with its shadow), the labels and the list.
        [Test]
        public void Header_OneStackGapBetweenEveryPart()
        {
            var info = PixelPassLayout.InfoDrop(PlateReach, Gap, LabelLine);
            var unlock = PixelPassLayout.UnlockDrop(info, LabelLine, Gap);
            var labels = PixelPassLayout.LabelsDrop(unlock, ShadowDrop, Gap, LabelLine);
            var unlockHalf = PixelPassLayout.UnlockSize.y / 2f;

            Assert.AreEqual(Gap, info - LabelLine / 2f - PlateReach, Tolerance, "plate lip, then the gap, then \"Ends in\"");
            Assert.AreEqual(Gap, unlock - unlockHalf - (info + LabelLine / 2f), Tolerance, "a gap above Unlock");
            Assert.AreEqual(Gap, labels - LabelLine / 2f - (unlock + unlockHalf + ShadowDrop), Tolerance, "a gap under Unlock's shadow");
            Assert.AreEqual(Gap, ListTop() - (labels + LabelLine / 2f), Tolerance, "a gap above the list");
        }

        [Test]
        public void ScreenHeight_WholeRowsThenThePadding_WithinTheMaximum()
        {
            var top = ListTop();

            var height = PixelPassLayout.ScreenHeight(MaxHeight, top, Pitch, Lip, Padding);

            var rows = PixelPassLayout.RowsThatFit(height - top - Padding, Pitch, Lip);
            Assert.AreEqual(6, rows, "six whole rows at the defaults once the header follows the stack gap rule");
            Assert.AreEqual(top + PixelPassLayout.ContentHeight(rows, Pitch, Lip) + Padding, height, Tolerance, "the padding under the last row, nothing more");
            Assert.LessOrEqual(height, MaxHeight);
            Assert.Greater(height + Pitch, MaxHeight, "one more row would not fit");
        }

        [Test]
        public void RowsThatFit_TooShortForOneCard_None()
        {
            Assert.AreEqual(0, PixelPassLayout.RowsThatFit(2f, Pitch, Lip));
            Assert.AreEqual(1, PixelPassLayout.RowsThatFit(PixelPassLayout.CardFace(Pitch) + Lip, Pitch, Lip));
        }

        [Test]
        public void Rows_FirstCardOnTheListTop_DrawnOnlyWhollyInside()
        {
            const float listTop = 5f;
            const float listBottom = -9.74f;

            var first = PixelPassLayout.RowCenterY(0, listTop, Pitch, 0f);
            var last = PixelPassLayout.RowCenterY(4, listTop, Pitch, 0f);

            Assert.AreEqual(listTop, first + PixelPassLayout.CardFace(Pitch) / 2f, Tolerance);
            Assert.IsTrue(PixelPassLayout.IsRowShown(last, listTop, listBottom, Pitch, Lip), "the fifth card rests on the list's bottom");
            Assert.IsFalse(PixelPassLayout.IsRowShown(PixelPassLayout.RowCenterY(5, listTop, Pitch, 0f), listTop, listBottom, Pitch, Lip));
            Assert.IsFalse(PixelPassLayout.IsRowShown(PixelPassLayout.RowCenterY(0, listTop, Pitch, 0.5f), listTop, listBottom, Pitch, Lip), "half out at the top");
        }

        // Second follow-up regression: on a list sized to exactly N whole cards, the Nth is drawn (its bottom landed one float
        // step under the list's bottom and was dropped).
        [Test]
        public void IsRowShown_ListOfExactlyWholeCards_LastOneDrawn()
        {
            var top = ListTop();
            var height = PixelPassLayout.ScreenHeight(MaxHeight, top, Pitch, Lip, Padding);
            var listTop = height / 2f - top;
            var listBottom = -height / 2f + Padding;
            var rows = PixelPassLayout.RowsThatFit(height - top - Padding, Pitch, Lip);

            var shown = 0;
            for (var i = 0; i < rows + 1; i++)
            {
                if (PixelPassLayout.IsRowShown(PixelPassLayout.RowCenterY(i, listTop, Pitch, 0f), listTop, listBottom, Pitch, Lip))
                {
                    shown++;
                }
            }

            Assert.AreEqual(rows, shown, "every row the layout says fits, and no more");
            var lastBottom = PixelPassLayout.RowCenterY(rows - 1, listTop, Pitch, 0f) - PixelPassLayout.CardFace(Pitch) / 2f - Lip;
            Assert.AreEqual(Padding, lastBottom - -height / 2f, Tolerance, "only the padding under the last row");
        }

        // At the farthest scroll the last card's lip rests on the list's bottom.
        [Test]
        public void ScrollViewHeight_LastCardRestsOnTheListBottom()
        {
            const int rows = 30;
            const float listTop = 5f;
            const float listBottom = -9.74f;
            var max = rows * Pitch - PixelPassLayout.ScrollViewHeight(listTop - listBottom, Pitch, Lip);

            var last = PixelPassLayout.RowCenterY(rows - 1, listTop, Pitch, max);

            Assert.AreEqual(listBottom, last - PixelPassLayout.CardFace(Pitch) / 2f - Lip, Tolerance);
        }

        [Test]
        public void RowFits_DefaultRowHoldsIconAndAmount_ShortRowDoesNot()
        {
            Assert.IsTrue(PixelPassLayout.RowFits(3f, 6.33f, 0.08f));
            Assert.IsFalse(PixelPassLayout.RowFits(2f, 6.33f, 0.08f));
        }
    }
}
