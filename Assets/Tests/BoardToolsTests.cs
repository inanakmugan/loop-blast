using System;
using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;
using static LoopBlast.Tests.DraftFixtures;

namespace LoopBlast.Tests
{
    public sealed class BoardToolsTests
    {
        [Test]
        public void Pencil_InsideBoard_PaintsOneCell()
        {
            var draft = Draft("...", "...");

            BoardTools.Pencil(draft, 2, 1, C);

            CollectionAssert.AreEqual(new[] { "...", "..C" }, Rows(draft));
        }

        [Test]
        public void Erase_PaintedCell_EmptiesIt()
        {
            var draft = Draft("AB");

            BoardTools.Erase(draft, 1, 0);

            CollectionAssert.AreEqual(new[] { "A." }, Rows(draft));
        }

        [Test]
        public void Pencil_ColorOutsidePalette_Throws()
        {
            var draft = Draft("A");

            Assert.Throws<ArgumentOutOfRangeException>(() => BoardTools.Pencil(draft, 0, 0, 3));
        }

        [Test]
        public void Operations_OutsideBoard_AreIgnored()
        {
            var draft = Draft("AB", "BA");

            BoardTools.Pencil(draft, -1, 0, C);
            BoardTools.Erase(draft, 2, 0);
            BoardTools.Fill(draft, 0, 5, C);
            BoardTools.SymmetricPencil(draft, 3, 3, C, SymmetryAxis.Both);

            CollectionAssert.AreEqual(new[] { "AB", "BA" }, Rows(draft));
        }

        [Test]
        public void Fill_ColorRegion_StopsAtOtherColorsAndDiagonals()
        {
            var draft = Draft(
                "AAB",
                "ABA",
                "BAA");

            BoardTools.Fill(draft, 0, 0, C);

            CollectionAssert.AreEqual(new[] { "CCB", "CBA", "BAA" }, Rows(draft));
        }

        [Test]
        public void Fill_EmptyRegion_FillsOnlyConnectedEmptyCells()
        {
            var draft = Draft(
                "..A.",
                "..A.",
                "AAA.");

            BoardTools.Fill(draft, 0, 0, B);

            CollectionAssert.AreEqual(new[] { "BBA.", "BBA.", "AAA." }, Rows(draft));
        }

        [Test]
        public void Rectangle_Filled_PaintsAllCellsWithCornersInAnyOrder()
        {
            var draft = Draft("....", "....", "....");

            BoardTools.Rectangle(draft, 2, 2, 1, 0, A, true);

            CollectionAssert.AreEqual(new[] { ".AA.", ".AA.", ".AA." }, Rows(draft));
        }

        [Test]
        public void Rectangle_Outline_PaintsBorderAndClipsOutside()
        {
            var draft = Draft("....", "....", "....");

            BoardTools.Rectangle(draft, 1, 0, 5, 2, B, false);

            CollectionAssert.AreEqual(new[] { ".BBB", ".B..", ".BBB" }, Rows(draft));
        }

        [Test]
        public void Resize_TopLeftGrow_AddsEmptyCellsRightAndBottom()
        {
            var draft = Draft("AB", "CA");

            BoardTools.Resize(draft, 3, 3, ResizeAnchor.TopLeft);

            CollectionAssert.AreEqual(new[] { "AB.", "CA.", "..." }, Rows(draft));
        }

        [Test]
        public void Resize_BottomRightShrink_KeepsBottomRightCells()
        {
            var draft = Draft("ABC", "BCA", "CAB");

            BoardTools.Resize(draft, 2, 1, ResizeAnchor.BottomRight);

            CollectionAssert.AreEqual(new[] { "AB" }, Rows(draft));
        }

        [Test]
        public void Resize_CenterOddDifference_ExtraOnRightAndBottom()
        {
            var draft = Draft("AB");

            BoardTools.Resize(draft, 5, 4, ResizeAnchor.Center);

            CollectionAssert.AreEqual(new[] { ".....", ".AB..", ".....", "....." }, Rows(draft));
        }

        [Test]
        public void Resize_CenterShrinkOddDifference_CutsMoreOnRight()
        {
            var draft = Draft("ABCAB");

            BoardTools.Resize(draft, 2, 1, ResizeAnchor.Center);

            CollectionAssert.AreEqual(new[] { "BC" }, Rows(draft));
        }

        [Test]
        public void Resize_BelowOneByOne_Throws()
        {
            var draft = Draft("A");

            Assert.Throws<ArgumentOutOfRangeException>(() => BoardTools.Resize(draft, 0, 3, ResizeAnchor.TopLeft));
        }

        [Test]
        public void MirrorHorizontal_FlipsLeftRight()
        {
            var draft = Draft("AB.", "C..");

            BoardTools.MirrorHorizontal(draft);

            CollectionAssert.AreEqual(new[] { ".BA", "..C" }, Rows(draft));
        }

        [Test]
        public void MirrorVertical_FlipsTopBottom()
        {
            var draft = Draft("AB.", "C..");

            BoardTools.MirrorVertical(draft);

            CollectionAssert.AreEqual(new[] { "C..", "AB." }, Rows(draft));
        }

        [Test]
        public void SymmetricPencil_VerticalAxisEvenWidth_PaintsMirrorCell()
        {
            var draft = Draft("....", "....");

            BoardTools.SymmetricPencil(draft, 1, 0, A, SymmetryAxis.Vertical);

            CollectionAssert.AreEqual(new[] { ".AA.", "...." }, Rows(draft));
        }

        [Test]
        public void SymmetricPencil_VerticalAxisOddWidthCentre_PaintsOneCell()
        {
            var draft = Draft("...", "...");

            BoardTools.SymmetricPencil(draft, 1, 1, B, SymmetryAxis.Vertical);

            CollectionAssert.AreEqual(new[] { "...", ".B." }, Rows(draft));
        }

        [Test]
        public void SymmetricPencil_BothAxesOddWidth_PaintsFourCorners()
        {
            var draft = Draft("...", "...", "...");

            BoardTools.SymmetricPencil(draft, 0, 0, C, SymmetryAxis.Both);

            CollectionAssert.AreEqual(new[] { "C.C", "...", "C.C" }, Rows(draft));
        }

        [Test]
        public void SymmetricPencil_HorizontalAxis_PaintsMirrorRow()
        {
            var draft = Draft("..", "..", "..", "..");

            BoardTools.SymmetricPencil(draft, 1, 0, A, SymmetryAxis.Horizontal);

            CollectionAssert.AreEqual(new[] { ".A", "..", "..", ".A" }, Rows(draft));
        }

        [Test]
        public void ReplaceColor_EveryCellOfOneColor_BecomesTheOther()
        {
            var draft = Draft("AB.", "BAC");

            BoardTools.ReplaceColor(draft, A, C);

            CollectionAssert.AreEqual(new[] { "CB.", "BCC" }, Rows(draft));
        }

        [Test]
        public void SetCells_ValueOutsidePalette_Throws()
        {
            var draft = Draft("A");

            Assert.Throws<ArgumentException>(() => BoardTools.SetCells(draft, new[,] { { 5 } }));
        }
    }
}
