using System;
using System.Collections.Generic;
using LoopBlast.Core;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class BoardTests
    {
        private static readonly ColorId Pink = new ColorId(0);
        private static readonly ColorId Cyan = new ColorId(1);

        private static Palette TwoColorPalette() => new Palette(new[]
        {
            new PaletteEntry(Pink, "pink", 'P', "#F063B0"),
            new PaletteEntry(Cyan, "cyan", 'C', "#4FD8F0")
        });

        [Test]
        public void FromRows_RaggedRows_Throws()
        {
            var rows = new[] { "PPC", "PC" };

            var exception = Assert.Throws<ArgumentException>(() => Board.FromRows(rows, TwoColorPalette()));

            StringAssert.Contains("row 1", exception.Message);
        }

        [Test]
        public void FromRows_UnknownSymbol_ThrowsNamingSymbolAndPosition()
        {
            var rows = new[] { "PPC", "PXC" };

            var exception = Assert.Throws<ArgumentException>(() => Board.FromRows(rows, TwoColorPalette()));

            StringAssert.Contains("'X'", exception.Message);
            StringAssert.Contains("(1, 1)", exception.Message);
        }

        [Test]
        public void CubeCount_PerColor_CountsCubesOfThatColor()
        {
            var board = Board.FromRows(new[] { "PPC", "P.C" }, TwoColorPalette());

            Assert.AreEqual(3, board.CubeCount(Pink));
            Assert.AreEqual(2, board.CubeCount(Cyan));
            Assert.AreEqual(0, board.CubeCount(new ColorId(5)));
            Assert.AreEqual(5, board.TotalCubeCount);
        }

        [Test]
        public void Indexer_EmptyCell_ReturnsNull()
        {
            var board = Board.FromRows(new[] { "PPC", "P.C" }, TwoColorPalette());

            Assert.IsNull(board[1, 1]);
            Assert.AreEqual(Cyan, board[new Coord(2, 0)]);
        }

        [Test]
        public void Indexer_OutOfRange_Throws()
        {
            var board = Board.FromRows(new[] { "PPC", "P.C" }, TwoColorPalette());

            Assert.Throws<ArgumentOutOfRangeException>(() => _ = board[3, 0]);
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = board[new Coord(0, -1)]);
        }

        [Test]
        public void Constructor_InputArrayChangedAfterwards_BoardUnchanged()
        {
            var cells = new ColorId?[2, 1];
            cells[0, 0] = Pink;
            var board = new Board(cells);

            cells[0, 0] = Cyan;
            cells[1, 0] = Cyan;

            Assert.AreEqual(Pink, board[0, 0]);
            Assert.IsNull(board[1, 0]);
            Assert.AreEqual(1, board.TotalCubeCount);
        }

        [Test]
        public void Constructor_ArrayIndexedXThenY_WidthIsFirstDimension()
        {
            var board = new Board(new ColorId?[4, 2]);

            Assert.AreEqual(4, board.Width);
            Assert.AreEqual(2, board.Height);
        }

        [Test]
        public void Constructor_ZeroSize_Throws()
        {
            Assert.Throws<ArgumentException>(() => new Board(new ColorId?[0, 3]));
        }

        [Test]
        public void IsInside_EdgesAndBeyond_ReportsBounds()
        {
            var board = new Board(new ColorId?[3, 2]);

            Assert.IsTrue(board.IsInside(new Coord(2, 1)));
            Assert.IsFalse(board.IsInside(new Coord(3, 0)));
            Assert.IsFalse(board.IsInside(new Coord(0, -1)));
        }

        [Test]
        public void Cells_Enumerated_RowByRowFromTopLeft()
        {
            var board = new Board(new ColorId?[2, 2]);

            var cells = new List<Coord>(board.Cells);

            CollectionAssert.AreEqual(
                new[] { new Coord(0, 0), new Coord(1, 0), new Coord(0, 1), new Coord(1, 1) }, cells);
        }
    }
}
