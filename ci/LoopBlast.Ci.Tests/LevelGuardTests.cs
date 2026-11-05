using System.Collections.Generic;
using System.IO;
using System.Linq;
using LoopBlast.Core;
using LoopBlast.Serialization;
using LoopBlast.Simulation;
using LoopBlast.Solver;
using NUnit.Framework;

namespace LoopBlast.Ci.Tests
{
    /// <summary>
    /// Guards every shipped level: each level_*.json in Assets/Resources/Levels,
    /// found at run time, must validate without errors and be won by the
    /// LookaheadPolicy (the careful player of the D58 revision rules) with the
    /// Hit Demand cross-check (D21) holding. GreedyExposed and Patient are run
    /// and their outcomes recorded in the test output, but they may lose: a Hard
    /// level that Greedy loses and a careful player wins is the intended shape.
    /// Every failure names the level file. In the category
    /// <see cref="Category"/> so CI can run it without coverage instrumentation,
    /// which makes the Lookahead runs several times slower.
    /// </summary>
    [Category(Category)]
    public sealed class LevelGuardTests
    {
        /// <summary>The NUnit category the workflow filters on; keep in sync with .github/workflows/tests.yml.</summary>
        public const string Category = "LevelGuard";

        private static IEnumerable<string> ShippedLevels() =>
            Directory.GetFiles(RepoRoot.LevelsFolder, "level_*.json").Select(Path.GetFileName).OrderBy(name => name);

        private static IEnumerable<TestCaseData> LookaheadCases() =>
            ShippedLevels().Select(file => new TestCaseData(file)
                .SetName($"Playable_{Path.GetFileNameWithoutExtension(file)}_LookaheadWins"));

        private static IEnumerable<TestCaseData> RecordedCases()
        {
            foreach (var file in ShippedLevels())
            {
                var name = Path.GetFileNameWithoutExtension(file);
                yield return new TestCaseData(file, "GreedyExposed").SetName($"Playable_{name}_GreedyExposedRecorded");
                yield return new TestCaseData(file, "Patient").SetName($"Playable_{name}_PatientRecorded");
            }
        }

        private static LevelData Load(string file)
        {
            try
            {
                return LevelMapper.ToModel(LevelJson.Read(File.ReadAllText(Path.Combine(RepoRoot.LevelsFolder, file))));
            }
            catch (System.Exception exception)
            {
                Assert.Fail($"{file}: could not be loaded: {exception.Message}");
                return null;
            }
        }

        private static IPolicy RecordedPolicyNamed(string name) =>
            name == "GreedyExposed" ? new GreedyExposedPolicy() : (IPolicy)new PatientPolicy();

        [Test]
        public void ShippedLevels_Folder_HasAtLeastOne()
        {
            CollectionAssert.IsNotEmpty(ShippedLevels(), "No level_*.json found in " + RepoRoot.LevelsFolder);
        }

        [TestCaseSource(nameof(ShippedLevels))]
        public void Validate_ShippedLevel_NoErrors(string file)
        {
            var level = Load(file);

            var errors = LevelSolver.Validate(level);

            Assert.IsEmpty(errors, $"{file}: validator errors:\n" + string.Join("\n", errors.Select(error => error.ToString())));
        }

        [TestCaseSource(nameof(LookaheadCases))]
        public void Playable_ShippedLevel_LookaheadWinsWithHitDemandMatching(string file)
        {
            var level = Load(file);
            var policy = new LookaheadPolicy(level, SimConfigData.Default);

            var result = LevelSolver.Playable(level, SimConfigData.Default, policy);

            Assert.AreEqual(PlayOutcome.Won, result.Outcome,
                $"{file}: {result.PolicyName} ended {result.Outcome} ({result.LossReason?.ToString() ?? "no loss reason"}) "
                + $"at tick {result.Ticks}; lookahead budget exhausted: {policy.IsBudgetExhausted}.");
            Assert.IsTrue(result.HitDemandMatches,
                $"{file}: {result.PolicyName} won with {result.Hits} hits but Hit Demand is {HitDemand.Total(level)}.");
        }

        [TestCaseSource(nameof(RecordedCases))]
        public void Playable_ShippedLevel_SimplePolicyOutcomeRecorded(string file, string policyName)
        {
            var level = Load(file);

            var result = LevelSolver.Playable(level, SimConfigData.Default, RecordedPolicyNamed(policyName));

            TestContext.Out.WriteLine(
                $"{file}: {result.PolicyName} ended {result.Outcome} ({result.LossReason?.ToString() ?? "no loss reason"}) at tick {result.Ticks}.");
            if (result.Outcome == PlayOutcome.Won)
            {
                Assert.IsTrue(result.HitDemandMatches,
                    $"{file}: {result.PolicyName} won with {result.Hits} hits but Hit Demand is {HitDemand.Total(level)}.");
            }
        }
    }
}
