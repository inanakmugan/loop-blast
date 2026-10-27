using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>The Hard Pixel in play: MECHANICS 3.1 and 4 on the element layer (Module 10).</summary>
    public sealed class HardPixelTests
    {
        private const int MaxTicks = 3000;

        // 5x3: two rows of A (10) over an empty row covered by a 5-wide B Hard Pixel of 10. Columns A10 and B10.
        private static LevelData BehindOtherColor()
        {
            var cubes = Level(new[] { "AAAAA", "AAAAA", "....." }, new[] { "A10", "B10" });
            return WithElements(cubes, HardPixel(0, ColorOf(cubes, 'B'), 0, 2, 5, 1, 10));
        }

        // 3x1: one 3-wide A Hard Pixel of 10 and nothing else. Column A10.
        private static LevelData LoneHardPixel()
        {
            var cubes = Level(new[] { "..." }, new[] { "A10" });
            return WithElements(cubes, HardPixel(0, ColorOf(cubes, 'A'), 0, 0, 3, 1, 10));
        }

        // 10x2: a row of B (10) above a 10-wide A Hard Pixel of 10. Columns A10 and B10.
        private static LevelData InFrontOfCubes()
        {
            var cubes = Level(new[] { "BBBBBBBBBB", ".........." }, new[] { "A10", "B10" });
            return WithElements(cubes, HardPixel(0, ColorOf(cubes, 'A'), 0, 1, 10, 1, 10));
        }

        // MECHANICS 4: the ray stops at the first occupied Cell; a Hard Pixel of another Color takes no hit and costs no Ammo.
        [Test]
        public void Step_HardPixelOfOtherColor_StopsRayWithoutHit()
        {
            var level = BehindOtherColor();
            var a = ColorOf(level, 'A');

            // Two Shooters would start the Finale at once; with the Queue rule the Shooter parks after one lap.
            var sim = new Sim(level, ConfigWith(finaleTrigger: FinaleTriggerRule.QueueEmpty));
            var events = StepWith(sim, SimInput.LaunchFromQueue(0));

            events.AddRange(StepUntil(sim, s => s.Shooters[0].Location != ShooterLocation.OnConveyor, MaxTicks));

            CollectionAssert.IsEmpty(OfType<ElementHit>(events));
            Assert.AreEqual(10, sim.State.BoardView.ElementHitsLeft(0));
            Assert.AreEqual(a, sim.State.BoardView[2, 1], "reachable only from the bottom, through the Hard Pixel");
            Assert.AreEqual(10 - OfType<CubeDestroyed>(events).Count, sim.State.Shooters[0].Ammo, "I2: every Ammo spent is a hit");
        }

        // MECHANICS 3.1 (VERIFIED, Level 54): a multi-cell Hard Pixel takes one hit per column passed.
        [Test]
        public void Step_ThreeWideHardPixelOnBottomEdge_ThreeHitsInColumnOrder()
        {
            var level = LoneHardPixel();
            var sim = new Sim(level, Config);
            var events = StepWith(sim, SimInput.LaunchFromQueue(0));

            events.AddRange(StepUntil(sim, s => s.Shooters[0].Location != ShooterLocation.OnConveyor, MaxTicks));

            var hits = OfType<ElementHit>(events);
            Assert.GreaterOrEqual(hits.Count, 3);
            for (var i = 0; i < 3; i++)
            {
                Assert.AreEqual(new ElementHit(hits[i].Tick, 0, 0, new Coord(i, 0), 9 - i, 9 - i), hits[i], "bottom edge hit " + i);
            }

            Assert.AreEqual(10 - hits.Count, sim.State.BoardView.ElementHitsLeft(0));
        }

        // At 0 the element leaves every Cell it covered and the Cells behind it are exposed and hit.
        [Test]
        public void Step_HardPixelReachesZero_RemovedAndCellsBehindHit()
        {
            var level = InFrontOfCubes();
            var b = ColorOf(level, 'B');
            var sim = new Sim(level, Config);
            var events = StepWith(sim, SimInput.LaunchFromQueue(0));
            Assert.AreEqual(ColorOf(level, 'A'), ExposureMap.Compute(sim.State.BoardView).FirstColor(Edge.Bottom, 3));

            events.AddRange(StepUntil(sim, s => s.BoardView.IsElementRemoved(0), MaxTicks));

            var hits = OfType<ElementHit>(events);
            Assert.AreEqual(10, hits.Count);
            Assert.AreEqual(0, hits[9].HitsLeft);
            Assert.AreEqual(new ElementRemoved(hits[9].Tick, 0), events[events.IndexOf(hits[9]) + 1], "removed right after the last hit");
            for (var x = 0; x < 10; x++)
            {
                Assert.AreEqual(OccupantKind.Empty, sim.State.BoardView.Occupant(x, 1).Kind, "cell " + x);
            }

            Assert.AreEqual(new Coord(3, 0), sim.State.BoardView.FirstOccupied(Edge.Bottom, 3));
            Assert.AreEqual(b, ExposureMap.Compute(sim.State.BoardView).FirstColor(Edge.Bottom, 3));

            var launch = StepWith(sim, SimInput.LaunchFromQueue(1));
            var destroyed = OfType<CubeDestroyed>(launch);
            Assert.AreEqual(1, destroyed.Count);
            Assert.AreEqual(new Coord(0, 0), destroyed[0].Cell, "the B Shooter hits from below where the Hard Pixel was");
        }

        // Board empty means no Cubes and no element with Hit Demand left.
        [Test]
        public void Step_NoCubesButHardPixelLeft_WonOnlyWhenRemoved()
        {
            var sim = new Sim(LoneHardPixel(), Config);
            Assert.AreEqual(0, sim.State.BoardView.TotalCubeCount);

            var result = Run(sim, GreedyFront, MaxTicks);

            Assert.AreEqual(SimPhase.Won, sim.State.Phase);
            var removed = OfType<ElementRemoved>(result.Events);
            var won = OfType<Won>(result.Events);
            Assert.AreEqual(1, removed.Count);
            Assert.AreEqual(1, won.Count);
            Assert.AreEqual(removed[0].Tick, won[0].Tick);
            Assert.AreEqual(10, OfType<ElementHit>(result.Events).Count, "D21: the hits equal the Hit Demand");
        }

        // D32: Super Shooter removes every element of the Color, after the Cubes, without ElementHit.
        [Test]
        public void SuperShooter_ColorWithCubesAndHardPixel_RemovesBothCubesFirst()
        {
            var cubes = Level(new[] { "AAAAA", "....." }, new[] { "A10" });
            var a = ColorOf(cubes, 'A');
            var sim = new Sim(WithElements(cubes, HardPixel(0, a, 0, 1, 5, 1, 5)), Config);

            var events = StepWith(sim, SimInput.UseSuperShooter(a));

            var lastCube = events.FindLastIndex(e => e is CubeDestroyed);
            var removal = events.FindIndex(e => e is ElementRemoved);
            Assert.AreEqual(5, OfType<CubeDestroyed>(events).Count);
            Assert.Greater(removal, lastCube);
            Assert.AreEqual(new ElementRemoved(0, 0), events[removal]);
            CollectionAssert.IsEmpty(OfType<ElementHit>(events));
            Assert.IsTrue(sim.State.BoardView.IsElementRemoved(0));
            Assert.AreEqual(SimPhase.Won, sim.State.Phase);
        }

        // D32: a Color present only as a Hard Pixel is on the Board; once removed, it is not.
        [Test]
        public void SuperShooter_ColorOnlyAsHardPixel_AcceptedThenColorNotOnBoard()
        {
            var level = BehindOtherColor();
            var b = ColorOf(level, 'B');
            var sim = new Sim(level, Config);

            var first = StepWith(sim, SimInput.UseSuperShooter(b));
            var second = StepWith(sim, SimInput.UseSuperShooter(b));

            CollectionAssert.Contains(first, new ElementRemoved(0, 0));
            CollectionAssert.IsEmpty(OfType<InputRejected>(first));
            Assert.IsFalse(sim.State.BoardView.HasColor(b));
            var rejected = OfType<InputRejected>(second);
            Assert.AreEqual(1, rejected.Count);
            Assert.AreEqual(InputRejectReason.ColorNotOnBoard, rejected[0].Reason);
        }

        // I4 on the element layer: the same inputs give the same events.
        [Test]
        public void Run_DevHardTwice_IdenticalEvents()
        {
            var first = Run(new Sim(DevHard(), Config), GreedyFront, MaxTicks);
            var second = Run(new Sim(DevHard(), Config), GreedyFront, MaxTicks);

            CollectionAssert.AreEqual(first.Events, second.Events);
            CollectionAssert.IsNotEmpty(OfType<ElementHit>(first.Events));
        }

        [Test]
        public void Constructor_ElementOverlappingCube_BoardViewThrows()
        {
            var level = Level(new[] { "AAAAA", "AAAAA" }, new[] { "A10" });

            Assert.Throws<System.ArgumentException>(() =>
                new BoardView(level.Board, new List<BoardElement> { HardPixel(0, ColorOf(level, 'A'), 0, 0, 1, 1, 1) }));
        }
    }
}
