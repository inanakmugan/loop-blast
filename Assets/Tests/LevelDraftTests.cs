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
    }
}
