using System;
using LoopBlast.Core;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class LevelDataTests
    {
        private static readonly ColorId Pink = new ColorId(0);
        private static readonly ColorId Cyan = new ColorId(1);

        private static Palette TwoColorPalette() => new Palette(new[]
        {
            new PaletteEntry(Pink, "pink", 'P', "#F063B0"),
            new PaletteEntry(Cyan, "cyan", 'C', "#4FD8F0")
        });

        private static Board ValidBoard() => Board.FromRows(new[] { "PC" }, TwoColorPalette());

        private static QueueCell Cell(int column, int row, ColorId color) =>
            new QueueCell(column, row, new ShooterDef(color, 10, false), null);

        private static QueueLayout ValidQueue() => new QueueLayout(2, new[] { Cell(0, 0, Pink), Cell(1, 0, Cyan) });

        private static LevelData Create(
            string id = "level_001",
            string name = "Test",
            Board board = null,
            QueueLayout queue = null,
            int trayCount = 5,
            int slotCount = 5) =>
            new LevelData(id, name, TwoColorPalette(), board ?? ValidBoard(), queue ?? ValidQueue(), trayCount, slotCount);

        [Test]
        public void Constructor_ValidParts_Constructs()
        {
            var level = Create();

            Assert.AreEqual("level_001", level.Id);
            Assert.AreEqual("Test", level.Name);
            Assert.AreEqual(5, level.TrayCount);
            Assert.AreEqual(5, level.SlotCount);
        }

        [Test]
        public void Constructor_EmptyId_ThrowsNamingId()
        {
            var exception = Assert.Throws<ArgumentException>(() => Create(id: ""));

            Assert.AreEqual("id", exception.ParamName);
            StringAssert.Contains("Level id", exception.Message);
        }

        [Test]
        public void Constructor_MalformedId_ThrowsNamingId()
        {
            var exception = Assert.Throws<ArgumentException>(() => Create(id: "Level-1"));

            Assert.AreEqual("id", exception.ParamName);
            StringAssert.Contains("'Level-1'", exception.Message);
        }

        [Test]
        public void Constructor_NullName_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => Create(name: null));
        }

        [Test]
        public void Constructor_BoardCubeOutsidePalette_ThrowsNamingCell()
        {
            var cells = new ColorId?[2, 1];
            cells[0, 0] = Pink;
            cells[1, 0] = new ColorId(2);

            var exception = Assert.Throws<ArgumentException>(() => Create(board: new Board(cells)));

            StringAssert.Contains("(1, 0)", exception.Message);
        }

        [Test]
        public void Constructor_QueueShooterOutsidePalette_ThrowsNamingColumnAndRow()
        {
            var queue = new QueueLayout(2, new[] { Cell(0, 0, Pink), Cell(0, 1, new ColorId(5)), Cell(1, 0, Cyan) });

            var exception = Assert.Throws<ArgumentException>(() => Create(queue: queue));

            StringAssert.Contains("column 0, row 1", exception.Message);
        }

        [Test]
        public void Constructor_TrayCountBelowOne_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Create(trayCount: 0));
        }

        [Test]
        public void Constructor_SlotCountBelowOne_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Create(slotCount: 0));
        }
    }
}
