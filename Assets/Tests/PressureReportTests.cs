using System;
using LoopBlast.Solver;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    public sealed class PressureReportTests
    {
        private const string Level001FrontFirstText =
            "level level_001 \"First Picture\" size 16x15 cubes 180 colors 2 queue 2 hidden 0 links 0 trays 5 slots 5\n" +
            "color 0 pink cubes 90 ammo 90 shooters 3 exposed 29 free 90 depth 0 maxDepth 0 frontAmmo 40 trapped 0 trappedDepth 0\n" +
            "color 1 cyan cubes 90 ammo 90 shooters 3 exposed 29 free 90 depth 0 maxDepth 0 frontAmmo 40 trapped 0 trappedDepth 0\n" +
            "run FrontFirst baseline outcome Won ticks 416 finale 207 parks 0 maxSlots 0 minTrays 0 stallChecks 0 loss -\n";

        private static PressureReport Level001Report(params IPolicy[] policies) =>
            LevelSolver.Pressure(Level001(), Config, policies);

        [Test]
        public void ToText_Level001FrontFirst_MatchesGolden()
        {
            var text = Level001Report(new FrontFirstPolicy()).ToText();

            TestContext.WriteLine(text);
            Assert.AreEqual(Level001FrontFirstText, text);
        }

        [Test]
        public void ToText_TwoCalls_Identical()
        {
            var report = LevelSolver.Pressure(Level001(), Config);

            Assert.AreEqual(report.ToText(), report.ToText());
        }

        [Test]
        public void ToText_DefaultPolicies_OneLinePerColorAndRunWithLfOnly()
        {
            var report = LevelSolver.Pressure(Level001(), Config);
            var text = report.ToText();

            StringAssert.DoesNotContain("\r", text);
            StringAssert.EndsWith("\n", text);
            var lines = text.TrimEnd('\n').Split('\n');
            Assert.AreEqual(1 + 2 + 6, lines.Length);
            StringAssert.StartsWith("level ", lines[0]);
            StringAssert.StartsWith("color 0 pink ", lines[1]);
            StringAssert.StartsWith("color 1 cyan ", lines[2]);
            for (var i = 0; i < report.Runs.Count; i++)
            {
                StringAssert.StartsWith("run " + report.Runs[i].PolicyName + " ", lines[3 + i]);
            }
        }

        [Test]
        public void ToText_LostRun_ShowsLossReasonAndNoFinale()
        {
            var level = RingLevel(trays: 1, slots: 1);
            var report = LevelSolver.Pressure(level, Config, new IPolicy[] { new FrontFirstPolicy() });

            var runLine = report.ToText().TrimEnd('\n').Split('\n')[3];

            StringAssert.Contains(" outcome Lost ", runLine);
            StringAssert.Contains(" finale - ", runLine);
            StringAssert.EndsWith(" loss Stall", runLine);
        }

        // D21: a won run whose hits differ from the computed Hit Demand is
        // reported on its own line.
        [Test]
        public void ToText_HitDemandMismatch_PrintsMismatchLine()
        {
            var level = TinyLevel();
            var real = PlayRunner.Run(level, Config, new FrontFirstPolicy(), 1000);
            var broken = WithHits(real, real.Hits - 1, false);

            var text = new PressureReport(level, StaticMetrics.Compute(level), new[] { real, broken }).ToText();

            var lines = text.TrimEnd('\n').Split('\n');
            Assert.AreEqual(PressureReport.HitDemandMismatchPrefix + " run FrontFirst hits 9 demand 10", lines[lines.Length - 1]);
            Assert.AreEqual(1, Array.FindAll(lines, l => l.StartsWith(PressureReport.HitDemandMismatchPrefix)).Length);
        }

        [Test]
        public void ToText_AllRunsMatch_NoMismatchLine()
        {
            StringAssert.DoesNotContain(PressureReport.HitDemandMismatchPrefix, LevelSolver.Pressure(Level001(), Config).ToText());
        }

        // Test helper: a copy of a real run with its hit count replaced.
        private static PlayResult WithHits(PlayResult r, int hits, bool hitDemandMatches) => new PlayResult(
            r.PolicyName,
            r.Outcome,
            r.LossReason,
            r.Ticks,
            r.FinaleTick,
            r.WonTick,
            r.Parks,
            r.Launches,
            r.Relaunches,
            r.InputsRejected,
            r.MaxSlotsUsed,
            r.MinFreeTrays,
            r.TicksAtZeroTrays,
            r.TicksSlotsFull,
            r.StallChecks,
            hits,
            hitDemandMatches,
            r.Inputs,
            r.Events);

        [Test]
        public void Constructor_NullRun_Throws()
        {
            var level = Level001();

            Assert.Throws<ArgumentException>(() => new PressureReport(level, StaticMetrics.Compute(level), new PlayResult[] { null }));
        }
    }
}
