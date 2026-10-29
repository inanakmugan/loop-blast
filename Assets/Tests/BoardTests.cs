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

        // D39: the Surprise flag is per Cell, copied in, and does not change Cube counts.
        [Test]
        public void Constructor_SurpriseFlags_CopiedAndCounted()
        {
            var cells = new ColorId?[2, 1];
            cells[0, 0] = Pink;
            cells[1, 0] = Cyan;
            var flags = new bool[2, 1];
            flags[1, 0] = true;

            var board = new Board(cells, flags);
            flags[0, 0] = true;

            Assert.IsFalse(board.IsSurprise(0, 0), "the array is copied");
            Assert.IsTrue(board.IsSurprise(1, 0));
            Assert.AreEqual(1, board.SurpriseCount);
            Assert.AreEqual(1, board.CubeCount(Cyan));
            Assert.AreEqual(0, new Board(cells).SurpriseCount);
        }

        [Test]
        public void Constructor_SurpriseFlagsOfOtherSize_Throws()
        {
            Assert.Throws<ArgumentException>(() => new Board(new ColorId?[2, 2], new bool[2, 1]));
        }

        [Test]
        public void IsSurprise_OutsideBoard_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Board(new ColorId?[2, 2]).IsSurprise(2, 0));
        }

        [Test]
        public void WithSurprise_Cells_NewBoardWithExactlyThoseFlags()
        {
            var board = Board.FromRows(new[] { "PC", "CP" }, TwoColorPalette());

            var marked = board.WithSurprise(new[] { new Coord(1, 0), new Coord(0, 1) });

            Assert.AreEqual(0, board.SurpriseCount, "the original is unchanged");
            Assert.IsTrue(marked.IsSurprise(1, 0));
            Assert.IsTrue(marked.IsSurprise(0, 1));
            Assert.IsFalse(marked.IsSurprise(0, 0));
            Assert.AreEqual(Cyan, marked[1, 0]);
        }

        [Test]
        public void WithSurprise_CellOutsideOrTwice_ThrowsNamingCell()
        {
            var board = Board.FromRows(new[] { "PC" }, TwoColorPalette());

            var outside = Assert.Throws<ArgumentException>(() => board.WithSurprise(new[] { new Coord(2, 0) }));
            var twice = Assert.Throws<ArgumentException>(() => board.WithSurprise(new[] { new Coord(1, 0), new Coord(1, 0) }));

            StringAssert.Contains("(2, 0)", outside.Message);
            StringAssert.Contains("(1, 0)", twice.Message);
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
