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

        // D62: a click places the smallest Pipe with the press Cell as its top-left corner.
        [Test]
        public void PipeRect_Click_TopLeftThreeByThree()
        {
            Assert.AreEqual((2, 5, 3, 3), ElementTools.PipeRect(2, 5, 2, 5));
        }

        // D62: the side is the drag's longer side; the square grows from the press Cell toward the drag.
        [TestCase(10, 10, 15, 12, 10, 10, 6)]
        [TestCase(10, 10, 5, 12, 5, 10, 6)]
        [TestCase(10, 10, 12, 5, 10, 5, 6)]
        [TestCase(10, 10, 4, 4, 4, 4, 7)]
        [TestCase(10, 10, 11, 10, 10, 10, 3)]
        public void PipeRect_Drag_SquareFromPressCellTowardTheDrag(int px, int py, int cx, int cy, int x, int y, int side)
        {
            Assert.AreEqual((x, y, side, side), ElementTools.PipeRect(px, py, cx, cy));
        }

        // D62: a drag longer than 8 Cells still places an 8x8 Pipe.
        [Test]
        public void PipeRect_LongDrag_ClampedToMaxSize()
        {
            Assert.AreEqual((0, 0, ElementRules.PipeMaxSize, ElementRules.PipeMaxSize), ElementTools.PipeRect(0, 0, 20, 3));
            Assert.AreEqual((12, 19, 8, 8), ElementTools.PipeRect(19, 19, 0, 19));
        }

        // D62: a dragged 6x6 Pipe clears the Cubes under it and builds with its size.
        [Test]
        public void CreatePipe_Drag_SixBySixCubesClearedBuilds()
        {
            var draft = Draft("AAAAAAAA", "AAAAAAAA", "AAAAAAAA", "AAAAAAAA", "AAAAAAAA", "AAAAAAAA", "AAAAAAAA", "AAAAAAAA");

            var index = ElementTools.CreatePipe(draft, B, 1, 1, 6, 4);

            Assert.AreEqual((1, 1, 6, 6), (draft.Elements[index].X, draft.Elements[index].Y, draft.Elements[index].Width, draft.Elements[index].Height));
            CollectionAssert.AreEqual(
                new[] { "AAAAAAAA", "A......A", "A......A", "A......A", "A......A", "A......A", "A......A", "AAAAAAAA" }, Rows(draft));
            Assert.IsTrue(draft.TryBuildElements(out var built, out _));
            Assert.AreEqual(6, built[0].Width);
            Assert.AreEqual(6, built[0].Height);
        }

        // D62: a dragged Pipe that would leave the board or overlap an element is refused with a message.
        [Test]
        public void DraftEditor_CreatePipeDragNotFittingOrOverlapping_FailureWithMessageNoStep()
        {
            var editor = new DraftEditor(Draft("........", "........", "........", "........", "........", "........"));
            editor.Apply("Create Key", d => ElementTools.CreateKey(d, 7, 5));
            var before = editor.Current;

            var offBoard = editor.Apply("Create Pipe", d => ElementTools.CreatePipe(d, A, 0, 0, 6, 6));
            var overlapping = editor.Apply("Create Pipe", d => ElementTools.CreatePipe(d, A, 7, 5, 3, 1));

            Assert.IsFalse(offBoard.IsSuccess);
            StringAssert.Contains("does not fit", offBoard.Error);
            Assert.IsFalse(overlapping.IsSuccess);
            StringAssert.Contains("overlap", overlapping.Error);
            Assert.IsTrue(editor.Current.ContentEquals(before));
        }

        // D62: the size field resizes a Pipe from its top-left corner, one undo step per change.
        [Test]
        public void DraftEditor_SetPipeSize_GrowsShrinksAndUndoes()
        {
            var editor = new DraftEditor(Draft("AAAAAA", "AAAAAA", "AAAAAA", "AAAAAA", "AAAAAA", "AAAAAA"));
            editor.Apply("Create Pipe", d => ElementTools.CreatePipe(d, B, 0, 0));
            var small = editor.Current;

            var grown = editor.Apply("Pipe size", d => ElementTools.SetPipeSize(d, 0, 5));

            Assert.IsTrue(grown.IsSuccess);
            Assert.AreEqual(5, editor.Current.Elements[0].Width);
            Assert.AreEqual(5, editor.Current.Elements[0].Height);
            CollectionAssert.AreEqual(new[] { ".....A", ".....A", ".....A", ".....A", ".....A", "AAAAAA" }, Rows(editor.Current));

            editor.Apply("Pipe size", d => ElementTools.SetPipeSize(d, 0, 4));
            Assert.AreEqual(4, editor.Current.Elements[0].Width);
            // The Cells it gave up stay empty.
            CollectionAssert.AreEqual(new[] { ".....A", ".....A", ".....A", ".....A", ".....A", "AAAAAA" }, Rows(editor.Current));

            editor.Undo();
            editor.Undo();
            Assert.IsTrue(editor.Current.ContentEquals(small));
        }

        // D62: a size outside 3..8, off the board or onto another element is refused and changes nothing.
        [Test]
        public void DraftEditor_SetPipeSizeInvalid_FailureWithMessageNoStep()
        {
            var editor = new DraftEditor(Draft("......", "......", "......", "......", "......", "......"));
            editor.Apply("Create Pipe", d => ElementTools.CreatePipe(d, A, 0, 0));
            editor.Apply("Create Key", d => ElementTools.CreateKey(d, 4, 4));
            var before = editor.Current;

            var tooSmall = editor.Apply("Pipe size", d => ElementTools.SetPipeSize(d, 0, 2));
            var tooLarge = editor.Apply("Pipe size", d => ElementTools.SetPipeSize(d, 0, 9));
            var offBoard = editor.Apply("Pipe size", d => ElementTools.SetPipeSize(d, 0, 7));
            var overlapping = editor.Apply("Pipe size", d => ElementTools.SetPipeSize(d, 0, 5));
            var notPipe = editor.Apply("Pipe size", d => ElementTools.SetPipeSize(d, 1, 3));

            Assert.IsFalse(tooSmall.IsSuccess);
            StringAssert.Contains("3 to 8", tooSmall.Error);
            Assert.IsFalse(tooLarge.IsSuccess);
            Assert.IsFalse(offBoard.IsSuccess);
            StringAssert.Contains("does not fit", offBoard.Error);
            Assert.IsFalse(overlapping.IsSuccess);
            StringAssert.Contains("overlap", overlapping.Error);
            Assert.IsFalse(notPipe.IsSuccess);
            Assert.IsTrue(editor.Current.ContentEquals(before));
        }

        // D62: resizing a Pipe keeps its stages.
        [Test]
        public void SetPipeSize_Chain_KeepsStages()
        {
            var draft = Draft("......", "......", "......", "......", "......", "......");
            ElementTools.CreatePipe(draft, A, 0, 0);
            ElementTools.AddPipeStage(draft, 0);
            ElementTools.SetPipeStageColor(draft, 0, 1, B);

            ElementTools.SetPipeSize(draft, 0, 6);

            Assert.AreEqual(2, draft.Elements[0].Stages.Count);
            Assert.AreEqual(A, draft.Elements[0].Stages[0].ColorIndex);
            Assert.AreEqual(B, draft.Elements[0].Stages[1].ColorIndex);
        }

        // D62: mirroring moves a 6x6 Pipe across the board and keeps its size; a resize that cuts it drops it.
        [Test]
        public void BoardTools_MirrorAndResize_CarryTheBigPipe()
        {
            var draft = Draft("........", "........", "........", "........", "........", "........", "........", "........");
            ElementTools.CreatePipe(draft, A, 0, 0, 5, 5);

            BoardTools.MirrorHorizontal(draft);

            Assert.AreEqual((2, 0, 6, 6), (draft.Elements[0].X, draft.Elements[0].Y, draft.Elements[0].Width, draft.Elements[0].Height));
            BoardTools.Resize(draft, 6, 8, ResizeAnchor.TopRight);
            Assert.AreEqual((0, 0, 6, 6), (draft.Elements[0].X, draft.Elements[0].Y, draft.Elements[0].Width, draft.Elements[0].Height));
            BoardTools.Resize(draft, 5, 8, ResizeAnchor.TopLeft);
            CollectionAssert.IsEmpty(draft.Elements);
        }

        // D38: a new Pipe has DefaultPipeCapacity as its hit count; Cubes under it are cleared.
        [Test]
        public void CreatePipe_FreeCorner_ThreeByThreeDefaultCapacityCubesCleared()
        {
            var draft = Draft("AAAA", "ABBA", "ABBA", "AAAA");

            var index = ElementTools.CreatePipe(draft, B, 1, 1);

            Assert.AreEqual(0, index);
            var expected = new DraftElement(ElementType.Pipe, B, 1, 1, 3, 3, ElementTools.DefaultPipeCapacity);
            Assert.IsTrue(draft.Elements[0].ContentEquals(expected));
            Assert.AreEqual(10, ElementTools.DefaultPipeCapacity);
            CollectionAssert.AreEqual(new[] { "AAAA", "A...", "A...", "A..." }, Rows(draft));
        }

        // A Pipe that does not fit or overlaps an element is refused with a message and changes nothing.
        [Test]
        public void DraftEditor_CreatePipeNotFittingOrOverlapping_FailureWithMessageNoStep()
        {
            var editor = new DraftEditor(Draft("....", "....", "...."));
            editor.Apply("Create Key", d => ElementTools.CreateKey(d, 3, 2));
            var before = editor.Current;

            var offBoard = editor.Apply("Create Pipe", d => ElementTools.CreatePipe(d, A, 2, 0));
            var overlapping = editor.Apply("Create Pipe", d => ElementTools.CreatePipe(d, A, 1, 0));

            Assert.IsFalse(offBoard.IsSuccess);
            StringAssert.Contains("does not fit", offBoard.Error);
            Assert.IsFalse(overlapping.IsSuccess);
            StringAssert.Contains("overlap", overlapping.Error);
            Assert.IsTrue(editor.Current.ContentEquals(before));
            Assert.AreEqual(1, editor.Current.Elements.Count);
        }

        // Placing a Pipe and editing its capacity are one undo step each; the draft builds it as a Pipe.
        [Test]
        public void DraftEditor_CreatePipeSetCapacity_EachUndoesAndBuilds()
        {
            var editor = new DraftEditor(Draft("AAA", "AAA", "AAA", "AAA"));
            var start = editor.Current;

            editor.Apply("Create Pipe", d => ElementTools.CreatePipe(d, A, 0, 0));
            var created = editor.Current;
            editor.Apply("Element hit count", d => ElementTools.SetHitCount(d, 0, 17));

            Assert.AreEqual(17, editor.Current.Elements[0].HitCount);
            Assert.IsTrue(editor.Current.TryBuildElements(out var built, out _));
            Assert.AreEqual(ElementType.Pipe, built[0].Type);
            Assert.AreEqual(17, built[0].HitCount);
            editor.Undo();
            Assert.IsTrue(editor.Current.ContentEquals(created));
            Assert.AreEqual(ElementTools.DefaultPipeCapacity, editor.Current.Elements[0].HitCount);
            editor.Undo();
            Assert.IsTrue(editor.Current.ContentEquals(start));
            CollectionAssert.AreEqual(new[] { "AAA", "AAA", "AAA", "AAA" }, Rows(editor.Current));
        }

        [Test]
        public void DraftEditor_RejectedCreate_FailureAndNoStep()
        {
            var editor = new DraftEditor(Draft("..", ".."));

            var result = editor.Apply("Create", d => ElementTools.Create(d, ElementType.HardPixel, A, 0, 0, 5, 0, 6));

            Assert.IsFalse(result.IsSuccess);
            CollectionAssert.IsEmpty(editor.Current.Elements);
        }

        // Module 15: a drag makes a Wall rectangle of any size, without a Color or hit count; the Cubes under it
        // go in the same undo step.
        [Test]
        public void CreateWall_Drag_RectangleWithoutColorCubesClearedOneUndoStep()
        {
            var editor = new DraftEditor(Draft("AAA", "BBB", "CCC"));
            var start = editor.Current;

            var result = editor.Apply("Create Wall", d => ElementTools.CreateWall(d, 2, 1, 1, 0));

            Assert.IsTrue(result.IsSuccess);
            var wall = editor.Current.Elements[0];
            Assert.IsTrue(wall.ContentEquals(new DraftElement(ElementType.Wall, DraftElement.NoColor, 1, 0, 2, 2, 0)));
            Assert.IsFalse(wall.HasColor);
            CollectionAssert.AreEqual(new[] { "A..", "B..", "CCC" }, Rows(editor.Current));
            Assert.IsTrue(editor.Current.TryBuildElements(out var built, out _));
            Assert.AreEqual(ElementType.Wall, built[0].Type);
            Assert.IsNull(built[0].Color);
            editor.Undo();
            Assert.IsTrue(editor.Current.ContentEquals(start));
        }

        [Test]
        public void CreateWall_Click_OneByOne()
        {
            var draft = Draft("AA");

            ElementTools.CreateWall(draft, 1, 0, 1, 0);

            Assert.AreEqual((1, 0, 1, 1), (draft.Elements[0].X, draft.Elements[0].Y, draft.Elements[0].Width, draft.Elements[0].Height));
        }

        [Test]
        public void CreateWall_OverElementOrOffBoard_Throws()
        {
            var draft = Draft("AAA");
            ElementTools.CreateKey(draft, 1, 0);

            Assert.Throws<InvalidOperationException>(() => ElementTools.CreateWall(draft, 0, 0, 2, 0));
            Assert.Throws<ArgumentException>(() => ElementTools.CreateWall(draft, 2, 0, 3, 0));
        }

        // Module 19: a drag makes an Ice rectangle without a Color, with the given count; the Cubes under it stay.
        [Test]
        public void CreateIce_DragOverCubes_CubesKeptOneUndoStep()
        {
            var editor = new DraftEditor(Draft("AAA", "BBB", "CCC"));
            var start = editor.Current;

            var result = editor.Apply("Create Ice", d => ElementTools.CreateIce(d, 2, 1, 1, 0, ElementTools.DefaultIceCount));

            Assert.IsTrue(result.IsSuccess);
            var ice = editor.Current.Elements[0];
            Assert.IsTrue(ice.ContentEquals(new DraftElement(ElementType.Ice, DraftElement.NoColor, 1, 0, 2, 2, 20)));
            Assert.IsFalse(ice.HasColor);
            Assert.IsTrue(ice.HasHitCount);
            CollectionAssert.AreEqual(new[] { "AAA", "BBB", "CCC" }, Rows(editor.Current));
            Assert.IsTrue(editor.Current.TryBuildElements(out var built, out _));
            Assert.AreEqual(ElementType.Ice, built[0].Type);
            Assert.IsNull(built[0].Color);
            Assert.AreEqual(20, built[0].HitCount);
            editor.Undo();
            Assert.IsTrue(editor.Current.ContentEquals(start));
        }

        // Module 19: a rectangle touching any element, other Ice included, is refused with a message.
        [Test]
        public void DraftEditor_CreateIceTouchingElement_FailureWithMessageNoStep()
        {
            var editor = new DraftEditor(Draft("AAAA", "AAAA"));
            editor.Apply("Key", d => ElementTools.CreateKey(d, 1, 0));
            editor.Apply("Ice", d => ElementTools.CreateIce(d, 3, 0, 3, 1, 5));
            var before = editor.Current;

            var overKey = editor.Apply("Create Ice", d => ElementTools.CreateIce(d, 0, 0, 1, 1, 5));
            var overIce = editor.Apply("Create Ice", d => ElementTools.CreateIce(d, 2, 1, 3, 1, 5));

            Assert.IsFalse(overKey.IsSuccess);
            StringAssert.Contains("Ice cannot cover or cross an element", overKey.Error);
            Assert.IsFalse(overIce.IsSuccess);
            Assert.IsTrue(editor.Current.ContentEquals(before));
        }

        // Module 19: the count is edited like a hit count; Ice has no Color to edit.
        [Test]
        public void SetHitCountAndColor_Ice_CountOnly()
        {
            var draft = Draft("AA");
            ElementTools.CreateIce(draft, 0, 0, 1, 0, 20);

            ElementTools.SetHitCount(draft, 0, 35);

            Assert.AreEqual(35, draft.Elements[0].HitCount);
            Assert.Throws<InvalidOperationException>(() => ElementTools.SetColor(draft, 0, A));
        }

        // Module 19: moving Ice alone moves only the Ice; the Cubes stay where they were, the target's Cubes stay too.
        [Test]
        public void Move_Ice_CubesStayAtSourceAndTarget()
        {
            var draft = Draft("AB..", "BA.C");
            ElementTools.CreateIce(draft, 0, 0, 1, 1, 5);

            ElementTools.Move(draft, 0, 2, 0);

            Assert.AreEqual((2, 0), (draft.Elements[0].X, draft.Elements[0].Y));
            CollectionAssert.AreEqual(new[] { "AB..", "BA.C" }, Rows(draft));
        }

        // Module 19: mirror and resize transform the Ice with the picture; the Cubes under it move with it.
        [Test]
        public void MirrorAndResize_Ice_TransformedWithThePicture()
        {
            var draft = Draft("AB..", "BA..");
            ElementTools.CreateIce(draft, 0, 0, 1, 1, 5);

            BoardTools.MirrorHorizontal(draft);

            Assert.AreEqual((2, 0, 2, 2), (draft.Elements[0].X, draft.Elements[0].Y, draft.Elements[0].Width, draft.Elements[0].Height));
            CollectionAssert.AreEqual(new[] { "..BA", "..AB" }, Rows(draft));
            BoardTools.Resize(draft, 6, 2, ResizeAnchor.Left);
            Assert.AreEqual(2, draft.Elements[0].X);
            BoardTools.Resize(draft, 3, 2, ResizeAnchor.Left);
            CollectionAssert.IsEmpty(draft.Elements, "an Ice cut by the resize is dropped, like any element");
        }

        // Module 19: a new picture imported over the board keeps the Ice and the new Cubes under it.
        [Test]
        public void SetCells_Import_IceKeptCubesUnderItKept()
        {
            var draft = Draft("AA", "AA");
            ElementTools.CreateIce(draft, 0, 0, 0, 0, 5);

            BoardTools.SetCells(draft, new[,] { { B, B }, { B, B } });

            Assert.AreEqual(1, draft.Elements.Count);
            CollectionAssert.AreEqual(new[] { "BB", "BB" }, Rows(draft));
        }

        // A Wall has no Color or hit count to edit, like a Key.
        [Test]
        public void SetColorAndHitCount_Wall_Throw()
        {
            var draft = Draft("..");
            ElementTools.CreateWall(draft, 0, 0, 0, 0);

            Assert.Throws<InvalidOperationException>(() => ElementTools.SetColor(draft, 0, A));
            Assert.Throws<InvalidOperationException>(() => ElementTools.SetHitCount(draft, 0, 3));
        }

        // Module 17: a Snake clears the Cubes on its path only, never the rest of its bounding rectangle.
        [Test]
        public void CreateSnake_BentPath_CubesOnPathClearedInsideRectangleKept()
        {
            var draft = Draft("AAA", "AAA", "AAA");

            var index = ElementTools.CreateSnake(draft, B, new[] { (2, 0), (2, 1), (2, 2), (1, 2), (0, 2) });

            Assert.AreEqual(0, index);
            Assert.IsTrue(draft.Elements[0].ContentEquals(DraftElement.Snake(B, new[] { (2, 0), (2, 1), (2, 2), (1, 2), (0, 2) })));
            CollectionAssert.AreEqual(new[] { "AA.", "AA.", "..." }, Rows(draft));
            Assert.AreEqual(0, draft.ElementAt(1, 2));
            Assert.AreEqual(-1, draft.ElementAt(0, 0), "inside the rectangle, off the path");
        }

        // A click alone, a diagonal or jumping step, a repeated Cell, a Cell off the board or on an element is refused.
        [Test]
        public void CreateSnake_InvalidPaths_ThrowAndChangeNothing()
        {
            var draft = Draft("....", "....");
            ElementTools.CreateKey(draft, 3, 1);

            Assert.Throws<ArgumentException>(() => ElementTools.CreateSnake(draft, A, new[] { (0, 0) }));
            Assert.Throws<ArgumentException>(() => ElementTools.CreateSnake(draft, A, new[] { (0, 0), (1, 1) }));
            Assert.Throws<ArgumentException>(() => ElementTools.CreateSnake(draft, A, new[] { (0, 0), (2, 0) }));
            Assert.Throws<ArgumentException>(() => ElementTools.CreateSnake(draft, A, new[] { (0, 0), (1, 0), (0, 0) }));
            Assert.Throws<ArgumentException>(() => ElementTools.CreateSnake(draft, A, new[] { (0, 1), (0, 2) }));
            Assert.Throws<InvalidOperationException>(() => ElementTools.CreateSnake(draft, A, new[] { (2, 1), (3, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => ElementTools.CreateSnake(draft, 9, new[] { (0, 0), (1, 0) }));
            Assert.AreEqual(1, draft.Elements.Count, "only the Key");
        }

        // An element may sit inside a Snake's bounding rectangle off its path, and the other way round.
        [Test]
        public void CreateSnakeAndElement_InsideEachOthersRectangleOffCells_Allowed()
        {
            var draft = Draft("...", "...", "...");
            ElementTools.CreateSnake(draft, A, new[] { (0, 0), (1, 0), (2, 0), (2, 1), (2, 2) });

            ElementTools.CreateKey(draft, 0, 2);
            ElementTools.CreateSnake(draft, B, new[] { (0, 1), (1, 1), (1, 2) });

            Assert.AreEqual(3, draft.Elements.Count);
            Assert.Throws<InvalidOperationException>(() => ElementTools.Create(draft, ElementType.HardPixel, C, 1, 1, 1, 1, 6));
        }

        // D44 editor: Reverse is one undo step, and only a Snake has one.
        [Test]
        public void Reverse_Snake_HeadAndNestSwappedOneUndoStep()
        {
            var editor = new DraftEditor(Draft("...", "..."));
            editor.Apply("Create Snake", d => ElementTools.CreateSnake(d, A, new[] { (0, 0), (1, 0), (1, 1) }));
            var created = editor.Current;

            editor.Apply("Reverse Snake", d => ElementTools.Reverse(d, 0));

            CollectionAssert.AreEqual(new[] { (1, 1), (1, 0), (0, 0) }, editor.Current.Elements[0].Path);
            editor.Undo();
            Assert.IsTrue(editor.Current.ContentEquals(created));
            editor.Undo();
            CollectionAssert.IsEmpty(editor.Current.Elements);
            var draft = Draft("..");
            ElementTools.CreateKey(draft, 0, 0);
            Assert.Throws<InvalidOperationException>(() => ElementTools.Reverse(draft, 0));
        }

        // A Snake has a Color to edit but no hit count; Move carries its path.
        [Test]
        public void SetColorHitCountAndMove_Snake_ColorAndMoveOnly()
        {
            var draft = Draft("....", "....");
            ElementTools.CreateSnake(draft, A, new[] { (0, 0), (1, 0), (1, 1) });

            ElementTools.SetColor(draft, 0, C);
            ElementTools.Move(draft, 0, 2, 0);

            Assert.Throws<InvalidOperationException>(() => ElementTools.SetHitCount(draft, 0, 3));
            Assert.AreEqual(C, draft.Elements[0].ColorIndex);
            CollectionAssert.AreEqual(new[] { (2, 0), (3, 0), (3, 1) }, draft.Elements[0].Path);
        }

        // (color, capacity) of each stage of element 0.
        private static (int, int)[] StagesOf(LevelDraft draft)
        {
            var stages = draft.Elements[0].Stages;
            var result = new (int, int)[stages.Count];
            for (var i = 0; i < result.Length; i++)
            {
                result[i] = (stages[i].ColorIndex, stages[i].Capacity);
            }

            return result;
        }

        // D47, Module 20: a new Pipe is one stage of the selected Color; Add copies the last stage, colour and
        // capacity edits change one stage; each change is one undo step.
        [Test]
        public void DraftEditor_PipeStageAddSetColorSetCapacity_EachUndoes()
        {
            var editor = new DraftEditor(Draft("....", "....", "...."));
            editor.Apply("Create Pipe", d => ElementTools.CreatePipe(d, A, 0, 0));
            var created = editor.Current;
            CollectionAssert.AreEqual(new[] { (A, ElementTools.DefaultPipeCapacity) }, StagesOf(created));

            editor.Apply("Add stage", d => ElementTools.AddPipeStage(d, 0));
            var added = editor.Current;
            editor.Apply("Stage color", d => ElementTools.SetPipeStageColor(d, 0, 1, B));
            var recolored = editor.Current;
            editor.Apply("Stage capacity", d => ElementTools.SetPipeStageCapacity(d, 0, 1, 4));

            CollectionAssert.AreEqual(new[] { (A, 10), (A, 10) }, StagesOf(added));
            CollectionAssert.AreEqual(new[] { (A, 10), (B, 4) }, StagesOf(editor.Current));
            Assert.AreEqual(14, editor.Current.Elements[0].HitCount, "the total");
            editor.Undo();
            Assert.IsTrue(editor.Current.ContentEquals(recolored));
            editor.Undo();
            Assert.IsTrue(editor.Current.ContentEquals(added));
            editor.Undo();
            Assert.IsTrue(editor.Current.ContentEquals(created));
        }

        // D47, Module 20: Up and Down swap neighbours; Remove drops one stage; each is one undo step.
        [Test]
        public void DraftEditor_PipeStageMoveAndRemove_EachUndoes()
        {
            var editor = new DraftEditor(Draft("....", "....", "...."));
            editor.Apply("Create Pipe", d => ElementTools.CreatePipe(d, A, 0, 0));
            editor.Apply("Add stage", d => ElementTools.AddPipeStage(d, 0));
            editor.Apply("Add stage", d => ElementTools.AddPipeStage(d, 0));
            editor.Apply("Stage color", d => ElementTools.SetPipeStageColor(d, 0, 1, B));
            editor.Apply("Stage color", d => ElementTools.SetPipeStageColor(d, 0, 2, C));
            var start = editor.Current;

            editor.Apply("Down", d => ElementTools.MovePipeStage(d, 0, 0, 1));
            CollectionAssert.AreEqual(new[] { (B, 10), (A, 10), (C, 10) }, StagesOf(editor.Current));
            Assert.AreEqual(B, editor.Current.Elements[0].ColorIndex, "the first stage is the Pipe's Color");
            var moved = editor.Current;
            editor.Apply("Up", d => ElementTools.MovePipeStage(d, 0, 2, -1));
            CollectionAssert.AreEqual(new[] { (B, 10), (C, 10), (A, 10) }, StagesOf(editor.Current));
            editor.Apply("Remove", d => ElementTools.RemovePipeStage(d, 0, 0));
            CollectionAssert.AreEqual(new[] { (C, 10), (A, 10) }, StagesOf(editor.Current));

            editor.Undo();
            editor.Undo();
            Assert.IsTrue(editor.Current.ContentEquals(moved));
            editor.Undo();
            Assert.IsTrue(editor.Current.ContentEquals(start));
        }

        // D47: a Pipe keeps at least one stage; a move past either end and a non-Pipe are refused, changing nothing.
        [Test]
        public void DraftEditor_PipeStageInvalidChanges_FailureNoStep()
        {
            var editor = new DraftEditor(Draft("....", "....", "...."));
            editor.Apply("Create Pipe", d => ElementTools.CreatePipe(d, A, 0, 0));
            editor.Apply("Create Key", d => ElementTools.CreateKey(d, 3, 2));
            var before = editor.Current;

            Assert.IsFalse(editor.Apply("Remove", d => ElementTools.RemovePipeStage(d, 0, 0)).IsSuccess);
            Assert.IsFalse(editor.Apply("Up", d => ElementTools.MovePipeStage(d, 0, 0, -1)).IsSuccess);
            Assert.IsFalse(editor.Apply("Down", d => ElementTools.MovePipeStage(d, 0, 0, 1)).IsSuccess);
            Assert.IsFalse(editor.Apply("Add", d => ElementTools.AddPipeStage(d, 1)).IsSuccess);
            Assert.IsFalse(editor.Apply("Color", d => ElementTools.SetPipeStageColor(d, 0, 0, 7)).IsSuccess);
            Assert.IsTrue(editor.Current.ContentEquals(before));
        }

        // D47: a chain builds as a Core chain and loads back from the level unchanged.
        [Test]
        public void TryBuildElementsThenFromLevel_Chain_SameStages()
        {
            var draft = Draft("AAAA", "BBBB", "CCCC", "ABCA").WithQueue("A10");
            ElementTools.CreatePipe(draft, A, 0, 0);
            ElementTools.AddPipeStage(draft, 0);
            ElementTools.SetPipeStageColor(draft, 0, 1, C);
            ElementTools.SetPipeStageCapacity(draft, 0, 1, 3);

            var build = draft.TryBuild();

            Assert.IsTrue(build.Succeeded, string.Join("\n", build.Problems));
            var pipe = build.Level.Elements[0];
            Assert.AreEqual(2, pipe.Stages.Count);
            Assert.AreEqual(new PipeStage(new ColorId(C), 3), pipe.Stages[1]);
            Assert.AreEqual(13, pipe.HitCount);
            var back = LevelDraft.FromLevel(build.Level);
            Assert.IsTrue(back.Elements[0].ContentEquals(draft.Elements[0]));
        }

        // Module 25: a drag makes a Plank rectangle without a Color, with the given count; the Cubes under it stay.
        [Test]
        public void CreatePlank_DragOverCubes_CubesKeptOneUndoStep()
        {
            var editor = new DraftEditor(Draft("AAA", "BBB", "CCC"));
            var start = editor.Current;

            var result = editor.Apply("Create Plank", d => ElementTools.CreatePlank(d, 2, 1, 1, 0, ElementTools.DefaultPlankCount));

            Assert.IsTrue(result.IsSuccess);
            var plank = editor.Current.Elements[0];
            Assert.IsTrue(plank.ContentEquals(new DraftElement(ElementType.Plank, DraftElement.NoColor, 1, 0, 2, 2, 4)));
            Assert.AreEqual(4, ElementTools.DefaultPlankCount);
            Assert.IsFalse(plank.HasColor);
            Assert.IsTrue(plank.HasHitCount);
            CollectionAssert.AreEqual(new[] { "AAA", "BBB", "CCC" }, Rows(editor.Current));
            Assert.IsTrue(editor.Current.TryBuildElements(out var built, out _));
            Assert.AreEqual(ElementType.Plank, built[0].Type);
            Assert.IsNull(built[0].Color);
            Assert.AreEqual(4, built[0].HitCount);
            editor.Undo();
            Assert.IsTrue(editor.Current.ContentEquals(start));
        }

        // Module 25: a rectangle touching any element or Ice is refused with a message; so is a second Plank.
        [Test]
        public void DraftEditor_CreatePlankOverElementIceOrSecondPlank_FailureWithMessageNoStep()
        {
            var editor = new DraftEditor(Draft("AAAAA", "AAAAA"));
            editor.Apply("Key", d => ElementTools.CreateKey(d, 1, 0));
            editor.Apply("Ice", d => ElementTools.CreateIce(d, 3, 0, 3, 1, 5));
            var before = editor.Current;

            var overKey = editor.Apply("Create Plank", d => ElementTools.CreatePlank(d, 0, 0, 1, 1, 4));
            var overIce = editor.Apply("Create Plank", d => ElementTools.CreatePlank(d, 2, 1, 3, 1, 4));
            var iceOverPlank = editor.Apply("Create Plank", d => ElementTools.CreatePlank(d, 4, 0, 4, 1, 4));
            Assert.IsTrue(iceOverPlank.IsSuccess);
            var iceOnPlank = editor.Apply("Create Ice", d => ElementTools.CreateIce(d, 4, 0, 4, 0, 5));
            var second = editor.Apply("Create Plank", d => ElementTools.CreatePlank(d, 2, 0, 2, 0, 4));

            Assert.IsFalse(overKey.IsSuccess);
            StringAssert.Contains("A Plank cannot cover or cross an element or Ice", overKey.Error);
            Assert.IsFalse(overIce.IsSuccess);
            StringAssert.Contains("A Plank cannot cover or cross", overIce.Error);
            Assert.IsFalse(iceOnPlank.IsSuccess);
            StringAssert.Contains("A Plank cannot cover or cross", iceOnPlank.Error);
            Assert.IsFalse(second.IsSuccess);
            StringAssert.Contains("at most one Plank", second.Error);
            Assert.AreEqual(before.Elements.Count + 1, editor.Current.Elements.Count);
        }

        // Module 25: the count is edited like a hit count; a Plank has no Color to edit.
        [Test]
        public void SetHitCountAndColor_Plank_CountOnly()
        {
            var draft = Draft("AA");
            ElementTools.CreatePlank(draft, 0, 0, 1, 0, 4);

            ElementTools.SetHitCount(draft, 0, 6);

            Assert.AreEqual(6, draft.Elements[0].HitCount);
            Assert.Throws<InvalidOperationException>(() => ElementTools.SetColor(draft, 0, A));
        }
    }
}
