using System;
using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    public sealed class BoardCanvasLayoutTests
    {
        private const float P = BoardCanvasLayout.Padding;

        [Test]
        public void Constructor_WidePanel_FitsByHeightAndCentresHorizontally()
        {
            var layout = new BoardCanvasLayout(new Rect(0f, 0f, 400f + 2f * P, 200f + 2f * P), 10, 10);

            Assert.AreEqual(20f, layout.CellSize);
            Assert.AreEqual(new Rect(108f, P, 200f, 200f), layout.BoardRect);
        }

        [Test]
        public void Constructor_TallPanel_FitsByWidthAndCentresVertically()
        {
            var layout = new BoardCanvasLayout(new Rect(0f, 0f, 200f + 2f * P, 400f + 2f * P), 10, 5);

            Assert.AreEqual(20f, layout.CellSize);
            Assert.AreEqual(new Rect(P, 158f, 200f, 100f), layout.BoardRect);
        }

        [Test]
        public void Constructor_FractionalFit_FloorsToWholePixels()
        {
            var layout = new BoardCanvasLayout(new Rect(0f, 0f, 100f + 2f * P, 100f + 2f * P), 7, 7);

            Assert.AreEqual(14f, layout.CellSize);
            Assert.AreEqual(9f, layout.BoardRect.x);
            Assert.AreEqual(98f, layout.BoardRect.width);
        }

        [Test]
        public void Constructor_CellBelowOnePixel_KeepsFractionalSize()
        {
            var layout = new BoardCanvasLayout(new Rect(0f, 0f, 5f + 2f * P, 5f + 2f * P), 10, 10);

            Assert.AreEqual(0.5f, layout.CellSize);
        }

        [Test]
        public void Constructor_SmallBoardInLargePanel_CellCappedAndBoardCentred()
        {
            var layout = new BoardCanvasLayout(new Rect(0f, 0f, 400f + 2f * P, 400f + 2f * P), 3, 1);

            Assert.AreEqual(BoardCanvasLayout.MaxCellPixels, layout.CellSize);
            Assert.AreEqual(new Rect(148f, 188f, 120f, 40f), layout.BoardRect);
        }

        [Test]
        public void Constructor_BoardFittingExactlyAtTheCap_CellAtTheCap()
        {
            var layout = new BoardCanvasLayout(new Rect(0f, 0f, 400f + 2f * P, 400f + 2f * P), 10, 10);

            Assert.AreEqual(BoardCanvasLayout.MaxCellPixels, layout.CellSize);
            Assert.AreEqual(new Rect(P, P, 400f, 400f), layout.BoardRect);
        }

        [Test]
        public void TryCellAt_CappedSmallBoard_OutsideTheCentredBoardIsNoCell()
        {
            var layout = new BoardCanvasLayout(new Rect(0f, 0f, 400f + 2f * P, 400f + 2f * P), 3, 1);

            Assert.IsTrue(layout.TryCellAt(new Vector2(148f + 100f, 200f), out var x, out var y));
            Assert.AreEqual((2, 0), (x, y));
            Assert.IsFalse(layout.TryCellAt(new Vector2(20f, 20f), out _, out _));
        }

        [Test]
        public void Constructor_PanelOffset_BoardRectOffsetToo()
        {
            var layout = new BoardCanvasLayout(new Rect(100f, 50f, 40f + 2f * P, 40f + 2f * P), 4, 4);

            Assert.AreEqual(new Rect(100f + P, 50f + P, 40f, 40f), layout.BoardRect);
        }

        [Test]
        public void Constructor_PanelSmallerThanPadding_NoRoomAndNoCell()
        {
            var layout = new BoardCanvasLayout(new Rect(0f, 0f, P, P), 4, 4);

            Assert.AreEqual(0f, layout.CellSize);
            Assert.IsFalse(layout.TryCellAt(new Vector2(P / 2f, P / 2f), out _, out _));
            Assert.AreEqual((0, 0), layout.CellCoordinates(new Vector2(1f, 1f)));
        }

        [Test]
        public void Constructor_EmptyBoard_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new BoardCanvasLayout(new Rect(0f, 0f, 100f, 100f), 0, 3));
        }

        [Test]
        public void TryCellAt_TopLeftCorner_FirstCell()
        {
            var layout = Square10();

            var found = layout.TryCellAt(new Vector2(P, P), out var x, out var y);

            Assert.IsTrue(found);
            Assert.AreEqual((0, 0), (x, y));
        }

        [Test]
        public void TryCellAt_JustInsideRightAndBottomEdges_LastCell()
        {
            var layout = Square10();

            var found = layout.TryCellAt(new Vector2(layout.BoardRect.xMax - 0.01f, layout.BoardRect.yMax - 0.01f), out var x, out var y);

            Assert.IsTrue(found);
            Assert.AreEqual((9, 9), (x, y));
        }

        [Test]
        public void TryCellAt_OnRightOrBottomEdgeOrBeforeBoard_Outside()
        {
            var layout = Square10();
            var board = layout.BoardRect;

            Assert.IsFalse(layout.TryCellAt(new Vector2(board.xMax, board.y + 1f), out _, out _));
            Assert.IsFalse(layout.TryCellAt(new Vector2(board.x + 1f, board.yMax), out _, out _));
            Assert.IsFalse(layout.TryCellAt(new Vector2(board.x - 0.01f, board.y + 1f), out _, out _));
            Assert.IsFalse(layout.TryCellAt(new Vector2(board.x + 1f, board.y - 0.01f), out _, out _));
        }

        [Test]
        public void RectOf_EveryCell_CentreMapsBackToTheCell()
        {
            var layout = new BoardCanvasLayout(new Rect(3f, 7f, 300f, 170f), 6, 4);

            for (var y = 0; y < 4; y++)
            {
                for (var x = 0; x < 6; x++)
                {
                    Assert.IsTrue(layout.TryCellAt(layout.RectOf(x, y).center, out var cx, out var cy));
                    Assert.AreEqual((x, y), (cx, cy));
                }
            }
        }

        [Test]
        public void CellCoordinates_OutsideBoard_ReturnsCoordinatesBeyondTheEdges()
        {
            var layout = Square10();
            var board = layout.BoardRect;

            Assert.AreEqual((-1, 0), layout.CellCoordinates(new Vector2(board.x - 1f, board.y + 1f)));
            Assert.AreEqual((10, 9), layout.CellCoordinates(new Vector2(board.xMax + 1f, board.yMax - 1f)));
        }

        // 10x10 board in a panel that gives exactly 20-pixel cells.
        private static BoardCanvasLayout Square10() => new BoardCanvasLayout(new Rect(0f, 0f, 200f + 2f * P, 200f + 2f * P), 10, 10);
    }
}
