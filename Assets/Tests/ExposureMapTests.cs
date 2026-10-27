using LoopBlast.Core;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    public sealed class ExposureMapTests
    {
        // D38: a Pipe blocks the ray and adds no Color to the exposed set, not even its own.
        [Test]
        public void Compute_Pipe_BlocksAndAddsNoColor()
        {
            var cubes = Level(new[] { "...", "...", "...", "A.." }, new[] { "A10" });
            var a = ColorOf(cubes, 'A');
            var level = WithElements(cubes, Pipe(0, a, 0, 0, 9));

            var map = ExposureMap.Compute(new BoardView(level.Board, level.Elements));

            Assert.IsNull(map.FirstColor(Edge.Top, 0), "the Pipe hides the Cube from the top");
            Assert.IsNull(map.FirstColor(Edge.Bottom, 1));
            Assert.IsNull(map.FirstColor(Edge.Left, 0));
            Assert.AreEqual(a, map.FirstColor(Edge.Bottom, 0));
            CollectionAssert.AreEqual(new[] { a }, map.ExposedColors);
        }

        // Layer peeling (MECHANICS 13): an inner Color behind a ring is not exposed.
        [Test]
        public void Compute_RingBoard_OnlyOuterColorExposed()
        {
            var level = RingLevel();
            var a = ColorOf(level, 'A');
            var b = ColorOf(level, 'B');

            var map = ExposureMap.Compute(new BoardView(level.Board));

            CollectionAssert.AreEqual(new[] { a }, map.ExposedColors);
            Assert.IsTrue(map.IsExposed(a));
            Assert.IsFalse(map.IsExposed(b));
            for (var x = 0; x < 12; x++)
            {
                Assert.AreEqual(a, map.FirstColor(Edge.Bottom, x));
                Assert.AreEqual(a, map.FirstColor(Edge.Top, x));
            }

            for (var y = 0; y < 5; y++)
            {
                Assert.AreEqual(a, map.FirstColor(Edge.Left, y));
                Assert.AreEqual(a, map.FirstColor(Edge.Right, y));
            }
        }

        [Test]
        public void Compute_TwoLayerBoard_FirstColorPerEdgeIndex()
        {
            var level = TwoColorLevel();
            var a = ColorOf(level, 'A');
            var b = ColorOf(level, 'B');

            var map = ExposureMap.Compute(new BoardView(level.Board));

            Assert.AreEqual(b, map.FirstColor(Edge.Bottom, 3));
            Assert.AreEqual(a, map.FirstColor(Edge.Top, 3));
            Assert.AreEqual(a, map.FirstColor(Edge.Left, 1));
            Assert.AreEqual(b, map.FirstColor(Edge.Left, 2));
            Assert.AreEqual(a, map.FirstColor(Edge.Right, 0));
            Assert.AreEqual(b, map.FirstColor(Edge.Right, 3));
            CollectionAssert.AreEqual(new[] { a, b }, map.ExposedColors);
        }

        [Test]
        public void Compute_EmptyColumnAndRow_GiveNull()
        {
            var level = Level(
                new[] { "A.A", "...", "A.A" },
                new[] { "A10" });

            var map = ExposureMap.Compute(new BoardView(level.Board));

            Assert.IsNull(map.FirstColor(Edge.Bottom, 1));
            Assert.IsNull(map.FirstColor(Edge.Top, 1));
            Assert.IsNull(map.FirstColor(Edge.Left, 1));
            Assert.IsNull(map.FirstColor(Edge.Right, 1));
            Assert.IsNotNull(map.FirstColor(Edge.Bottom, 0));
        }

        [Test]
        public void Compute_AfterCubesDestroyed_ReflectsCurrentBoard()
        {
            // The A10 Shooter takes (9, 1) and (9, 0) from the right edge, which
            // opens column 9 so B is now first from the top there.
            var level = TwoColorLevel(trays: 2);
            var b = ColorOf(level, 'B');
            var sim = new Sim(level, Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));

            StepUntil(sim, s => s.Shooters[0].Ammo == 0, 400);
            var map = ExposureMap.Compute(sim.State.BoardView);

            Assert.AreEqual(b, map.FirstColor(Edge.Top, 9));
            Assert.AreEqual(new Coord(9, 2), sim.State.BoardView.FirstOccupied(Edge.Top, 9));
        }

        // Module 10: a Hard Pixel that is the first occupied Cell of a ray exposes its Color; the Cubes behind it are not.
        [Test]
        public void Compute_HardPixelInFront_ExposesItsColorOnly()
        {
            var cubes = Level(new[] { "............", ".BBBBBBBBBB.", "............" }, new[] { "A20 B10" });
            var a = ColorOf(cubes, 'A');
            var level = WithElements(
                cubes,
                HardPixel(0, a, 0, 0, 12, 1, 8),
                HardPixel(1, a, 0, 2, 12, 1, 8),
                HardPixel(2, a, 0, 1, 1, 1, 2),
                HardPixel(3, a, 11, 1, 1, 1, 2));

            var map = ExposureMap.Compute(new BoardView(level.Board, level.Elements));

            CollectionAssert.AreEqual(new[] { a }, map.ExposedColors);
            Assert.IsFalse(map.IsExposed(ColorOf(level, 'B')));
            Assert.AreEqual(a, map.FirstColor(Edge.Bottom, 5));
            Assert.AreEqual(a, map.FirstColor(Edge.Left, 1));
        }

        // Module 12: a Key stops the ray but is never a hit target, so it adds no Color
        // and hides what is behind it.
        [Test]
        public void Compute_KeyInFrontOfCube_RayStopsNoColorExposed()
        {
            var level = WithElements(Level(new[] { "...", ".A.", "..." }, new[] { "A10" }), Key(0, 1, 0), Key(1, 1, 2), Key(2, 0, 1), Key(3, 2, 1));
            var board = new BoardView(level.Board, level.Elements);

            var map = ExposureMap.Compute(board);

            CollectionAssert.IsEmpty(map.ExposedColors);
            Assert.AreEqual(new Coord(1, 0), board.FirstOccupied(Edge.Top, 1));
            Assert.IsNull(map.FirstColor(Edge.Top, 1));
            Assert.IsNull(ExposureMap.HittableColor(board, new Coord(1, 0)));
        }

        [Test]
        public void FirstOccupied_RayStopsAtFirstCube()
        {
            var level = TwoColorLevel();
            var board = new BoardView(level.Board);

            Assert.AreEqual(new Coord(4, 3), board.FirstOccupied(Edge.Bottom, 4));
            Assert.AreEqual(new Coord(4, 0), board.FirstOccupied(Edge.Top, 4));
            Assert.AreEqual(new Coord(0, 2), board.FirstOccupied(Edge.Left, 2));
            Assert.AreEqual(new Coord(9, 1), board.FirstOccupied(Edge.Right, 1));
        }
    }
}
