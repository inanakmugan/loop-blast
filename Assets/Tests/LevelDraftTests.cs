using LoopBlast.Core;
using LoopBlast.EditorTools.LevelEditing;
using LoopBlast.Serialization;
using NUnit.Framework;
using static LoopBlast.Tests.DraftFixtures;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    public sealed class LevelDraftTests
    {
        [Test]
        public void FromLevelThenTryBuild_Level001_SameLevel()
        {
            var original = Level001();

            var result = LevelDraft.FromLevel(original).TryBuild();

            Assert.IsTrue(result.Succeeded, string.Join("\n", result.Problems));
            Assert.AreEqual(LevelJson.Write(LevelMapper.ToDto(original)), LevelJson.Write(LevelMapper.ToDto(result.Level)));
        }

        [Test]
        public void FromLevelThenTryBuild_DevLinks_KeepsLinks()
        {
            var original = DevLinks();

            var result = LevelDraft.FromLevel(original).TryBuild();

            Assert.IsTrue(result.Succeeded, string.Join("\n", result.Problems));
            Assert.AreEqual(LevelJson.Write(LevelMapper.ToDto(original)), LevelJson.Write(LevelMapper.ToDto(result.Level)));
        }

        [Test]
        public void TryBuild_NoQueueColumnsAndLoneLinkMember_ReportsBothWithoutThrowing()
        {
            var draft = LevelDraft.FromLevel(DevLinks());
            draft.ColumnList[2][1] = draft.ColumnList[2][1].WithLinkId(null);
            var withLoneLink = draft.TryBuild();
            draft.ColumnList.Clear();

            var withoutColumns = draft.TryBuild();

            Assert.IsFalse(withLoneLink.Succeeded);
            StringAssert.Contains("Link 1 has only one member", withLoneLink.Problems[0]);
            Assert.IsFalse(withoutColumns.Succeeded);
            StringAssert.Contains("column count", withoutColumns.Problems[0]);
        }

        [Test]
        public void TryBuild_SeveralProblems_ListsEachNamingItsElement()
        {
            var draft = Draft("AB").WithQueue("A10");
            draft.Id = "Bad Id";
            draft.ColumnList[0][0] = draft.ColumnList[0][0].WithAmmo(0);
            draft.ColumnList[0].Add(new DraftShooter(7, 10));

            var result = draft.TryBuild();

            Assert.IsFalse(result.Succeeded);
            Assert.IsNull(result.Level);
            Assert.AreEqual(2, result.Problems.Count, string.Join("\n", result.Problems));
            StringAssert.Contains("(column 0, row 0)", result.Problems[0]);
            StringAssert.Contains("(column 0, row 1) uses color index 7", result.Problems[1]);
        }

        [Test]
        public void TryBuild_InvalidId_ReportsIt()
        {
            var draft = Draft("AB").WithQueue("A10");
            draft.Id = "Bad Id";

            var result = draft.TryBuild();

            Assert.IsFalse(result.Succeeded);
            StringAssert.Contains("Bad Id", result.Problems[0]);
        }

        [Test]
        public void Clone_ChangesToCopy_DoNotReachOriginal()
        {
            var original = Draft("AB", "BA").WithQueue("A10", "B10");
            var copy = original.Clone();

            BoardTools.Pencil(copy, 0, 0, B);
            PaletteTools.Rename(copy, 0, "renamed");
            QueueTools.SetAmmo(copy, 0, 0, 20);
            QueueTools.Insert(copy, 1, 0, A, 30);
            BoardTools.Resize(copy, 5, 5, ResizeAnchor.TopLeft);
            copy.Name = "other";

            CollectionAssert.AreEqual(new[] { "AB", "BA" }, Rows(original));
            Assert.AreEqual("color1", original.Palette[0].Name);
            Assert.AreEqual("A10", ColumnText(original, 0));
            Assert.AreEqual("B10", ColumnText(original, 1));
            Assert.AreEqual(string.Empty, original.Name);
            Assert.IsTrue(original.ContentEquals(Draft("AB", "BA").WithQueue("A10", "B10")));
        }

        [Test]
        public void NewEmpty_Defaults_EmptyBoardStarterPaletteOneColumn()
        {
            var draft = LevelDraft.NewEmpty("level_new", 4, 3);

            Assert.AreEqual(4, draft.Width);
            Assert.AreEqual(3, draft.Height);
            CollectionAssert.AreEqual(new[] { "....", "....", "...." }, Rows(draft));
            Assert.AreEqual(2, draft.Palette.Count);
            Assert.AreEqual(1, draft.ColumnCount);
            Assert.AreEqual(LevelDraft.DefaultTrayCount, draft.TrayCount);
            Assert.AreEqual(LevelDraft.DefaultSlotCount, draft.SlotCount);
            Assert.IsTrue(draft.TryBuild().Succeeded);
        }

        [Test]
        public void TryBuildBoard_DraftWithoutQueue_BuildsBoardWithCubeCounts()
        {
            var draft = Draft("AAB", ".C.");

            var built = draft.TryBuildBoard(out var board, out var problems);

            Assert.IsTrue(built);
            Assert.AreEqual(0, problems.Count);
            Assert.AreEqual(3, board.Width);
            Assert.AreEqual(2, board.Height);
            Assert.AreEqual(2, board.CubeCount(new ColorId(A)));
            Assert.AreEqual(1, board.CubeCount(new ColorId(B)));
            Assert.AreEqual(1, board.CubeCount(new ColorId(C)));
        }

        [Test]
        public void TryBuildBoard_CellsOutsidePalette_ReportsEachCellWithoutThrowing()
        {
            var draft = Draft("AB", "BA");
            draft.SetCell(1, 0, 7);
            draft.SetCell(0, 1, 9);

            var built = draft.TryBuildBoard(out var board, out var problems);

            Assert.IsFalse(built);
            Assert.IsNull(board);
            Assert.AreEqual(2, problems.Count);
            StringAssert.Contains("(1, 0)", problems[0]);
            StringAssert.Contains("(0, 1)", problems[1]);
        }

        [Test]
        public void TryBuild_CellOutsidePalette_ReportsTheSameProblemAsTryBuildBoard()
        {
            var draft = Draft("AB").WithQueue("A10", "B10");
            draft.SetCell(0, 0, 5);
            draft.TryBuildBoard(out _, out var boardProblems);

            var result = draft.TryBuild();

            Assert.IsFalse(result.Succeeded);
            CollectionAssert.AreEqual(boardProblems, result.Problems);
        }

        // Module 10: elements come and go with the draft.
        [Test]
        public void FromLevelThenTryBuild_DevHard_KeepsElements()
        {
            var original = DevHard();

            var draft = LevelDraft.FromLevel(original);
            var result = draft.TryBuild();

            Assert.AreEqual(6, draft.Elements.Count);
            Assert.IsTrue(result.Succeeded, string.Join("\n", result.Problems));
            Assert.AreEqual(LevelJson.Write(LevelMapper.ToDto(original)), LevelJson.Write(LevelMapper.ToDto(result.Level)));
        }

        // Q2: an overlap is not structural; TryBuild succeeds and the validator reports it.
        [Test]
        public void TryBuild_ElementOverlappingCube_BuildsAndValidatorReportsOverlap()
        {
            var draft = Draft("AAAAAAAAAA").WithQueue("A10");
            draft.ElementList.Add(new DraftElement(ElementType.HardPixel, A, 0, 0, 1, 1, 1));

            var result = draft.TryBuild();

            Assert.IsTrue(result.Succeeded, string.Join("\n", result.Problems));
            var codes = new System.Collections.Generic.List<string>();
            foreach (var error in LevelValidator.Validate(result.Level))
            {
                codes.Add(error.Code);
            }

            CollectionAssert.Contains(codes, LevelValidator.ElementOverlap);
        }

        [Test]
        public void TryBuildElements_SizeBelowOne_ReportsElement()
        {
            var draft = Draft("A");
            draft.ElementList.Add(new DraftElement(ElementType.HardPixel, A, 0, 0, 0, 1, 1));

            Assert.IsFalse(draft.TryBuildElements(out _, out var problems));
            StringAssert.StartsWith("Element 0:", problems[0]);
            Assert.IsFalse(draft.TryBuild().Succeeded);
        }

        [Test]
        public void CloneAndContentEquals_Elements()
        {
            var draft = Draft("...");
            ElementTools.Create(draft, ElementType.HardPixel, A, 0, 0, 1, 0, 6);

            var copy = draft.Clone();
            Assert.IsTrue(copy.ContentEquals(draft));

            ElementTools.SetHitCount(copy, 0, 7);
            Assert.IsFalse(copy.ContentEquals(draft));
            Assert.AreEqual(6, draft.Elements[0].HitCount, "the original is untouched");
        }

        // Module 17: a Snake goes from level to draft and back with its path in order and no stored hit count.
        [Test]
        public void FromLevelThenTryBuild_DevSnake_SnakesRoundTrip()
        {
            var level = DevSnake();

            var draft = LevelDraft.FromLevel(level);
            var build = draft.TryBuild();

            Assert.IsTrue(build.Succeeded, string.Join("\n", build.Problems));
            Assert.IsTrue(draft.Elements[0].IsSnake);
            Assert.AreEqual(30, draft.Elements[0].Path.Count);
            for (var id = 0; id < level.Elements.Count; id++)
            {
                var expected = level.Elements[id];
                var actual = build.Level.Elements[id];
                Assert.AreEqual(ElementType.Snake, actual.Type);
                Assert.AreEqual(expected.Color, actual.Color);
                CollectionAssert.AreEqual(expected.Cells, actual.Cells, "element " + id);
                Assert.AreEqual(expected.HitCount, actual.HitCount);
            }

            Assert.AreEqual(LevelJson.Write(LevelMapper.ToDto(level)), LevelJson.Write(LevelMapper.ToDto(build.Level)));
        }
    }
}
