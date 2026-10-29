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

        // Module 10: Pencil, Fill and Rectangle skip element Cells.
        [Test]
        public void Painting_ElementCells_Skipped()
        {
            var draft = Draft("....", "....");
            ElementTools.Create(draft, LoopBlast.Core.ElementType.HardPixel, B, 1, 0, 2, 0, 6);

            BoardTools.Pencil(draft, 1, 0, C);
            BoardTools.Rectangle(draft, 0, 0, 3, 1, A, true);
            BoardTools.SymmetricPencil(draft, 0, 0, C, SymmetryAxis.Vertical);

            CollectionAssert.AreEqual(new[] { "C..C", "AAAA" }, Rows(draft));
        }

        [Test]
        public void Fill_ElementCellsAreWalls()
        {
            var draft = Draft("....", "....", "....");
            ElementTools.Create(draft, LoopBlast.Core.ElementType.HardPixel, B, 1, 0, 1, 2, 6);

            BoardTools.Fill(draft, 0, 0, A);
            BoardTools.Fill(draft, 1, 1, C);

            CollectionAssert.AreEqual(new[] { "A...", "A...", "A..." }, Rows(draft));
        }

        [Test]
        public void Resize_ElementsShiftWithAnchorAndOutOfBoundsDropped()
        {
            var draft = Draft("....", "....");
            ElementTools.Create(draft, LoopBlast.Core.ElementType.HardPixel, A, 0, 0, 0, 0, 6);
            ElementTools.Create(draft, LoopBlast.Core.ElementType.HardPixel, B, 2, 1, 3, 1, 6);

            BoardTools.Resize(draft, 3, 2, ResizeAnchor.Right);

            Assert.AreEqual(1, draft.Elements.Count, "the 1x1 at column 0 is cut off");
            Assert.AreEqual(1, draft.Elements[0].X);
            Assert.AreEqual(B, draft.Elements[0].ColorIndex);
        }

        [Test]
        public void Mirror_ElementsMirrored()
        {
            var draft = Draft("....", "....", "....");
            ElementTools.Create(draft, LoopBlast.Core.ElementType.HardPixel, A, 0, 0, 1, 0, 6);

            BoardTools.MirrorHorizontal(draft);
            BoardTools.MirrorVertical(draft);

            Assert.AreEqual(2, draft.Elements[0].X);
            Assert.AreEqual(2, draft.Elements[0].Y);
        }

        // Module 17: mirroring moves every Snake Cell with the picture and keeps the head first; Cubes stay off its path.
        [Test]
        public void Mirror_Snake_PathMirroredHeadKept()
        {
            var draft = Draft("....", "...A", "....");
            ElementTools.CreateSnake(draft, B, new[] { (0, 0), (1, 0), (1, 1), (1, 2) });

            BoardTools.MirrorHorizontal(draft);

            CollectionAssert.AreEqual(new[] { (3, 0), (2, 0), (2, 1), (2, 2) }, draft.Elements[0].Path);
            CollectionAssert.AreEqual(new[] { "....", "A...", "...." }, Rows(draft));

            BoardTools.MirrorVertical(draft);

            CollectionAssert.AreEqual(new[] { (3, 2), (2, 2), (2, 1), (2, 0) }, draft.Elements[0].Path);
        }

        // Resize shifts a Snake's path with the anchor and drops it when any Cell is cut.
        [Test]
        public void Resize_Snake_PathShiftedOrDropped()
        {
            var draft = Draft("....", "....");
            ElementTools.CreateSnake(draft, A, new[] { (2, 0), (3, 0), (3, 1) });

            BoardTools.Resize(draft, 6, 3, ResizeAnchor.BottomRight);
            CollectionAssert.AreEqual(new[] { (4, 1), (5, 1), (5, 2) }, draft.Elements[0].Path);

            BoardTools.Resize(draft, 5, 3, ResizeAnchor.Right);
            CollectionAssert.AreEqual(new[] { (3, 1), (4, 1), (4, 2) }, draft.Elements[0].Path);

            BoardTools.Resize(draft, 4, 3, ResizeAnchor.Left);
            CollectionAssert.IsEmpty(draft.Elements, "column 4 is cut");
        }

        // Module 13: Mirror H flips the housing of horizontal Doors, Mirror V of vertical ones; the other axis keeps it.
        [Test]
        public void Mirror_Doors_HousingFlipsAlongTheMirroredAxisOnly()
        {
            var draft = Draft("....", "....", "....");
            ElementTools.CreateDoor(draft, A, 0, 0, 2, 0);
            ElementTools.CreateDoor(draft, B, 3, 0, 3, 2);
            ElementTools.CreateDoor(draft, C, 0, 2, 0, 2);

            BoardTools.MirrorHorizontal(draft);

            Assert.IsFalse(draft.Elements[0].HousingAtStart, "horizontal Door flipped by Mirror H");
            Assert.AreEqual(1, draft.Elements[0].X);
            Assert.IsTrue(draft.Elements[1].HousingAtStart, "vertical Door kept by Mirror H");
            Assert.IsTrue(draft.Elements[2].HousingAtStart, "1x1 Door kept");

            BoardTools.MirrorVertical(draft);

            Assert.IsFalse(draft.Elements[0].HousingAtStart, "horizontal Door kept by Mirror V");
            Assert.IsFalse(draft.Elements[1].HousingAtStart, "vertical Door flipped by Mirror V");
            Assert.IsTrue(draft.Elements[2].HousingAtStart, "1x1 Door kept");
        }

        // Imports go through SetCells: elements stay and drop the imported Cubes under them.
        [Test]
        public void SetCells_KeepsElementsAndDropsCubesUnderThem()
        {
            var draft = Draft("...", "...");
            ElementTools.Create(draft, LoopBlast.Core.ElementType.HardPixel, B, 0, 0, 0, 0, 6);
            ElementTools.Create(draft, LoopBlast.Core.ElementType.HardPixel, B, 2, 1, 2, 1, 6);
            var grid = new[,] { { A }, { A } };

            BoardTools.SetCells(draft, grid);

            Assert.AreEqual(1, draft.Elements.Count, "the element at (2, 1) no longer fits a 2x1 board");
            CollectionAssert.AreEqual(new[] { ".A" }, Rows(draft));
        }

        [Test]
        public void Clear_RemovesCubesAndElements()
        {
            var draft = Draft("AB.");
            ElementTools.Create(draft, LoopBlast.Core.ElementType.HardPixel, C, 2, 0, 2, 0, 6);

            BoardTools.Clear(draft);

            CollectionAssert.IsEmpty(draft.Elements);
            CollectionAssert.AreEqual(new[] { "..." }, Rows(draft));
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

        [Test]
        public void EraseWithElements_StrokeTouchesElementByOneCell_ElementRemovedWholeOthersStay()
        {
            var draft = Draft("A.....", "......");
            ElementTools.Create(draft, LoopBlast.Core.ElementType.HardPixel, B, 1, 0, 3, 1, 10);
            ElementTools.Create(draft, LoopBlast.Core.ElementType.HardPixel, C, 5, 0, 5, 1, 4);
            var cells = new[] { (0, 0), (1, 1) };

            CollectionAssert.AreEqual(new[] { 0 }, BoardTools.ElementsOnCells(draft, cells));
            var removed = BoardTools.EraseWithElements(draft, cells);

            Assert.AreEqual(1, removed);
            Assert.AreEqual(1, draft.Elements.Count);
            Assert.AreEqual(C, draft.Elements[0].ColorIndex);
            CollectionAssert.AreEqual(new[] { "......", "......" }, Rows(draft));
        }

        [Test]
        public void EraseWithElements_StrokeTouchesNoElement_RemovesNoneErasesCubes()
        {
            var draft = Draft("AB..", "....");
            ElementTools.Create(draft, LoopBlast.Core.ElementType.HardPixel, C, 3, 0, 3, 1, 6);
            var cells = new[] { (0, 0), (1, 0), (2, 0), (9, 9) };

            CollectionAssert.IsEmpty(BoardTools.ElementsOnCells(draft, cells));
            var removed = BoardTools.EraseWithElements(draft, cells);

            Assert.AreEqual(0, removed);
            Assert.AreEqual(1, draft.Elements.Count);
            CollectionAssert.AreEqual(new[] { "....", "...." }, Rows(draft));
        }

        [Test]
        public void EraseWithElements_CubesAndElementsInOneUndoStep()
        {
            var editor = new DraftEditor(Draft("AA..", "...."));
            editor.Apply("Create", d => ElementTools.Create(d, LoopBlast.Core.ElementType.HardPixel, B, 2, 0, 3, 1, 6));
            var before = editor.Current;
            var cells = new[] { (1, 0), (2, 0) };

            var result = editor.Apply("Erase", d => BoardTools.EraseWithElements(d, cells));

            Assert.IsTrue(result.IsSuccess);
            CollectionAssert.AreEqual(new[] { "A...", "...." }, Rows(editor.Current));
            CollectionAssert.IsEmpty(editor.Current.Elements);
            Assert.AreEqual(2, editor.History.UndoCount);
            editor.Undo();
            Assert.AreSame(before, editor.Current);
        }
    }
}
