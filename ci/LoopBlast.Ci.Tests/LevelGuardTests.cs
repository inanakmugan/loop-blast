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
    /// GreedyExposed and Patient policies with the Hit Demand cross-check (D21)
    /// holding. Every failure names the level file.
    /// </summary>
    public sealed class LevelGuardTests
    {
        private static IEnumerable<string> ShippedLevels() =>
            Directory.GetFiles(RepoRoot.LevelsFolder, "level_*.json").Select(Path.GetFileName).OrderBy(name => name);

        private static IEnumerable<TestCaseData> LevelsAndPolicies()
        {
            foreach (var file in ShippedLevels())
            {
                yield return new TestCaseData(file, "GreedyExposed").SetName($"Playable_{Path.GetFileNameWithoutExtension(file)}_GreedyExposedWins");
                yield return new TestCaseData(file, "Patient").SetName($"Playable_{Path.GetFileNameWithoutExtension(file)}_PatientWins");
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

        private static IPolicy PolicyNamed(string name) =>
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

        [TestCaseSource(nameof(LevelsAndPolicies))]
        public void Playable_ShippedLevel_WonWithHitDemandMatching(string file, string policyName)
        {
            var level = Load(file);

            var result = LevelSolver.Playable(level, SimConfigData.Default, PolicyNamed(policyName));

            Assert.AreEqual(PlayOutcome.Won, result.Outcome,
                $"{file}: {result.PolicyName} ended {result.Outcome} ({result.LossReason?.ToString() ?? "no loss reason"}) at tick {result.Ticks}.");
            Assert.IsTrue(result.HitDemandMatches,
                $"{file}: {result.PolicyName} won with {result.Hits} hits but Hit Demand is {HitDemand.Total(level)}.");
        }
    }
}
