using LoopBlast.Core;
using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;
using static LoopBlast.Tests.DraftFixtures;

namespace LoopBlast.Tests
{
    /// <summary>The Level Editor's Surprise flag: the Surprise tool, painting, erasing, selection, board edits (Module 15).</summary>
    public sealed class SurpriseToolsTests
    {
        private static bool[] Flags(LevelDraft draft, int y)
        {
            var flags = new bool[draft.Width];
            for (var x = 0; x < draft.Width; x++)
            {
                flags[x] = draft.IsSurprise(x, y);
            }

            return flags;
        }

        private static LevelDraft Marked(string row, params int[] xs)
        {
            var draft = Draft(row);
            var cells = new System.Collections.Generic.List<(int X, int Y)>();
            foreach (var x in xs)
            {
                cells.Add((x, 0));
            }

            BoardTools.ToggleSurprise(draft, cells);
            return draft;
        }

        [Test]
        public void ToggleSurprise_StrokeFromUnmarkedCube_MarksEveryCubeAndSkipsEmptyCells()
        {
            var draft = Draft("A.BC");

            var changed = BoardTools.ToggleSurprise(draft, new[] { (0, 0), (1, 0), (2, 0), (3, 0) });

            Assert.AreEqual(3, changed);
            CollectionAssert.AreEqual(new[] { true, false, true, true }, Flags(draft, 0));
            Assert.AreEqual(3, draft.SurpriseCount);
        }

        // The first Cube entered decides: a stroke starting on a marked Cube clears, also over unmarked ones.
        [Test]
        public void ToggleSurprise_StrokeFromMarkedCube_ClearsEveryCube()
        {
            var draft = Marked("ABC", 0, 1);

            BoardTools.ToggleSurprise(draft, new[] { (1, 0), (2, 0), (0, 0) });

            CollectionAssert.AreEqual(new[] { false, false, false }, Flags(draft, 0));
        }

        // An empty first Cell does not decide; the first Cube does.
        [Test]
        public void ToggleSurprise_StrokeStartingOnEmptyCell_FirstCubeDecides()
        {
            var draft = Marked(".AB", 2);

            BoardTools.ToggleSurprise(draft, new[] { (0, 0), (1, 0), (2, 0) });

            CollectionAssert.AreEqual(new[] { false, true, true }, Flags(draft, 0));
        }

        [Test]
        public void ToggleSurprise_ElementCell_Skipped()
        {
            var draft = Draft("AAA");
            ElementTools.Create(draft, ElementType.HardPixel, B, 1, 0, 1, 0, 6);

            BoardTools.ToggleSurprise(draft, new[] { (1, 0), (0, 0) });

            CollectionAssert.AreEqual(new[] { true, false, false }, Flags(draft, 0));
        }

        // One stroke is one undo step.
        [Test]
        public void ToggleSurprise_ThroughEditor_OneUndoStep()
        {
            var editor = new DraftEditor(Draft("AB"));
            var start = editor.Current;

            var result = editor.Apply("Surprise", d => BoardTools.ToggleSurprise(d, new[] { (0, 0), (1, 0) }));

            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(2, editor.Current.SurpriseCount);
            Assert.IsFalse(editor.Current.ContentEquals(start), "the flag is part of the content");
            editor.Undo();
            Assert.IsTrue(editor.Current.ContentEquals(start));
            Assert.AreEqual(0, editor.Current.SurpriseCount);
        }

        // Module 15: painting another Color on a Surprise Cube keeps the flag (Pencil, Fill, Rectangle).
        [Test]
        public void Paint_OverSurpriseCube_KeepsFlag()
        {
            var draft = Marked("AAA", 0, 1, 2);

            BoardTools.Pencil(draft, 0, 0, B);
            BoardTools.Rectangle(draft, 1, 0, 1, 0, C, true);
            BoardTools.Fill(draft, 2, 0, B);

            CollectionAssert.AreEqual(new[] { "BCB" }, Rows(draft));
            CollectionAssert.AreEqual(new[] { true, true, true }, Flags(draft, 0));
        }

        // Module 15: erasing clears the flag, and so does a right-button erase stroke.
        [Test]
        public void Erase_SurpriseCube_ClearsFlag()
        {
            var draft = Marked("AAA", 0, 1, 2);

            BoardTools.Erase(draft, 0, 0);
            BoardTools.EraseWithElements(draft, new[] { (1, 0) });
            BoardTools.Pencil(draft, 0, 0, A);

            CollectionAssert.AreEqual(new[] { false, false, true }, Flags(draft, 0));
        }

        // An element placed over a Surprise Cube clears the Cube and its flag.
        [Test]
        public void CreateWall_OverSurpriseCube_ClearsFlag()
        {
            var draft = Marked("AA", 0, 1);

            ElementTools.CreateWall(draft, 0, 0, 0, 0);

            CollectionAssert.AreEqual(new[] { false, true }, Flags(draft, 0));
        }

        // Module 11 selection: move, copy and paste carry the flag; the moved-from Cells lose it.
        [Test]
        public void SelectionMove_SurpriseCubes_FlagsMoveWithThem()
        {
            var draft = Marked("AB..", 0);
            var selection = new BoardSelection();
            selection.SelectRectangle(draft, 0, 0, 1, 0);

            SelectionTools.Move(draft, selection, 2, 0);

            CollectionAssert.AreEqual(new[] { "..AB" }, Rows(draft));
            CollectionAssert.AreEqual(new[] { false, false, true, false }, Flags(draft, 0));
        }

        [Test]
        public void SelectionCopyPaste_SurpriseCubes_FlagsCopied()
        {
            var draft = Marked("ABBB", 0);
            var selection = new BoardSelection();
            selection.SelectRectangle(draft, 0, 0, 1, 0);

            var clipboard = SelectionTools.Copy(draft, selection);
            SelectionTools.Paste(draft, clipboard, 2, 0);

            Assert.IsTrue(clipboard.IsSurpriseAt(0, 0));
            CollectionAssert.AreEqual(new[] { "ABAB" }, Rows(draft));
            CollectionAssert.AreEqual(new[] { true, false, true, false }, Flags(draft, 0));
        }

        // A pasted unmarked Cube over a marked one replaces it, flag included.
        [Test]
        public void SelectionPaste_UnmarkedOverMarked_FlagCleared()
        {
            var draft = Marked("AB", 1);
            var selection = new BoardSelection();
            selection.SelectRectangle(draft, 0, 0, 0, 0);

            SelectionTools.Paste(draft, SelectionTools.Copy(draft, selection), 1, 0);

            CollectionAssert.AreEqual(new[] { false, false }, Flags(draft, 0));
        }

        [Test]
        public void MirrorAndResize_SurpriseCubes_FlagsFollowThePicture()
        {
            var draft = Marked("ABC", 0);

            BoardTools.MirrorHorizontal(draft);
            CollectionAssert.AreEqual(new[] { false, false, true }, Flags(draft, 0));

            BoardTools.Resize(draft, 4, 1, ResizeAnchor.Right);
            CollectionAssert.AreEqual(new[] { false, false, false, true }, Flags(draft, 0));

            BoardTools.Clear(draft);
            Assert.AreEqual(0, draft.SurpriseCount);
        }

        // Q4b answer: an import keeps the flag where the new picture still has a Cube and drops the rest.
        [Test]
        public void SetCells_Import_KeepsFlagOnCubesDropsOnEmpty()
        {
            var draft = Marked("ABC", 0, 1, 2);
            var imported = TextGrid.Import("B.A", draft.Palette);

            BoardTools.SetCells(draft, imported.ToGrid());

            CollectionAssert.AreEqual(new[] { true, false, true }, Flags(draft, 0));
        }

        // The flag survives a domain reload (snapshot) and a build into a LevelData and back.
        [Test]
        public void SnapshotAndBuild_SurpriseCubes_RoundTrip()
        {
            var draft = Marked("ABAB", 1, 3).WithQueue("A20 B20");

            var restored = DraftSnapshot.FromDto(DraftSnapshot.ToDto(draft));
            var built = draft.TryBuild();

            Assert.IsTrue(restored.ContentEquals(draft));
            Assert.IsTrue(built.Succeeded, string.Join("; ", built.Problems));
            Assert.IsTrue(built.Level.Board.IsSurprise(1, 0));
            Assert.AreEqual(2, built.Level.Board.SurpriseCount);
            Assert.IsTrue(LevelDraft.FromLevel(built.Level).ContentEquals(draft));
        }

        // Snapshots written before Surprise Pixels existed have no list and load without flags.
        [Test]
        public void Snapshot_WithoutSurpriseList_NoFlags()
        {
            var dto = DraftSnapshot.ToDto(Draft("AB"));
            dto.surprise = null;

            Assert.AreEqual(0, DraftSnapshot.FromDto(dto).SurpriseCount);
        }
    }
}
