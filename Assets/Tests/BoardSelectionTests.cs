using System;
using LoopBlast.Core;
using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;
using static LoopBlast.Tests.DraftFixtures;

namespace LoopBlast.Tests
{
    /// <summary>The Level Editor's board selection model (Module 11).</summary>
    public sealed class BoardSelectionTests
    {
        [Test]
        public void SelectRectangle_ElementsFullyInside_OnlyThoseSelected()
        {
            var draft = Draft("......", "......", "......");
            ElementTools.Create(draft, ElementType.HardPixel, A, 1, 0, 2, 0, 6);
            ElementTools.Create(draft, ElementType.HardPixel, B, 3, 1, 4, 1, 6);
            var selection = new BoardSelection();

            selection.SelectRectangle(draft, 0, 0, 3, 2);

            Assert.AreEqual((0, 0, 4, 3), selection.Cells);
            CollectionAssert.AreEqual(new[] { 0 }, selection.ElementIndices(draft));
            Assert.IsFalse(selection.IsElementSelected(draft, 1));
        }

        [Test]
        public void SelectRectangle_CornersReversedAndPartlyOffBoard_ClippedAndNormalized()
        {
            var draft = Draft("...", "...");
            var selection = new BoardSelection();

            selection.SelectRectangle(draft, 4, 1, 1, -2);

            Assert.AreEqual((1, 0, 2, 2), selection.Cells);
        }

        [Test]
        public void SelectRectangle_WhollyOffBoard_Empty()
        {
            var draft = Draft("...", "...");
            var selection = new BoardSelection();

            selection.SelectRectangle(draft, 5, 5, 7, 7);

            Assert.IsTrue(selection.IsEmpty);
        }

        [Test]
        public void SelectElement_ReplacesCellSelection()
        {
            var draft = Draft("....", "....");
            ElementTools.Create(draft, ElementType.HardPixel, A, 2, 0, 3, 1, 6);
            var selection = new BoardSelection();
            selection.SelectCell(draft, 0, 0);

            selection.SelectElement(draft, 0);

            Assert.IsNull(selection.Cells);
            Assert.IsTrue(selection.Contains(3, 1));
            Assert.IsFalse(selection.Contains(0, 0));
            Assert.AreEqual((2, 0, 2, 2), selection.Bounds);
        }

        [Test]
        public void SelectCell_OffBoard_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new BoardSelection().SelectCell(Draft(".."), 2, 0));
        }

        [Test]
        public void ElementIndices_AnotherElementRemovedBefore_FollowsTheShiftedIndex()
        {
            var draft = Draft("....");
            ElementTools.Create(draft, ElementType.HardPixel, A, 0, 0, 0, 0, 6);
            ElementTools.Create(draft, ElementType.HardPixel, B, 2, 0, 2, 0, 6);
            var selection = new BoardSelection();
            selection.SelectElement(draft, 1);

            ElementTools.Delete(draft, 0);
            selection.Clamp(draft);

            CollectionAssert.AreEqual(new[] { 0 }, selection.ElementIndices(draft));
        }

        [Test]
        public void Clamp_SelectedElementHitCountEdited_SelectionKept()
        {
            var draft = Draft("...");
            ElementTools.Create(draft, ElementType.HardPixel, A, 0, 0, 1, 0, 6);
            var selection = new BoardSelection();
            selection.SelectElement(draft, 0);

            ElementTools.SetHitCount(draft, 0, 9);
            selection.Clamp(draft);

            Assert.IsTrue(selection.IsElementSelected(draft, 0));
        }

        [Test]
        public void Clamp_BoardResized_Cleared()
        {
            var editor = new DraftEditor(Draft("AAA", "AAA", "AAA"));
            var selection = new BoardSelection();
            selection.SelectRectangle(editor.Current, 0, 0, 1, 1);

            editor.Apply("Resize", d => BoardTools.Resize(d, 4, 3, ResizeAnchor.TopLeft));
            selection.Clamp(editor.Current);

            Assert.IsTrue(selection.IsEmpty);
        }

        [Test]
        public void Clamp_UndoRemovesSelectedElement_Cleared()
        {
            var editor = new DraftEditor(Draft("....", "...."));
            editor.Apply("Create", d => ElementTools.Create(d, ElementType.HardPixel, A, 0, 0, 1, 1, 6));
            var selection = new BoardSelection();
            selection.SelectRectangle(editor.Current, 0, 0, 3, 1);

            editor.Undo();
            selection.Clamp(editor.Current);

            Assert.IsTrue(selection.IsEmpty);
        }

        [Test]
        public void Clamp_UndoOfCubeEdit_CellSelectionKept()
        {
            var editor = new DraftEditor(Draft("AA", "AA"));
            editor.Apply("Erase", d => BoardTools.Erase(d, 0, 0));
            var selection = new BoardSelection();
            selection.SelectRectangle(editor.Current, 0, 0, 1, 0);

            editor.Undo();
            selection.Clamp(editor.Current);

            Assert.AreEqual((0, 0, 2, 1), selection.Cells);
        }

        [Test]
        public void DropMissingElements_OneSelectedElementErased_OnlyItLeavesTheSelection()
        {
            var draft = Draft("....", "....");
            ElementTools.Create(draft, ElementType.HardPixel, A, 0, 0, 0, 0, 6);
            ElementTools.Create(draft, ElementType.HardPixel, B, 2, 0, 2, 0, 6);
            var selection = new BoardSelection();
            selection.SelectRectangle(draft, 0, 0, 3, 1);

            BoardTools.EraseWithElements(draft, new[] { (0, 0) });
            selection.DropMissingElements(draft);
            selection.Clamp(draft);

            Assert.AreEqual((0, 0, 4, 2), selection.Cells);
            CollectionAssert.AreEqual(new[] { 0 }, selection.ElementIndices(draft));
            Assert.AreEqual(B, draft.Elements[0].ColorIndex);
        }

        [Test]
        public void Offset_ShiftsCellsAndElements()
        {
            var draft = Draft("....", "....");
            ElementTools.Create(draft, ElementType.HardPixel, A, 0, 0, 0, 0, 6);
            var selection = new BoardSelection();
            selection.SelectRectangle(draft, 0, 0, 1, 0);

            selection.Offset(2, 1);

            Assert.AreEqual((2, 1, 2, 1), selection.Cells);
            Assert.AreEqual((2, 1, 1, 1), selection.ElementRects[0]);
        }

        [Test]
        public void SelectPasted_ClipboardAt_SelectsPlacedCellsAndElements()
        {
            var draft = Draft("A...", "....");
            ElementTools.Create(draft, ElementType.HardPixel, B, 1, 0, 1, 0, 6);
            var selection = new BoardSelection();
            selection.SelectRectangle(draft, 0, 0, 1, 0);
            var clipboard = SelectionTools.Copy(draft, selection);

            selection.SelectPasted(draft, clipboard, 2, 1);

            Assert.AreEqual((2, 1, 2, 1), selection.Cells);
            Assert.AreEqual((3, 1, 1, 1), selection.ElementRects[0]);
        }

        // Module 17: an element inside a Snake's bounding rectangle is a different element; selecting either selects
        // only that one, and a rectangle selection takes the Snake when its whole path lies inside.
        [Test]
        public void SelectElementAndRectangle_KeyInsideSnakeRectangle_SelectedApart()
        {
            var draft = Draft("....", "....", "....");
            ElementTools.CreateSnake(draft, A, new[] { (0, 0), (1, 0), (2, 0), (2, 1), (2, 2) });
            ElementTools.CreateKey(draft, 0, 2);
            var selection = new BoardSelection();

            selection.SelectElement(draft, 1);
            CollectionAssert.AreEqual(new[] { 1 }, selection.ElementIndices(draft));
            Assert.IsFalse(selection.IsElementSelected(draft, 0));
            Assert.IsFalse(selection.Contains(2, 2));

            selection.SelectRectangle(draft, 0, 0, 2, 2);
            CollectionAssert.AreEqual(new[] { 0, 1 }, selection.ElementIndices(draft));
            selection.SelectRectangle(draft, 1, 0, 3, 2);
            CollectionAssert.IsEmpty(selection.ElementIndices(draft), "the Snake's head (0, 0) is outside");
        }

        // A selected Snake contains its path Cells only; a Reverse keeps it selected.
        [Test]
        public void Contains_SelectedSnake_PathOnlyAndReverseKeepsSelection()
        {
            var draft = Draft("...", "...");
            ElementTools.CreateSnake(draft, A, new[] { (0, 0), (1, 0), (1, 1) });
            var selection = new BoardSelection();
            selection.SelectElement(draft, 0);

            ElementTools.Reverse(draft, 0);
            selection.Clamp(draft);

            Assert.IsTrue(selection.Contains(1, 1));
            Assert.IsFalse(selection.Contains(0, 1), "inside the rectangle, off the path");
            CollectionAssert.AreEqual(new[] { 0 }, selection.ElementIndices(draft));
        }

        // Moving the selection shifts the remembered path, so the moved Snake stays selected.
        [Test]
        public void Offset_AfterSnakeMove_SnakeStillSelected()
        {
            var draft = Draft("....", "....");
            ElementTools.CreateSnake(draft, A, new[] { (0, 0), (0, 1), (1, 1) });
            var selection = new BoardSelection();
            selection.SelectElement(draft, 0);

            SelectionTools.Move(draft, selection, 2, 0);
            selection.Offset(2, 0);

            Assert.IsTrue(selection.MatchesDraft(draft));
            Assert.IsTrue(selection.Contains(3, 1));
            Assert.IsFalse(selection.Contains(0, 0));
        }
    }
}
