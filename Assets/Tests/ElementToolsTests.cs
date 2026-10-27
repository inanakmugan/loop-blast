using System;
using LoopBlast.Core;
using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;
using static LoopBlast.Tests.DraftFixtures;

namespace LoopBlast.Tests
{
    /// <summary>The Level Editor's element operations (Module 10).</summary>
    public sealed class ElementToolsTests
    {
        [Test]
        public void Create_CornersInAnyOrder_NormalizedRectangleAndCubesUnderCleared()
        {
            var draft = Draft("AAAA", "BBBB", "CCCC");

            var index = ElementTools.Create(draft, ElementType.HardPixel, B, 2, 1, 1, 0, ElementTools.DefaultHardPixelHitCount);

            Assert.AreEqual(0, index);
            Assert.IsTrue(draft.Elements[0].ContentEquals(new DraftElement(ElementType.HardPixel, B, 1, 0, 2, 2, 6)));
            CollectionAssert.AreEqual(new[] { "A..A", "B..B", "CCCC" }, Rows(draft));
        }

        [Test]
        public void Create_OffBoard_ThrowsAndChangesNothing()
        {
            var draft = Draft("AA", "AA");

            Assert.Throws<ArgumentException>(() => ElementTools.Create(draft, ElementType.HardPixel, A, 1, 1, 2, 1, 6));
            CollectionAssert.IsEmpty(draft.Elements);
        }

        [Test]
        public void Create_OverlappingAnotherElement_Throws()
        {
            var draft = Draft("....", "....");
            ElementTools.Create(draft, ElementType.HardPixel, A, 0, 0, 1, 1, 6);

            Assert.Throws<InvalidOperationException>(() => ElementTools.Create(draft, ElementType.HardPixel, B, 1, 1, 3, 1, 6));
        }

        [Test]
        public void Move_ToFreeCells_MovesAndClearsCubesThere()
        {
            var draft = Draft("....", "..BB");
            ElementTools.Create(draft, ElementType.HardPixel, A, 0, 0, 1, 0, 6);

            ElementTools.Move(draft, 0, 2, 1);

            Assert.AreEqual(2, draft.Elements[0].X);
            Assert.AreEqual(1, draft.Elements[0].Y);
            CollectionAssert.AreEqual(new[] { "....", "...." }, Rows(draft));
        }

        [Test]
        public void Move_OffBoardOrOntoElement_Throws()
        {
            var draft = Draft("....", "....");
            ElementTools.Create(draft, ElementType.HardPixel, A, 0, 0, 0, 0, 6);
            ElementTools.Create(draft, ElementType.HardPixel, B, 2, 0, 2, 0, 6);

            Assert.Throws<ArgumentException>(() => ElementTools.Move(draft, 0, -1, 0));
            Assert.Throws<InvalidOperationException>(() => ElementTools.Move(draft, 0, 2, 0));
            Assert.AreEqual(0, draft.Elements[0].X);
        }

        [Test]
        public void Delete_RemovesElementAndLeavesCellsEmpty()
        {
            var draft = Draft("A..");
            ElementTools.Create(draft, ElementType.HardPixel, B, 1, 0, 2, 0, 6);

            ElementTools.Delete(draft, 0);

            CollectionAssert.IsEmpty(draft.Elements);
            Assert.AreEqual(-1, draft.ElementAt(1, 0));
            CollectionAssert.AreEqual(new[] { "A.." }, Rows(draft));
        }

        [Test]
        public void SetColorAndHitCount_Edit()
        {
            var draft = Draft("...");
            ElementTools.Create(draft, ElementType.HardPixel, A, 0, 0, 0, 0, 6);

            ElementTools.SetColor(draft, 0, C);
            ElementTools.SetHitCount(draft, 0, 11);

            Assert.AreEqual(C, draft.Elements[0].ColorIndex);
            Assert.AreEqual(11, draft.Elements[0].HitCount);
            Assert.Throws<ArgumentOutOfRangeException>(() => ElementTools.SetColor(draft, 0, 7));
        }

        // Each tool step is one undo step: create, move, edit and delete, each undone in turn.
        [Test]
        public void DraftEditor_CreateMoveEditDelete_EachUndoes()
        {
            var editor = new DraftEditor(Draft("....", "...."));
            var start = editor.Current;

            editor.Apply("Create", d => ElementTools.Create(d, ElementType.HardPixel, A, 0, 0, 1, 0, 6));
            var created = editor.Current;
            editor.Apply("Move", d => ElementTools.Move(d, 0, 1, 1));
            var moved = editor.Current;
            editor.Apply("Hits", d => ElementTools.SetHitCount(d, 0, 9));
            var edited = editor.Current;
            editor.Apply("Delete", d => ElementTools.Delete(d, 0));
            CollectionAssert.IsEmpty(editor.Current.Elements);

            editor.Undo();
            Assert.IsTrue(editor.Current.ContentEquals(edited));
            editor.Undo();
            Assert.IsTrue(editor.Current.ContentEquals(moved));
            editor.Undo();
            Assert.IsTrue(editor.Current.ContentEquals(created));
            editor.Undo();
            Assert.IsTrue(editor.Current.ContentEquals(start));
        }

        // Module 12: a click places a 1x1 Key on a Cube Cell, clearing the Cube in the same undo step.
        [Test]
        public void CreateKey_OnCubeCell_KeyPlacedCubeClearedOneUndoStep()
        {
            var editor = new DraftEditor(Draft("AAA", "BBB"));
            var start = editor.Current;

            var result = editor.Apply("Create Key", d => ElementTools.CreateKey(d, 1, 0));

            Assert.IsTrue(result.IsSuccess);
            Assert.IsTrue(editor.Current.Elements[0].ContentEquals(DraftElement.Key(1, 0)));
            Assert.AreEqual(DraftElement.NoColor, editor.Current.Elements[0].ColorIndex);
            Assert.IsFalse(editor.Current.Elements[0].HasColor);
            CollectionAssert.AreEqual(new[] { "A.A", "BBB" }, Rows(editor.Current));
            editor.Undo();
            Assert.IsTrue(editor.Current.ContentEquals(start));
        }

        [Test]
        public void CreateKey_OnElementCell_Throws()
        {
            var draft = Draft("...", "...");
            ElementTools.CreateKey(draft, 0, 0);

            Assert.Throws<InvalidOperationException>(() => ElementTools.CreateKey(draft, 0, 0));
            Assert.Throws<ArgumentException>(() => ElementTools.CreateKey(draft, 3, 0));
        }

        // A Key has neither a Color nor a hit count to edit.
        [Test]
        public void SetColorOrHitCount_Key_Throws()
        {
            var draft = Draft("...");
            ElementTools.CreateKey(draft, 2, 0);

            Assert.Throws<InvalidOperationException>(() => ElementTools.SetColor(draft, 0, A));
            Assert.Throws<InvalidOperationException>(() => ElementTools.SetHitCount(draft, 0, 3));
        }

        // The draft builds a Key without a Color, whatever the stored index.
        [Test]
        public void TryBuildElements_Key_NoColor()
        {
            var draft = Draft("...");
            ElementTools.CreateKey(draft, 1, 0);

            Assert.IsTrue(draft.TryBuildElements(out var built, out _));
            Assert.AreEqual(ElementType.Key, built[0].Type);
            Assert.IsNull(built[0].Color);
        }

        // Module 13, D37: the line follows the drag's longer axis and the press Cell is the housing end.
        [TestCase(1, 1, 4, 2, 1, 1, 4, 1, true, TestName = "DoorLine_DragRight_HorizontalHousingAtStart")]
        [TestCase(4, 1, 1, 2, 1, 1, 4, 1, false, TestName = "DoorLine_DragLeft_HorizontalHousingAtEnd")]
        [TestCase(2, 0, 3, 3, 2, 0, 1, 4, true, TestName = "DoorLine_DragDown_VerticalHousingAtStart")]
        [TestCase(2, 3, 1, 0, 2, 0, 1, 4, false, TestName = "DoorLine_DragUp_VerticalHousingAtEnd")]
        [TestCase(1, 1, 3, 3, 1, 1, 3, 1, true, TestName = "DoorLine_DiagonalTie_Horizontal")]
        [TestCase(2, 2, 2, 2, 2, 2, 1, 1, true, TestName = "DoorLine_Click_OneByOneHousingAtStart")]
        public void DoorLine_Cases(int pressX, int pressY, int currentX, int currentY, int x, int y, int width, int height, bool housingAtStart)
        {
            var line = ElementTools.DoorLine(pressX, pressY, currentX, currentY);

            Assert.AreEqual((x, y, width, height, housingAtStart), line);
        }

        // D37: a new Door's hit count is DoorHitCountPerCell x length; Cubes under it are cleared.
        [Test]
        public void CreateDoor_DragLeft_LineHousingAtPressCellDefaultHitCount()
        {
            var draft = Draft("AAAAA", "BBBBB");

            var index = ElementTools.CreateDoor(draft, C, 3, 1, 0, 0);

            Assert.AreEqual(0, index);
            var expected = new DraftElement(ElementType.Door, C, 0, 1, 4, 1, ElementTools.DoorHitCountPerCell * 4, false);
            Assert.IsTrue(draft.Elements[0].ContentEquals(expected));
            CollectionAssert.AreEqual(new[] { "AAAAA", "....B" }, Rows(draft));
        }

        [Test]
        public void CreateDoor_OffBoardOrOverlapping_Throws()
        {
            var draft = Draft("....", "....");
            ElementTools.CreateKey(draft, 2, 0);

            Assert.Throws<ArgumentException>(() => ElementTools.CreateDoor(draft, A, 0, 1, 5, 1));
            Assert.Throws<InvalidOperationException>(() => ElementTools.CreateDoor(draft, A, 0, 0, 3, 0));
            Assert.AreEqual(1, draft.Elements.Count);
        }

        // Flip housing is one undo step; a Door's housing survives a move.
        [Test]
        public void DraftEditor_CreateDoorFlipMove_HousingKeptAndEachUndoes()
        {
            var editor = new DraftEditor(Draft("....", "...."));
            var start = editor.Current;

            editor.Apply("Create Door", d => ElementTools.CreateDoor(d, A, 0, 0, 2, 0));
            var created = editor.Current;
            editor.Apply("Flip housing", d => ElementTools.FlipHousing(d, 0));
            var flipped = editor.Current;
            editor.Apply("Move", d => ElementTools.Move(d, 0, 1, 1));

            Assert.IsTrue(created.Elements[0].HousingAtStart);
            Assert.IsFalse(flipped.Elements[0].HousingAtStart);
            Assert.IsFalse(editor.Current.Elements[0].HousingAtStart, "a moved Door keeps its housing end");
            Assert.AreEqual(1, editor.Current.Elements[0].X);
            editor.Undo();
            Assert.IsTrue(editor.Current.ContentEquals(flipped));
            editor.Undo();
            Assert.IsTrue(editor.Current.ContentEquals(created));
            editor.Undo();
            Assert.IsTrue(editor.Current.ContentEquals(start));
        }

        [Test]
        public void FlipHousing_NotADoor_Throws()
        {
            var draft = Draft("...");
            ElementTools.Create(draft, ElementType.HardPixel, A, 0, 0, 1, 0, 6);

            Assert.Throws<InvalidOperationException>(() => ElementTools.FlipHousing(draft, 0));
        }

        // The draft builds a Door with its housing end.
        [Test]
        public void TryBuildElements_Door_KeepsHousingEnd()
        {
            var draft = Draft("....");
            ElementTools.CreateDoor(draft, B, 3, 0, 0, 0);

            Assert.IsTrue(draft.TryBuildElements(out var built, out _));
            Assert.AreEqual(ElementType.Door, built[0].Type);
            Assert.IsFalse(built[0].HousingAtStart);
            Assert.AreEqual(8, built[0].HitCount);
        }

        [Test]
        public void DraftEditor_RejectedCreate_FailureAndNoStep()
        {
            var editor = new DraftEditor(Draft("..", ".."));

            var result = editor.Apply("Create", d => ElementTools.Create(d, ElementType.HardPixel, A, 0, 0, 5, 0, 6));

            Assert.IsFalse(result.IsSuccess);
            CollectionAssert.IsEmpty(editor.Current.Elements);
        }
    }
}
