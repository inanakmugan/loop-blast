using System.Collections.Generic;
using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;
using static LoopBlast.Tests.DraftFixtures;

namespace LoopBlast.Tests
{
    // Level fixture palette: color1 'A' #F063B0, color2 'B' #4FD8F0, color3 'C' #40C060.
    public sealed class MasterImportTests
    {
        private static readonly DraftColor Red = new DraftColor("red", 'R', "#E53935");
        private static readonly DraftColor Lime = new DraftColor("lime", 'L', "#9CCC65");
        private static readonly DraftColor Yellow = new DraftColor("yellow", 'Y', "#FDD835");

        private static IReadOnlyList<DraftColor> Master => new[] { Red, Lime, Yellow };

        [Test]
        public void ImportTextGrid_MasterOnlySymbols_AddedInOrderOfAppearanceThenImported()
        {
            var draft = Draft("AB");

            var grid = MasterImport.ImportTextGrid(draft, "RL\nYR", Master);

            Assert.AreEqual(0, grid.Unknown.Count);
            Assert.AreEqual(0, grid.Mapped.Count);
            CollectionAssert.AreEqual(new[] { "red", "lime", "yellow" }, Names(grid.Added));
            Assert.AreEqual(6, draft.Palette.Count);
            Assert.AreEqual(("red", 'R', "#E53935"), (draft.Palette[3].Name, draft.Palette[3].Symbol, draft.Palette[3].Hex));
            CollectionAssert.AreEqual(new[] { "RL", "YR" }, Rows(draft));
        }

        [Test]
        public void ImportTextGrid_KnownMasterAndUnknownSymbols_OnlyMasterAddedUnknownLeftEmptyAndReported()
        {
            var draft = Draft("AB");

            var grid = MasterImport.ImportTextGrid(draft, "AR?", Master);

            CollectionAssert.AreEqual(new[] { "red" }, Names(grid.Added));
            Assert.AreEqual(1, grid.Unknown.Count);
            Assert.AreEqual(('?', 2, 0), (grid.Unknown[0].Symbol, grid.Unknown[0].X, grid.Unknown[0].Y));
            CollectionAssert.AreEqual(new[] { "AR." }, Rows(draft));
        }

        [Test]
        public void ImportTextGrid_MasterNameTaken_NextFreeNameKeepsSymbolAndHex()
        {
            var draft = Draft("AB");

            var added = MasterImport.ImportTextGrid(draft, "Q", new[] { new DraftColor("color2", 'Q', "#123456") }).Added;

            Assert.AreEqual(1, added.Count);
            Assert.AreEqual(("color4", 'Q', "#123456"), (added[0].Name, added[0].Symbol, added[0].Hex));
        }

        // Two entries with one hex would look identical but be different Colors: the master symbol is written with
        // the level color that already has that hex, and nothing is added.
        [Test]
        public void ImportTextGrid_MasterHexAlreadyInLevelUnderAnotherSymbol_MappedToTheExistingColorNoAdd()
        {
            var draft = Draft("AB");
            PaletteTools.Add(draft, "yellow", 'Q', "#fdd835");
            var queueYellow = draft.Palette.Count - 1;

            var grid = MasterImport.ImportTextGrid(draft, "YRY\nQ..", Master);

            CollectionAssert.AreEqual(new[] { "red" }, Names(grid.Added));
            Assert.AreEqual(1, grid.Mapped.Count);
            Assert.AreEqual('Y', grid.Mapped[0].Symbol);
            Assert.AreEqual("yellow", grid.Mapped[0].Existing.Name);
            Assert.AreEqual(0, grid.Unknown.Count);
            Assert.AreEqual(queueYellow, draft[0, 0]);
            Assert.AreEqual(queueYellow, draft[2, 0]);
            Assert.AreEqual(queueYellow, draft[0, 1]);
            Assert.AreEqual(5, draft.Palette.Count, "no second entry with #FDD835");
            Assert.AreEqual("Y mapped to existing yellow Q", grid.MappedMessage());
        }

        [Test]
        public void ImportTextGrid_EmptyText_ThrowsSoApplyRejectsIt()
        {
            Assert.Throws<System.ArgumentException>(() => MasterImport.ImportTextGrid(Draft("AB"), string.Empty, Master));
        }

        [Test]
        public void ImportPixels_NearMasterNearNothingAndLevelColor_MasterAddedAndUsedOnlyFarPixelOutlier()
        {
            var draft = Draft("AB");
            var added = new List<DraftColor>();
            var rgba = Pixels((0xE5, 0x39, 0x37), (0x00, 0x00, 0xFF), (0xF0, 0x63, 0xB0));

            var result = MasterImport.ImportPixels(draft, 3, 1, rgba, Master, added);

            CollectionAssert.AreEqual(new[] { "red" }, Names(added), "near red adds red; the exact level pink adds nothing");
            Assert.AreEqual(3, draft[0, 0], "near-red pixel takes the added red");
            Assert.AreEqual(LevelDraft.EmptyCell, draft[1, 0]);
            Assert.AreEqual(A, draft[2, 0]);
            Assert.AreEqual(1, result.Outliers.Count);
            Assert.AreEqual("#0000FF", result.Outliers[0].Hex);
        }

        [Test]
        public void ImportPixels_EquallyNearTwoMasterColors_LowerMasterIndexWins()
        {
            var draft = Draft("AB");
            var added = new List<DraftColor>();
            var master = new[] { new DraftColor("dark1", 'X', "#000010"), new DraftColor("dark2", 'Z', "#000030") };

            MasterImport.ImportPixels(draft, 1, 1, Pixels((0x00, 0x00, 0x20)), master, added);

            CollectionAssert.AreEqual(new[] { "dark1" }, Names(added));
            Assert.AreEqual(3, draft[0, 0]);
        }

        [Test]
        public void ImportPixels_OnlyLevelColors_NothingAdded()
        {
            var draft = Draft("AB");
            var added = new List<DraftColor>();

            MasterImport.ImportPixels(draft, 2, 1, Pixels((0xF0, 0x63, 0xB0), (0x4F, 0xD8, 0xF0)), Master, added);

            Assert.AreEqual(0, added.Count);
            Assert.AreEqual(3, draft.Palette.Count);
        }

        [Test]
        public void ImportTextGrid_ThroughDraftEditor_UndoRemovesCellsAndAddedColors()
        {
            var editor = new DraftEditor(Draft(".."));

            editor.Apply("Import text grid", d => MasterImport.ImportTextGrid(d, "RL", Master));
            Assert.AreEqual(5, editor.Current.Palette.Count);
            Assert.AreEqual(1, editor.History.UndoCount, "one undo step");

            editor.Undo();

            Assert.AreEqual(3, editor.Current.Palette.Count);
            CollectionAssert.AreEqual(new[] { ".." }, Rows(editor.Current));
        }

        [Test]
        public void ImportPixels_ThroughDraftEditor_UndoRemovesCellsAndAddedColors()
        {
            var editor = new DraftEditor(Draft("."));

            editor.Apply("Import PNG", d => MasterImport.ImportPixels(d, 1, 1, Pixels((0xE5, 0x39, 0x35)), Master, new List<DraftColor>()));
            Assert.AreEqual(4, editor.Current.Palette.Count);
            Assert.AreEqual(1, editor.History.UndoCount, "one undo step");

            editor.Undo();

            Assert.AreEqual(3, editor.Current.Palette.Count);
            Assert.AreEqual(LevelDraft.EmptyCell, editor.Current[0, 0]);
        }

        [Test]
        public void AddedMessage_AddedColors_NamesAndSymbolsInOrder()
        {
            Assert.AreEqual("Added from master palette: red R, lime L, yellow Y", MasterImport.AddedMessage(new[] { Red, Lime, Yellow }));
            Assert.IsNull(MasterImport.AddedMessage(new DraftColor[0]));
        }

        private static string[] Names(IReadOnlyList<DraftColor> colors)
        {
            var names = new string[colors.Count];
            for (var i = 0; i < names.Length; i++)
            {
                names[i] = colors[i].Name;
            }

            return names;
        }

        private static byte[] Pixels(params (int R, int G, int B)[] pixels)
        {
            var rgba = new byte[pixels.Length * 4];
            for (var i = 0; i < pixels.Length; i++)
            {
                rgba[i * 4] = (byte)pixels[i].R;
                rgba[i * 4 + 1] = (byte)pixels[i].G;
                rgba[i * 4 + 2] = (byte)pixels[i].B;
                rgba[i * 4 + 3] = 255;
            }

            return rgba;
        }
    }
}
