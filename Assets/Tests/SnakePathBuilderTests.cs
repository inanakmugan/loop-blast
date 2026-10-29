using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;
using static LoopBlast.Tests.DraftFixtures;

namespace LoopBlast.Tests
{
    /// <summary>Drawing a Snake's path with the Element tool (Module 17).</summary>
    public sealed class SnakePathBuilderTests
    {
        // A drag from the nest through a bend to the head; the stored path runs head first.
        [Test]
        public void Add_BentDrag_PathFromNestThroughEveryCellHeadFirstOnRequest()
        {
            var builder = Begin(Draft("....", "....", "...."), (0, 0));

            builder.Add((1, 0));
            builder.Add((2, 0));
            builder.Add((2, 1));
            builder.Add((2, 2));

            CollectionAssert.AreEqual(new[] { (0, 0), (1, 0), (2, 0), (2, 1), (2, 2) }, builder.PathFromNest);
            CollectionAssert.AreEqual(new[] { (2, 2), (2, 1), (2, 0), (1, 0), (0, 0) }, builder.PathHeadFirst());
        }

        // Stepping back onto the Cell before the last removes the last Cell; a drag can back up several Cells.
        [Test]
        public void Add_StepBack_RemovesLastCells()
        {
            var builder = Begin(Draft("....", "...."), (0, 0));
            builder.Add((3, 0));

            builder.Add((2, 0));
            CollectionAssert.AreEqual(new[] { (0, 0), (1, 0), (2, 0) }, builder.PathFromNest);

            builder.Add((0, 0));
            CollectionAssert.AreEqual(new[] { (0, 0) }, builder.PathFromNest);

            builder.Add((0, 1));
            CollectionAssert.AreEqual(new[] { (0, 0), (0, 1) }, builder.PathFromNest);
        }

        // Plan answer: a diagonal move inserts the horizontal step first.
        [Test]
        public void Add_DiagonalMove_HorizontalStepInserted()
        {
            var builder = Begin(Draft("...", "..."), (0, 0));

            builder.Add((1, 1));

            CollectionAssert.AreEqual(new[] { (0, 0), (1, 0), (1, 1) }, builder.PathFromNest);
        }

        // Plan answer: when the horizontal Cell is refused, the vertical step is taken instead.
        [Test]
        public void Add_DiagonalMoveHorizontalCellOnElement_VerticalStepInserted()
        {
            var draft = Draft("...", "...");
            ElementTools.CreateKey(draft, 1, 0);
            var builder = Begin(draft, (0, 0));

            builder.Add((1, 1));

            CollectionAssert.AreEqual(new[] { (0, 0), (0, 1), (1, 1) }, builder.PathFromNest);
        }

        // Crossing the path is refused for that Cell: the path waits at its last Cell and goes on once the cursor leaves.
        [Test]
        public void Add_CrossingOwnPath_RefusedThenContinues()
        {
            var builder = Begin(Draft("....", "....", "...."), (1, 0));
            builder.Add((1, 1));
            builder.Add((2, 1));
            builder.Add((2, 0));
            builder.Add((3, 0));
            builder.Add((3, 2));
            builder.Add((0, 2));
            CollectionAssert.AreEqual(new[] { (1, 0), (1, 1), (2, 1), (2, 0), (3, 0), (3, 1), (3, 2), (2, 2), (1, 2), (0, 2) }, builder.PathFromNest);

            builder.Add((0, 1));
            builder.Add((1, 1));

            CollectionAssert.AreEqual(
                new[] { (1, 0), (1, 1), (2, 1), (2, 0), (3, 0), (3, 1), (3, 2), (2, 2), (1, 2), (0, 2), (0, 1) },
                builder.PathFromNest,
                "(1, 1) is on the path: refused");

            builder.Add((0, 0));
            Assert.AreEqual((0, 0), builder.PathFromNest[builder.PathFromNest.Count - 1]);
        }

        // An element Cell and a Cell off the board are refused; Cubes are not, since creating the Snake clears them.
        [Test]
        public void Add_ElementOrOffBoard_RefusedCubeAccepted()
        {
            var draft = Draft("AA.", "...");
            ElementTools.CreateKey(draft, 2, 0);
            var builder = Begin(draft, (0, 0));

            builder.Add((1, 0));
            builder.Add((2, 0));
            builder.Add((1, -1));

            CollectionAssert.AreEqual(new[] { (0, 0), (1, 0) }, builder.PathFromNest);
        }

        // A click alone leaves one Cell, too short for a Snake; a press on an element starts no path at all.
        [Test]
        public void Begin_ClickOrPressOnElement_TooShortOrEmpty()
        {
            var draft = Draft("...");
            ElementTools.CreateKey(draft, 2, 0);

            Assert.AreEqual(1, Begin(draft, (0, 0)).PathHeadFirst().Count);
            var onKey = Begin(draft, (2, 0));
            onKey.Add((1, 0));
            CollectionAssert.IsEmpty(onKey.PathFromNest);
        }

        // Draw, then create as one undo step: the drawn path becomes the Snake, head at the release Cell.
        [Test]
        public void CreateSnake_FromDrawnPath_OneUndoStep()
        {
            var editor = new DraftEditor(Draft("AAA", "AAA"));
            var builder = Begin(editor.Current, (0, 1));
            builder.Add((2, 1));
            builder.Add((2, 0));
            var path = builder.PathHeadFirst();

            editor.Apply("Create Snake", d => ElementTools.CreateSnake(d, B, path));

            CollectionAssert.AreEqual(new[] { (2, 0), (2, 1), (1, 1), (0, 1) }, editor.Current.Elements[0].Path);
            CollectionAssert.AreEqual(new[] { "AA.", "..." }, Rows(editor.Current));
            editor.Undo();
            CollectionAssert.IsEmpty(editor.Current.Elements);
            CollectionAssert.AreEqual(new[] { "AAA", "AAA" }, Rows(editor.Current));
        }

        private static SnakePathBuilder Begin(LevelDraft draft, (int X, int Y) nest)
        {
            var builder = new SnakePathBuilder();
            builder.Begin(draft, nest);
            return builder;
        }
    }
}
