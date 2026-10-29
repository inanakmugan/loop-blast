using LoopBlast.Core;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>The Surprise Pixel in play: MECHANICS 3.1 (Surprise Pixel), D39 (Module 15), D40.</summary>
    public sealed class SurprisePixelTests
    {
        private const int MaxTicks = 8000;

        private static readonly Coord Centre = new Coord(1, 1);

        // 4x3: a hidden A Cube in the centre (1, 1) with one Cube on each side, one Color per side: C above,
        // D below, E left, F right; the right line runs on through the empty (3, 1). Each Color's other 9 of
        // Hit Demand is a 1x1 Hard Pixel off the centre's lines: A at (0, 0), C at (2, 0), D at (3, 0), E at
        // (0, 2), F at (2, 2). Queue columns A10 C10 D10 E10 F10. Every line from the centre is blocked until a
        // side Cube goes; Super Shooter on a side Color removes exactly that Cube (D40).
        private static LevelData Plus(bool withBottom = true)
        {
            var cubes = Level(
                withBottom ? new[] { ".C..", "EAF.", ".D.." } : new[] { ".C..", "EAF.", "...." },
                withBottom ? new[] { "A10", "C10", "D10", "E10", "F10" } : new[] { "A10", "C10", "E10", "F10" });
            var elements = new System.Collections.Generic.List<BoardElement>
            {
                HardPixel(0, ColorOf(cubes, 'A'), 0, 0, 1, 1, 9),
                HardPixel(1, ColorOf(cubes, 'C'), 2, 0, 1, 1, 9),
                HardPixel(2, ColorOf(cubes, 'E'), 0, 2, 1, 1, 9),
                HardPixel(3, ColorOf(cubes, 'F'), 2, 2, 1, 1, 9)
            };
            if (withBottom)
            {
                elements.Add(HardPixel(4, ColorOf(cubes, 'D'), 3, 0, 1, 1, 9));
            }

            return WithSurprise(WithElements(cubes, elements.ToArray()), Centre);
        }

        // D39: while each of the four lines holds something, the Cube stays hidden and nothing is emitted.
        [Test]
        public void Step_EveryLineBlocked_NotRevealed()
        {
            var sim = new Sim(Plus(), Config);

            var events = StepIdle(sim, 10);

            CollectionAssert.IsEmpty(OfType<SurpriseRevealed>(events));
            Assert.IsTrue(sim.State.BoardView.IsHidden(1, 1));
            Assert.AreEqual(1, sim.State.BoardView.HiddenCount);
        }

        // D39: the tick a line to an edge clears (each direction), the Cube is revealed for good with its true Color.
        [TestCase('C', TestName = "Step_LineUpClears_RevealedThatTick")]
        [TestCase('D', TestName = "Step_LineDownClears_RevealedThatTick")]
        [TestCase('E', TestName = "Step_LineLeftClears_RevealedThatTick")]
        [TestCase('F', TestName = "Step_LineRightClears_RevealedThatTick")]
        public void Step_LineClears_RevealedThatTick(char side)
        {
            var level = Plus();
            var sim = new Sim(level, Config);
            StepIdle(sim, 3);
            var tick = sim.State.Tick;

            var events = StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, side)));
            var later = StepIdle(sim, 5);

            var revealed = OfType<SurpriseRevealed>(events);
            Assert.AreEqual(1, revealed.Count);
            Assert.AreEqual(new SurpriseRevealed(tick, Centre, ColorOf(level, 'A')), revealed[0]);
            Assert.IsFalse(sim.State.BoardView.IsHidden(1, 1));
            CollectionAssert.IsEmpty(OfType<SurpriseRevealed>(later), "revealed once, for good");
        }

        // D39: a Surprise Cube with a clear line at the start is revealed in the first Step (tick 0).
        [Test]
        public void Step_FreeAtStart_RevealedOnFirstTick()
        {
            var cubes = Level(new[] { "AAAAAAAAAA" }, new[] { "A10" });
            var level = WithSurprise(cubes, new Coord(3, 0), new Coord(7, 0));
            var sim = new Sim(level, Config);
            Assert.IsTrue(sim.State.BoardView.IsHidden(3, 0), "hidden before the first Step");

            var events = StepIdle(sim, 1);

            var revealed = OfType<SurpriseRevealed>(events);
            Assert.AreEqual(2, revealed.Count);
            Assert.AreEqual(new SurpriseRevealed(0, new Coord(3, 0), ColorOf(level, 'A')), revealed[0]);
            Assert.AreEqual(new SurpriseRevealed(0, new Coord(7, 0), ColorOf(level, 'A')), revealed[1]);
            Assert.AreEqual(0, sim.State.BoardView.HiddenCount);
        }

        // Q2 answer: a hidden Cube hit in the same tick its line cleared is revealed immediately before its
        // CubeDestroyed. The reference run without the bottom Cube gives the tick the A Shooter fires up the
        // centre column; in the real run, Super Shooter removes that Cube in the input step of the same tick,
        // before the Shooter fires.
        [Test]
        public void Step_HiddenCubeHitTheTickItsLineClears_RevealedRightBeforeDestroyed()
        {
            var reference = new Sim(Plus(withBottom: false), Config);
            var referenceEvents = StepWith(reference, SimInput.LaunchFromQueue(0));
            referenceEvents.AddRange(StepUntil(reference, s => s.BoardView[1, 1] == null, MaxTicks));
            var hitTick = OfType<CubeDestroyed>(referenceEvents)[0].Tick;

            var level = Plus();
            var sim = new Sim(level, Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            while (sim.State.Tick < hitTick)
            {
                StepIdle(sim, 1);
            }

            Assert.IsTrue(sim.State.BoardView.IsHidden(1, 1), "still hidden before the hit tick");
            var events = StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'D')));

            var revealed = OfType<SurpriseRevealed>(events);
            var destroyed = OfType<CubeDestroyed>(events).FindAll(d => d.ShooterId >= 0);
            Assert.AreEqual(1, revealed.Count);
            Assert.AreEqual(1, destroyed.Count);
            Assert.AreEqual(Centre, destroyed[0].Cell);
            Assert.AreEqual(hitTick, destroyed[0].Tick);
            Assert.AreEqual(events.IndexOf(destroyed[0]) - 1, events.IndexOf(revealed[0]), "right before its CubeDestroyed");
        }

        // D40 with the Module 15 Q3 answer: Super Shooter removes the Surprise Cubes of its Color, hidden or not, and each
        // hidden one is revealed before the first CubeDestroyed of the sweep.
        [Test]
        public void SuperShooter_HiddenCubesOfItsColor_RevealedThenRemoved()
        {
            var level = Plus();
            var a = ColorOf(level, 'A');
            var sim = new Sim(level, Config);
            StepIdle(sim, 1);

            var events = StepWith(sim, SimInput.UseSuperShooter(a));

            var revealed = OfType<SurpriseRevealed>(events);
            var destroyed = OfType<CubeDestroyed>(events);
            Assert.AreEqual(1, revealed.Count);
            Assert.AreEqual(Centre, revealed[0].Cell);
            Assert.AreEqual(1, destroyed.Count);
            Assert.Less(events.IndexOf(revealed[0]), events.IndexOf(destroyed[0]));
            Assert.IsNull(sim.State.BoardView[1, 1]);
            Assert.AreEqual(0, sim.State.BoardView.HiddenCount);
        }

        // D39: a Pipe refill keeps the Cell's Surprise flag and its revealed state; no second reveal.
        [Test]
        public void Step_RefilledSurpriseCube_StaysRevealed()
        {
            var cubes = Level(new[] { "...", "...", "...", "A.." }, new[] { "A10" });
            var level = WithSurprise(WithElements(cubes, Pipe(0, ColorOf(cubes, 'A'), 0, 0, 9)), new Coord(0, 3));
            var sim = new Sim(level, Config);
            var events = StepWith(sim, SimInput.LaunchFromQueue(0));

            events.AddRange(StepUntil(sim, s => s.BoardView.ElementHitsLeft(0) <= 7, MaxTicks));

            Assert.AreEqual(1, OfType<SurpriseRevealed>(events).Count, "revealed on tick 0 only");
            Assert.AreEqual(0, OfType<SurpriseRevealed>(events)[0].Tick);
            Assert.GreaterOrEqual(OfType<CubeRefilled>(events).Count, 2);
            Assert.IsFalse(sim.State.BoardView.IsHidden(0, 3));
            Assert.IsTrue(level.Board.IsSurprise(0, 3), "the flag is level data and never changes");
        }

        // D39: the true Color is used everywhere in play, so the level is won exactly as without the flag.
        [Test]
        public void Run_SurpriseLevel_SameEventsAsWithoutTheFlagApartFromReveals()
        {
            var plain = Level(new[] { "BBBBBBBBBB", "AAAAAAAAAA", "BBBBBBBBBB" }, new[] { "B10 B10", "A10" });
            var surprise = WithSurprise(plain, new Coord(2, 1), new Coord(5, 1), new Coord(8, 1));

            var plainSim = new Sim(plain, Config);
            var surpriseSim = new Sim(surprise, Config);
            var plainRun = Run(plainSim, GreedyFront, MaxTicks);
            var surpriseRun = Run(surpriseSim, GreedyFront, MaxTicks);

            var withoutReveals = surpriseRun.Events.FindAll(e => !(e is SurpriseRevealed));
            CollectionAssert.AreEqual(plainRun.Events, withoutReveals);
            Assert.AreEqual(SimPhase.Won, plainSim.State.Phase);
            Assert.AreEqual(SimPhase.Won, surpriseSim.State.Phase);
            Assert.AreEqual(3, OfType<SurpriseRevealed>(surpriseRun.Events).Count);
        }
    }
}
