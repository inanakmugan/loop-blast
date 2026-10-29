using System;
using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;
using static LoopBlast.Tests.DraftFixtures;

namespace LoopBlast.Tests
{
    public sealed class StrokeBuilderTests
    {
        [Test]
        public void Begin_Pencil_CollectsStartCell()
        {
            var stroke = new StrokeBuilder();

            stroke.Begin(BoardTool.Pencil, Symmetry.Off, 4, 4, (1, 2));

            Assert.IsTrue(stroke.IsActive);
            Assert.IsFalse(stroke.IsErase);
            CollectionAssert.AreEqual(new[] { (1, 2) }, stroke.Cells);
        }

        // Module 15 (Q7 answer): a Surprise stroke collects exactly the Cells entered, without mirrors, in order.
        [Test]
        public void Surprise_WithSymmetry_NoMirrorCells()
        {
            var stroke = new StrokeBuilder();

            stroke.Begin(BoardTool.Surprise, Symmetry.Both, 4, 4, (0, 0));
            stroke.Add((2, 0));

            Assert.IsFalse(stroke.IsErase);
            Assert.IsFalse(stroke.IsRectangleShaped);
            CollectionAssert.AreEqual(new[] { (0, 0), (1, 0), (2, 0) }, stroke.Cells);
        }

        [Test]
        public void Begin_Eraser_IsErase()
        {
            var stroke = new StrokeBuilder();

            stroke.Begin(BoardTool.Eraser, Symmetry.Off, 4, 4, (0, 0));

            Assert.IsTrue(stroke.IsErase);
        }

        [Test]
        public void Add_SameCellAgainAndBack_NoDuplicates()
        {
            var stroke = Pencil(Symmetry.Off, 4, 4, (0, 0));

            stroke.Add((0, 0));
            stroke.Add((1, 0));
            stroke.Add((0, 0));

            CollectionAssert.AreEqual(new[] { (0, 0), (1, 0) }, stroke.Cells);
        }

        [Test]
        public void Add_FastDragSkippingCells_FillsTheLine()
        {
            var stroke = Pencil(Symmetry.Off, 6, 6, (0, 1));

            stroke.Add((4, 1));

            CollectionAssert.AreEqual(new[] { (0, 1), (1, 1), (2, 1), (3, 1), (4, 1) }, stroke.Cells);
        }

        [Test]
        public void Add_DiagonalJump_ContinuousDiagonal()
        {
            var stroke = Pencil(Symmetry.Off, 6, 6, (0, 0));

            stroke.Add((3, 3));

            CollectionAssert.AreEqual(new[] { (0, 0), (1, 1), (2, 2), (3, 3) }, stroke.Cells);
        }

        [Test]
        public void Add_DragLeavesAndReentersBoard_OffBoardCellsDropped()
        {
            var stroke = Pencil(Symmetry.Off, 3, 2, (1, 0));

            stroke.Add((5, 0));
            stroke.Add((5, 1));
            stroke.Add((0, 1));

            CollectionAssert.AreEqual(new[] { (1, 0), (2, 0), (2, 1), (1, 1), (0, 1) }, stroke.Cells);
        }

        [Test]
        public void Begin_VerticalSymmetryEvenWidth_AddsMirrorCell()
        {
            var stroke = Pencil(Symmetry.Vertical, 4, 3, (0, 1));

            CollectionAssert.AreEqual(new[] { (0, 1), (3, 1) }, stroke.Cells);
        }

        [Test]
        public void Begin_VerticalSymmetryOddWidthCentreColumn_MirrorsOntoItself()
        {
            var stroke = Pencil(Symmetry.Vertical, 5, 3, (2, 0));

            CollectionAssert.AreEqual(new[] { (2, 0) }, stroke.Cells);
        }

        [Test]
        public void Begin_HorizontalSymmetry_AddsMirrorRow()
        {
            var stroke = Pencil(Symmetry.Horizontal, 3, 4, (1, 0));

            CollectionAssert.AreEqual(new[] { (1, 0), (1, 3) }, stroke.Cells);
        }

        [Test]
        public void Begin_BothSymmetry_FourCells()
        {
            var stroke = Pencil(Symmetry.Both, 4, 4, (0, 1));

            CollectionAssert.AreEquivalent(new[] { (0, 1), (3, 1), (0, 2), (3, 2) }, stroke.Cells);
        }

        [Test]
        public void Cells_VerticalSymmetry_SameCellsAsSymmetricPencil()
        {
            var stroke = Pencil(Symmetry.Vertical, 5, 2, (0, 0));
            stroke.Add((1, 1));
            var painted = Draft(".....", ".....");
            var expected = Draft(".....", ".....");

            foreach (var cell in stroke.Cells)
            {
                BoardTools.Pencil(painted, cell.X, cell.Y, A);
            }

            BoardTools.SymmetricPencil(expected, 0, 0, A, SymmetryAxis.Vertical);
            BoardTools.SymmetricPencil(expected, 1, 1, A, SymmetryAxis.Vertical);
            CollectionAssert.AreEqual(Rows(expected), Rows(painted));
        }

        [Test]
        public void Add_Rectangle_MovesCornerWithoutCollectingCells()
        {
            var stroke = new StrokeBuilder();
            stroke.Begin(BoardTool.Rectangle, Symmetry.Both, 5, 5, (3, 3));

            stroke.Add((1, 0));

            Assert.AreEqual(0, stroke.Cells.Count);
            Assert.AreEqual((3, 3), stroke.Start);
            Assert.AreEqual((1, 0), stroke.Current);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void RectangleCells_PartlyOffBoard_SameCellsAsBoardToolsRectangle(bool filled)
        {
            var stroke = new StrokeBuilder();
            stroke.Begin(BoardTool.Rectangle, Symmetry.Off, 5, 4, (4, 3));
            stroke.Add((1, -2));
            var expected = Draft(".....", ".....", ".....", ".....");
            BoardTools.Rectangle(expected, 4, 3, 1, -2, A, filled);
            var painted = Draft(".....", ".....", ".....", ".....");

            foreach (var cell in stroke.RectangleCells(filled))
            {
                BoardTools.Pencil(painted, cell.X, cell.Y, A);
            }

            CollectionAssert.AreEqual(Rows(expected), Rows(painted));
        }

        [Test]
        public void Begin_AfterEnd_StartsAnEmptyStroke()
        {
            var stroke = Pencil(Symmetry.Off, 4, 4, (0, 0));
            stroke.Add((3, 0));
            stroke.End();

            stroke.Begin(BoardTool.Eraser, Symmetry.Off, 4, 4, (2, 2));

            Assert.IsTrue(stroke.IsActive);
            CollectionAssert.AreEqual(new[] { (2, 2) }, stroke.Cells);
        }

        [Test]
        public void Begin_Fill_Throws()
        {
            Assert.Throws<ArgumentException>(() => new StrokeBuilder().Begin(BoardTool.Fill, Symmetry.Off, 4, 4, (0, 0)));
        }

        [Test]
        public void Add_SelectStroke_RectangleShapedWithoutCollectingCells()
        {
            var stroke = new StrokeBuilder();
            stroke.Begin(BoardTool.Select, Symmetry.Both, 4, 4, (0, 0));

            stroke.Add((2, 1));

            Assert.IsTrue(stroke.IsRectangleShaped);
            Assert.AreEqual((2, 1), stroke.Current);
            CollectionAssert.IsEmpty(stroke.Cells);
        }

        [Test]
        public void Add_WithoutBegin_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => new StrokeBuilder().Add((0, 0)));
        }

        private static StrokeBuilder Pencil(Symmetry symmetry, int width, int height, (int X, int Y) start)
        {
            var stroke = new StrokeBuilder();
            stroke.Begin(BoardTool.Pencil, symmetry, width, height, start);
            return stroke;
        }
    }
}
