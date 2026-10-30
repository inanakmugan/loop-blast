using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>The Ice Block in play: MECHANICS 3.1 (Ice Block), D42, D46 (Module 19).</summary>
    public sealed class IceTests
    {
        private const int MaxTicks = 8000;

        // 10x2: an Ice of 10 over the ten A Cubes of the top row, ten B Cubes below. Columns A10 and B10.
        private static LevelData Sheet()
        {
            var cubes = Level(new[] { "AAAAAAAAAA", "BBBBBBBBBB" }, new[] { "A10", "B10" });
            return WithElements(cubes, Ice(0, 0, 0, 10, 1, 10));
        }

        // Sheet with the top row under two Ice Blocks of 10, left and right halves.
        private static LevelData TwoSheets()
        {
            var cubes = Level(new[] { "AAAAAAAAAA", "BBBBBBBBBB" }, new[] { "A10", "B10" });
            return WithElements(cubes, Ice(0, 0, 0, 5, 1, 10), Ice(1, 5, 0, 5, 1, 10));
        }

        // D42: while unbroken, every ray stops at the Ice; no hit, no Ammo spent over two full laps (the level is in
        // the Finale from the start, so the A Shooter keeps lapping).
        [Test]
        public void Step_ShooterOfCoveredColor_RaysStopAtIceNoAmmoSpent()
        {
            var sim = new Sim(Sheet(), Config);
            var events = StepWith(sim, SimInput.LaunchFromQueue(0));
            events.AddRange(StepIdle(sim, 2 * sim.State.Lap.LapTicks));

            CollectionAssert.IsEmpty(OfType<CubeDestroyed>(events));
            CollectionAssert.IsEmpty(OfType<IceCountChanged>(events));
            Assert.AreEqual(10, sim.State.Shooters[0].Ammo);
            Assert.AreEqual(10, sim.State.BoardView.ElementHitsLeft(0));
        }

        // D42: the Ice blocks the Cell, the Cube under it stays on the Board and adds nothing to exposure.
        [Test]
        public void BoardView_CoveredCell_IceOccupantCubeKeptNotExposed()
        {
            var level = Sheet();
            var a = ColorOf(level, 'A');
            var board = new Sim(level, Config).State.BoardView;

            Assert.IsTrue(board.IsCovered(3, 0));
            Assert.AreEqual(OccupantKind.Element, board.Occupant(3, 0).Kind);
            Assert.AreEqual(0, board.Occupant(3, 0).ElementId);
            Assert.AreEqual(a, board[3, 0]);
            Assert.AreEqual(20, board.TotalCubeCount);
            Assert.AreEqual(new Coord(3, 0), board.FirstOccupied(Edge.Top, 3));
            Assert.AreEqual(new Coord(0, 0), board.FirstOccupied(Edge.Left, 0));
            Assert.IsFalse(ExposureMap.Compute(board).IsExposed(a));
            Assert.IsTrue(ExposureMap.Compute(board).IsExposed(ColorOf(level, 'B')));
        }

        // D42, D46: every Cube destroyed lowers every unbroken Ice by 1, one IceCountChanged per Ice and tick with
        // the count left after that tick's destructions.
        [Test]
        public void Step_CubesDestroyed_EveryIceLoweredOncePerTick()
        {
            var sim = new Sim(TwoSheets(), Config);
            var events = StepWith(sim, SimInput.LaunchFromQueue(1));

            events.AddRange(StepUntil(sim, s => s.BoardView.IsElementRemoved(0), MaxTicks));

            var destroyedByTick = new SortedDictionary<int, int>();
            foreach (var destroyed in OfType<CubeDestroyed>(events))
            {
                destroyedByTick.TryGetValue(destroyed.Tick, out var count);
                destroyedByTick[destroyed.Tick] = count + 1;
            }

            var changes = OfType<IceCountChanged>(events);
            Assert.AreEqual(2 * destroyedByTick.Count, changes.Count, "one per Ice per tick with a destruction");
            var destroyedSoFar = 0;
            var index = 0;
            foreach (var tick in destroyedByTick)
            {
                destroyedSoFar += tick.Value;
                Assert.AreEqual(new IceCountChanged(tick.Key, 0, 10 - destroyedSoFar), changes[index]);
                Assert.AreEqual(new IceCountChanged(tick.Key, 1, 10 - destroyedSoFar), changes[index + 1]);
                index += 2;
            }

            Assert.AreEqual(10, destroyedSoFar);
        }

        // D46: at 0 the Ice breaks in the same tick, IceBroken right after its last IceCountChanged; its Cells open
        // and the Cubes under it are ordinary.
        [Test]
        public void Step_CountReachesZero_IceBrokenSameTickCellsOpen()
        {
            var level = TwoSheets();
            var a = ColorOf(level, 'A');
            var sim = new Sim(level, Config);
            var events = StepWith(sim, SimInput.LaunchFromQueue(1));

            events.AddRange(StepUntil(sim, s => s.BoardView.IsElementRemoved(1), MaxTicks));

            var broken = OfType<IceBroken>(events);
            Assert.AreEqual(2, broken.Count);
            var lastChange = OfType<IceCountChanged>(events)[OfType<IceCountChanged>(events).Count - 1];
            Assert.AreEqual(new IceCountChanged(broken[1].Tick, 1, 0), lastChange);
            Assert.AreEqual(new IceBroken(lastChange.Tick, 1), events[events.IndexOf(lastChange) + 1]);
            Assert.AreEqual(broken[0].Tick, OfType<CubeDestroyed>(events)[9].Tick, "the tick of the tenth destruction");
            var board = sim.State.BoardView;
            Assert.IsFalse(board.IsCovered(0, 0));
            Assert.AreEqual(OccupantKind.Cube, board.Occupant(7, 0).Kind);
            Assert.AreEqual(a, board.Occupant(7, 0).Color);
            Assert.IsTrue(ExposureMap.Compute(board).IsExposed(a));
        }

        // D46: once broken the Cubes are hit like any other, and the level is won only after both Ice Blocks broke.
        [Test]
        public void Run_TwoSheets_WonAfterEveryIceBroke()
        {
            var sim = new Sim(TwoSheets(), Config);

            var run = Run(sim, GreedyFront, MaxTicks);

            Assert.AreEqual(SimPhase.Won, sim.State.Phase);
            var won = OfType<Won>(run.Events)[0];
            var broken = OfType<IceBroken>(run.Events);
            Assert.AreEqual(2, broken.Count);
            Assert.Less(broken[1].Tick, won.Tick);
            Assert.AreEqual(20, OfType<CubeDestroyed>(run.Events).Count);
        }

        // D46: a Cube refilled by a Pipe and destroyed again counts. Five B Cubes outside the Ice and a B Pipe of 5:
        // the Ice of 8 can only break through refilled Cubes being hit again.
        [Test]
        public void Run_RefilledCubeHitAgain_CountsForTheIce()
        {
            var cubes = Level(new[] { "AAAAAAAAAA", "..........", "..........", "..........", "BBBBB....." }, new[] { "B10", "A10" });
            var level = WithElements(cubes, Ice(0, 0, 0, 10, 1, 8), Pipe(1, ColorOf(cubes, 'B'), 7, 1, 5));
            var sim = new Sim(level, Config);

            var run = Run(sim, GreedyFront, MaxTicks);

            Assert.AreEqual(SimPhase.Won, sim.State.Phase);
            var broken = OfType<IceBroken>(run.Events)[0];
            var destroyed = OfType<CubeDestroyed>(run.Events);
            Assert.AreEqual(destroyed[7].Tick, broken.Tick, "the eighth destruction breaks it");
            var refilledBefore = OfType<CubeRefilled>(run.Events).FindAll(r => r.Tick <= broken.Tick).Count;
            Assert.GreaterOrEqual(refilledBefore, 3, "at least three of the eight were refilled Cubes");
        }

        // D46: a Key whose only clear line runs through an Ice is released on the tick the Ice breaks, after it.
        [Test]
        public void Step_KeyBehindIce_ReleasedOnTheBreakTick()
        {
            // Key at (1, 1) walled in on the left, right and below; above it an Ice of 10 over (0, 0) and (1, 0).
            var cubes = Level(new[] { "A.BBBBBBBB", "...AAAAAAA", "B.BAA....." }, new[] { "B10", "!A10" });
            var level = WithElements(cubes,
                Ice(0, 0, 0, 2, 1, 10), Wall(1, 0, 1), Wall(2, 2, 1), Wall(3, 1, 2), Key(4, 1, 1));
            CollectionAssert.IsEmpty(LevelValidator.Validate(level));
            var sim = new Sim(level, Config);
            var events = StepWith(sim, SimInput.LaunchFromQueue(0));

            events.AddRange(StepUntil(sim, s => s.BoardView.IsElementRemoved(0), MaxTicks));

            var broken = OfType<IceBroken>(events)[0];
            var released = OfType<KeyReleased>(events);
            Assert.AreEqual(1, released.Count);
            Assert.AreEqual(broken.Tick, released[0].Tick);
            Assert.Less(events.IndexOf(broken), events.IndexOf(released[0]));
        }

        // D46: a Surprise Cube under Ice stays hidden although its own line to the top edge is empty, and is
        // revealed in the break tick, after IceBroken.
        [Test]
        public void Step_SurpriseCubeUnderIce_HiddenUntilTheBreak()
        {
            var level = WithSurprise(TwoSheets(), new Coord(0, 0));
            var sim = new Sim(level, Config);
            var events = StepWith(sim, SimInput.LaunchFromQueue(1));
            Assert.IsTrue(sim.State.BoardView.IsHidden(0, 0), "not revealed on the first tick");

            events.AddRange(StepUntil(sim, s => s.BoardView.IsElementRemoved(0), MaxTicks));

            var revealed = OfType<SurpriseRevealed>(events);
            Assert.AreEqual(1, revealed.Count);
            Assert.AreEqual(new SurpriseRevealed(OfType<IceBroken>(events)[0].Tick, new Coord(0, 0), ColorOf(level, 'A')), revealed[0]);
            Assert.Less(events.IndexOf(OfType<IceBroken>(events)[1]), events.IndexOf(revealed[0]));
        }

        // D42, D40: Super Shooter skips the Cubes under unbroken Ice, whose Ammo stays, and the swept Cubes count:
        // here the five swept A Cubes break the Ice of 5 in the sweep tick.
        [Test]
        public void SuperShooter_SkipsCoveredCubesAndItsSweepBreaksTheIce()
        {
            var cubes = Level(new[] { "AAAAA.....", "AAAAABBBBB", "BBBBB....." }, new[] { "A10", "B10" });
            var level = WithElements(cubes, Ice(0, 0, 0, 5, 1, 5));
            var a = ColorOf(level, 'A');
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.UseSuperShooter(a));

            var destroyed = OfType<CubeDestroyed>(events);
            Assert.AreEqual(5, destroyed.Count);
            foreach (var cube in destroyed)
            {
                Assert.AreEqual(1, cube.Cell.Y, "only the uncovered row");
            }

            CollectionAssert.AreEqual(new[] { new IceCountChanged(0, 0, 0) }, OfType<IceCountChanged>(events));
            Assert.AreEqual(1, OfType<IceBroken>(events).Count);
            Assert.AreEqual(5, sim.State.BoardView.CubeCount(a));
            Assert.AreEqual(5, sim.State.Queue.Front(0).Ammo, "the Ammo for the covered Cubes stays");
            var run = Run(sim, GreedyFront, MaxTicks);
            Assert.AreEqual(SimPhase.Won, sim.State.Phase);
            Assert.AreEqual(5, OfType<CubeDestroyed>(run.Events).FindAll(c => c.Color == a).Count, "the five freed A Cubes, hit normally");
        }

        // D42: one IceCountChanged per Ice in a tick that destroys many Cubes, with the final count.
        [Test]
        public void SuperShooter_TenCubesInOneTick_OneCountChangePerIce()
        {
            var level = TwoSheets();
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'B')));

            Assert.AreEqual(10, OfType<CubeDestroyed>(events).Count);
            CollectionAssert.AreEqual(
                new SimEvent[] { new IceCountChanged(0, 0, 0), new IceBroken(0, 0), new IceCountChanged(0, 1, 0), new IceBroken(0, 1) },
                events.FindAll(e => e is IceCountChanged || e is IceBroken));
        }

        // Module 19: a Colour whose Cubes are all under unbroken Ice cannot be swept; nothing is spent and its live
        // Pipe stays.
        [Test]
        public void SuperShooter_ColorOnlyUnderIce_RejectedPipeStays()
        {
            var cubes = Level(
                new[] { "AAAAAAAAAA", "BBBBBBBBBB", "..........", "..........", ".........." }, new[] { "A10 A10", "B10" });
            var a = ColorOf(cubes, 'A');
            var level = WithElements(cubes, Ice(0, 0, 0, 10, 1, 10), Pipe(1, a, 0, 2, 10));
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.UseSuperShooter(a));

            var rejected = OfType<InputRejected>(events);
            Assert.AreEqual(1, rejected.Count);
            Assert.AreEqual(InputRejectReason.ColorNotOnBoard, rejected[0].Reason);
            CollectionAssert.IsEmpty(OfType<SuperShooterUsed>(events));
            CollectionAssert.AreEqual(new[] { 1 }, sim.State.BoardView.LivePipesOf(a));
            Assert.AreEqual(10, sim.State.BoardView.CubeCount(a));
        }

        // I4: the same inputs give the same events, Ice included.
        [Test]
        public void Run_TwoSheetsTwice_IdenticalEvents()
        {
            var first = Run(new Sim(TwoSheets(), Config), GreedyFront, MaxTicks);
            var second = Run(new Sim(TwoSheets(), Config), Replay(first.Inputs), MaxTicks);

            CollectionAssert.AreEqual(first.Events, second.Events);
        }
    }
}
