using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;
using static LoopBlast.Tests.DraftFixtures;

namespace LoopBlast.Tests
{
    // Fixture palette: color1 'A' #F063B0, color2 'B' #4FD8F0, color3 'C' #40C060.
    public sealed class PaletteActionsTests
    {
        [Test]
        public void AddOrFind_NewHex_AppendsWithMasterNameAndSymbol()
        {
            var draft = Draft("AB");

            var index = PaletteActions.AddOrFind(draft, new DraftColor("red", 'R', "#E53935"));

            Assert.AreEqual(3, index);
            Assert.AreEqual(("red", 'R', "#E53935"), (draft.Palette[3].Name, draft.Palette[3].Symbol, draft.Palette[3].Hex));
        }

        [Test]
        public void AddOrFind_HexAlreadyPresentInOtherCase_ReturnsItsIndexUnchanged()
        {
            var draft = Draft("AB");
            var before = draft.Clone();

            var index = PaletteActions.AddOrFind(draft, new DraftColor("cyan", 'C', "#4fd8f0"));

            Assert.AreEqual(B, index);
            Assert.IsTrue(draft.ContentEquals(before));
        }

        [Test]
        public void AddOrFind_NameTaken_NextFreeName()
        {
            var draft = Draft("AB");

            var index = PaletteActions.AddOrFind(draft, new DraftColor("color1", 'R', "#E53935"));

            Assert.AreEqual("color4", draft.Palette[index].Name);
            Assert.AreEqual('R', draft.Palette[index].Symbol);
        }

        [Test]
        public void AddOrFind_SymbolTaken_NextFreeSymbol()
        {
            var draft = Draft("AB");

            var index = PaletteActions.AddOrFind(draft, new DraftColor("red", 'A', "#E53935"));

            Assert.AreEqual("red", draft.Palette[index].Name);
            Assert.AreEqual('D', draft.Palette[index].Symbol);
        }

        [Test]
        public void AddOrFind_ThroughDraftEditor_OneUndoStep()
        {
            var editor = new DraftEditor(Draft("AB"));

            editor.Apply("Add color red", d => PaletteActions.AddOrFind(d, new DraftColor("red", 'R', "#E53935")));
            editor.Apply("Add color red", d => PaletteActions.AddOrFind(d, new DraftColor("red", 'R', "#E53935")));

            Assert.AreEqual(1, editor.History.UndoCount);
            Assert.AreEqual(4, editor.Current.Palette.Count);
        }

        [Test]
        public void RemoveUnused_UnusedColorBetweenUsedOnes_RemovedAndBoardAndQueueRenumbered()
        {
            var draft = Draft("AC").WithQueue("C10");

            var removed = PaletteActions.RemoveUnused(draft);

            Assert.AreEqual(1, removed);
            Assert.AreEqual(2, draft.Palette.Count);
            Assert.AreEqual("color1", draft.Palette[0].Name);
            Assert.AreEqual("color3", draft.Palette[1].Name);
            Assert.AreEqual(1, draft[1, 0]);
            Assert.AreEqual(1, draft.Column(0)[0].ColorIndex);
            CollectionAssert.AreEqual(new[] { "AC" }, Rows(draft));
        }

        [Test]
        public void RemoveUnused_ColorUsedOnlyByAShooter_Kept()
        {
            var draft = Draft("A.").WithQueue("A10 B10");

            var removed = PaletteActions.RemoveUnused(draft);

            Assert.AreEqual(1, removed);
            Assert.AreEqual(new[] { "color1", "color2" }, new[] { draft.Palette[0].Name, draft.Palette[1].Name });
        }

        // Module 10: a Color used only by an element is kept, and the element follows the renumbering.
        [Test]
        public void RemoveUnused_ColorUsedOnlyByElement_KeptAndRenumbered()
        {
            var draft = Draft("A.");
            ElementTools.Create(draft, LoopBlast.Core.ElementType.HardPixel, C, 1, 0, 1, 0, 6);

            var removed = PaletteActions.RemoveUnused(draft);

            Assert.AreEqual(1, removed, "only B goes");
            Assert.AreEqual("color3", draft.Palette[1].Name);
            Assert.AreEqual(1, draft.Elements[0].ColorIndex);
        }

        [Test]
        public void RemoveUnused_EveryColorUsed_NothingChanges()
        {
            var draft = Draft("ABC");
            var before = draft.Clone();

            var removed = PaletteActions.RemoveUnused(draft);

            Assert.AreEqual(0, removed);
            Assert.IsTrue(draft.ContentEquals(before));
        }
    }
}
