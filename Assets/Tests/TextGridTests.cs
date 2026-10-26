using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;
using static LoopBlast.Tests.DraftFixtures;

namespace LoopBlast.Tests
{
    public sealed class TextGridTests
    {
        [Test]
        public void ExportThenImport_Board_RoundTrips()
        {
            var draft = Draft("AB.C", ".CBA", "....");

            var text = TextGrid.Export(draft);
            var result = TextGrid.Import(text, draft.Palette);

            Assert.AreEqual("AB.C\n.CBA\n....", text);
            Assert.IsTrue(result.Succeeded);
            Assert.AreEqual(0, result.Unknown.Count);
            var copy = draft.Clone();
            BoardTools.SetCells(copy, result.ToGrid());
            Assert.IsTrue(copy.ContentEquals(draft));
        }

        [Test]
        public void Import_UnknownSymbol_ReportedWithPositionAndLeftEmpty()
        {
            var palette = Draft("A").Palette;

            var result = TextGrid.Import("AX\nA.", palette);

            Assert.IsTrue(result.Succeeded);
            Assert.AreEqual(1, result.Unknown.Count);
            Assert.AreEqual('X', result.Unknown[0].Symbol);
            Assert.AreEqual(1, result.Unknown[0].X);
            Assert.AreEqual(0, result.Unknown[0].Y);
            Assert.AreEqual(LevelDraft.EmptyCell, result[1, 0]);
        }

        [Test]
        public void Import_RaggedCrLfLines_PaddedToLongest()
        {
            var palette = Draft("A").Palette;

            var result = TextGrid.Import("A\r\nABC\r\nAB\r\n", palette);

            Assert.AreEqual(3, result.Width);
            Assert.AreEqual(3, result.Height);
            Assert.AreEqual(0, result.Unknown.Count);
            Assert.AreEqual(LevelDraft.EmptyCell, result[1, 0]);
            Assert.AreEqual(LevelDraft.EmptyCell, result[2, 0]);
            Assert.AreEqual(DraftFixtures.C, result[2, 1]);
            Assert.AreEqual(LevelDraft.EmptyCell, result[2, 2]);
        }

        [Test]
        public void Import_NoCells_Fails()
        {
            var result = TextGrid.Import("\n\n", Draft("A").Palette);

            Assert.IsFalse(result.Succeeded);
            Assert.IsNotNull(result.Error);
        }
    }
}
