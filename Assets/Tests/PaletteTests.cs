using System;
using LoopBlast.Core;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class PaletteTests
    {
        private static PaletteEntry Entry(int id, string name, char symbol) =>
            new PaletteEntry(new ColorId(id), name, symbol, "#AABBCC");

        [Test]
        public void Constructor_DuplicateId_Throws()
        {
            var entries = new[] { Entry(0, "pink", 'P'), Entry(0, "cyan", 'C') };

            var exception = Assert.Throws<ArgumentException>(() => new Palette(entries));

            StringAssert.Contains("Duplicate palette id", exception.Message);
        }

        [Test]
        public void Constructor_DuplicateName_Throws()
        {
            var entries = new[] { Entry(0, "pink", 'P'), Entry(1, "pink", 'C') };

            var exception = Assert.Throws<ArgumentException>(() => new Palette(entries));

            StringAssert.Contains("'pink'", exception.Message);
        }

        [Test]
        public void Constructor_DuplicateSymbol_Throws()
        {
            var entries = new[] { Entry(0, "pink", 'P'), Entry(1, "purple", 'P') };

            var exception = Assert.Throws<ArgumentException>(() => new Palette(entries));

            StringAssert.Contains("'P'", exception.Message);
        }

        [Test]
        public void Constructor_IdsNotZeroToNInOrder_Throws()
        {
            var entries = new[] { Entry(1, "pink", 'P'), Entry(2, "cyan", 'C') };

            Assert.Throws<ArgumentException>(() => new Palette(entries));
        }

        [Test]
        public void TryGetBySymbol_KnownSymbol_ReturnsEntry()
        {
            var palette = new Palette(new[] { Entry(0, "pink", 'P'), Entry(1, "cyan", 'C') });

            var found = palette.TryGetBySymbol('C', out var entry);

            Assert.IsTrue(found);
            Assert.AreEqual(new ColorId(1), entry.Id);
        }

        [Test]
        public void TryGetBySymbol_UnknownSymbol_ReturnsFalse()
        {
            var palette = new Palette(new[] { Entry(0, "pink", 'P') });

            var found = palette.TryGetBySymbol('X', out _);

            Assert.IsFalse(found);
        }

        [Test]
        public void Indexer_ColorId_ReturnsEntryAtThatIndex()
        {
            var palette = new Palette(new[] { Entry(0, "pink", 'P'), Entry(1, "cyan", 'C') });

            var entry = palette[new ColorId(1)];

            Assert.AreEqual("cyan", entry.Name);
            Assert.AreEqual(2, palette.Count);
        }

        [Test]
        public void PaletteEntry_EmptySymbol_Throws()
        {
            Assert.Throws<ArgumentException>(() => Entry(0, "pink", Board.EmptySymbol));
        }

        [Test]
        public void PaletteEntry_MalformedHex_Throws()
        {
            Assert.Throws<ArgumentException>(() => new PaletteEntry(new ColorId(0), "pink", 'P', "F063B0"));
        }
    }
}
