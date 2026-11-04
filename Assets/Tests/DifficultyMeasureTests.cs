using System;
using LoopBlast.Core;
using LoopBlast.Solver;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    public sealed class DifficultyMeasureTests
    {
        // One row of ten A, one A10 Shooter: nothing to decide wrongly.
        private static LevelData TrivialLevel() => Level(new[] { "AAAAAAAAAA" }, new[] { "A10" });

        [Test]
        public void Measure_TrivialLevel_NoMistakeCanLose()
        {
            var report = DifficultyMeasure.Measure(TrivialLevel(), Config);

            Assert.AreEqual(PlayOutcome.Won, report.Clean.Outcome);
            Assert.AreEqual(0, report.MistakeLossPercent);
            Assert.AreEqual(0, report.CriticalDecisions);
            Assert.AreEqual(report.FirstMoveOptions, report.WinningFirstMoves);
        }

        // The measure orders a trivial level below a crafted trap (remainder trap with one Slot, MECHANICS 13).
        [Test]
        public void Measure_TrapLevel_HarderThanTrivial()
        {
            var trivial = DifficultyMeasure.Measure(TrivialLevel(), Config);
            var trap = DifficultyMeasure.Measure(LookaheadPolicyTests.TrapLevel(), Config);

            Assert.AreEqual(PlayOutcome.Won, trap.Clean.Outcome);
            Assert.Greater(trap.MistakeLossPercent, trivial.MistakeLossPercent);
            Assert.GreaterOrEqual(trap.LosingOptionPercent, trivial.LosingOptionPercent);
        }

        [Test]
        public void Measure_SameLevelTwice_SameText()
        {
            var level = LookaheadPolicyTests.TrapLevel();

            Assert.AreEqual(DifficultyMeasure.Measure(level, Config).ToText(), DifficultyMeasure.Measure(level, Config).ToText());
        }

        [Test]
        public void Measure_NoSlipRuns_ZeroMistakeLoss()
        {
            var report = DifficultyMeasure.Measure(LookaheadPolicyTests.TrapLevel(), Config, new DifficultySettings(slipRuns: 0));

            Assert.AreEqual(0, report.SlipWins);
            Assert.AreEqual(0, report.MistakeLossPercent);
        }

        [Test]
        public void Measure_InvalidLevel_ThrowsListingCodes()
        {
            var invalid = Level(new[] { "AAAAAAAAAA" }, new[] { "A20" });

            var e = Assert.Throws<ArgumentException>(() => DifficultyMeasure.Measure(invalid, Config));

            StringAssert.Contains(LevelValidator.AmmoMismatch, e.Message);
        }

        [Test]
        public void ToText_InvariantLines_LfEndings()
        {
            var text = DifficultyMeasure.Measure(TrivialLevel(), Config).ToText();

            StringAssert.StartsWith("difficulty sim_test lookahead Won", text);
            StringAssert.Contains("mistakeLoss 0% slips 30% wins 20/20\n", text);
            StringAssert.DoesNotContain("\r", text);
            Assert.AreEqual(5, text.Split('\n').Length - 1);
        }

        [Test]
        public void Settings_SlippingCleanRun_Throws()
        {
            Assert.Throws<ArgumentException>(() => new DifficultySettings(LookaheadSettings.Default.WithSlips(10, 1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DifficultySettings(slipPercent: 0));
        }
    }
}
