using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>Module 42 (D76): the Shop page's grid and a coin pack's parts, on a card and on a coin-pack card row.</summary>
    public sealed class ShopLayoutTests
    {
        private const float Tolerance = 0.0001f;
        private static readonly Vector2 Page = new Vector2(16f, 24f);
        private static readonly Vector2 Inset = new Vector2(0.55f, 0.78f);
        private static readonly PackSizes Sizes = new PackSizes(0.3f, 0.15f, 0.9f, 1f, 1.5f, 3.6f);

        [Test]
        public void GridArea_BetweenTheTitlePlateAndTheNoteInsideTheFace()
        {
            var area = ShopLayout.GridArea(Page, Inset, 0.4f, 2.4f, 0.7f, 0.4f, 0.4f);
            var face = DialogLayout.FaceRect(Page, Inset);

            Assert.AreEqual(face.xMin + 0.4f, area.xMin, Tolerance);
            Assert.AreEqual(face.xMax - 0.4f, area.xMax, Tolerance);
            Assert.AreEqual(Page.y / 2f - 0.4f - 1.2f - 0.4f, area.yMax, Tolerance, "a gap under the ribbon");
            Assert.AreEqual(face.yMin + 0.4f + 0.7f + 0.4f, area.yMin, Tolerance, "a gap over the note line");
            var note = ShopLayout.NoteCenter(Page, Inset, 0.7f, 0.4f);
            Assert.AreEqual(face.yMin + 0.4f + 0.35f, note.y, Tolerance);
            Assert.Less(note.y + 0.35f, area.yMin);
        }

        [TestCase(6, 2, 3)]
        [TestCase(5, 2, 3)]
        [TestCase(4, 2, 2)]
        [TestCase(1, 2, 1)]
        [TestCase(3, 0, 0)]
        public void RowsFor_EnoughRows(int count, int columns, int expected) => Assert.AreEqual(expected, ShopLayout.RowsFor(count, columns));

        [Test]
        public void Cell_TwoColumnsThreeRows_LeftToRightTopFirstWithGaps()
        {
            var area = new Rect(-7f, -9f, 14f, 18f);

            var first = ShopLayout.Cell(area, 0, 2, 3, 0.5f, 0.5f);
            var second = ShopLayout.Cell(area, 1, 2, 3, 0.5f, 0.5f);
            var last = ShopLayout.Cell(area, 5, 2, 3, 0.5f, 0.5f);

            Assert.AreEqual(6.75f, first.width, Tolerance);
            Assert.AreEqual(17f / 3f, first.height, Tolerance);
            Assert.AreEqual(area.xMin, first.xMin, Tolerance);
            Assert.AreEqual(area.yMax, first.yMax, Tolerance);
            Assert.AreEqual(first.xMax + 0.5f, second.xMin, Tolerance, "the gap between columns");
            Assert.AreEqual(first.y, second.y, Tolerance);
            Assert.AreEqual(area.xMax, last.xMax, Tolerance);
            Assert.AreEqual(area.yMin, last.yMin, Tolerance);
        }

        // Module 42 follow-up: the rows are further apart than the columns, for the tag on a card's top edge.
        [Test]
        public void Cell_RowGapDiffersFromColumnGap()
        {
            var area = new Rect(-7f, -9f, 14f, 18f);

            var first = ShopLayout.Cell(area, 0, 2, 3, 0.4f, 0.9f);
            var second = ShopLayout.Cell(area, 1, 2, 3, 0.4f, 0.9f);
            var below = ShopLayout.Cell(area, 2, 2, 3, 0.4f, 0.9f);
            var last = ShopLayout.Cell(area, 5, 2, 3, 0.4f, 0.9f);

            Assert.AreEqual(first.xMax + 0.4f, second.xMin, Tolerance, "the gap across");
            Assert.AreEqual(below.yMax + 0.9f, first.yMin, Tolerance, "the gap down");
            Assert.AreEqual((18f - 2f * 0.9f) / 3f, first.height, Tolerance);
            Assert.AreEqual(area.yMin, last.yMin, Tolerance);
        }

        [TestCase(0.9f, 0.9f, true)]
        [TestCase(0.46f, 0.9f, true)]
        [TestCase(0.45f, 0.9f, false)]
        [TestCase(0.4f, 0.9f, false)]
        public void TagClears_OnlyAboveHalfTheTag(float gap, float tagHeight, bool expected) =>
            Assert.AreEqual(expected, ShopLayout.TagClears(gap, tagHeight));

        // The coin-pack card at the defaults: 14 x 14, ribbon drop 0.4 and height 2.4, stack gap 0.6, line 1, rows 3.2
        // with 0.9 above each, note line 0.7 with gap 0.4.
        [Test]
        public void CoinCardStack_Defaults_LineRowsAndNoteInOrder()
        {
            var card = new Vector2(14f, 14f);

            var places = ShopLayout.CoinCardStack(card, Inset, 0.4f, 2.4f, 0.6f, 1f, 3.2f, 0.9f, 2, 0.7f, 0.4f);

            Assert.AreEqual(4.3f, places.MissingY, Tolerance, "0.6 under the ribbon's bottom at 5.4");
            Assert.AreEqual(1.3f, places.RowY(0), Tolerance, "0.9 under the line");
            Assert.AreEqual(-2.8f, places.RowY(1), Tolerance, "0.9 under the first row");
            Assert.AreEqual(4.1f, places.RowPitch, Tolerance);
            Assert.AreEqual(ShopLayout.NoteCenter(card, Inset, 0.7f, 0.4f).y, places.NoteY, Tolerance, "the note as on the Shop page");
            Assert.IsTrue(places.Fits);
        }

        [Test]
        public void CoinCardStack_TagsClearTheLineAndTheRowAbove()
        {
            var places = ShopLayout.CoinCardStack(new Vector2(14f, 14f), Inset, 0.4f, 2.4f, 0.6f, 1f, 3.2f, 0.9f, 2, 0.7f, 0.4f);
            var halfTag = 0.45f;

            Assert.Less(places.RowY(0) + 1.6f + halfTag, places.MissingY - 0.5f, "the first row's tag under the line");
            Assert.Less(places.RowY(1) + 1.6f + halfTag, places.RowY(0) - 1.6f, "the second row's tag under the first row");
        }

        [Test]
        public void CoinCardStack_TooTall_DoesNotFit()
        {
            Assert.IsFalse(ShopLayout.CoinCardStack(new Vector2(14f, 14f), Inset, 0.4f, 2.4f, 0.6f, 1f, 5f, 0.9f, 2, 0.7f, 0.4f).Fits);
        }

        [Test]
        public void CardParts_TopToBottom_PictureAmountPrice()
        {
            var size = new Vector2(6.8f, 6.3f);

            var parts = ShopLayout.CardParts(size, Sizes);

            Assert.IsTrue(parts.Fits);
            Assert.Greater(parts.Art.yMin, parts.AmountCenter.y + Sizes.AmountHeight / 2f, "the picture is above the amount");
            Assert.Greater(parts.AmountCenter.y - Sizes.AmountHeight / 2f, parts.Price.yMax, "the amount is above the price");
            Assert.AreEqual(-size.y / 2f + Sizes.Padding + UiLayout.ButtonShadowDrop, parts.Price.yMin, Tolerance,
                "the price button's image (face and shadow) sits on the bottom padding");
            Assert.AreEqual(size.x - 2f * Sizes.Padding, parts.Price.width, Tolerance);
            Assert.AreEqual(Sizes.PriceHeight, parts.Price.height, Tolerance);
            Assert.AreEqual(size.y / 2f - Sizes.TagHeight / 2f, parts.Art.yMax, Tolerance, "the picture keeps clear of the tag's lower half");
            Assert.AreEqual(0f, parts.Art.center.x, Tolerance);
        }

        [Test]
        public void CardParts_TooShort_DoesNotFit()
        {
            Assert.IsFalse(ShopLayout.CardParts(new Vector2(6.8f, 3f), Sizes).Fits);
        }

        [Test]
        public void RowParts_LeftToRight_PictureAmountPrice()
        {
            var size = new Vector2(12.1f, 3.2f);

            var parts = ShopLayout.RowParts(size, Sizes);

            Assert.IsTrue(parts.Fits);
            Assert.AreEqual(size.y - 2f * Sizes.Padding, parts.Art.height, Tolerance);
            Assert.AreEqual(parts.Art.height, parts.Art.width, Tolerance, "a square picture box");
            Assert.AreEqual(-size.x / 2f + Sizes.Padding, parts.Art.xMin, Tolerance);
            Assert.AreEqual(size.x / 2f - Sizes.Padding, parts.Price.xMax, Tolerance);
            Assert.AreEqual(Sizes.RowPriceWidth, parts.Price.width, Tolerance);
            Assert.AreEqual(UiLayout.ButtonShadowDrop / 2f, parts.Price.center.y, Tolerance, "the face and its shadow centred on the row");
            Assert.AreEqual(parts.Price.xMin - Sizes.Gap - (parts.Art.xMax + Sizes.Gap), parts.AmountWidth, Tolerance);
            Assert.AreEqual((parts.Art.xMax + parts.Price.xMin) / 2f, parts.AmountCenter.x, Tolerance);
        }

        [Test]
        public void TagCenter_OnTheMiddleOfTheTopEdge()
        {
            Assert.AreEqual(new Vector2(0f, 3.15f), ShopLayout.TagCenter(new Vector2(6.8f, 6.3f)));
        }

        [Test]
        public void ArtScale_FitsTheBoxAtTheFillKeepingTheAspect()
        {
            Assert.AreEqual(0.9f * 2f, ShopLayout.ArtScale(new Vector2(2f, 1f), new Vector2(4f, 4f), 0.9f), Tolerance, "the width decides");
            Assert.AreEqual(1f, ShopLayout.ArtScale(new Vector2(1f, 2f), new Vector2(4f, 2f), 1f), Tolerance, "the height decides");
        }
    }
}
