using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>The Plank in play: MECHANICS 3.1 (Plank and Hammer), D56 (Module 25).</summary>
    public sealed class PlankTests
    {
        private const int MaxTicks = 8000;

        // 10x2: a Plank of 2 over the ten A Cubes of the top row, ten B Cubes below. Column 0: a Hammer at the
        // front, then A10; column 1: B10, then a Hammer that leaves when B10 launches.
        private static LevelData Sheet(params Coord[] surprise)
        {
            var cubes = Level(new[] { "AAAAAAAAAA", "BBBBBBBBBB" }, new[] { "# A10", "B10 #" });
            var level = WithElements(cubes, Plank(0, 0, 0, 10, 1, 2));
            return surprise.Length == 0 ? level : WithSurprise(level, surprise);
        }

        // D56: while unbroken every ray stops at the Plank: no hit, no Ammo spent over two laps (the level is in
        // the Finale from the start, so the A Shooter keeps lapping). Only one Hammer has left, so it stays.
        [Test]
        public void Step_ShooterOfCoveredColor_RaysStopAtPlankNoAmmoSpent()
        {
            var sim = new Sim(Sheet(), Config);
            StepIdle(sim, 1);
            var events = StepWith(sim, SimInput.LaunchFromQueue(0));
            events.AddRange(StepIdle(sim, 2 * sim.State.Lap.LapTicks));

            CollectionAssert.IsEmpty(OfType<CubeDestroyed>(events));
            Assert.AreEqual(10, sim.State.Shooters[0].Ammo);
            Assert.AreEqual(1, sim.State.BoardView.ElementHitsLeft(0));
            Assert.IsTrue(sim.State.BoardView.IsCovered(4, 0));
        }

        // D56: the Plank blocks the Cell, the Cube under it stays on the Board and adds nothing to exposure.
        [Test]
        public void BoardView_CoveredCell_PlankOccupantCubeKeptNotExposed()
        {
            var level = Sheet();
            var board = new Sim(level, Config).State.BoardView;

            Assert.IsTrue(board.IsCovered(3, 0));
            Assert.AreEqual(OccupantKind.Element, board.Occupant(3, 0).Kind);
            Assert.AreEqual(ColorOf(level, 'A'), board[3, 0]);
            Assert.AreEqual(20, board.TotalCubeCount);
            Assert.AreEqual(new Coord(3, 0), board.FirstOccupied(Edge.Top, 3));
            Assert.IsFalse(ExposureMap.Compute(board).IsExposed(ColorOf(level, 'A')));
        }

        // D56: the count drops when a Hammer lands, HammerFlightTicks after it left, not when it leaves.
        [Test]
        public void Step_HammerLeaves_CountDropsOnLandingNotDeparture()
        {
            var sim = new Sim(Sheet(), Config);
            var departure = StepWith(sim, null);
            var flight = sim.HammerFlightTicks;

            var beforeLanding = StepIdle(sim, flight - 1);
            Assert.AreEqual(2, sim.State.BoardView.ElementHitsLeft(0));
            var landing = StepWith(sim, null);

            Assert.AreEqual(new HammerLaunched(0, 0, 0, flight), OfType<HammerLaunched>(departure)[0]);
            CollectionAssert.IsEmpty(OfType<PlankCountChanged>(departure));
            CollectionAssert.IsEmpty(OfType<PlankCountChanged>(beforeLanding));
            CollectionAssert.AreEqual(new[] { new PlankCountChanged(flight, 0, 1) }, OfType<PlankCountChanged>(landing));
            Assert.AreEqual(1, sim.State.BoardView.ElementHitsLeft(0));
            CollectionAssert.IsEmpty(sim.State.HammerFlights);
        }

        // D56: HammerFlightSeconds sets the flight; default the Key flight value, at least 1 tick.
        [Test]
        public void HammerFlightTicks_FromConfig_RoundedAtLeastOne()
        {
            Assert.AreEqual(SimConfigData.DefaultKeyFlightSeconds, SimConfigData.DefaultHammerFlightSeconds);
            Assert.AreEqual(30, new Sim(Sheet(), Config).HammerFlightTicks);
            Assert.AreEqual(12, new Sim(Sheet(), ConfigWith(hammerFlightSeconds: 0.2)).HammerFlightTicks);
            Assert.AreEqual(1, new Sim(Sheet(), ConfigWith(hammerFlightSeconds: 0.001)).HammerFlightTicks);
        }

        // D56: at 0 the Plank breaks in the landing tick, PlankBroken right after its last PlankCountChanged; its
        // Cells open and the Cubes under it are ordinary.
        [Test]
        public void Step_LastHammerLands_PlankBrokenSameTickCellsOpen()
        {
            var level = Sheet();
            var sim = new Sim(level, Config);
            var events = StepWith(sim, SimInput.LaunchFromQueue(1));
            events.AddRange(StepUntil(sim, s => s.BoardView.IsElementRemoved(0), MaxTicks));

            var counts = OfType<PlankCountChanged>(events);
            CollectionAssert.AreEqual(new[] { new PlankCountChanged(sim.HammerFlightTicks, 0, 1), new PlankCountChanged(sim.HammerFlightTicks, 0, 0) }, counts);
            Assert.AreEqual(new PlankBroken(counts[1].Tick, 0), events[events.IndexOf(counts[1]) + 1]);
            var board = sim.State.BoardView;
            Assert.IsFalse(board.IsCovered(0, 0));
            Assert.AreEqual(OccupantKind.Cube, board.Occupant(7, 0).Kind);
            Assert.IsTrue(ExposureMap.Compute(board).IsExposed(ColorOf(level, 'A')));
        }

        // D56, D39: a Surprise Cube under the Plank stays hidden until the break, then reveals in the break tick.
        [Test]
        public void Step_SurpriseUnderPlank_RevealedOnBreakTickNotBefore()
        {
            var sim = new Sim(Sheet(new Coord(3, 0)), Config);
            var events = StepWith(sim, SimInput.LaunchFromQueue(1));
            events.AddRange(StepUntil(sim, s => s.BoardView.IsElementRemoved(0), MaxTicks));

            var revealed = OfType<SurpriseRevealed>(events);
            Assert.AreEqual(1, revealed.Count);
            Assert.AreEqual(OfType<PlankBroken>(events)[0].Tick, revealed[0].Tick);
            Assert.Greater(events.IndexOf(revealed[0]), events.IndexOf(OfType<PlankBroken>(events)[0]));
        }

        // D56, D35: a Key whose only clear line runs through the Plank is released in the break tick.
        [Test]
        public void Step_KeyBehindPlank_ReleasedOnBreakTick()
        {
            var cubes = Level(new[] { "BB.BB", "BB.BB", "BBBBB", "BBBBB", "B...B" }, new[] { "#", "!B10", "B10" });
            var level = WithElements(cubes, Plank(0, 0, 0, 3, 1, 1), Key(1, 2, 1));
            Assert.IsEmpty(LevelValidator.Validate(level));
            var sim = new Sim(level, Config);

            var events = StepUntil(sim, s => s.BoardView.IsElementRemoved(0), MaxTicks);

            var released = OfType<KeyReleased>(events);
            Assert.AreEqual(1, released.Count);
            Assert.AreEqual(OfType<PlankBroken>(events)[0].Tick, released[0].Tick);
        }

        // D56, D40: Super Shooter does not sweep Cubes under the Plank, and a Color with no uncovered Cube is refused.
        [Test]
        public void Step_SuperShooter_SkipsCoveredCubesRejectsColorOnlyUnderPlank()
        {
            var level = Sheet();
            var sim = new Sim(level, Config);
            var onlyUnder = StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'A')));

            var rejected = OfType<InputRejected>(onlyUnder);
            Assert.AreEqual(InputRejectReason.ColorNotOnBoard, rejected[0].Reason);

            var mixedCubes = Level(new[] { "AAAAAAAAAA", "AAAAAAAAAA", "BBBBBBBBBB", "BBBBBBBBBB" }, new[] { "A10 B10 #", "B10 A10" });
            var mixed = WithElements(mixedCubes, Plank(0, 0, 0, 10, 1, 1));
            var mixedSim = new Sim(mixed, Config);
            var swept = StepWith(mixedSim, SimInput.UseSuperShooter(ColorOf(mixed, 'A')));

            Assert.AreEqual(10, OfType<CubeDestroyed>(swept).Count);
            Assert.AreEqual(10, mixedSim.State.BoardView.CubeCount(ColorOf(mixed, 'A')), "the row under the Plank stays");
        }

        // D56, I3: the level is won only after the break; every A Cube is destroyed after it.
        [Test]
        public void Run_GreedyFront_WonOnlyAfterPlankBroke()
        {
            var result = Run(new Sim(Sheet(), Config), GreedyFront, MaxTicks);

            var broken = OfType<PlankBroken>(result.Events);
            Assert.AreEqual(1, broken.Count);
            Assert.AreEqual(1, OfType<Won>(result.Events).Count);
            Assert.Greater(OfType<Won>(result.Events)[0].Tick, broken[0].Tick);
            foreach (var destroyed in OfType<CubeDestroyed>(result.Events))
            {
                if (destroyed.Cell.Y == 0)
                {
                    Assert.Greater(destroyed.Tick, broken[0].Tick);
                }
            }
        }

        // I4: the same inputs on dev_planks produce the same events.
        [Test]
        public void Run_DevPlanksReplay_IdenticalEvents()
        {
            var first = Run(new Sim(DevPlanks(), Config), GreedyFront, MaxTicks);
            var second = Run(new Sim(DevPlanks(), Config), Replay(first.Inputs), MaxTicks);

            CollectionAssert.AreEqual(first.Events, second.Events);
            Assert.AreEqual(4, OfType<HammerLaunched>(first.Events).Count);
            Assert.AreEqual(1, OfType<PlankBroken>(first.Events).Count);
        }
    }
}
