using System;
using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;
using static LoopBlast.Tests.DraftFixtures;

namespace LoopBlast.Tests
{
    public sealed class PaletteToolsTests
    {
        [Test]
        public void Add_NewColor_AppendsEntry()
        {
            var draft = Draft("A");

            PaletteTools.Add(draft, "white", 'W', "#FFFFFF");

            Assert.AreEqual(4, draft.Palette.Count);
            Assert.AreEqual('W', draft.Palette[3].Symbol);
        }

        [Test]
        public void Add_DuplicateSymbol_Throws()
        {
            var draft = Draft("A");

            var exception = Assert.Throws<ArgumentException>(() => PaletteTools.Add(draft, "other", 'B', "#123456"));

            StringAssert.Contains("'B'", exception.Message);
        }

        [Test]
        public void Add_DuplicateName_Throws()
        {
            var draft = Draft("A");

            Assert.Throws<ArgumentException>(() => PaletteTools.Add(draft, "color1", 'Z', "#123456"));
        }

        [TestCase('.')]
        [TestCase(' ')]
        public void SetSymbol_ReservedSymbol_Throws(char symbol)
        {
            var draft = Draft("A");

            Assert.Throws<ArgumentException>(() => PaletteTools.SetSymbol(draft, 0, symbol));
        }

        [TestCase("123456")]
        [TestCase("#12345")]
        [TestCase("#12345G")]
        public void SetHex_Malformed_Throws(string hex)
        {
            var draft = Draft("A");

            Assert.Throws<ArgumentException>(() => PaletteTools.SetHex(draft, 0, hex));
        }

        [Test]
        public void RenameAndSetSymbol_OwnValue_Allowed()
        {
            var draft = Draft("A");

            PaletteTools.Rename(draft, 0, "color1");
            PaletteTools.SetSymbol(draft, 0, 'A');
            PaletteTools.SetHex(draft, 0, "#abcdef");

            Assert.AreEqual("#abcdef", draft.Palette[0].Hex);
        }

        [Test]
        public void Remove_UsedColor_RefusedWithCounts()
        {
            var draft = Draft("AAB").WithQueue("A10 B10", "A20");

            var exception = Assert.Throws<InvalidOperationException>(() => PaletteTools.Remove(draft, A));

            StringAssert.Contains("2 board cells, 0 elements and 2 Shooters", exception.Message);
            Assert.AreEqual(3, draft.Palette.Count);
        }

        // Module 18: a Color used only inside a Tube is in use, and renumbering reaches every Tube member.
        [Test]
        public void Remove_ColorUsedOnlyInsideTube_RefusedWithCounts()
        {
            var draft = Draft("A").WithQueue("A10+C10");

            var exception = Assert.Throws<InvalidOperationException>(() => PaletteTools.Remove(draft, C));

            StringAssert.Contains("1 Shooters", exception.Message);
        }

        [Test]
        public void Move_TubeMembers_Renumbered()
        {
            var draft = Draft("A").WithQueue("A10+C10+B10");

            PaletteTools.Move(draft, C, A);

            Assert.AreEqual("B10+A10+C10", ColumnText(draft, 0));
        }

        // Module 10: an element's Color is in use.
        [Test]
        public void Remove_ColorUsedOnlyByElement_RefusedWithCounts()
        {
            var draft = Draft("A..");
            ElementTools.Create(draft, LoopBlast.Core.ElementType.HardPixel, C, 1, 0, 2, 0, 6);

            var exception = Assert.Throws<InvalidOperationException>(() => PaletteTools.Remove(draft, C));

            StringAssert.Contains("1 elements", exception.Message);
        }

        // D47: a Color used only by a later stage of a Pipe chain is in use.
        [Test]
        public void Remove_ColorUsedOnlyByPipeStage_RefusedWithCounts()
        {
            var draft = Draft("A..", "...", "...");
            ElementTools.CreatePipe(draft, A, 0, 0);
            ElementTools.AddPipeStage(draft, 0);
            ElementTools.SetPipeStageColor(draft, 0, 1, C);

            var exception = Assert.Throws<InvalidOperationException>(() => PaletteTools.Remove(draft, C));

            StringAssert.Contains("1 elements", exception.Message);
        }

        // D47: moving palette entries renumbers every stage of a chain.
        [Test]
        public void Move_PipeChain_EveryStageRenumbered()
        {
            var draft = Draft("...", "...", "...");
            ElementTools.CreatePipe(draft, A, 0, 0);
            ElementTools.AddPipeStage(draft, 0);
            ElementTools.SetPipeStageColor(draft, 0, 1, C);

            PaletteTools.Move(draft, C, A);

            Assert.AreEqual(B, draft.Elements[0].Stages[0].ColorIndex, "A moved to index 1");
            Assert.AreEqual(A, draft.Elements[0].Stages[1].ColorIndex, "C moved to index 0");
            Assert.AreEqual(B, draft.Elements[0].ColorIndex);
        }

        [Test]
        public void MoveAndRemove_RenumberElements()
        {
            var draft = Draft("A..");
            ElementTools.Create(draft, LoopBlast.Core.ElementType.HardPixel, C, 1, 0, 2, 0, 6);

            PaletteTools.Move(draft, C, A);
            Assert.AreEqual(A, draft.Elements[0].ColorIndex);

            PaletteTools.Remove(draft, C);
            Assert.AreEqual(A, draft.Elements[0].ColorIndex, "B (now index 2) removed; the element's index 0 is unchanged");
        }

        [Test]
        public void Remove_UnusedColor_RenumbersBoardAndQueue()
        {
            var draft = Draft("AC.").WithQueue("C10 A10");

            PaletteTools.Remove(draft, B);

            Assert.AreEqual(2, draft.Palette.Count);
            Assert.AreEqual("color3", draft.Palette[1].Name);
            Assert.AreEqual(1, draft[1, 0]);
            Assert.AreEqual(1, draft.Column(0)[0].ColorIndex);
            Assert.AreEqual(0, draft.Column(0)[1].ColorIndex);
            Assert.AreEqual("AC.", TextGrid.Export(draft));
        }

        [Test]
        public void Move_FirstToLast_RenumbersBoardAndQueue()
        {
            var draft = Draft("ABC").WithQueue("A10 B10 C10");

            PaletteTools.Move(draft, 0, 2);

            Assert.AreEqual("color2", draft.Palette[0].Name);
            Assert.AreEqual("color3", draft.Palette[1].Name);
            Assert.AreEqual("color1", draft.Palette[2].Name);
            Assert.AreEqual(2, draft[0, 0]);
            Assert.AreEqual(0, draft[1, 0]);
            Assert.AreEqual(1, draft[2, 0]);
            Assert.AreEqual("ABC", TextGrid.Export(draft));
            Assert.AreEqual(2, draft.Column(0)[0].ColorIndex);
            Assert.AreEqual(0, draft.Column(0)[1].ColorIndex);
            Assert.AreEqual(1, draft.Column(0)[2].ColorIndex);
        }
    }
}
