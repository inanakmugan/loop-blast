using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Simulation;
using LoopBlast.Solver;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>The Snake in play: MECHANICS 3.1 (Snake), D31, D40, D44 (Module 17).</summary>
    public sealed class SnakeTests
    {
        private const int MaxTicks = 3000;

        // 10x1: one 10-Cell A Snake along the only row, head at the right end (9, 0), nest at (0, 0). Column A10.
        private static LevelData StraightSnake()
        {
            var cubes = Level(new[] { ".........." }, new[] { "A10" });
            return WithElements(cubes, Snake(0, ColorOf(cubes, 'A'),
                (9, 0), (8, 0), (7, 0), (6, 0), (5, 0), (4, 0), (3, 0), (2, 0), (1, 0), (0, 0)));
        }

        // 12x3: B Cubes block three lines of (1, 1); the fourth, to the right, is blocked only by the head (2, 1) of a
        // 10-Cell A Snake that bends down to (2, 2) and runs right to its nest (10, 2). With isKey the Cell holds a Key
        // and column 1 a Locked B10; otherwise it holds a hidden Surprise B Cube.
        private static LevelData HeadBlocksLine(bool isKey)
        {
            var rows = isKey
                ? new[] { "BBBBBBBB....", "B...........", ".B.........." }
                : new[] { "BBBBBBB.....", "BB..........", ".B.........." };
            var cubes = Level(rows, new[] { "A10", isKey ? "!B10" : "B10" });
            var snake = Snake(0, ColorOf(cubes, 'A'),
                (2, 1), (2, 2), (3, 2), (4, 2), (5, 2), (6, 2), (7, 2), (8, 2), (9, 2), (10, 2));
            return isKey ? WithElements(cubes, snake, Key(1, 1, 1)) : WithSurprise(WithElements(cubes, snake), new Coord(1, 1));
        }

        // D44: wherever the ray meets the body, the Cell at the head end goes: the first hit lands on the nest Cell
        // (0, 0) and frees the head (9, 0). One hit per column crossing along the bottom edge; freed Cells let the
        // right edge's ray through to the new head.
        [Test]
        public void Step_StraightSnakeAlongBottomEdge_HitAnywhereFreesHeadCellOnePerCrossing()
        {
            var sim = new Sim(StraightSnake(), Config);
            var events = StepWith(sim, SimInput.LaunchFromQueue(0));

            events.AddRange(StepUntil(sim, s => s.BoardView.IsElementRemoved(0), MaxTicks));
            var hits = OfType<ElementHit>(events);
            var retracted = OfType<SnakeRetracted>(events);

            // Bottom edge: columns 0..4 (column c still holds a Cell while c <= 9 - c); right edge: the head (4, 0);
            // top edge, right to left: columns 3..0, the nest last.
            var expectedHits = new[] { 0, 1, 2, 3, 4, 4, 3, 2, 1, 0 };
            Assert.AreEqual(expectedHits.Length, hits.Count);
            for (var i = 0; i < expectedHits.Length; i++)
            {
                Assert.AreEqual(new Coord(expectedHits[i], 0), hits[i].Cell, "hit " + i);
                Assert.AreEqual(9 - i, hits[i].HitsLeft, "hits left after hit " + i);
            }

            Assert.AreEqual(9, retracted.Count, "every hit but the last");
            for (var i = 0; i < retracted.Count; i++)
            {
                Assert.AreEqual(new SnakeRetracted(hits[i].Tick, 0, new Coord(9 - i, 0), 9 - i), retracted[i], "retraction " + i);
                Assert.AreEqual(events.IndexOf(hits[i]) + 1, events.IndexOf(retracted[i]), "follows its ElementHit");
            }
        }

        // D44: the nest is the last Cell and takes a hit; that hit emits ElementRemoved only, never a length of 0.
        [Test]
        public void Step_HitOnNestWhenOnlyCellLeft_SnakeRemovedWithElementRemovedOnly()
        {
            var sim = new Sim(StraightSnake(), Config);
            var result = Run(sim, GreedyFront, MaxTicks);

            var hits = OfType<ElementHit>(result.Events);
            var last = hits[hits.Count - 1];
            Assert.AreEqual(new Coord(0, 0), last.Cell, "the nest");
            Assert.AreEqual(0, last.HitsLeft);
            Assert.AreEqual(new ElementRemoved(last.Tick, 0), result.Events[result.Events.IndexOf(last) + 1]);
            foreach (var retracted in OfType<SnakeRetracted>(result.Events))
            {
                Assert.Greater(retracted.NewLength, 0);
            }

            Assert.IsTrue(sim.State.BoardView.IsElementRemoved(0));
            Assert.AreEqual(0, sim.State.BoardView.SnakeLength(0));
            Assert.AreEqual(1, OfType<Won>(result.Events).Count, "I3: all Ammo spent, Board clear");
        }

        // D44: freed Cells are empty at once; the Cells still in the Snake stay occupied by it.
        [Test]
        public void Step_AfterRetractions_FreedCellsEmptyRestOccupiedBySnake()
        {
            var sim = new Sim(StraightSnake(), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));

            StepUntil(sim, s => s.BoardView.SnakeLength(0) == 7, MaxTicks);

            var board = sim.State.BoardView;
            for (var x = 0; x < 10; x++)
            {
                var occupant = board.Occupant(x, 0);
                if (x < 7)
                {
                    Assert.AreEqual(CellOccupant.Element(0), occupant, "still Snake at " + x);
                }
                else
                {
                    Assert.AreEqual(CellOccupant.Empty, occupant, "freed at " + x);
                }
            }

            Assert.AreEqual(3, ElementRules.SnakeHeadIndex(board.Elements[0], 7));
        }

        // D44: a Snake blocks other Colors' rays like a Door: a B Shooter on the bottom edge meets the A Snake in every
        // column and spends nothing; its first hit is the B Cube (9, 0) from the right edge.
        [Test]
        public void Step_OtherColorShooter_RaysStopAtSnakeNoAmmoSpent()
        {
            var cubes = Level(new[] { "BBBBBBBBBB", ".........." }, new[] { "B10", "A10" });
            var level = WithElements(cubes, Snake(0, ColorOf(cubes, 'A'),
                (9, 1), (8, 1), (7, 1), (6, 1), (5, 1), (4, 1), (3, 1), (2, 1), (1, 1), (0, 1)));
            var sim = new Sim(level, Config);
            var events = StepWith(sim, SimInput.LaunchFromQueue(0));

            events.AddRange(StepUntil(sim, s => s.Shooters[0].Location == ShooterLocation.Gone, MaxTicks));

            CollectionAssert.IsEmpty(OfType<ElementHit>(events));
            CollectionAssert.IsEmpty(OfType<SnakeRetracted>(events));
            var destroyed = OfType<CubeDestroyed>(events);
            Assert.AreEqual(10, destroyed.Count);
            Assert.AreEqual(new Coord(9, 0), destroyed[0].Cell);
            Assert.AreEqual(10, sim.State.BoardView.SnakeLength(0));
        }

        // D44, D35: the Cell the Snake frees counts for Key release in the same tick.
        [Test]
        public void Step_FreedHeadCellClearsKeyLine_KeyReleasedSameTick()
        {
            var sim = new Sim(HeadBlocksLine(true), Config);
            var events = StepWith(sim, SimInput.LaunchFromQueue(0));

            events.AddRange(StepUntil(sim, s => s.BoardView.SnakeLength(0) < 10, MaxTicks));

            var retracted = OfType<SnakeRetracted>(events);
            var released = OfType<KeyReleased>(events);
            Assert.AreEqual(1, retracted.Count);
            Assert.AreEqual(new Coord(2, 1), retracted[0].FreedCell, "the head bent out of the Key's row");
            Assert.AreEqual(new[] { new KeyReleased(retracted[0].Tick, 1, new Coord(1, 1)) }, released.ToArray());
            Assert.Less(events.IndexOf(retracted[0]), events.IndexOf(released[0]));
        }

        // D44, D39: the Cell the Snake frees counts for Surprise reveal in the same tick.
        [Test]
        public void Step_FreedHeadCellClearsSurpriseLine_RevealedSameTick()
        {
            var level = HeadBlocksLine(false);
            var sim = new Sim(level, Config);
            var events = StepWith(sim, SimInput.LaunchFromQueue(0));

            events.AddRange(StepUntil(sim, s => s.BoardView.SnakeLength(0) < 10, MaxTicks));

            var retracted = OfType<SnakeRetracted>(events);
            var revealed = OfType<SurpriseRevealed>(events);
            Assert.AreEqual(1, retracted.Count);
            Assert.AreEqual(new[] { new SurpriseRevealed(retracted[0].Tick, new Coord(1, 1), ColorOf(level, 'B')) }, revealed.ToArray());
            Assert.IsFalse(sim.State.BoardView.IsHidden(1, 1));
        }

        // D40, D44: Super Shooter removes only Cubes; the Snake of the chosen Color stays at full length and keeps its Ammo.
        [Test]
        public void UseSuperShooter_SnakeOfChosenColor_LeftInPlace()
        {
            var cubes = Level(new[] { "AAAAAAAAAA", ".........." }, new[] { "A10 A10" });
            var a = ColorOf(cubes, 'A');
            var level = WithElements(cubes, Snake(0, a, (0, 1), (1, 1), (2, 1), (3, 1), (4, 1), (5, 1), (6, 1), (7, 1), (8, 1), (9, 1)));
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.UseSuperShooter(a));

            Assert.AreEqual(10, OfType<CubeDestroyed>(events).Count);
            CollectionAssert.IsEmpty(OfType<ElementRemoved>(events));
            CollectionAssert.IsEmpty(OfType<ElementHit>(events));
            CollectionAssert.IsEmpty(OfType<SnakeRetracted>(events));
            Assert.IsFalse(sim.State.BoardView.IsElementRemoved(0));
            Assert.AreEqual(10, sim.State.BoardView.SnakeLength(0));
            Assert.AreEqual(10, sim.State.Queue.Front(0).Ammo, "the Snake's 10 hits keep their Ammo");
        }

        // Module 17 confirmation: a Snake on a ray is first occupied like any element, so exposure needs no special case.
        [Test]
        public void ExposureMap_DevSnake_SnakeFirstOnItsRaysIsExposed()
        {
            var level = DevSnake();
            var green = ColorOf(level, 'G');
            var sim = new Sim(level, Config);

            var exposure = ExposureMap.Compute(sim.State.BoardView);

            Assert.IsTrue(exposure.IsExposed(green));
            Assert.AreEqual(green, exposure.FirstColor(Edge.Top, 5), "the top run of the green Snake");
            Assert.AreEqual(green, exposure.FirstColor(Edge.Left, 6), "the left run of the green Snake");
            Assert.AreEqual(ColorOf(level, 'B'), exposure.FirstColor(Edge.Right, 9), "the blue Snake shields the picture's right side");
        }

        // Module 17 confirmation: with only the Snake's Color in play the stall check sees a possible hit.
        [Test]
        public void IsStalled_OnlySnakeColorExposed_False()
        {
            var sim = new Sim(StraightSnake(), Config);

            Assert.IsFalse(StallDetector.IsStalled(sim.State));
        }

        // D44: along every bend the Snake gives up its path in order, head first, down to the nest.
        [Test]
        public void Run_DevSnake_RetractsAlongItsPathHeadFirst()
        {
            var level = DevSnake();
            var sim = new Sim(level, Config);

            var result = Run(sim, GreedyFront, LevelSolver.DefaultMaxTicks(SimConfigData.Default));

            for (var id = 0; id < level.Elements.Count; id++)
            {
                var path = level.Elements[id].Cells;
                var freed = new List<Coord>();
                foreach (var retracted in OfType<SnakeRetracted>(result.Events))
                {
                    if (retracted.ElementId == id)
                    {
                        Assert.AreEqual(path.Count - 1 - freed.Count, retracted.NewLength);
                        freed.Add(retracted.FreedCell);
                    }
                }

                Assert.AreEqual(path.Count - 1, freed.Count, "element " + id);
                for (var i = 0; i < freed.Count; i++)
                {
                    Assert.AreEqual(path[i], freed[i], $"element {id} retraction {i}");
                }
            }

            Assert.AreEqual(1, OfType<Won>(result.Events).Count);
        }

        // Module 17 test level: valid, I1 holds, and every default policy wins with Ammo spent equal to Hit Demand (D21).
        [Test]
        public void Playable_DevSnake_AllDefaultPoliciesWinHitDemandMatches()
        {
            var level = DevSnake();
            CollectionAssert.IsEmpty(LevelSolver.Validate(level));
            Assert.AreEqual(2, level.Elements.Count);
            Assert.AreEqual(ElementType.Snake, level.Elements[0].Type);
            Assert.AreEqual(ElementType.Snake, level.Elements[1].Type);

            foreach (var policy in LevelSolver.DefaultPolicies())
            {
                var result = LevelSolver.Playable(level, Config, policy);

                Assert.AreEqual(PlayOutcome.Won, result.Outcome, policy.Name);
                Assert.IsTrue(result.HitDemandMatches, policy.Name);
            }
        }

        // I4: the same inputs give the same events, retractions included.
        [Test]
        public void Run_DevSnakeTwice_IdenticalEvents()
        {
            var first = Run(new Sim(DevSnake(), Config), GreedyFront, LevelSolver.DefaultMaxTicks(SimConfigData.Default));
            var second = Run(new Sim(DevSnake(), Config), Replay(first.Inputs), LevelSolver.DefaultMaxTicks(SimConfigData.Default));

            CollectionAssert.AreEqual(first.Events, second.Events);
            CollectionAssert.IsNotEmpty(OfType<SnakeRetracted>(first.Events));
        }
    }
}
