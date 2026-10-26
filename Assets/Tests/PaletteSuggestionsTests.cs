using System;
using System.Collections.Generic;
using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class PaletteSuggestionsTests
    {
        [Test]
        public void NewColor_StarterPalette_NextFreeNameAndSymbolInGrey()
        {
            var palette = LevelDraft.NewEmpty("p", 1, 1).Palette;

            var color = PaletteSuggestions.NewColor(palette);

            Assert.AreEqual("color3", color.Name);
            Assert.AreEqual('C', color.Symbol);
            Assert.AreEqual(PaletteSuggestions.NewColorHex, color.Hex);
        }

        [Test]
        public void NextNameAndSymbol_GapInUse_FillsTheGap()
        {
            var palette = Palette(("color1", 'A', "#000000"), ("color3", 'C', "#111111"));

            Assert.AreEqual("color2", PaletteSuggestions.NextName(palette));
            Assert.AreEqual('B', PaletteSuggestions.NextSymbol(palette));
        }

        [Test]
        public void NewColorsFrom_ProposalOverlapsPalette_AddsOnlyNewHexesWithFreeNamesAndSymbols()
        {
            var palette = Palette(("pink", 'A', "#F063B0"), ("color1", 'B', "#4FD8F0"));
            var proposal = Palette(("color1", 'A', "#f063b0"), ("color2", 'B', "#40C060"), ("color3", 'C', "#202020"));

            var added = PaletteSuggestions.NewColorsFrom(palette, proposal);

            Assert.AreEqual(2, added.Count);
            Assert.AreEqual(("color2", 'C', "#40C060"), (added[0].Name, added[0].Symbol, added[0].Hex));
            Assert.AreEqual(("color3", 'D', "#202020"), (added[1].Name, added[1].Symbol, added[1].Hex));
        }

        [Test]
        public void NewColorsFrom_ThenAppliedThroughPaletteTools_NoDuplicateRejected()
        {
            var draft = LevelDraft.NewEmpty("p", 1, 1);
            var proposal = Palette(("color1", 'A', "#F063B0"), ("color2", 'B', "#123456"), ("color3", 'C', "#654321"));

            foreach (var color in PaletteSuggestions.NewColorsFrom(draft.Palette, proposal))
            {
                PaletteTools.Add(draft, color.Name, color.Symbol, color.Hex);
            }

            Assert.AreEqual(4, draft.Palette.Count);
            Assert.AreEqual("#F063B0", draft.Palette[0].Hex);
            Assert.AreEqual("#4FD8F0", draft.Palette[1].Hex);
        }

        [Test]
        public void NextSymbol_EverySymbolUsed_Throws()
        {
            var entries = new List<(string, char, string)>();
            const string all = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
            for (var i = 0; i < all.Length; i++)
            {
                entries.Add(("c" + i, all[i], "#000000"));
            }

            Assert.Throws<InvalidOperationException>(() => PaletteSuggestions.NextSymbol(Palette(entries.ToArray())));
        }

        private static IReadOnlyList<DraftColor> Palette(params (string Name, char Symbol, string Hex)[] entries)
        {
            var palette = new List<DraftColor>();
            foreach (var entry in entries)
            {
                palette.Add(new DraftColor(entry.Name, entry.Symbol, entry.Hex));
            }

            return palette;
        }
    }
}
