using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>
    /// D59: a Pipe whose chain moves to a stage of Colour C first refills, one
    /// per tick from the next tick on and in destruction order, the earlier
    /// destroyed Cells of C that are still empty (MECHANICS 3.1 Pixel Pipe,
    /// OQ13). Also <see cref="RefillBacklog"/> on its own.
    /// </summary>
    public sealed class PipeRefillTests
    {
        private const int MaxTicks = 8000;

        // The review's H1 repro: 10 wide, a chain A10 then B10 at (0, 0) in three
        // empty rows, a row of 10 A, then 10 B at the bottom. One column
        // B10 A10 A10 B10 and one Tray, so the only play order clears every B
        // before the Pipe reaches its B stage.
        private static LevelData H1Level()
        {
            var cubes = Level(
                new[] { "..........", "..........", "..........", "AAAAAAAAAA", "BBBBBBBBBB" },
                new[] { "B10 A10 A10 B10" },
                trays: 1);
            return WithElements(cubes, PipeChain(0, 0, 0, (ColorOf(cubes, 'A'), 10), (ColorOf(cubes, 'B'), 10)));
        }

        private static List<SimEvent> Play(Sim sim, System.Func<SimState, bool> until)
        {
            var events = new List<SimEvent>();
            for (var i = 0; i < MaxTicks && !until(sim.State); i++)
            {
                events.AddRange(sim.Step(GreedyFront(sim.State)));
            }

            Assert.IsTrue(until(sim.State), $"Condition not reached within {MaxTicks} ticks.");
            return events;
        }

        // D59, regression for the review's H1: the level is now won with every Ammo spent (I3).
        [Test]
        public void Step_H1ChainWhoseLaterColourWasClearedFirst_Won()
        {
            var level = H1Level();
            Assert.IsEmpty(LevelValidator.Validate(level));
            var sim = new Sim(level, Config);

            Play(sim, s => s.Phase == SimPhase.Won || s.Phase == SimPhase.Lost);

            Assert.AreEqual(SimPhase.Won, sim.State.Phase);
            Assert.AreEqual(0, sim.State.BoardView.TotalCubeCount);
        }

        // D59: the first catch-up refill is on the tick after the stage change, then one per tick, in destruction order.
        [Test]
        public void Step_StageChangeToClearedColour_RefillsOnePerTickFromNextTickInDestructionOrder()
        {
            var level = H1Level();
            var b = ColorOf(level, 'B');
            var sim = new Sim(level, Config);
            var events = Play(sim, s => s.BoardView.PipeStageIndex(0) == 1);
            var destroyedB = new List<Coord>();
            foreach (var e in OfType<CubeDestroyed>(events))
            {
                if (e.Color == b)
                {
                    destroyedB.Add(e.Cell);
                }
            }

            var changeTick = OfType<PipeStageChanged>(events)[0].Tick;
            Assert.AreEqual(10, destroyedB.Count);
            Assert.IsTrue(sim.State.BoardView.IsCatchingUp(0));

            var later = StepIdle(sim, 12);
            var refills = OfType<CubeRefilled>(later);

            Assert.AreEqual(10, refills.Count);
            for (var i = 0; i < refills.Count; i++)
            {
                Assert.AreEqual(changeTick + 1 + i, refills[i].Tick, $"refill {i}");
                Assert.AreEqual(destroyedB[i], refills[i].Cell, $"refill {i}");
                Assert.AreEqual(b, refills[i].Color);
                Assert.AreEqual(0, refills[i].PipeElementId);
                Assert.AreEqual(9 - i, refills[i].StageLeft);
                Assert.AreEqual(9 - i, refills[i].TotalLeft);
            }

            // The stage is used up by the last catch-up refill: the Pipe leaves the Board.
            Assert.AreEqual(1, OfType<ElementRemoved>(later).Count);
            Assert.AreEqual(refills[9].Tick, OfType<ElementRemoved>(later)[0].Tick);
        }

        // D59, D15: a Pipe still catching up is progress, so the stall check says not stalled.
        [Test]
        public void IsStalled_PipeCatchingUp_False()
        {
            var sim = new Sim(H1Level(), Config);
            Play(sim, s => s.BoardView.PipeStageIndex(0) == 1);

            Assert.IsTrue(sim.State.BoardView.HasPendingRefill);
            Assert.IsFalse(StallDetector.IsStalled(sim.State));
        }

        // D59: with no earlier destroyed Cell of the new Colour left empty, the Pipe refills as before at once.
        [Test]
        public void AdvancePipeStage_NoDestroyedCellOfNewColour_LiveAtOnce()
        {
            var level = H1Level();
            var a = ColorOf(level, 'A');
            var b = ColorOf(level, 'B');
            var board = new BoardView(level.Board, level.Elements);

            Assert.IsTrue(board.AdvancePipeStage(0, 5));

            Assert.IsFalse(board.IsCatchingUp(0));
            Assert.IsFalse(board.HasPendingRefill);
            Assert.AreEqual(new[] { 0 }, ToArray(board.LivePipesOf(b)));
            Assert.IsEmpty(ToArray(board.LivePipesOf(a)));
        }

        // D59 (owner, Module 29): a Cube of C destroyed while its Pipe catches up joins the end of the list.
        [Test]
        public void CatchUpRefill_CubeDestroyedDuringCatchUp_RefilledAfterTheEarlierOnes()
        {
            var level = H1Level();
            var b = ColorOf(level, 'B');
            var board = new BoardView(level.Board, level.Elements);
            board.Destroy(new Coord(3, 4));
            board.Destroy(new Coord(1, 4));
            board.AdvancePipeStage(0, 7);

            Assert.IsFalse(board.IsCatchUpDue(0, 7));
            Assert.IsTrue(board.IsCatchUpDue(0, 8));
            Assert.IsEmpty(ToArray(board.LivePipesOf(b)), "A Pipe catching up is not live.");
            Assert.AreEqual(new Coord(3, 4), board.CatchUpRefill(0));
            board.Destroy(new Coord(6, 4));
            Assert.AreEqual(new Coord(1, 4), board.CatchUpRefill(0));
            Assert.AreEqual(new Coord(6, 4), board.CatchUpRefill(0));

            Assert.IsFalse(board.IsCatchingUp(0), "No empty destroyed Cell is left, so the Pipe is live again.");
            Assert.AreEqual(new[] { 0 }, ToArray(board.LivePipesOf(b)));
            Assert.AreEqual(7, board.PipeStageLeft(0));
        }

        // D59: a Cell destroyed twice is refilled once, at the place of its last destruction.
        [Test]
        public void TryTake_CellDestroyedRefilledAndDestroyedAgain_TakenOnceAtItsLastPlace()
        {
            var b = new ColorId(1);
            var cells = new ColorId?[3, 1];
            var backlog = BacklogOfB(cells.GetLength(0));
            backlog.Record(new Coord(0, 0), b);
            backlog.Record(new Coord(1, 0), b);
            backlog.Record(new Coord(0, 0), b);

            Assert.IsTrue(backlog.TryTake(b, cells, out var first));
            Assert.AreEqual(new Coord(1, 0), first);
            cells[1, 0] = b;
            Assert.IsTrue(backlog.TryTake(b, cells, out var second));
            Assert.AreEqual(new Coord(0, 0), second);
            cells[0, 0] = b;
            Assert.IsFalse(backlog.TryTake(b, cells, out _));
        }

        // D59: a Cell filled by anything else since its destruction is skipped for good.
        [Test]
        public void TryTake_CellFilledSinceDestruction_Skipped()
        {
            var b = new ColorId(1);
            var cells = new ColorId?[3, 1];
            var backlog = BacklogOfB(cells.GetLength(0));
            backlog.Record(new Coord(0, 0), b);
            backlog.Record(new Coord(2, 0), b);
            cells[0, 0] = b;

            Assert.IsTrue(backlog.HasValid(b, cells));
            Assert.IsTrue(backlog.TryTake(b, cells, out var cell));
            Assert.AreEqual(new Coord(2, 0), cell);
            cells[0, 0] = null;
            Assert.IsFalse(backlog.TryTake(b, cells, out _), "A passed entry is not taken later.");
        }

        // D59: only Colours that are a later stage of a chain are tracked; a level without chains has no backlog.
        [Test]
        public void Create_NoChain_Null()
        {
            var level = WithElements(Level(new[] { "...", "...", "...", "A.." }, new[] { "A10" }), Pipe(0, new ColorId(0), 0, 0, 9));

            Assert.IsNull(RefillBacklog.Create(3, 4, new Dictionary<ColorId, int> { { new ColorId(0), 1 } }, level.Elements));
        }

        // D59: the backlog lists are sized once and never grow; overflowing one means I1 broke upstream.
        [Test]
        public void Record_MoreThanCapacity_Throws()
        {
            var b = new ColorId(1);
            var backlog = BacklogOfB(1);
            backlog.Record(new Coord(0, 0), b);
            backlog.Record(new Coord(0, 0), b);
            backlog.Record(new Coord(0, 0), b);

            Assert.Throws<System.InvalidOperationException>(() => backlog.Record(new Coord(0, 0), b));
        }

        // D59: chains whose later Colour is never cleared early still play as before (Module 20 level).
        [Test]
        public void Run_DevPipeChain_WonWithEveryAmmoSpent()
        {
            var sim = new Sim(DevPipeChain(), Config);

            var result = SimTestHelpers.Run(sim, GreedyFront, MaxTicks);

            Assert.AreEqual(SimPhase.Won, sim.State.Phase);
            Assert.AreEqual(HitDemand.Total(DevPipeChain()), OfType<CubeDestroyed>(result.Events).Count + OfType<ElementHit>(result.Events).Count);
        }

        // Stage A1 then B2: B's list holds 1 starting B Cube plus 2 capacity, so three destructions fit.
        private static RefillBacklog BacklogOfB(int width)
        {
            var a = new ColorId(0);
            var b = new ColorId(1);
            var pipe = BoardElement.Pipe(0, 0, 0, 3, 3, new[] { new PipeStage(a, 1), new PipeStage(b, 2) });
            return RefillBacklog.Create(width, 1, new Dictionary<ColorId, int> { { b, 1 } }, new[] { pipe });
        }

        private static int[] ToArray(IReadOnlyList<int> list)
        {
            var array = new int[list.Count];
            for (var i = 0; i < array.Length; i++)
            {
                array[i] = list[i];
            }

            return array;
        }
    }
}
