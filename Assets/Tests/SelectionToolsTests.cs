using LoopBlast.Core;
using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;
using static LoopBlast.Tests.DraftFixtures;

namespace LoopBlast.Tests
{
    /// <summary>The Level Editor's selection operations: delete, move, copy and paste (Module 11).</summary>
    public sealed class SelectionToolsTests
    {
        [Test]
        public void Delete_CellsAndElement_CubesEmptiedElementRemoved()
        {
            var draft = Draft("AAB.", "AAB.");
            ElementTools.Create(draft, ElementType.HardPixel, C, 3, 0, 3, 1, 6);
            var selection = Rectangle(draft, 1, 0, 3, 1);

            SelectionTools.Delete(draft, selection);

            CollectionAssert.AreEqual(new[] { "A...", "A..." }, Rows(draft));
            CollectionAssert.IsEmpty(draft.Elements);
        }

        [Test]
        public void Delete_ElementOnlyPartlyInside_ElementStays()
        {
            var draft = Draft("....");
            ElementTools.Create(draft, ElementType.HardPixel, A, 1, 0, 2, 0, 6);

            SelectionTools.Delete(draft, Rectangle(draft, 0, 0, 1, 0));

            Assert.AreEqual(1, draft.Elements.Count);
        }

        [Test]
        public void Move_OntoCubes_TargetCubesReplacedIncludingByHoles()
        {
            var draft = Draft("A.BB");
            var selection = Rectangle(draft, 0, 0, 1, 0);

            var removed = SelectionTools.Move(draft, selection, 2, 0);

            Assert.AreEqual(0, removed);
            CollectionAssert.AreEqual(new[] { "..A." }, Rows(draft));
        }

        [Test]
        public void Move_OverlappingItsOwnSource_ContentShiftsIntact()
        {
            var draft = Draft("ABC.");
            var selection = Rectangle(draft, 0, 0, 2, 0);

            SelectionTools.Move(draft, selection, 1, 0);

            CollectionAssert.AreEqual(new[] { ".ABC" }, Rows(draft));
        }

        [Test]
        public void Move_CubesAndElementTogether_ElementMovesWithCubes()
        {
            var draft = Draft("A...", "....");
            ElementTools.Create(draft, ElementType.HardPixel, B, 1, 0, 1, 0, 6);
            var selection = Rectangle(draft, 0, 0, 1, 0);

            SelectionTools.Move(draft, selection, 2, 1);

            CollectionAssert.AreEqual(new[] { "....", "..A." }, Rows(draft));
            Assert.IsTrue(draft.Elements[0].ContentEquals(new DraftElement(ElementType.HardPixel, B, 3, 1, 1, 1, 6)));
        }

        [Test]
        public void Move_TargetTouchesForeignElementByOneCell_ElementRemovedWholeAndCounted()
        {
            var draft = Draft("A.....", "......", "......");
            ElementTools.Create(draft, ElementType.HardPixel, B, 2, 1, 4, 2, 10);
            ElementTools.Create(draft, ElementType.HardPixel, C, 5, 0, 5, 0, 3);
            var selection = Rectangle(draft, 0, 0, 1, 1);

            CollectionAssert.AreEqual(new[] { 0 }, SelectionTools.TouchedElements(draft, selection, 1, 0));
            var removed = SelectionTools.Move(draft, selection, 1, 0);

            Assert.AreEqual(1, removed);
            Assert.AreEqual(1, draft.Elements.Count);
            Assert.AreEqual(C, draft.Elements[0].ColorIndex);
            CollectionAssert.AreEqual(new[] { ".A....", "......", "......" }, Rows(draft));
        }

        [Test]
        public void Move_DirectlySelectedElementOntoCubes_CubesUnderItCleared()
        {
            var draft = Draft("..AA");
            ElementTools.Create(draft, ElementType.HardPixel, B, 0, 0, 1, 0, 6);
            var selection = new BoardSelection();
            selection.SelectElement(draft, 0);

            SelectionTools.Move(draft, selection, 2, 0);

            CollectionAssert.AreEqual(new[] { "...." }, Rows(draft));
            Assert.AreEqual(2, draft.Elements[0].X);
        }

        [Test]
        public void Move_TargetOffBoard_ThrowsAndChangesNothing()
        {
            var draft = Draft("AB.");
            ElementTools.Create(draft, ElementType.HardPixel, C, 2, 0, 2, 0, 6);
            var before = draft.Clone();

            Assert.Throws<System.ArgumentException>(() => SelectionTools.Move(draft, Rectangle(draft, 0, 0, 1, 0), -1, 0));
            Assert.Throws<System.ArgumentException>(() => SelectionTools.Move(draft, Rectangle(draft, 1, 0, 2, 0), 1, 0));

            Assert.IsTrue(draft.ContentEquals(before));
        }

        [Test]
        public void Move_OneUndoStepForMoveAndRemovals()
        {
            var editor = new DraftEditor(Draft("A...", "...."));
            editor.Apply("Create", d => ElementTools.Create(d, ElementType.HardPixel, B, 1, 1, 1, 1, 6));
            var original = editor.Current;
            var selection = Rectangle(original, 0, 0, 0, 0);
            var removed = 0;

            var result = editor.Apply("Move selection", d => removed = SelectionTools.Move(d, selection, 1, 1));

            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(1, removed);
            Assert.AreEqual(2, editor.History.UndoCount);
            editor.Undo();
            Assert.AreSame(original, editor.Current);
        }

        [Test]
        public void Move_Rejected_DraftAndHistoryUnchanged()
        {
            var editor = new DraftEditor(Draft("AB"));
            var original = editor.Current;
            var selection = Rectangle(original, 0, 0, 1, 0);

            var result = editor.Apply("Nudge", d => SelectionTools.Move(d, selection, 0, 1));

            Assert.IsFalse(result.IsSuccess);
            Assert.AreSame(original, editor.Current);
            Assert.AreEqual(0, editor.History.UndoCount);
        }

        [Test]
        public void Delete_OneUndoStep()
        {
            var editor = new DraftEditor(Draft("AB"));
            var original = editor.Current;
            var selection = Rectangle(original, 0, 0, 1, 0);

            editor.Apply("Delete selection", d => SelectionTools.Delete(d, selection));

            CollectionAssert.AreEqual(new[] { ".." }, Rows(editor.Current));
            Assert.AreEqual(1, editor.History.UndoCount);
            editor.Undo();
            Assert.AreSame(original, editor.Current);
        }

        [Test]
        public void CopyPaste_RoundTrip_HolesAndElementsKept()
        {
            var draft = Draft("A.B...", "......", "......");
            ElementTools.Create(draft, ElementType.HardPixel, C, 1, 0, 1, 1, 7);
            var clipboard = SelectionTools.Copy(draft, Rectangle(draft, 0, 0, 2, 1));

            SelectionTools.Paste(draft, clipboard, 3, 1);

            CollectionAssert.AreEqual(new[] { "A.B...", "...A.B", "......" }, Rows(draft));
            Assert.AreEqual(2, draft.Elements.Count);
            Assert.IsTrue(draft.Elements[1].ContentEquals(new DraftElement(ElementType.HardPixel, C, 4, 1, 1, 2, 7)));
        }

        [Test]
        public void Paste_HolesOverCubes_CubesEmptied()
        {
            var draft = Draft("A.", "BB");
            var clipboard = SelectionTools.Copy(draft, Rectangle(draft, 0, 0, 1, 0));

            SelectionTools.Paste(draft, clipboard, 0, 1);

            CollectionAssert.AreEqual(new[] { "A.", "A." }, Rows(draft));
        }

        [Test]
        public void Paste_ElementOnlyClipboard_PlacedWithItsTopLeftAtTarget()
        {
            var draft = Draft("....", "....");
            ElementTools.Create(draft, ElementType.HardPixel, A, 0, 0, 1, 0, 4);
            var selection = new BoardSelection();
            selection.SelectElement(draft, 0);
            var clipboard = SelectionTools.Copy(draft, selection);

            SelectionTools.Paste(draft, clipboard, 2, 1);

            Assert.AreEqual(0, clipboard.OriginX);
            Assert.IsNull(clipboard.Cells);
            Assert.IsTrue(draft.Elements[1].ContentEquals(new DraftElement(ElementType.HardPixel, A, 2, 1, 2, 1, 4)));
        }

        [Test]
        public void Paste_TouchingElement_RemovedWholeAndCounted()
        {
            var draft = Draft("A...", "....");
            ElementTools.Create(draft, ElementType.HardPixel, B, 2, 0, 3, 1, 6);
            var clipboard = SelectionTools.Copy(draft, Rectangle(draft, 0, 0, 0, 0));

            CollectionAssert.AreEqual(new[] { 0 }, SelectionTools.PasteTouched(draft, clipboard, 3, 1));
            var removed = SelectionTools.Paste(draft, clipboard, 3, 1);

            Assert.AreEqual(1, removed);
            CollectionAssert.IsEmpty(draft.Elements);
            CollectionAssert.AreEqual(new[] { "A...", "...A" }, Rows(draft));
        }

        [Test]
        public void Paste_OffBoard_Rejected()
        {
            var editor = new DraftEditor(Draft("AB", ".."));
            var original = editor.Current;
            var clipboard = SelectionTools.Copy(original, Rectangle(original, 0, 0, 1, 0));

            var result = editor.Apply("Paste", d => SelectionTools.Paste(d, clipboard, 1, 1));

            Assert.IsFalse(result.IsSuccess);
            Assert.AreSame(original, editor.Current);
            Assert.AreEqual(0, editor.History.UndoCount);
        }

        [Test]
        public void Paste_ColorIndexNoLongerInPalette_RejectedWithMessage()
        {
            var editor = new DraftEditor(Draft("C.", ".."));
            var clipboard = SelectionTools.Copy(editor.Current, Rectangle(editor.Current, 0, 0, 0, 0));
            editor.Apply("Clear", BoardTools.Clear);
            editor.Apply("Remove color", d => PaletteTools.Remove(d, C));
            var before = editor.Current;
            var undoCount = editor.History.UndoCount;

            var result = editor.Apply("Paste", d => SelectionTools.Paste(d, clipboard, 1, 1));

            Assert.IsFalse(result.IsSuccess);
            StringAssert.Contains("color index 2", result.Error);
            Assert.AreSame(before, editor.Current);
            Assert.AreEqual(undoCount, editor.History.UndoCount);
        }

        [Test]
        public void Paste_OneUndoStep()
        {
            var editor = new DraftEditor(Draft("A.", ".."));
            var original = editor.Current;
            var clipboard = SelectionTools.Copy(original, Rectangle(original, 0, 0, 0, 0));

            editor.Apply("Paste", d => SelectionTools.Paste(d, clipboard, 1, 1));

            CollectionAssert.AreEqual(new[] { "A.", ".A" }, Rows(editor.Current));
            Assert.AreEqual(1, editor.History.UndoCount);
            editor.Undo();
            Assert.AreSame(original, editor.Current);
        }

        [Test]
        public void Copy_NothingSelected_Throws()
        {
            Assert.Throws<System.InvalidOperationException>(() => SelectionTools.Copy(Draft(".."), new BoardSelection()));
        }

        [Test]
        public void Move_SelectionNoLongerMatchesDraft_Throws()
        {
            var draft = Draft("...");
            ElementTools.Create(draft, ElementType.HardPixel, A, 0, 0, 0, 0, 6);
            var selection = new BoardSelection();
            selection.SelectElement(draft, 0);
            ElementTools.Delete(draft, 0);

            Assert.Throws<System.InvalidOperationException>(() => SelectionTools.Move(draft, selection, 1, 0));
        }

        // Module 13: a moved or pasted Door keeps its housing end (D37).
        [Test]
        public void MoveAndPaste_Door_KeepHousingEnd()
        {
            var draft = Draft("....", "....", "....");
            ElementTools.CreateDoor(draft, B, 2, 0, 0, 0);
            Assert.IsFalse(draft.Elements[0].HousingAtStart);

            SelectionTools.Move(draft, Rectangle(draft, 0, 0, 2, 0), 1, 1);
            var clipboard = SelectionTools.Copy(draft, Rectangle(draft, 1, 1, 3, 1));
            SelectionTools.Paste(draft, clipboard, 0, 2);

            Assert.AreEqual(2, draft.Elements.Count);
            Assert.IsTrue(draft.Elements[0].ContentEquals(new DraftElement(ElementType.Door, B, 1, 1, 3, 1, 6, false)));
            Assert.IsTrue(draft.Elements[1].ContentEquals(new DraftElement(ElementType.Door, B, 0, 2, 3, 1, 6, false)));
        }

        // Module 17: moving a selected Snake carries its path and clears the Cubes it lands on, only on the path.
        [Test]
        public void Move_SelectedSnake_PathMovesCubesOnNewPathCleared()
        {
            var draft = Draft("......", "...AAA", "...AAA");
            ElementTools.CreateSnake(draft, B, new[] { (0, 0), (0, 1), (1, 1) });
            var selection = new BoardSelection();
            selection.SelectElement(draft, 0);

            var removed = SelectionTools.Move(draft, selection, 3, 1);

            Assert.AreEqual(0, removed);
            CollectionAssert.AreEqual(new[] { (3, 1), (3, 2), (4, 2) }, draft.Elements[0].Path);
            CollectionAssert.AreEqual(new[] { "......", "....AA", ".....A" }, Rows(draft));
        }

        // A Snake is touched only on its path: moving it so that a Key falls inside its new bounding rectangle but off
        // the path removes nothing; moving it onto the Key removes the Key.
        [Test]
        public void Move_SnakeRectangleOverElementWithoutSharedCell_NothingRemoved()
        {
            var draft = Draft("....", "....", "....");
            ElementTools.CreateSnake(draft, A, new[] { (0, 0), (1, 0), (2, 0), (2, 1), (2, 2) });
            ElementTools.CreateKey(draft, 1, 2);
            var selection = new BoardSelection();
            selection.SelectElement(draft, 0);

            CollectionAssert.IsEmpty(SelectionTools.TouchedElements(draft, selection, 1, 0));
            CollectionAssert.AreEqual(new[] { 1 }, SelectionTools.TouchedElements(draft, selection, -1, 0));
            var removed = SelectionTools.Move(draft, selection, 1, 0);

            Assert.AreEqual(0, removed);
            Assert.AreEqual(2, draft.Elements.Count);
        }

        // Copy and paste keep a Snake's path, relative to the pasted top-left.
        [Test]
        public void CopyThenPaste_Snake_PathKeptAtNewPlace()
        {
            var draft = Draft(".....", ".....", ".....");
            ElementTools.CreateSnake(draft, C, new[] { (1, 0), (0, 0), (0, 1) });
            var selection = new BoardSelection();
            selection.SelectElement(draft, 0);
            var clipboard = SelectionTools.Copy(draft, selection);

            SelectionTools.Paste(draft, clipboard, 3, 1);

            Assert.AreEqual(2, draft.Elements.Count);
            CollectionAssert.AreEqual(new[] { (4, 1), (3, 1), (3, 2) }, draft.Elements[1].Path);
            Assert.AreEqual(C, draft.Elements[1].ColorIndex);
        }

        // Module 19: a rectangle selection holding an Ice and its Cubes moves both together.
        [Test]
        public void Move_IceWithItsCubes_BothMove()
        {
            var draft = Draft("AB...", ".....");
            ElementTools.CreateIce(draft, 0, 0, 1, 0, 5);

            SelectionTools.Move(draft, Rectangle(draft, 0, 0, 1, 0), 3, 1);

            CollectionAssert.AreEqual(new[] { ".....", "...AB" }, Rows(draft));
            Assert.AreEqual((3, 1), (draft.Elements[0].X, draft.Elements[0].Y));
        }

        // Module 19: an Ice selected alone moves without its Cubes, and lands over the target's Cubes, which stay.
        [Test]
        public void Move_IceAlone_CubesStayTargetCubesKept()
        {
            var draft = Draft("AB.CC");
            ElementTools.CreateIce(draft, 0, 0, 1, 0, 5);
            var selection = new BoardSelection();
            selection.SelectElement(draft, 0);

            var removed = SelectionTools.Move(draft, selection, 3, 0);

            Assert.AreEqual(0, removed);
            CollectionAssert.AreEqual(new[] { "AB.CC" }, Rows(draft));
            Assert.AreEqual(3, draft.Elements[0].X);
        }

        // Module 19: Cubes moved or pasted under an Ice do not remove it; Cubes may lie under Ice (D46).
        [Test]
        public void MoveAndPaste_CubesUnderIce_IceKept()
        {
            var draft = Draft("AB...", ".....");
            ElementTools.CreateIce(draft, 3, 0, 4, 1, 5);
            var cubes = Rectangle(draft, 0, 0, 1, 0);

            CollectionAssert.IsEmpty(SelectionTools.TouchedElements(draft, cubes, 3, 0));
            var clipboard = SelectionTools.Copy(draft, cubes);
            var removed = SelectionTools.Paste(draft, clipboard, 3, 1);

            Assert.AreEqual(0, removed);
            Assert.AreEqual(1, draft.Elements.Count);
            CollectionAssert.AreEqual(new[] { "AB...", "...AB" }, Rows(draft));
        }

        // Module 19: an element moved onto an Ice removes it whole, as any element a move lands on; the Cubes stay.
        [Test]
        public void Move_ElementOntoIce_IceRemovedCubesStay()
        {
            var draft = Draft("..AA");
            ElementTools.Create(draft, ElementType.HardPixel, B, 0, 0, 0, 0, 6);
            ElementTools.CreateIce(draft, 2, 0, 3, 0, 5);
            var selection = new BoardSelection();
            selection.SelectElement(draft, 0);

            var removed = SelectionTools.Move(draft, selection, 3, 0);

            Assert.AreEqual(1, removed);
            Assert.AreEqual(1, draft.Elements.Count);
            Assert.AreEqual(ElementType.HardPixel, draft.Elements[0].Type);
            CollectionAssert.AreEqual(new[] { "..A." }, Rows(draft), "the Hard Pixel clears the Cube it lands on");
        }

        private static BoardSelection Rectangle(LevelDraft draft, int x0, int y0, int x1, int y1)
        {
            var selection = new BoardSelection();
            selection.SelectRectangle(draft, x0, y0, x1, y1);
            return selection;
        }
    }
}
