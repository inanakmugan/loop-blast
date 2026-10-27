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
                new[] { "FrontFirst", "GreedyExposed", "Patient(2,1)", "Random(1)", "Random(2)", "Random(3)" },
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

        [Test]
        public void Pressure_DefaultPolicies_OneRunPerPolicyInOrder()
        {
            var report = LevelSolver.Pressure(Level001(), Config);

            Assert.AreEqual(6, report.Runs.Count);
            Assert.AreEqual("FrontFirst", report.Runs[0].PolicyName);
            Assert.AreEqual("Random(3)", report.Runs[5].PolicyName);
            Assert.AreEqual(2, report.Static.Colors.Count);
        }

        [Test]
        public void Playable_SameAsPlayRunner()
        {
            var level = Level001();

            var viaFacade = LevelSolver.Playable(level, Config, new GreedyExposedPolicy());
            var direct = PlayRunner.Run(level, Config, new GreedyExposedPolicy(), LevelSolver.DefaultMaxTicks);

            CollectionAssert.AreEqual(direct.Events, viaFacade.Events);
        }
    }
}
