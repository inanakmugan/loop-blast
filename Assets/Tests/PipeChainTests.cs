using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>Pixel Pipe colour chains in play: MECHANICS 3.1 (Pixel Pipe), D47, Module 20.</summary>
    public sealed class PipeChainTests
    {
        private const int MaxTicks = 8000;

        // 3x4: a Pipe of A 9 then B 9 in the top 3x3, an A Cube at (0, 3) and a B Cube at (1, 3).
        // One column A10 B10, one Tray and one Slot, so B rides only after A is spent.
        private static LevelData ChainOverTwoCubes(params (char Symbol, int Capacity)[] stages)
        {
            var cubes = Level(new[] { "...", "...", "...", "AB." }, new[] { "A10 B10" }, trays: 1);
            var list = new (ColorId, int)[stages.Length];
            for (var i = 0; i < stages.Length; i++)
            {
                list[i] = (ColorOf(cubes, stages[i].Symbol), stages[i].Capacity);
            }

            return WithElements(cubes, PipeChain(0, 0, 0, list));
        }

        private static LevelData AThenB() => ChainOverTwoCubes(('A', 9), ('B', 9));

        // Steps with GreedyFront, which relaunches parked Shooters, until until holds; returns all events.
        private static List<SimEvent> PlayUntil(Sim sim, System.Func<SimState, bool> until)
        {
            var events = new List<SimEvent>();
            for (var i = 0; i < MaxTicks && !until(sim.State); i++)
            {
                events.AddRange(sim.Step(GreedyFront(sim.State)));
            }

            Assert.IsTrue(until(sim.State), $"Condition not reached within {MaxTicks} ticks.");
            return events;
        }

        // 9x4: two one-stage A Pipes, ids 0 at (0, 0) and 1 at (6, 0), centres (1, 1) and (7, 1); A Cubes at
        // (1, 3) nearer Pipe 0, (7, 3) nearer Pipe 1 and (4, 3) as far from both. Column A10.
        private static LevelData TwoPipesOfOneColor()
        {
            var cubes = Level(new[] { ".........", ".........", ".........", ".A..A..A." }, new[] { "A10" });
            var a = ColorOf(cubes, 'A');
            return WithElements(cubes, Pipe(0, a, 0, 0, 3), Pipe(1, a, 6, 0, 4));
        }

        // D47: a one-stage Pipe is a chain of one: its Color and capacity.
        [Test]
        public void BoardView_OneStagePipe_CurrentStageIsItsColorAndCapacity()
        {
            var level = WithElements(Level(new[] { "...", "...", "...", "A.." }, new[] { "A10" }), Pipe(0, new ColorId(0), 0, 0, 9));

            var board = new BoardView(level.Board, level.Elements);

            Assert.AreEqual(0, board.PipeStageIndex(0));
            Assert.AreEqual(9, board.PipeStageLeft(0));
            Assert.AreEqual(new ColorId(0), board.PipeCurrentColor(0));
            CollectionAssert.AreEqual(new[] { 0 }, board.LivePipesOf(new ColorId(0)));
        }

        // D47: only the current stage's Colour is live; later stages wait.
        [Test]
        public void BoardView_Chain_OnlyCurrentStageColorIsLive()
        {
            var level = AThenB();
            var board = new BoardView(level.Board, level.Elements);

            CollectionAssert.AreEqual(new[] { 0 }, board.LivePipesOf(ColorOf(level, 'A')));
            CollectionAssert.IsEmpty(board.LivePipesOf(ColorOf(level, 'B')));
            Assert.AreEqual(18, board.ElementHitsLeft(0), "the total over both stages");
            Assert.AreEqual(9, board.PipeStageLeft(0, 1));
        }

        // D47: of two Pipes showing the Colour, the nearer centre Cell refills; a tie goes to the lower id.
        [TestCase(1, 0, TestName = "NearestLivePipe_CubeNearerPipe0_Pipe0")]
        [TestCase(7, 1, TestName = "NearestLivePipe_CubeNearerPipe1_Pipe1")]
        [TestCase(4, 0, TestName = "NearestLivePipe_CubeAsFarFromBoth_LowerId")]
        public void NearestLivePipe_TwoPipesOfOneColor_NearerOrLowerId(int x, int expected)
        {
            var level = TwoPipesOfOneColor();
            var board = new BoardView(level.Board, level.Elements);

            Assert.AreEqual(expected, board.NearestLivePipe(ColorOf(level, 'A'), new Coord(x, 3)));
        }

        [Test]
        public void NearestLivePipe_NoPipeShowsColor_MinusOne()
        {
            var level = AThenB();
            var board = new BoardView(level.Board, level.Elements);

            Assert.AreEqual(-1, board.NearestLivePipe(ColorOf(level, 'B'), new Coord(1, 3)));
        }

        // D47 in play: the bottom edge passes (1, 3), (4, 3) and (7, 3) in that order; Pipe 0, Pipe 0 (tie), Pipe 1.
        [Test]
        public void Step_TwoPipesOfOneColor_NearerPipeRefillsTieToLowerId()
        {
            var sim = new Sim(TwoPipesOfOneColor(), Config);
            var events = StepWith(sim, SimInput.LaunchFromQueue(0));

            // Three refills take the two capacities, 3 + 4, down to 4.
            events.AddRange(StepUntil(sim, s => s.BoardView.ElementHitsLeft(0) + s.BoardView.ElementHitsLeft(1) <= 4, MaxTicks));

            var refilled = OfType<CubeRefilled>(events);
            Assert.GreaterOrEqual(refilled.Count, 3);
            Assert.AreEqual((new Coord(1, 3), 0), (refilled[0].Cell, refilled[0].PipeElementId));
            Assert.AreEqual((new Coord(4, 3), 0), (refilled[1].Cell, refilled[1].PipeElementId));
            Assert.AreEqual((new Coord(7, 3), 1), (refilled[2].Cell, refilled[2].PipeElementId));
        }

        // D47: a Cube whose Colour no live Pipe shows is not refilled, even if a later stage has it.
        [Test]
        public void Step_CubeOfLaterStageColor_NotRefilled()
        {
            var level = WithElements(
                Level(new[] { "...", "...", "...", "AB." }, new[] { "B10", "A10" }),
                PipeChain(0, 0, 0, (new ColorId(0), 9), (new ColorId(1), 9)));
            var b = ColorOf(level, 'B');
            var sim = new Sim(level, Config);
            var events = StepWith(sim, SimInput.LaunchFromQueue(0));

            events.AddRange(StepUntil(sim, s => s.BoardView.CubeCount(b) == 0, MaxTicks));

            CollectionAssert.IsEmpty(OfType<CubeRefilled>(events));
            Assert.AreEqual(0, sim.State.BoardView.PipeStageIndex(0));
            Assert.AreEqual(18, sim.State.BoardView.ElementHitsLeft(0));
        }

        // D47: each refill lowers the stage and the total; at stage 0 PipeStageChanged follows the CubeRefilled in
        // the same tick, and the next Colour is live at once.
        [Test]
        public void Step_StageEmptied_PipeStageChangedRightAfterRefillNextColorLive()
        {
            var level = AThenB();
            var a = ColorOf(level, 'A');
            var b = ColorOf(level, 'B');
            var sim = new Sim(level, Config);

            var events = PlayUntil(sim, s => s.BoardView.PipeStageIndex(0) == 1);

            var refilled = OfType<CubeRefilled>(events);
            Assert.AreEqual(9, refilled.Count);
            for (var i = 0; i < refilled.Count; i++)
            {
                Assert.AreEqual(a, refilled[i].Color);
                Assert.AreEqual(8 - i, refilled[i].StageLeft);
                Assert.AreEqual(17 - i, refilled[i].TotalLeft);
            }

            var last = refilled[8];
            Assert.AreEqual(new PipeStageChanged(last.Tick, 0, b, 9), events[events.IndexOf(last) + 1]);
            var board = sim.State.BoardView;
            CollectionAssert.IsEmpty(board.LivePipesOf(a));
            CollectionAssert.AreEqual(new[] { 0 }, board.LivePipesOf(b));
            Assert.AreEqual(9, board.PipeStageLeft(0));
            Assert.AreEqual(b, board.PipeCurrentColor(0));
        }

        // D47: after the last stage the Pipe is removed (ElementRemoved right after the CubeRefilled with TotalLeft
        // 0); the level is won, every Ammo removing one unit of Hit Demand.
        [Test]
        public void Run_AThenB_LastStageRemovesPipeWon()
        {
            var level = AThenB();
            var sim = new Sim(level, Config);

            var run = Run(sim, GreedyFront, MaxTicks);

            Assert.AreEqual(SimPhase.Won, sim.State.Phase);
            var refilled = OfType<CubeRefilled>(run.Events);
            Assert.AreEqual(18, refilled.Count);
            var last = refilled[17];
            Assert.AreEqual(0, last.TotalLeft);
            Assert.AreEqual(new ElementRemoved(last.Tick, 0), run.Events[run.Events.IndexOf(last) + 1]);
            Assert.AreEqual(1, OfType<PipeStageChanged>(run.Events).Count);
            Assert.AreEqual(HitDemand.Total(level), OfType<CubeDestroyed>(run.Events).Count);
        }

        // D47: back-to-back stages of one Colour are allowed; the Pipe changes stage, its Colour does not.
        [Test]
        public void Run_TwoStagesOfOneColor_StageChangeKeepsColorWon()
        {
            var level = WithElements(
                Level(new[] { "...", "...", "...", "A.." }, new[] { "A10" }),
                PipeChain(0, 0, 0, (new ColorId(0), 4), (new ColorId(0), 5)));
            var sim = new Sim(level, Config);

            var run = Run(sim, GreedyFront, MaxTicks);

            Assert.AreEqual(SimPhase.Won, sim.State.Phase);
            var changed = OfType<PipeStageChanged>(run.Events);
            Assert.AreEqual(1, changed.Count);
            Assert.AreEqual(new ColorId(0), changed[0].NewColor);
            Assert.AreEqual(5, changed[0].TotalLeft);
        }

        // Module 20 (owner, option B): Super Shooter on the current stage's Colour drains it; the Pipe moves on to
        // its next stage, after the sweep's CubeDestroyed and before the deduction; I1 holds.
        [Test]
        public void SuperShooter_CurrentStageColor_StageDrainedPipeMovesOn()
        {
            var level = AThenB();
            var a = ColorOf(level, 'A');
            var b = ColorOf(level, 'B');
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.UseSuperShooter(a));

            Assert.AreEqual(new SuperShooterUsed(0, a), events[0]);
            Assert.AreEqual(new CubeDestroyed(0, -1, new Coord(0, 3), a, 0), events[1]);
            Assert.AreEqual(new PipeStageChanged(0, 0, b, 9), events[2]);
            Assert.IsInstanceOf<ShooterAmmoChanged>(events[3]);
            CollectionAssert.IsEmpty(OfType<CubeRefilled>(events));
            var board = sim.State.BoardView;
            Assert.AreEqual(1, board.PipeStageIndex(0));
            Assert.AreEqual(9, board.ElementHitsLeft(0));
            Assert.IsFalse(board.IsElementRemoved(0));
            SuperShooterTests.AssertAmmoMatchesHitDemand(level, sim.State);
        }

        // Module 20 (owner, option B): every stage of the swept Colour goes, current and later, so no stage is left
        // with no Cube to refill; the Pipe skips the drained stages later and the level is won.
        [Test]
        public void SuperShooter_ColorOfCurrentAndLaterStage_AllDrainedSkippedLaterWon()
        {
            var level = ChainOverTwoCubes(('A', 4), ('B', 5), ('A', 5), ('B', 4));
            var a = ColorOf(level, 'A');
            var b = ColorOf(level, 'B');
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.UseSuperShooter(a));

            Assert.AreEqual(new PipeStageChanged(0, 0, b, 9), events[2], "A 4 and A 5 drained, B 5 current");
            Assert.AreEqual(0, sim.State.BoardView.PipeStageLeft(0, 2));
            SuperShooterTests.AssertAmmoMatchesHitDemand(level, sim.State);

            var run = Run(sim, GreedyFront, MaxTicks);

            Assert.AreEqual(SimPhase.Won, sim.State.Phase);
            var changed = OfType<PipeStageChanged>(run.Events);
            Assert.AreEqual(1, changed.Count);
            Assert.AreEqual(new PipeStageChanged(changed[0].Tick, 0, b, 4), changed[0], "the drained A stage is skipped");
            Assert.AreEqual(9, OfType<CubeRefilled>(run.Events).Count);
        }

        // Module 20 (owner, option B): a later stage of the swept Colour is drained while the current one of
        // another Colour stays; PipeStageChanged carries the same Colour and the lower total.
        [Test]
        public void SuperShooter_ColorOnlyInLaterStage_DrainedCurrentStays()
        {
            var level = ChainOverTwoCubes(('A', 4), ('B', 5), ('A', 5), ('B', 4));
            var a = ColorOf(level, 'A');
            var b = ColorOf(level, 'B');
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.UseSuperShooter(b));

            Assert.AreEqual(new PipeStageChanged(0, 0, a, 9), events[2]);
            var board = sim.State.BoardView;
            Assert.AreEqual(0, board.PipeStageIndex(0));
            Assert.AreEqual(4, board.PipeStageLeft(0));
            Assert.AreEqual(0, board.PipeStageLeft(0, 1));
            Assert.AreEqual(0, board.PipeStageLeft(0, 3));
            CollectionAssert.AreEqual(new[] { 0 }, board.LivePipesOf(a));
            SuperShooterTests.AssertAmmoMatchesHitDemand(level, sim.State);
        }

        // Module 20: a Pipe whose every remaining stage has the swept Colour is removed, once, with no stage change.
        [Test]
        public void SuperShooter_EveryStageOfSweptColor_PipeRemovedOnce()
        {
            var level = WithElements(
                Level(new[] { "...", "...", "...", "A.." }, new[] { "A10" }),
                PipeChain(0, 0, 0, (new ColorId(0), 4), (new ColorId(0), 5)));
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.UseSuperShooter(new ColorId(0)));

            Assert.AreEqual(new ElementRemoved(0, 0), events[2]);
            Assert.AreEqual(1, OfType<ElementRemoved>(events).Count);
            CollectionAssert.IsEmpty(OfType<PipeStageChanged>(events));
            Assert.AreEqual(SimPhase.Won, sim.State.Phase);
        }

        // Module 20: on dev_pipe_chain both Pipes start green; sweeping green drains both green stages in id order.
        [Test]
        public void SuperShooter_DevPipeChainGreen_BothPipesMoveToOrangeInIdOrder()
        {
            var level = DevPipeChain();
            var green = ColorOf(level, 'G');
            var orange = ColorOf(level, 'O');
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.UseSuperShooter(green));

            var changed = OfType<PipeStageChanged>(events);
            Assert.AreEqual(2, changed.Count);
            Assert.AreEqual(new PipeStageChanged(0, 0, orange, 18), changed[0]);
            Assert.AreEqual(new PipeStageChanged(0, 1, orange, 8), changed[1]);
            SuperShooterTests.AssertAmmoMatchesHitDemand(level, sim.State);
        }

        // D46 with D47: refilled Cubes destroyed again count for Ice, across a stage change. 5x6: Pipe A 3 then A 6,
        // an A Cube at (0, 3) seen only from the left, Ice of 4 over a B Cube at (4, 3); A rides alone (one Tray).
        [Test]
        public void Step_ChainRefillsDestroyedAgain_CountForIceAcrossStageChange()
        {
            var cubes = Level(new[] { ".....", ".....", ".....", "A...B", "BBBBB", "BBBB." }, new[] { "A10", "B10" }, trays: 1);
            var a = ColorOf(cubes, 'A');
            var level = WithElements(cubes, PipeChain(0, 0, 0, (a, 3), (a, 6)), Ice(1, 4, 3, 1, 1, 4));
            var sim = new Sim(level, Config);

            var events = PlayUntil(sim, s => s.BoardView.IsElementRemoved(1));

            var counts = OfType<IceCountChanged>(events);
            CollectionAssert.AreEqual(new[] { 3, 2, 1, 0 }, counts.ConvertAll(e => e.CountLeft));
            var changed = OfType<PipeStageChanged>(events);
            Assert.AreEqual(1, changed.Count);
            Assert.Less(changed[0].Tick, counts[3].Tick, "the stage changed before the Ice broke");
            Assert.AreEqual(4, OfType<CubeDestroyed>(events).Count);
            Assert.AreEqual(1, OfType<IceBroken>(events).Count);
        }

        // I4 with chains: the same inputs give the same events.
        [Test]
        public void Run_DevPipeChainReplay_IdenticalEvents()
        {
            var level = DevPipeChain();
            var recorded = Run(new Sim(level, Config), GreedyFront, MaxTicks * 4);

            var replayed = Run(new Sim(level, Config), Replay(recorded.Inputs), recorded.Ticks);

            Assert.AreEqual(1, OfType<Won>(recorded.Events).Count);
            Assert.AreEqual(50, OfType<CubeRefilled>(recorded.Events).Count, "capacities 30 + 20");
            CollectionAssert.AreEqual(recorded.Events, replayed.Events);
        }
    }
}
