using System;
using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    public sealed class RayGeometryTests
    {
        private static readonly Edge[] AllEdges = { Edge.Bottom, Edge.Right, Edge.Top, Edge.Left };

        private static List<Coord> Walk(Edge edge, int index, int width, int height)
        {
            var cells = new List<Coord>();
            foreach (var cell in RayGeometry.Cells(edge, index, width, height))
            {
                cells.Add(cell);
            }

            return cells;
        }

        // MECHANICS 4: FirstOccupied is the first non-empty cell along the ray.
        [Test]
        public void FirstOccupied_RingLevel_EqualsFirstNonEmptyRayCellOnEveryRay()
        {
            var level = RingLevel();
            var board = new BoardView(level.Board);
            foreach (var edge in AllEdges)
            {
                for (var index = 0; index < RayGeometry.RayCount(edge, board.Width, board.Height); index++)
                {
                    Coord? expected = null;
                    foreach (var cell in RayGeometry.Cells(edge, index, board.Width, board.Height))
                    {
                        if (board[cell.X, cell.Y].HasValue)
                        {
                            expected = cell;
                            break;
                        }
                    }

                    Assert.AreEqual(expected, board.FirstOccupied(edge, index), $"{edge} {index}");
                }
            }
        }

        // MECHANICS 4: Bottom fires up, Right fires left, Top fires down, Left fires right.
        [Test]
        public void Cells_EachEdge_StartsAtThatEdgeAndWalksInward()
        {
            CollectionAssert.AreEqual(new[] { new Coord(1, 2), new Coord(1, 1), new Coord(1, 0) }, Walk(Edge.Bottom, 1, 4, 3));
            CollectionAssert.AreEqual(new[] { new Coord(1, 0), new Coord(1, 1), new Coord(1, 2) }, Walk(Edge.Top, 1, 4, 3));
            CollectionAssert.AreEqual(new[] { new Coord(3, 2), new Coord(2, 2), new Coord(1, 2), new Coord(0, 2) }, Walk(Edge.Right, 2, 4, 3));
            CollectionAssert.AreEqual(new[] { new Coord(0, 2), new Coord(1, 2), new Coord(2, 2), new Coord(3, 2) }, Walk(Edge.Left, 2, 4, 3));
        }

        [Test]
        public void Ray_Indexer_MatchesEnumeration()
        {
            var ray = RayGeometry.Cells(Edge.Right, 1, 5, 3);
            var walked = Walk(Edge.Right, 1, 5, 3);

            Assert.AreEqual(5, ray.Length);
            for (var i = 0; i < ray.Length; i++)
            {
                Assert.AreEqual(walked[i], ray[i]);
            }
        }

        [Test]
        public void RayCount_HorizontalEdgesUseWidth_VerticalUseHeight()
        {
            Assert.AreEqual(4, RayGeometry.RayCount(Edge.Bottom, 4, 3));
            Assert.AreEqual(4, RayGeometry.RayCount(Edge.Top, 4, 3));
            Assert.AreEqual(3, RayGeometry.RayCount(Edge.Right, 4, 3));
            Assert.AreEqual(3, RayGeometry.RayCount(Edge.Left, 4, 3));
        }

        [Test]
        public void Cells_IndexOutsideBoard_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => RayGeometry.Cells(Edge.Bottom, 4, 4, 3));
            Assert.Throws<ArgumentOutOfRangeException>(() => RayGeometry.Cells(Edge.Left, -1, 4, 3));
        }
    }
}
