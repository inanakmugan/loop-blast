using System;
using LoopBlast.Core;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>The element layer's data model (Module 10).</summary>
    public sealed class BoardElementTests
    {
        [Test]
        public void Constructor_Rectangle_CellsRowByRow()
        {
            var element = new BoardElement(2, ElementType.HardPixel, new ColorId(1), 4, 7, 3, 2, 6);

            CollectionAssert.AreEqual(
                new[] { new Coord(4, 7), new Coord(5, 7), new Coord(6, 7), new Coord(4, 8), new Coord(5, 8), new Coord(6, 8) },
                element.Cells);
            Assert.AreEqual(2, element.Id);
            Assert.AreEqual(6, element.HitCount);
        }

        [TestCase(0, 1)]
        [TestCase(1, 0)]
        public void Constructor_SizeBelowOne_Throws(int width, int height)
        {
            Assert.Throws<ArgumentException>(() => new BoardElement(0, ElementType.HardPixel, new ColorId(0), 0, 0, width, height, 1));
        }

        [Test]
        public void Constructor_NegativeId_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new BoardElement(-1, ElementType.HardPixel, new ColorId(0), 0, 0, 1, 1, 1));
        }

        // Palette, bounds and hit count are validator codes, so a broken element must be constructible.
        [Test]
        public void Constructor_OffBoardAndZeroHits_Constructs()
        {
            var element = new BoardElement(0, ElementType.HardPixel, new ColorId(9), -2, -1, 1, 1, 0);

            Assert.AreEqual(new Coord(-2, -1), element.Cells[0]);
        }

        [Test]
        public void Covers_InsideAndOutside()
        {
            var element = new BoardElement(0, ElementType.HardPixel, new ColorId(0), 1, 1, 3, 3, 9);

            Assert.IsTrue(element.Covers(new Coord(3, 3)));
            Assert.IsFalse(element.Covers(new Coord(4, 1)));
        }

        [Test]
        public void LevelData_DefaultConstructor_NoElements()
        {
            CollectionAssert.IsEmpty(new LevelBuilder().Build().Elements);
        }

        [Test]
        public void LevelData_ElementIdNotIndex_Throws()
        {
            var level = new LevelBuilder().Build();
            var element = new BoardElement(1, ElementType.HardPixel, LevelBuilder.A, 0, 0, 1, 1, 1);

            var exception = Assert.Throws<ArgumentException>(() => new LevelData(
                level.Id, level.Name, level.Palette, level.Board, level.Queue, level.TrayCount, level.SlotCount, new[] { element }));
            StringAssert.Contains("index 0 has id 1", exception.Message);
        }

        // Q4: element Color and bounds are left to the validator.
        [Test]
        public void LevelData_ElementColorOutsidePalette_Constructs()
        {
            var level = new LevelBuilder().WithHardPixel(new ColorId(7), 20, 20, 1, 1, 1).Build();

            Assert.AreEqual(1, level.Elements.Count);
        }
    }
}
