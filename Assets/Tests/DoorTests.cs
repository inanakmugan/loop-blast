using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>The Door in play: MECHANICS 3.1 (Door), D31, D32, D37 (Module 13).</summary>
    public sealed class DoorTests
    {
        private const int MaxTicks = 3000;

        // 5x1: one 5-Cell A Door of 10 hits housed at the left end, nothing else. Column A10.
        private static LevelData LoneDoor()
        {
            var cubes = Level(new[] { "....." }, new[] { "A10" });
            return WithElements(cubes, Door(0, ColorOf(cubes, 'A'), 0, 0, 5, 1, 10, true));
        }

        // 5x3: B rows on top and bottom (10 Cubes); between them a 5-Cell A Door of 10 hits housed at the right
        // end, reachable only from the side edges. Columns A10 and B10.
        private static LevelData SideDoor()
        {
            var cubes = Level(new[] { "BBBBB", ".....", "BBBBB" }, new[] { "A10", "B10" });
            return WithElements(cubes, Door(0, ColorOf(cubes, 'A'), 0, 1, 5, 1, 10, false));
        }

        // 5x3: three stacked 5-Cell Doors of 10 hits, A outside (bottom row), B in the middle, C inside.
        // Columns A10, B10 and C10.
        private static LevelData StackedDoors()
        {
            var cubes = Level(new[] { ".....", ".....", "....." }, new[] { "A10", "B10", "C10" });
            return WithElements(
                cubes,
                Door(0, ColorOf(cubes, 'A'), 0, 2, 5, 1, 10, true),
                Door(1, ColorOf(cubes, 'B'), 0, 1, 5, 1, 10, false),
                Door(2, ColorOf(cubes, 'C'), 0, 0, 5, 1, 10, true));
        }

        // D37: one hit per Cell crossing along the Door's edge; after a hit the Cells beyond the new length go,
        // from the end opposite the housing, in the same tick, and the next crossing passes through them.
        [Test]
        public void Step_DoorAlongBottomEdge_HitPerColumnRetractsFromFarEnd()
        {
            var sim = new Sim(LoneDoor(), Config);
            var events = StepWith(sim, SimInput.LaunchFromQueue(0));

            events.AddRange(StepUntil(sim, s => s.BoardView.ElementHitsLeft(0) <= 5, MaxTicks));
            var hits = OfType<ElementHit>(events);

            // Bottom edge, columns 0..3 (column 4 was freed by the second hit); then the right edge's ray along
            // row 0 passes the freed Cells 4 and 3 and meets the Door at Cell 2.
            var expectedCells = new[] { new Coord(0, 0), new Coord(1, 0), new Coord(2, 0), new Coord(3, 0), new Coord(2, 0) };
            for (var i = 0; i < expectedCells.Length; i++)
            {
                Assert.AreEqual(expectedCells[i], hits[i].Cell, "hit " + i);
                Assert.AreEqual(9 - i, hits[i].HitsLeft, "hits left after hit " + i);
            }

            var retracted = OfType<DoorRetracted>(events);
            Assert.AreEqual(new DoorRetracted(hits[1].Tick, 0, 4), retracted[0], "ceiling(5 x 8 / 10) = 4");
            Assert.AreEqual(new DoorRetracted(hits[3].Tick, 0, 3), retracted[1], "ceiling(5 x 6 / 10) = 3");
            Assert.AreEqual(events.IndexOf(hits[1]) + 1, events.IndexOf(retracted[0]), "follows its ElementHit");
            Assert.AreEqual(2, retracted.Count, "hits 1, 3 and 5 leave the length unchanged");
        }

        [Test]
        public void Step_DoorRetracted_FreedCellsEmptyRestOccupied()
        {
            var sim = new Sim(LoneDoor(), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));

            StepUntil(sim, s => s.BoardView.DoorLength(0) == 3, MaxTicks);

            var board = sim.State.BoardView;
            for (var x = 0; x < 5; x++)
            {
                Assert.AreEqual(x < 3 ? OccupantKind.Element : OccupantKind.Empty, board.Occupant(x, 0).Kind, "cell " + x);
            }

            Assert.AreEqual(new Coord(2, 0), board.FirstOccupied(Edge.Right, 0));
            Assert.IsNull(board.FirstOccupied(Edge.Bottom, 4));
        }

        // D37: from a side edge the ray meets the Door's end Cell; the housing end is never freed before the far end.
        [Test]
        public void Step_DoorFromSideEdges_EndCellsHitFarEndFreedFirst()
        {
            var level = SideDoor();
            var sim = new Sim(level, Config);
            var events = StepWith(sim, SimInput.LaunchFromQueue(0));

            events.AddRange(StepUntil(sim, s => s.BoardView.ElementHitsLeft(0) <= 6, MaxTicks));
            var hits = OfType<ElementHit>(events);

            // Lap order bottom, right, top, left: the right edge meets the housing end (4, 1), the left edge the
            // far end (0, 1), which the second hit frees; the next left crossing passes it and meets (1, 1).
            Assert.AreEqual(new Coord(4, 1), hits[0].Cell);
            Assert.AreEqual(new Coord(0, 1), hits[1].Cell);
            Assert.AreEqual(new Coord(4, 1), hits[2].Cell);
            Assert.AreEqual(new Coord(1, 1), hits[3].Cell);
            var retracted = OfType<DoorRetracted>(events);
            Assert.AreEqual(new DoorRetracted(hits[1].Tick, 0, 4), retracted[0]);
            Assert.AreEqual(new DoorRetracted(hits[3].Tick, 0, 3), retracted[1]);
            Assert.AreEqual(OccupantKind.Empty, sim.State.BoardView.Occupant(0, 1).Kind);
            Assert.AreEqual(OccupantKind.Element, sim.State.BoardView.Occupant(4, 1).Kind, "the housing end stays");
            CollectionAssert.IsEmpty(OfType<CubeDestroyed>(events), "B Cubes block the A Shooter's other rays");
        }

        // D37: the last hit removes the Door with ElementRemoved only, never DoorRetracted with length 0;
        // the level is won and the hits equal the Hit Demand (D21).
        [Test]
        public void Run_LoneDoor_WonLastHitRemovesWithoutZeroLength()
        {
            var sim = new Sim(LoneDoor(), Config);

            var result = Run(sim, GreedyFront, MaxTicks);

            Assert.AreEqual(SimPhase.Won, sim.State.Phase);
            var hits = OfType<ElementHit>(result.Events);
            Assert.AreEqual(10, hits.Count);
            var last = hits[hits.Count - 1];
            Assert.AreEqual(0, last.HitsLeft);
            Assert.AreEqual(new ElementRemoved(last.Tick, 0), result.Events[result.Events.IndexOf(last) + 1]);
            foreach (var retracted in OfType<DoorRetracted>(result.Events))
            {
                Assert.Greater(retracted.NewLength, 0);
            }

            Assert.AreEqual(0, sim.State.BoardView.DoorLength(0));
        }

        // MECHANICS 3.1 (Level 82): stacked Doors open from the outside in. From the bottom edge only the outer
        // Door is visible; the middle one shows only where the outer has retracted, and the inner one not at all.
        [Test]
        public void Step_StackedDoors_BottomEdgeSeesOuterThenMiddle()
        {
            var level = StackedDoors();
            var a = ColorOf(level, 'A');
            var b = ColorOf(level, 'B');
            var sim = new Sim(level, Config);
            AssertBottomColors(sim, a, a, a, a, a);

            var events = StepWith(sim, SimInput.LaunchFromQueue(0));
            events.AddRange(StepUntil(sim, s => s.BoardView.DoorLength(0) <= 3, MaxTicks));

            Assert.AreEqual(a, ExposureMap.Compute(sim.State.BoardView).FirstColor(Edge.Bottom, 0), "outer Door housed at the left");
            Assert.AreEqual(b, ExposureMap.Compute(sim.State.BoardView).FirstColor(Edge.Bottom, 4), "middle Door behind the freed Cell");

            StepUntil(sim, s => s.BoardView.IsElementRemoved(0), MaxTicks);

            AssertBottomColors(sim, b, b, b, b, b);
            Assert.AreEqual(5, sim.State.BoardView.DoorLength(1), "only the A Shooter rode; the middle Door is whole");
        }

        // D40 (owner's observation): Super Shooter leaves a Door of its Color whole;
        // the Ammo left clears it afterwards.
        [Test]
        public void SuperShooter_DoorOfColor_StaysWholeLevelStillWon()
        {
            var cubes = Level(new[] { "AAAAA", "....." }, new[] { "A10" });
            var a = ColorOf(cubes, 'A');
            var level = WithElements(cubes, Door(0, a, 0, 1, 5, 1, 5, false));
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.UseSuperShooter(a));

            CollectionAssert.IsEmpty(OfType<ElementRemoved>(events));
            CollectionAssert.IsEmpty(OfType<ElementHit>(events));
            CollectionAssert.IsEmpty(OfType<DoorRetracted>(events));
            Assert.AreEqual(5, sim.State.BoardView.DoorLength(0));
            for (var x = 0; x < 5; x++)
            {
                Assert.AreEqual(OccupantKind.Element, sim.State.BoardView.Occupant(x, 1).Kind, "cell " + x);
            }

            SuperShooterTests.AssertAmmoMatchesHitDemand(level, sim.State);
            var result = Run(sim, GreedyFront, MaxTicks);

            Assert.AreEqual(1, OfType<Won>(result.Events).Count);
        }

        // Module 12 with D37: Cells freed by a retraction count for Key release in the same tick.
        [Test]
        public void Step_DoorFreesLastBlockingCell_KeyReleasedSameTick()
        {
            // The Key at (4, 1) is boxed in by B on the left, top and right; below it is the far end (4, 2) of
            // a 5-Cell A Door housed at the left, which the Door's first retraction frees.
            var cubes = Level(new[] { "BBBBBB", "BBB..B", "......" }, new[] { "A10", "!B10" });
            var level = WithElements(cubes, Door(0, ColorOf(cubes, 'A'), 0, 2, 5, 1, 10, true), Key(1, 4, 1));
            var sim = new Sim(level, Config);
            var events = StepWith(sim, SimInput.LaunchFromQueue(0));
            CollectionAssert.IsEmpty(OfType<KeyReleased>(events));

            events.AddRange(StepUntil(sim, s => s.Keys[0].Phase != KeyPhase.OnBoard, MaxTicks));

            var released = OfType<KeyReleased>(events);
            var retracted = OfType<DoorRetracted>(events);
            Assert.AreEqual(1, released.Count);
            Assert.AreEqual(new DoorRetracted(released[0].Tick, 0, 4), retracted[0], "the first retraction frees (4, 2)");
            Assert.AreEqual(new Coord(4, 1), released[0].Cell);
            Assert.IsFalse(sim.State.BoardView.IsElementRemoved(0), "the Door is still on the Board");
        }

        [Test]
        public void DoorLength_NotADoor_Throws()
        {
            var cubes = Level(new[] { "..." }, new[] { "A10" });
            var view = new BoardView(cubes.Board, new List<BoardElement> { HardPixel(0, ColorOf(cubes, 'A'), 0, 0, 3, 1, 10) });

            Assert.Throws<System.ArgumentException>(() => view.DoorLength(0));
        }

        // I4 with Doors retracting: the same inputs give the same events.
        [Test]
        public void Run_DevDoorsReplay_IdenticalEvents()
        {
            var level = DevDoors();
            var recorded = Run(new Sim(level, Config), GreedyFront, MaxTicks * 4);

            var replayed = Run(new Sim(level, Config), Replay(recorded.Inputs), recorded.Ticks);

            Assert.AreEqual(1, OfType<Won>(recorded.Events).Count);
            CollectionAssert.IsNotEmpty(OfType<DoorRetracted>(recorded.Events));
            Assert.AreEqual(4, OfType<ElementRemoved>(recorded.Events).Count);
            CollectionAssert.AreEqual(recorded.Events, replayed.Events);
        }

        private static void AssertBottomColors(Sim sim, params ColorId[] expected)
        {
            var map = ExposureMap.Compute(sim.State.BoardView);
            for (var x = 0; x < expected.Length; x++)
            {
                Assert.AreEqual(expected[x], map.FirstColor(Edge.Bottom, x), "bottom column " + x);
            }
        }
    }
}
