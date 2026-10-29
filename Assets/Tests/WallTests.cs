using LoopBlast.Core;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>The Wall in play: MECHANICS 3.1 (Wall), D39 (Module 15).</summary>
    public sealed class WallTests
    {
        private const int MaxTicks = 8000;

        // 3x3 around (1, 1): Hard Pixels of 10 above (C), below (D) and to the right (F), a Wall on the left,
        // and an A Hard Pixel of 10 in the top-left corner. The centre holds what the test puts there.
        private static BoardElement[] Ring(LevelData cubes, int firstId) => new[]
        {
            HardPixel(firstId, ColorOf(cubes, 'A'), 0, 0, 1, 1, 10),
            HardPixel(firstId + 1, ColorOf(cubes, 'C'), 1, 0, 1, 1, 10),
            HardPixel(firstId + 2, ColorOf(cubes, 'D'), 1, 2, 1, 1, 10),
            HardPixel(firstId + 3, ColorOf(cubes, 'F'), 2, 1, 1, 1, 10),
            Wall(firstId + 4, 0, 1)
        };

        // Ring with an F Cube to the right, at (2, 1), instead of the F Hard Pixel; the rest of F's Hit Demand is an
        // F Hard Pixel of 9 in the top-right corner. Super Shooter on F removes only the Cube (D40), which clears
        // the right line of (1, 1). The board rows must hold the F at (2, 1).
        private static BoardElement[] RingOpenRight(LevelData cubes, int firstId) => new[]
        {
            HardPixel(firstId, ColorOf(cubes, 'A'), 0, 0, 1, 1, 10),
            HardPixel(firstId + 1, ColorOf(cubes, 'C'), 1, 0, 1, 1, 10),
            HardPixel(firstId + 2, ColorOf(cubes, 'D'), 1, 2, 1, 1, 10),
            HardPixel(firstId + 3, ColorOf(cubes, 'F'), 2, 0, 1, 1, 9),
            Wall(firstId + 4, 0, 1)
        };

        // D39: a Wall blocks the Surprise reveal on its own side only; the reveal comes when another side clears.
        [Test]
        public void Step_WallOnOneSide_BlocksRevealThereOnly()
        {
            var cubes = Level(new[] { "...", ".BF", "..." }, new[] { "A10", "C10", "D10", "F10", "B10" });
            var hardB = HardPixel(5, ColorOf(cubes, 'B'), 2, 2, 1, 1, 9);
            var elements = new System.Collections.Generic.List<BoardElement>(RingOpenRight(cubes, 0)) { hardB };
            var level = WithSurprise(WithElements(cubes, elements.ToArray()), new Coord(1, 1));
            var sim = new Sim(level, Config);

            var idle = StepIdle(sim, 5);
            var events = StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'F')));

            CollectionAssert.IsEmpty(OfType<SurpriseRevealed>(idle), "the left line holds only the Wall, which never goes");
            Assert.AreEqual(1, OfType<SurpriseRevealed>(events).Count, "revealed once the right side clears");
        }

        // D35 with D39: a Wall blocks Key release on its own side only.
        [Test]
        public void Step_WallOnOneSide_BlocksKeyReleaseThereOnly()
        {
            var cubes = Level(new[] { "...", "..F", "..." }, new[] { "!A10", "C10", "D10", "F10" });
            var elements = new System.Collections.Generic.List<BoardElement>(RingOpenRight(cubes, 0)) { Key(5, 1, 1) };
            var level = WithElements(cubes, elements.ToArray());
            var sim = new Sim(level, Config);

            var idle = StepIdle(sim, 5);
            var events = StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'F')));

            CollectionAssert.IsEmpty(OfType<KeyReleased>(idle));
            Assert.AreEqual(1, OfType<KeyReleased>(events).Count);
        }

        // MECHANICS 3.1 (Wall): rays stop at a Wall and nothing is spent on it; the level is won with the Walls
        // still there, since a Wall has no Hit Demand.
        [Test]
        public void Run_LevelWithWalls_WonWithWallsLeft()
        {
            var cubes = Level(new[] { "AAAAAAAAAA", "..........", "BBBBBBBBBB" }, new[] { "A10", "B10" });
            var level = WithElements(cubes, Wall(0, 0, 1, 10, 1));
            var sim = new Sim(level, Config);

            var run = Run(sim, GreedyFront, MaxTicks);

            Assert.AreEqual(SimPhase.Won, sim.State.Phase);
            Assert.IsFalse(sim.State.BoardView.IsElementRemoved(0));
            Assert.IsTrue(sim.State.BoardView.IsClear);
            Assert.AreEqual(OccupantKind.Element, sim.State.BoardView.Occupant(4, 1).Kind);
            CollectionAssert.IsEmpty(OfType<ElementHit>(run.Events));
            CollectionAssert.IsEmpty(OfType<ElementRemoved>(run.Events));
        }

        // D39: a Wall accepts no Color, so it adds nothing to the exposed set and Super Shooter cannot pick it.
        [Test]
        public void WallCells_NotExposedAndNotAColor()
        {
            var cubes = Level(new[] { "AAAAAAAAAA", ".........." }, new[] { "A10" });
            var level = WithElements(cubes, Wall(0, 0, 1, 10, 1));
            var sim = new Sim(level, Config);

            var exposure = ExposureMap.Compute(sim.State.BoardView);

            Assert.IsNull(exposure.FirstColor(Edge.Bottom, 3), "the bottom ray stops at the Wall");
            Assert.IsNull(ExposureMap.HittableColor(sim.State.BoardView, new Coord(3, 1)));
            Assert.AreEqual(ColorOf(level, 'A'), exposure.FirstColor(Edge.Top, 3));
        }
    }
}
