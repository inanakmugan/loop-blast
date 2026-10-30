using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Simulation;
using LoopBlast.Solver;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>The Pixel Pipe in play: MECHANICS 3.1 (Pixel Pipe), D22, D38 (Module 14), D40 (Module 16).</summary>
    public sealed class PipeTests
    {
        private const int MaxTicks = 8000;

        // 3x4: an A Pipe of capacity 9 in the top 3x3, one A Cube at (0, 3) below it. Column A10.
        // The Cube is seen from the bottom (column 0), the right (row 3) and the left (row 3) edges.
        private static LevelData LonePipe()
        {
            var cubes = Level(new[] { "...", "...", "...", "A.." }, new[] { "A10" });
            return WithElements(cubes, Pipe(0, ColorOf(cubes, 'A'), 0, 0, 9));
        }

        // LonePipe plus a 1x1 A Hard Pixel of 10 at (3, 3) on a 4x4 board. Columns A10 and A10.
        private static LevelData PipeAndHardPixel()
        {
            var cubes = Level(new[] { "....", "....", "....", "A..." }, new[] { "A10", "A10" });
            var a = ColorOf(cubes, 'A');
            return WithElements(cubes, Pipe(0, a, 0, 0, 9), HardPixel(1, a, 3, 3, 1, 1, 10));
        }

        // D38: the destroyed Cube is back in the same Cell in the same tick; CubeRefilled follows its CubeDestroyed.
        [Test]
        public void Step_CubeOfPipeColorDestroyed_RefilledSameCellAndTick()
        {
            var level = LonePipe();
            var a = ColorOf(level, 'A');
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.LaunchFromQueue(0));
            events.AddRange(StepUntil(sim, s => s.BoardView.ElementHitsLeft(0) < 9, MaxTicks));

            var destroyed = OfType<CubeDestroyed>(events)[0];
            var refilled = OfType<CubeRefilled>(events);
            Assert.AreEqual(1, refilled.Count);
            Assert.AreEqual(new CubeRefilled(destroyed.Tick, new Coord(0, 3), a, 0, 8, 8), refilled[0]);
            Assert.AreEqual(events.IndexOf(destroyed) + 1, events.IndexOf(refilled[0]), "right after its CubeDestroyed");
            var board = sim.State.BoardView;
            Assert.AreEqual(a, board[0, 3]);
            Assert.AreEqual(1, board.CubeCount(a));
            Assert.AreEqual(8, board.ElementHitsLeft(0), "capacity -1");
            CollectionAssert.AreEqual(new[] { 0 }, board.LivePipesOf(a));
        }

        // MECHANICS 4 with D38: one shot per Cell crossing; the refilled Cube is hit again only in a later crossing.
        [Test]
        public void Step_RefilledCube_NotHitTwiceInOneCrossingHitInALaterOne()
        {
            var sim = new Sim(LonePipe(), Config);
            var events = StepWith(sim, SimInput.LaunchFromQueue(0));

            events.AddRange(StepUntil(sim, s => s.BoardView.ElementHitsLeft(0) <= 7, MaxTicks));

            var destroyed = OfType<CubeDestroyed>(events);
            Assert.AreEqual(2, destroyed.Count);
            Assert.Less(destroyed[0].Tick, destroyed[1].Tick, "the second hit is a later crossing");
            Assert.AreEqual(destroyed[0].Cell, destroyed[1].Cell);
            Assert.AreEqual(8, destroyed[1].AmmoLeft);
        }

        // D38: a Cube of another Color is not refilled.
        [Test]
        public void Step_CubeOfOtherColor_NotRefilled()
        {
            var cubes = Level(new[] { "...BB", "...BB", "...BB", "ABBBB" }, new[] { "A10", "B10" });
            var level = WithElements(cubes, Pipe(0, ColorOf(cubes, 'A'), 0, 0, 9));
            var b = ColorOf(level, 'B');
            var sim = new Sim(level, Config);
            var events = StepWith(sim, SimInput.LaunchFromQueue(1));

            events.AddRange(StepUntil(sim, s => s.BoardView.CubeCount(b) <= 5, MaxTicks));

            CollectionAssert.IsEmpty(OfType<CubeRefilled>(events));
            Assert.AreEqual(9, sim.State.BoardView.ElementHitsLeft(0));
            CollectionAssert.IsEmpty(sim.State.BoardView.LivePipesOf(b));
        }

        // D38: only Cubes are refilled; a Hard Pixel of the Pipe's Color takes its hits without a refill.
        [Test]
        public void Step_HardPixelOfPipeColorHit_NotRefilled()
        {
            var sim = new Sim(PipeAndHardPixel(), Config);
            var events = StepWith(sim, SimInput.LaunchFromQueue(0));

            events.AddRange(StepUntil(sim, s => s.BoardView.ElementHitsLeft(1) <= 8, MaxTicks));

            var hits = OfType<ElementHit>(events);
            Assert.AreEqual(2, hits.Count);
            foreach (var hit in hits)
            {
                Assert.AreEqual(1, hit.ElementId);
                var next = events.IndexOf(hit) + 1;
                Assert.IsFalse(next < events.Count && events[next] is CubeRefilled, "no refill after an element hit");
            }

            Assert.AreEqual(1, OfType<CubeRefilled>(events).Count, "only the Cube hit refilled");
            Assert.AreEqual(8, sim.State.BoardView.ElementHitsLeft(0));
        }

        // D38: after the last refill the Pipe leaves in the same tick and its Cells let rays through.
        [Test]
        public void Step_LastRefill_PipeRemovedCellsFree()
        {
            var sim = new Sim(LonePipe(), Config);
            var events = StepWith(sim, SimInput.LaunchFromQueue(0));

            events.AddRange(StepUntil(sim, s => s.BoardView.IsElementRemoved(0), MaxTicks));

            var last = OfType<CubeRefilled>(events);
            Assert.AreEqual(9, last.Count);
            Assert.AreEqual(0, last[8].StageLeft);
            Assert.AreEqual(0, last[8].TotalLeft);
            Assert.AreEqual(new ElementRemoved(last[8].Tick, 0), events[events.IndexOf(last[8]) + 1]);
            var board = sim.State.BoardView;
            for (var y = 0; y < 3; y++)
            {
                for (var x = 0; x < 3; x++)
                {
                    Assert.AreEqual(OccupantKind.Empty, board.Occupant(x, y).Kind, $"cell ({x}, {y})");
                }
            }

            Assert.IsNull(board.FirstOccupied(Edge.Top, 1));
            Assert.AreEqual(new Coord(0, 3), board.FirstOccupied(Edge.Top, 0), "the refilled Cube stays");
            CollectionAssert.IsEmpty(board.LivePipesOf(ColorOf(LonePipe(), 'A')));
        }

        // D21, D38: the Board is clear only after the Pipe is gone; every Ammo removed one unit of Hit Demand.
        [Test]
        public void Run_LonePipe_WonOnlyAfterPipeRemoved()
        {
            var level = LonePipe();
            var sim = new Sim(level, Config);

            var result = Run(sim, GreedyFront, MaxTicks);

            Assert.AreEqual(SimPhase.Won, sim.State.Phase);
            var won = OfType<Won>(result.Events)[0];
            var removed = OfType<ElementRemoved>(result.Events)[0];
            Assert.Less(result.Events.IndexOf(removed), result.Events.IndexOf(won));
            Assert.Less(removed.Tick, won.Tick, "the last refilled Cube is still to be hit");
            Assert.AreEqual(HitDemand.Total(level), OfType<CubeDestroyed>(result.Events).Count);
            Assert.AreEqual(9, OfType<CubeRefilled>(result.Events).Count);
        }

        // D38 with Module 12: a refilled Cell is never empty to Key release.
        [Test]
        public void Step_KeyBehindRefilledCube_NotReleased()
        {
            // The Key at (1, 3) has the Pipe above it, B on the left and right, and an A Cube at (1, 4) below.
            var cubes = Level(new[] { ".........", ".........", ".........", "B.BBBBBBB", "BAB......" }, new[] { "A10", "!B10" });
            var level = WithElements(cubes, Pipe(0, ColorOf(cubes, 'A'), 0, 0, 9), Key(1, 1, 3));
            var sim = new Sim(level, Config);
            var events = StepWith(sim, SimInput.LaunchFromQueue(0));

            events.AddRange(StepUntil(sim, s => s.BoardView.ElementHitsLeft(0) <= 7, MaxTicks));

            Assert.AreEqual(2, OfType<CubeRefilled>(events).Count);
            CollectionAssert.IsEmpty(OfType<KeyReleased>(events));
            Assert.AreEqual(KeyPhase.OnBoard, sim.State.Keys[0].Phase);
        }

        // D38 with Module 12: the Pipe's freed Cells count for Key release in the tick it goes.
        [Test]
        public void Run_KeyBehindPipe_ReleasedInTheTickThePipeGoes()
        {
            // The Key at (2, 3) is ringed by B on three sides; above it is the Pipe at (1, 0), the only way out.
            var cubes = Level(new[] { "A...B", ".....", ".....", "BB.BB", "BBBBB" }, new[] { "A10", "!B10" });
            var level = WithElements(cubes, Pipe(0, ColorOf(cubes, 'A'), 1, 0, 9), Key(1, 2, 3));
            var sim = new Sim(level, Config);

            var result = Run(sim, GreedyFront, MaxTicks);

            var removed = OfType<ElementRemoved>(result.Events);
            var released = OfType<KeyReleased>(result.Events);
            Assert.AreEqual(1, removed.Count);
            Assert.AreEqual(1, released.Count);
            Assert.AreEqual(removed[0].Tick, released[0].Tick);
            Assert.Less(result.Events.IndexOf(removed[0]), result.Events.IndexOf(released[0]));
            Assert.AreEqual(SimPhase.Won, sim.State.Phase);
        }

        // D40 with the Module 16 Pipe decision: Super Shooter removes the Cube and the live Pipe of the Color
        // without a refill, and takes the Cube plus the Pipe's capacity (1 + 9) from the front Shooter; the Hard
        // Pixel stays, so the level is still won by the other Shooter.
        [Test]
        public void SuperShooter_PipeColor_PipeDrainedAndRemovedNoRefill()
        {
            var level = PipeAndHardPixel();
            var a = ColorOf(level, 'A');
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.UseSuperShooter(a));

            Assert.AreEqual(new SuperShooterUsed(0, a), events[0]);
            Assert.AreEqual(new CubeDestroyed(0, -1, new Coord(0, 3), a, 0), events[1]);
            Assert.AreEqual(new ElementRemoved(0, 0), events[2], "after the CubeDestroyed, before the deduction");
            Assert.AreEqual(new ShooterAmmoChanged(0, -1, 0, 0), events[3]);
            CollectionAssert.IsEmpty(OfType<CubeRefilled>(events));
            var board = sim.State.BoardView;
            Assert.AreEqual(0, board.CubeCount(a));
            Assert.IsTrue(board.IsElementRemoved(0));
            CollectionAssert.IsEmpty(board.LivePipesOf(a));
            Assert.AreEqual(OccupantKind.Empty, board.Occupant(1, 1).Kind, "the Pipe's Cells are free");
            Assert.AreEqual(10, board.ElementHitsLeft(1));
            SuperShooterTests.AssertAmmoMatchesHitDemand(level, sim.State);

            var run = Run(sim, GreedyFront, MaxTicks);

            Assert.AreEqual(SimPhase.Won, sim.State.Phase);
            CollectionAssert.IsEmpty(OfType<CubeRefilled>(run.Events));
        }

        // D40 with the Module 16 Pipe decision: the Pipe's Cells count for Key release in the sweep tick.
        [Test]
        public void SuperShooter_KeyBehindPipe_ReleasedInTheSweepTick()
        {
            var cubes = Level(new[] { "A...B", ".....", ".....", "BB.BB", "BBBBB" }, new[] { "A10", "!B10" });
            var level = WithElements(cubes, Pipe(0, ColorOf(cubes, 'A'), 1, 0, 9), Key(1, 2, 3));
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'A')));

            var removed = OfType<ElementRemoved>(events);
            var released = OfType<KeyReleased>(events);
            Assert.AreEqual(new ElementRemoved(0, 0), removed[0]);
            Assert.AreEqual(1, released.Count);
            Assert.Less(events.IndexOf(removed[0]), events.IndexOf(released[0]));
        }

        // Module 16 spec test: on dev_pipes, Super Shooter on each Pipe Color at a fixed tick removes that Pipe
        // (its ElementRemoved after the sweep's CubeDestroyed and before the first ShooterAmmoChanged), nothing of
        // the Color is refilled from then on, I1 holds right after the sweep, and the Greedy policy wins.
        [TestCase('P', 0, TestName = "Run_DevPipesSuperShooterOnPinkPipeColor_GreedyWon")]
        [TestCase('Y', 1, TestName = "Run_DevPipesSuperShooterOnYellowPipeColor_GreedyWon")]
        [TestCase('G', 2, TestName = "Run_DevPipesSuperShooterOnGreenPipeColor_GreedyWon")]
        public void Run_DevPipesSuperShooterOnPipeColor_GreedyWon(char symbol, int pipeId)
        {
            var level = DevPipes();
            var color = ColorOf(level, symbol);
            const int sweepTick = 60;
            var greedy = new GreedyExposedPolicy();
            var isChecked = false;
            Policy policy = state =>
            {
                if (state.Tick == sweepTick + 1 && !isChecked)
                {
                    SuperShooterTests.AssertAmmoMatchesHitDemand(level, state);
                    isChecked = true;
                }

                return state.Tick == sweepTick ? (IReadOnlyList<SimInput>)new[] { SimInput.UseSuperShooter(color) } : greedy.Decide(state);
            };
            var sim = new Sim(level, Config);

            var result = Run(sim, policy, MaxTicks * 4);

            Assert.IsTrue(isChecked);
            var events = result.Events;
            var used = OfType<SuperShooterUsed>(events);
            Assert.AreEqual(1, used.Count);
            Assert.AreEqual(sweepTick, used[0].Tick);
            var pipeRemoved = OfType<ElementRemoved>(events).FindAll(e => e.ElementId == pipeId);
            Assert.AreEqual(1, pipeRemoved.Count);
            Assert.AreEqual(sweepTick, pipeRemoved[0].Tick);
            var removedAt = events.IndexOf(pipeRemoved[0]);
            var sweptCubes = OfType<CubeDestroyed>(events).FindAll(e => e.ShooterId < 0);
            CollectionAssert.IsNotEmpty(sweptCubes);
            Assert.Less(events.IndexOf(sweptCubes[sweptCubes.Count - 1]), removedAt);
            Assert.Less(removedAt, events.IndexOf(OfType<ShooterAmmoChanged>(events)[0]));
            for (var i = events.IndexOf(used[0]); i < removedAt; i++)
            {
                Assert.IsFalse(events[i] is CubeRefilled, "no refill during the sweep");
            }

            CollectionAssert.IsEmpty(OfType<CubeRefilled>(events).FindAll(e => e.Color == color && e.Tick >= sweepTick));
            Assert.AreEqual(SimPhase.Won, sim.State.Phase);
        }

        // I4 with Pipes refilling: the same inputs give the same events.
        [Test]
        public void Run_DevPipesReplay_IdenticalEvents()
        {
            var level = DevPipes();
            var recorded = Run(new Sim(level, Config), GreedyFront, MaxTicks * 4);

            var replayed = Run(new Sim(level, Config), Replay(recorded.Inputs), recorded.Ticks);

            Assert.AreEqual(1, OfType<Won>(recorded.Events).Count);
            Assert.AreEqual(40, OfType<CubeRefilled>(recorded.Events).Count, "capacities 13 + 14 + 13");
            Assert.AreEqual(3, OfType<ElementRemoved>(recorded.Events).Count);
            CollectionAssert.AreEqual(recorded.Events, replayed.Events);
        }
    }
}
