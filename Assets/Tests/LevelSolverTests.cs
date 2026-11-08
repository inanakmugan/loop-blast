using System;
using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Solver;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    public sealed class LevelSolverTests
    {
        private static IEnumerable<string> DefaultPolicyNames()
        {
            foreach (var policy in LevelSolver.DefaultPolicies())
            {
                yield return policy.Name;
            }
        }

        private static IPolicy PolicyNamed(string name)
        {
            foreach (var candidate in LevelSolver.DefaultPolicies())
            {
                if (candidate.Name == name)
                {
                    return candidate;
                }
            }

            throw new ArgumentException($"No default policy named {name}.", nameof(name));
        }

        // I1 broken: 10 A Cubes, 20 A Ammo.
        private static LevelData InvalidLevel() => Level(new[] { "AAAAAAAAAA" }, new[] { "A20" });

        [Test]
        public void Validate_InvalidLevel_ReturnsValidatorErrors()
        {
            var errors = LevelSolver.Validate(InvalidLevel());

            Assert.AreEqual(1, errors.Count);
            Assert.AreEqual(LevelValidator.AmmoMismatch, errors[0].Code);
        }

        [Test]
        public void Validate_Level001_NoErrors()
        {
            CollectionAssert.IsEmpty(LevelSolver.Validate(Level001()));
        }

        [Test]
        public void Pressure_InvalidLevel_ThrowsListingCodes()
        {
            var e = Assert.Throws<ArgumentException>(() => LevelSolver.Pressure(InvalidLevel(), Config));

            StringAssert.Contains(LevelValidator.AmmoMismatch, e.Message);
        }

        [Test]
        public void DefaultPolicies_SixDistinctNamesInSpecOrder()
        {
            var names = new List<string>();
            foreach (var policy in LevelSolver.DefaultPolicies())
            {
                names.Add(policy.Name);
            }

            CollectionAssert.AreEqual(
                new[] { "FrontFirst", "GreedyExposed", "Patient(2,1)", "Random(1,50%)", "Random(2,50%)", "Random(3,50%)" },
                names);
            CollectionAssert.AllItemsAreUnique(names);
        }

        [Test]
        public void DefaultPolicies_TwoCalls_NewInstances()
        {
            Assert.AreNotSame(LevelSolver.DefaultPolicies()[3], LevelSolver.DefaultPolicies()[3]);
        }

        // Solver acceptance (ARCHITECTURE section 9): Level 1 is Playable.
        [TestCaseSource(nameof(DefaultPolicyNames))]
        public void Playable_Level001_WonUnderEveryDefaultPolicy(string policyName)
        {
            IPolicy policy = null;
            foreach (var candidate in LevelSolver.DefaultPolicies())
            {
                if (candidate.Name == policyName)
                {
                    policy = candidate;
                }
            }

            var result = LevelSolver.Playable(Level001(), Config, policy);

            TestContext.WriteLine($"{result.PolicyName}: {result.Outcome} at tick {result.WonTick}, parks {result.Parks}");
            Assert.AreEqual(PlayOutcome.Won, result.Outcome);
        }

        // D21 cross-check: a won run spends exactly the computed Hit Demand.
        [TestCaseSource(nameof(DefaultPolicyNames))]
        public void Playable_Level001_HitDemandMatchesUnderEveryDefaultPolicy(string policyName)
        {
            var result = LevelSolver.Playable(Level001(), Config, PolicyNamed(policyName));

            Assert.AreEqual(PlayOutcome.Won, result.Outcome);
            Assert.AreEqual(180, result.Hits);
            Assert.IsTrue(result.HitDemandMatches);
        }

        // D21 cross-check on the D20 link test level.
        [TestCaseSource(nameof(DefaultPolicyNames))]
        public void Playable_DevLinks_HitDemandMatchesUnderEveryDefaultPolicy(string policyName)
        {
            var result = LevelSolver.Playable(DevLinks(), Config, PolicyNamed(policyName));

            TestContext.WriteLine($"{result.PolicyName}: {result.Outcome} at tick {result.WonTick}, hits {result.Hits}");
            Assert.IsTrue(result.HitDemandMatches);
        }

        [Test]
        public void Validate_DevLinks_NoErrors()
        {
            CollectionAssert.IsEmpty(LevelSolver.Validate(DevLinks()));
        }

        // Module 10: the Hard Pixel test level validates and is won with hits equal to its Hit Demand (D21).
        [Test]
        public void Validate_DevHard_NoErrors()
        {
            var level = DevHard();

            CollectionAssert.IsEmpty(LevelSolver.Validate(level));
            Assert.AreEqual(6, level.Elements.Count);
        }

        [TestCaseSource(nameof(DefaultPolicyNames))]
        public void Playable_DevHard_WonWithHitDemandMatchUnderEveryDefaultPolicy(string policyName)
        {
            var result = LevelSolver.Playable(DevHard(), Config, PolicyNamed(policyName));

            Assert.AreEqual(PlayOutcome.Won, result.Outcome);
            Assert.AreEqual(HitDemand.Total(DevHard()), result.Hits);
            Assert.IsTrue(result.HitDemandMatches);
        }

        // Module 12: the Key and Lock test level validates (three Keys, three Locks, none in front)
        // and is won with hits equal to its Hit Demand (Keys add 0).
        [Test]
        public void Validate_DevKeys_NoErrors()
        {
            var level = DevKeys();

            CollectionAssert.IsEmpty(LevelSolver.Validate(level));
            Assert.AreEqual(3, level.Elements.Count);
            var locks = 0;
            foreach (var cell in level.Queue.Cells)
            {
                if (cell.Shooter.IsLocked)
                {
                    locks++;
                    Assert.Greater(cell.Row, 0, "no Lock starts in the front row");
                }
            }

            Assert.AreEqual(3, locks);
        }

        [TestCaseSource(nameof(DefaultPolicyNames))]
        public void Playable_DevKeys_WonWithHitDemandMatchUnderEveryDefaultPolicy(string policyName)
        {
            var result = LevelSolver.Playable(DevKeys(), Config, PolicyNamed(policyName));

            Assert.AreEqual(PlayOutcome.Won, result.Outcome);
            Assert.AreEqual(HitDemand.Total(DevKeys()), result.Hits);
            Assert.IsTrue(result.HitDemandMatches);
        }

        // Module 13: the Door test level validates and is won with hits equal to its Hit Demand (Doors add their hit count).
        [Test]
        public void Validate_DevDoors_NoErrors()
        {
            var level = DevDoors();

            CollectionAssert.IsEmpty(LevelSolver.Validate(level));
            Assert.AreEqual(4, level.Elements.Count);
            foreach (var element in level.Elements)
            {
                Assert.AreEqual(ElementType.Door, element.Type);
            }
        }

        [TestCaseSource(nameof(DefaultPolicyNames))]
        public void Playable_DevDoors_WonWithHitDemandMatchUnderEveryDefaultPolicy(string policyName)
        {
            var result = LevelSolver.Playable(DevDoors(), Config, PolicyNamed(policyName));

            Assert.AreEqual(PlayOutcome.Won, result.Outcome);
            Assert.AreEqual(HitDemand.Total(DevDoors()), result.Hits);
            Assert.IsTrue(result.HitDemandMatches);
        }

        // Module 14: the Pipe test level validates: three Pipes of three Colors, two inside the picture, one outside.
        [Test]
        public void Validate_DevPipes_NoErrors()
        {
            var level = DevPipes();

            CollectionAssert.IsEmpty(LevelSolver.Validate(level));
            Assert.AreEqual(3, level.Elements.Count);
            var colors = new HashSet<ColorId>();
            foreach (var element in level.Elements)
            {
                Assert.AreEqual(ElementType.Pipe, element.Type);
                Assert.That(element.HitCount, Is.InRange(10, 20));
                colors.Add(element.Color.Value);
            }

            Assert.AreEqual(3, colors.Count);
        }

        // D21, D38: refilled Cubes destroyed again are hits, so the hits equal the Hit Demand including capacity.
        [TestCaseSource(nameof(DefaultPolicyNames))]
        public void Playable_DevPipes_WonWithHitDemandMatchUnderEveryDefaultPolicy(string policyName)
        {
            var result = LevelSolver.Playable(DevPipes(), Config, PolicyNamed(policyName));

            Assert.AreEqual(PlayOutcome.Won, result.Outcome);
            Assert.AreEqual(HitDemand.Total(DevPipes()), result.Hits);
            Assert.IsTrue(result.HitDemandMatches);
        }

        // Module 15: the Surprise test level validates: an inner picture of Surprise Cubes behind an outer ring,
        // plus one Surprise Cube free at the start.
        [Test]
        public void Validate_DevSurprise_NoErrors()
        {
            var level = DevSurprise();

            CollectionAssert.IsEmpty(LevelSolver.Validate(level));
            Assert.AreEqual(4, level.Palette.Count);
            Assert.AreEqual(65, level.Board.SurpriseCount);
            Assert.IsFalse(level.Board.IsSurprise(0, 0), "the outer ring is plain");
            Assert.IsTrue(level.Board.IsSurprise(3, 12), "free at the start");
        }

        // D39: every Surprise Cube is revealed before it is destroyed, and the hits equal the Hit Demand.
        [TestCaseSource(nameof(DefaultPolicyNames))]
        public void Playable_DevSurprise_WonWithHitDemandMatchUnderEveryDefaultPolicy(string policyName)
        {
            var level = DevSurprise();

            var result = LevelSolver.Playable(level, Config, PolicyNamed(policyName));

            Assert.AreEqual(PlayOutcome.Won, result.Outcome);
            Assert.IsTrue(result.HitDemandMatches);
            var revealed = new HashSet<Coord>();
            foreach (var simEvent in result.Events)
            {
                if (simEvent is LoopBlast.Simulation.SurpriseRevealed reveal)
                {
                    revealed.Add(reveal.Cell);
                }
                else if (simEvent is LoopBlast.Simulation.CubeDestroyed destroyed && level.Board.IsSurprise(destroyed.Cell.X, destroyed.Cell.Y))
                {
                    Assert.IsTrue(revealed.Contains(destroyed.Cell), $"{destroyed.Cell} destroyed while hidden");
                }
            }

            Assert.AreEqual(level.Board.SurpriseCount, revealed.Count);
        }

        // Module 15: the Wall test level validates: a region open from one direction, one open from two, and a
        // Key behind a gap in the Walls with its Lock.
        [Test]
        public void Validate_DevWalls_NoErrors()
        {
            var level = DevWalls();

            CollectionAssert.IsEmpty(LevelSolver.Validate(level));
            var walls = 0;
            var keys = 0;
            foreach (var element in level.Elements)
            {
                walls += element.Type == ElementType.Wall ? 1 : 0;
                keys += element.Type == ElementType.Key ? 1 : 0;
            }

            Assert.AreEqual(8, walls);
            Assert.AreEqual(1, keys);
        }

        // D39: Walls take no hits, so the hits equal the Hit Demand; the Key is released once the gap clears.
        [TestCaseSource(nameof(DefaultPolicyNames))]
        public void Playable_DevWalls_WonWithHitDemandMatchUnderEveryDefaultPolicy(string policyName)
        {
            var result = LevelSolver.Playable(DevWalls(), Config, PolicyNamed(policyName));

            Assert.AreEqual(PlayOutcome.Won, result.Outcome);
            Assert.AreEqual(HitDemand.Total(DevWalls()), result.Hits);
            Assert.IsTrue(result.HitDemandMatches);
            var keyReleased = 0;
            foreach (var simEvent in result.Events)
            {
                keyReleased += simEvent is LoopBlast.Simulation.KeyReleased ? 1 : 0;
            }

            Assert.AreEqual(1, keyReleased);
        }

        // Module 19: the Ice test level validates: two Ice Blocks of the same count over the picture's centre,
        // a Surprise Cube under the first, a mixed ring outside.
        [Test]
        public void Validate_DevIce_NoErrorsTwoIceSameCountSurpriseUnderOne()
        {
            var level = DevIce();

            CollectionAssert.IsEmpty(LevelSolver.Validate(level));
            var ice = new List<BoardElement>();
            foreach (var element in level.Elements)
            {
                if (element.Type == ElementType.Ice)
                {
                    ice.Add(element);
                }
            }

            Assert.AreEqual(2, ice.Count);
            Assert.AreEqual(ice[0].HitCount, ice[1].HitCount);
            Assert.AreEqual(1, level.Board.SurpriseCount);
            Assert.IsTrue(ice[0].Covers(new Coord(3, 4)) && level.Board.IsSurprise(3, 4));
        }

        // D42, D46: Ice takes no hits, so the hits equal the Hit Demand; both Ice Blocks break, together.
        [TestCaseSource(nameof(DefaultPolicyNames))]
        public void Playable_DevIce_WonWithHitDemandMatchUnderEveryDefaultPolicy(string policyName)
        {
            var result = LevelSolver.Playable(DevIce(), Config, PolicyNamed(policyName));

            Assert.AreEqual(PlayOutcome.Won, result.Outcome);
            Assert.AreEqual(HitDemand.Total(DevIce()), result.Hits);
            Assert.IsTrue(result.HitDemandMatches);
            var broken = new List<LoopBlast.Simulation.IceBroken>();
            foreach (var simEvent in result.Events)
            {
                if (simEvent is LoopBlast.Simulation.IceBroken iceBroken)
                {
                    broken.Add(iceBroken);
                }
            }

            Assert.AreEqual(2, broken.Count);
            Assert.AreEqual(broken[0].Tick, broken[1].Tick);
        }

        // Module 25: the Plank test level validates: one Plank of 4 over the centre, four Hammers in three columns at
        // depths 0 to 3 (two in a row), purple only under the Plank, a Surprise Cube under it.
        [Test]
        public void Validate_DevPlanks_NoErrorsPlankOfFourHammersAndColorOnlyUnderIt()
        {
            var level = DevPlanks();

            CollectionAssert.IsEmpty(LevelSolver.Validate(level));
            Assert.AreEqual(1, level.Elements.Count);
            var plank = level.Elements[0];
            Assert.AreEqual(ElementType.Plank, plank.Type);
            Assert.AreEqual(4, plank.HitCount);
            var hammerRows = new List<(int, int)>();
            foreach (var cell in level.Queue.Cells)
            {
                if (cell.IsHammer)
                {
                    hammerRows.Add((cell.Column, cell.Row));
                }
            }

            CollectionAssert.AreEqual(new[] { (0, 0), (1, 1), (1, 2), (2, 3) }, hammerRows);
            Assert.AreEqual(1, level.Board.SurpriseCount);
            Assert.IsTrue(plank.Covers(new Coord(5, 5)) && level.Board.IsSurprise(5, 5));
            var purple = new ColorId(3);
            for (var y = 0; y < level.Board.Height; y++)
            {
                for (var x = 0; x < level.Board.Width; x++)
                {
                    if (level.Board[x, y] == purple)
                    {
                        Assert.IsTrue(plank.Covers(new Coord(x, y)), $"purple at ({x}, {y}) is under the Plank");
                    }
                }
            }
        }

        // D56: the Plank takes no hits, so the hits equal the Hit Demand; every Hammer flies and the Plank breaks once.
        [TestCaseSource(nameof(DefaultPolicyNames))]
        public void Playable_DevPlanks_WonWithHitDemandMatchUnderEveryDefaultPolicy(string policyName)
        {
            var result = LevelSolver.Playable(DevPlanks(), Config, PolicyNamed(policyName));

            Assert.AreEqual(PlayOutcome.Won, result.Outcome);
            Assert.AreEqual(HitDemand.Total(DevPlanks()), result.Hits);
            Assert.IsTrue(result.HitDemandMatches);
            var hammers = 0;
            var broken = 0;
            foreach (var simEvent in result.Events)
            {
                hammers += simEvent is LoopBlast.Simulation.HammerLaunched ? 1 : 0;
                broken += simEvent is LoopBlast.Simulation.PlankBroken ? 1 : 0;
            }

            Assert.AreEqual(4, hammers);
            Assert.AreEqual(1, broken);
        }

        // Module 20: the Pipe chain test level validates: two corner Pipes, both starting green, with four and
        // three stages over a picture that holds every stage Colour.
        [Test]
        public void Validate_DevPipeChain_NoErrorsTwoChainsStartingWithOneColor()
        {
            var level = DevPipeChain();

            CollectionAssert.IsEmpty(LevelSolver.Validate(level));
            Assert.AreEqual(2, level.Elements.Count);
            Assert.AreEqual(4, level.Elements[0].Stages.Count);
            Assert.AreEqual(3, level.Elements[1].Stages.Count);
            Assert.AreEqual(level.Elements[0].Stages[0].Color, level.Elements[1].Stages[0].Color);
            foreach (var element in level.Elements)
            {
                Assert.AreEqual(ElementType.Pipe, element.Type);
                foreach (var stage in element.Stages)
                {
                    Assert.Greater(level.Board.CubeCount(stage.Color), 0, $"stage Colour {stage.Color} is on the picture");
                }
            }
        }

        // Module 20 spec: dev_pipe_chain is won under every default policy, with hits equal to its Hit Demand (D21),
        // and both Pipes change Colour and are removed on the way.
        [TestCaseSource(nameof(DefaultPolicyNames))]
        public void Playable_DevPipeChain_WonWithHitDemandMatchUnderEveryDefaultPolicy(string policyName)
        {
            var result = LevelSolver.Playable(DevPipeChain(), Config, PolicyNamed(policyName));

            TestContext.WriteLine($"{result.PolicyName}: {result.Outcome} at tick {result.WonTick}, hits {result.Hits}");
            Assert.AreEqual(PlayOutcome.Won, result.Outcome);
            Assert.AreEqual(HitDemand.Total(DevPipeChain()), result.Hits);
            Assert.IsTrue(result.HitDemandMatches);
            var stageChanges = 0;
            var removed = 0;
            foreach (var simEvent in result.Events)
            {
                if (simEvent is LoopBlast.Simulation.PipeStageChanged)
                {
                    stageChanges++;
                }
                else if (simEvent is LoopBlast.Simulation.ElementRemoved)
                {
                    removed++;
                }
            }

            Assert.AreEqual(5, stageChanges, "three changes on Pipe 0, two on Pipe 1");
            Assert.AreEqual(2, removed);
        }

        // Module 28 spec: dev_pipe_sizes validates, holds Pipes of 8, 5 and 3 Cells (the 3x3 a two-stage chain),
        // and every default policy wins it with hits equal to its Hit Demand (D21).
        [TestCaseSource(nameof(DefaultPolicyNames))]
        public void Playable_DevPipeSizes_ValidAndWonWithHitDemandMatchUnderEveryDefaultPolicy(string policyName)
        {
            var level = DevPipeSizes();
            CollectionAssert.IsEmpty(LevelValidator.Validate(level));
            var sides = new List<int>();
            foreach (var element in level.Elements)
            {
                Assert.AreEqual(ElementType.Pipe, element.Type);
                sides.Add(element.Width);
            }

            CollectionAssert.AreEqual(new[] { 8, 5, 3 }, sides);
            Assert.AreEqual(2, level.Elements[2].Stages.Count, "the 3x3 is a chain");

            var result = LevelSolver.Playable(level, Config, PolicyNamed(policyName));

            TestContext.WriteLine($"{result.PolicyName}: {result.Outcome} at tick {result.WonTick}, hits {result.Hits}");
            Assert.AreEqual(PlayOutcome.Won, result.Outcome);
            Assert.AreEqual(HitDemand.Total(level), result.Hits);
            Assert.IsTrue(result.HitDemandMatches);
        }

        // Module 20: the chain level leaves dev_pipes as it was: three one-stage Pipes of three Colours.
        [Test]
        public void DevPipes_AfterChains_StillThreeOneStagePipes()
        {
            foreach (var element in DevPipes().Elements)
            {
                Assert.AreEqual(1, element.Stages.Count);
                Assert.AreEqual(element.Color.Value, element.Stages[0].Color);
                Assert.AreEqual(element.HitCount, element.Stages[0].Capacity);
            }
        }

        // Module 18: the Tube test level validates: two Tubes of 5 and 4 Shooters, and a column with an
        // ordinary Shooter in front of a Tube of 4 and another behind it.
        [Test]
        public void Validate_DevTube_NoErrorsWithThreeTubes()
        {
            var level = DevTube();

            CollectionAssert.IsEmpty(LevelSolver.Validate(level));
            var tubeSizes = new List<int>();
            foreach (var cell in level.Queue.Cells)
            {
                if (cell.IsTube)
                {
                    tubeSizes.Add(cell.TubeContents.Count);
                }
            }

            CollectionAssert.AreEqual(new[] { 5, 4, 4 }, tubeSizes);
            Assert.IsFalse(level.Queue.Get(2, 0).Value.IsTube);
            Assert.IsTrue(level.Queue.Get(2, 1).Value.IsTube);
            Assert.IsFalse(level.Queue.Get(2, 2).Value.IsTube);
        }

        // D41: every Tube Shooter rides, so a win spends exactly the Hit Demand, and every Tube empties.
        [TestCaseSource(nameof(DefaultPolicyNames))]
        public void Playable_DevTube_WonWithHitDemandMatchUnderEveryDefaultPolicy(string policyName)
        {
            var result = LevelSolver.Playable(DevTube(), Config, PolicyNamed(policyName));

            TestContext.WriteLine($"{result.PolicyName}: {result.Outcome} at tick {result.WonTick}, hits {result.Hits}, parks {result.Parks}");
            Assert.AreEqual(PlayOutcome.Won, result.Outcome);
            Assert.AreEqual(HitDemand.Total(DevTube()), result.Hits);
            Assert.IsTrue(result.HitDemandMatches);
            var emptied = 0;
            foreach (var simEvent in result.Events)
            {
                emptied += simEvent is LoopBlast.Simulation.TubeAdvanced advanced && advanced.RemainingInside == 0 ? 1 : 0;
            }

            Assert.AreEqual(3, emptied, "each of the three Tubes shows its last Shooter once");
        }

        [Test]
        public void Pressure_DefaultPolicies_OneRunPerPolicyInOrder()
        {
            var report = LevelSolver.Pressure(Level001(), Config);

            Assert.AreEqual(6, report.Runs.Count);
            Assert.AreEqual("FrontFirst", report.Runs[0].PolicyName);
            Assert.AreEqual("Random(3,50%)", report.Runs[5].PolicyName);
            Assert.IsTrue(report.Runs[0].IsBaseline, "FrontFirst is the baseline (D63)");
            Assert.IsFalse(report.Runs[5].IsBaseline);
            Assert.AreEqual(2, report.Static.Colors.Count);
        }

        [Test]
        public void Playable_SameAsPlayRunner()
        {
            var level = Level001();

            var viaFacade = LevelSolver.Playable(level, Config, new GreedyExposedPolicy());
            var direct = PlayRunner.Run(level, Config, new GreedyExposedPolicy(), LevelSolver.DefaultMaxTicks(Config));

            CollectionAssert.AreEqual(direct.Events, viaFacade.Events);
        }

        // Module 24 spec: dev_perf is a dense 20x20 picture (at least 340 Cubes) with 6 Colours, 5 Queue columns,
        // one Pixel Pipe and two Hard Pixels, and it validates: I1 per Colour through the shared Hit Demand
        // function (D21) and Queue Ammo in multiples of 10 (I1a).
        [Test]
        public void DevPerf_Validates_DenseBoardWithPipeAndTwoHardPixels()
        {
            var level = DevPerf();

            CollectionAssert.IsEmpty(LevelSolver.Validate(level));
            Assert.AreEqual(20, level.Board.Width);
            Assert.AreEqual(20, level.Board.Height);
            Assert.AreEqual(6, level.Palette.Count);
            Assert.AreEqual(5, level.Queue.ColumnCount);
            var cubes = 0;
            for (var c = 0; c < level.Palette.Count; c++)
            {
                cubes += level.Board.CubeCount(new ColorId(c));
            }

            Assert.GreaterOrEqual(cubes, 340);
            var pipes = 0;
            var hardPixels = 0;
            foreach (var element in level.Elements)
            {
                pipes += element.Type == ElementType.Pipe ? 1 : 0;
                hardPixels += element.Type == ElementType.HardPixel ? 1 : 0;
            }

            Assert.AreEqual(1, pipes);
            Assert.AreEqual(2, hardPixels);
            var demand = HitDemand.PerColor(level);
            var ammo = new int[level.Palette.Count];
            foreach (var cell in level.Queue.Cells)
            {
                Assert.AreEqual(0, cell.Shooter.Ammo % 10, $"Queue Ammo at ({cell.Column}, {cell.Row}) is a multiple of 10 (I1a)");
                ammo[cell.Shooter.Color.Value] += cell.Shooter.Ammo;
            }

            CollectionAssert.AreEqual(demand, ammo, "Ammo per Colour equals Hit Demand per Colour (I1)");
        }

        // Module 24 spec: dev_perf plays to Won under Greedy (GreedyExposed), every hit accounted for (D21).
        // FrontFirst times out on it; the spec asks only for Greedy (plan answer 3).
        [Test]
        public void Playable_DevPerf_WonUnderGreedyWithHitDemandMatch()
        {
            var level = DevPerf();

            var result = LevelSolver.Playable(level, Config, new GreedyExposedPolicy());

            TestContext.WriteLine($"{result.PolicyName}: {result.Outcome} at tick {result.WonTick}, hits {result.Hits}");
            Assert.AreEqual(PlayOutcome.Won, result.Outcome);
            Assert.AreEqual(HitDemand.Total(level), result.Hits);
            Assert.IsTrue(result.HitDemandMatches);
        }
    }
}
