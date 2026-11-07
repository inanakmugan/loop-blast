using System.Linq;
using LoopBlast.Core;
using LoopBlast.EditorTools.LevelEditing;
using LoopBlast.Solver;
using NUnit.Framework;
using static LoopBlast.Tests.DraftFixtures;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    public sealed class LivePanelModelTests
    {
        private const double Debounce = LivePanelModel.DebounceSeconds;

        [Test]
        public void Observe_Level001_SolvableWithoutProblems()
        {
            var model = new LivePanelModel();

            model.Observe(1, LevelDraft.FromLevel(Level001()), 0);

            Assert.AreEqual(0, model.BuildProblems.Count);
            Assert.AreEqual(0, model.ValidatorLines.Count);
            Assert.IsNotNull(model.Level);
            Assert.IsTrue(model.IsSolvable);
        }

        // Module 28 follow-ups: readability warnings are listed beside a valid level, never as errors.
        [Test]
        public void Observe_DevBig40WithCountRule_WarningsButSolvable()
        {
            var model = new LivePanelModel(CountFitWarningsTests.Rule);

            model.Observe(1, LevelDraft.FromLevel(ShippedLevel("dev_big40")), 0);

            Assert.IsTrue(model.ChecksCounts);
            Assert.AreEqual(5, model.CountWarnings.Count);
            Assert.AreEqual(0, model.ValidatorLines.Count);
            Assert.IsTrue(model.IsSolvable);
        }

        // Without a rule (the window could not load the game's assets) the panel lists none.
        [Test]
        public void Observe_WithoutCountRule_NoWarnings()
        {
            var model = new LivePanelModel();

            model.Observe(1, LevelDraft.FromLevel(ShippedLevel("dev_big40")), 0);

            Assert.IsFalse(model.ChecksCounts);
            CollectionAssert.IsEmpty(model.CountWarnings);
        }

        [Test]
        public void Observe_DraftWithAmmoShortfall_ValidatorLineShowsTheI1Delta()
        {
            var model = new LivePanelModel();

            model.Observe(1, Draft("AAAAAAAAAA").WithQueue("A20"), 0);

            Assert.IsFalse(model.IsSolvable);
            var line = model.ValidatorLines.Single(l => l.StartsWith(LevelValidator.AmmoMismatch));
            StringAssert.Contains("delta", line);
            StringAssert.Contains("20 queue ammo but 10 hit demand", line);
        }

        [Test]
        public void Observe_Demand_HitDemandNextToQueueAmmoPerColor()
        {
            var model = new LivePanelModel();

            model.Observe(1, Draft("AAB", "C..").WithQueue("A10 B20", "C10"), 0);

            Assert.AreEqual(3, model.Demand.Count);
            Assert.AreEqual(("color1", (int?)2, 10), Values(model.Demand[A]));
            Assert.AreEqual(("color2", (int?)1, 20), Values(model.Demand[B]));
            Assert.AreEqual(("color3", (int?)1, 10), Values(model.Demand[C]));
        }

        // Module 18, D45: every Shooter of a Tube counts in the queue Ammo column (I1).
        [Test]
        public void Observe_Tube_QueueAmmoIncludesEveryMember()
        {
            var model = new LivePanelModel();

            model.Observe(1, Draft("AAB", "C..").WithQueue("A10+B20+A30", "C10"), 0);

            Assert.AreEqual(40, model.Demand[A].QueueAmmo);
            Assert.AreEqual(20, model.Demand[B].QueueAmmo);
            Assert.AreEqual(10, model.Demand[C].QueueAmmo);
        }

        // Module 10: the demand readout includes element Hit Demand, and element codes reach the validator lines.
        [Test]
        public void Observe_HardPixel_DemandIncludesItAndValidatorLinesShowElementCodes()
        {
            var draft = Draft("AA..").WithQueue("A10");
            ElementTools.Create(draft, LoopBlast.Core.ElementType.HardPixel, A, 2, 0, 3, 0, 8);
            ElementTools.SetHitCount(draft, 0, 0);
            var model = new LivePanelModel();

            model.Observe(1, draft, 0);

            Assert.AreEqual(2, model.Demand[A].HitDemand);
            StringAssert.StartsWith(LoopBlast.Core.LevelValidator.ElementHitCountInvalid, model.ValidatorLines[model.ValidatorLines.Count - 1]);
        }

        [Test]
        public void Observe_HardPixel_DemandAddsHitCount()
        {
            var draft = Draft("AA..").WithQueue("A10");
            ElementTools.Create(draft, LoopBlast.Core.ElementType.HardPixel, A, 2, 0, 3, 0, 8);
            var model = new LivePanelModel();

            model.Observe(1, draft, 0);

            Assert.AreEqual(10, model.Demand[A].HitDemand);
            Assert.AreEqual(10, model.Demand[A].QueueAmmo);
        }

        // Module 12: the "Keys N / Locks M" line, and the mismatch code in the validator lines.
        [Test]
        public void Observe_OneKeyTwoLocks_KeysLocksLineAndMismatchCode()
        {
            var draft = Draft("AAAAAAAAAA.").WithQueue("!A10");
            ElementTools.CreateKey(draft, 10, 0);
            QueueTools.Insert(draft, 0, 1, A, 10);
            QueueTools.SetLocked(draft, 0, 1, true);
            var model = new LivePanelModel();

            model.Observe(1, draft, 0);

            Assert.AreEqual(1, model.KeyCount);
            Assert.AreEqual(2, model.LockCount);
            Assert.AreEqual("Keys 1 / Locks 2", model.KeysAndLocksLine);
            Assert.IsTrue(model.ValidatorLines.Any(l => l.StartsWith(LevelValidator.KeyLockCountMismatch)));
        }

        [Test]
        public void Observe_DevKeys_ThreeKeysThreeLocksSolvable()
        {
            var model = new LivePanelModel();

            model.Observe(1, LevelDraft.FromLevel(DevKeys()), 0);

            Assert.AreEqual("Keys 3 / Locks 3", model.KeysAndLocksLine);
            Assert.IsTrue(model.IsSolvable, string.Join("\n", model.ValidatorLines));
        }

        // Module 25: the Hammers line shows Hammers against the Plank's count, like Keys / Locks; a mismatch shows as
        // HammerCountMismatch.
        [Test]
        public void Observe_PlankOfThreeTwoHammers_HammersLineMismatch()
        {
            var draft = Draft("AAAAAAAAAA", "BBBBBBBBBB").WithQueue("H A10", "B10 H");
            ElementTools.CreatePlank(draft, 0, 0, 9, 0, 3);
            var model = new LivePanelModel();

            model.Observe(1, draft, 0);

            Assert.IsTrue(model.HasHammersLine);
            Assert.AreEqual(2, model.HammerCount);
            Assert.AreEqual(3, model.PlankCount);
            Assert.IsFalse(model.AreHammersMatched);
            Assert.AreEqual("Hammers 2 / Plank count 3", model.HammersLine);
            Assert.IsTrue(model.ValidatorLines.Any(l => l.StartsWith(LevelValidator.HammerCountMismatch)));
        }

        [Test]
        public void Observe_DevPlanks_FourHammersPlankOfFourSolvable()
        {
            var model = new LivePanelModel();

            model.Observe(1, LevelDraft.FromLevel(DevPlanks()), 0);

            Assert.AreEqual("Hammers 4 / Plank count 4", model.HammersLine);
            Assert.IsTrue(model.AreHammersMatched);
            Assert.IsTrue(model.IsSolvable, string.Join("\n", model.ValidatorLines));
        }

        // Module 25: without a Plank or a Hammer the line is not shown; Hammers alone read "no Plank".
        [Test]
        public void Observe_NoPlankOrHammers_NoHammersLine()
        {
            var plain = new LivePanelModel();
            var hammersOnly = new LivePanelModel();

            plain.Observe(1, Draft("AB").WithQueue("A10", "B10"), 0);
            hammersOnly.Observe(1, Draft("AB").WithQueue("H A10", "B10"), 0);

            Assert.IsFalse(plain.HasHammersLine);
            Assert.AreEqual("Hammers 1 / no Plank", hammersOnly.HammersLine);
        }

        // Module 25: Queue Generate does not place Hammers; after regenerating the line shows the mismatch.
        [Test]
        public void Observe_DevPlanksQueueRegenerated_HammersDropped()
        {
            var draft = LevelDraft.FromLevel(DevPlanks());
            var generated = QueueGenerator.Generate(draft, 3, QueueProfile.Mixed, 1, 0, 0);
            Assert.IsTrue(generated.Succeeded, generated.Error);
            QueueTools.SetColumns(draft, generated.Columns);
            var model = new LivePanelModel();

            model.Observe(1, draft, 0);

            Assert.AreEqual("Hammers 0 / Plank count 4", model.HammersLine);
            Assert.IsTrue(model.ValidatorLines.Any(l => l.StartsWith(LevelValidator.HammerCountMismatch)));
        }

        [Test]
        public void Observe_BoardIndexOutsidePalette_BuildProblemAndUnknownDemand()
        {
            var draft = Draft("AB").WithQueue("A10");
            draft.SetCell(1, 0, 8);
            var model = new LivePanelModel();

            model.Observe(1, draft, 0);

            Assert.AreEqual(1, model.BuildProblems.Count);
            Assert.IsNull(model.Level);
            Assert.AreEqual(0, model.ValidatorLines.Count);
            Assert.IsFalse(model.IsSolvable);
            Assert.IsNull(model.Demand[A].HitDemand);
            Assert.AreEqual(10, model.Demand[A].QueueAmmo);
        }

        [Test]
        public void Observe_SameVersionAgain_KeepsWhatItComputed()
        {
            var model = new LivePanelModel();
            model.Observe(1, LevelDraft.FromLevel(Level001()), 0);

            model.Observe(1, Draft("A").WithQueue("A20"), 5);

            Assert.IsTrue(model.IsSolvable);
            Assert.AreEqual(1, model.Version);
        }

        [Test]
        public void ShouldRunSolver_BeforeAndAfterTheDebounce_FalseThenTrue()
        {
            var model = Level001Model(version: 1, now: 10);

            Assert.IsFalse(model.ShouldRunSolver(10 + Debounce * 0.5, true));
            Assert.IsTrue(model.ShouldRunSolver(10 + Debounce * 1.5, true));
        }

        [Test]
        public void ShouldRunSolver_AutoOff_False()
        {
            var model = Level001Model(version: 1, now: 0);

            Assert.IsFalse(model.ShouldRunSolver(Debounce * 10, false));
        }

        [Test]
        public void ShouldRunSolver_NewVersion_RestartsTheDebounce()
        {
            var model = Level001Model(version: 1, now: 0);

            model.Observe(2, LevelDraft.FromLevel(Level001()), Debounce * 0.9);

            Assert.IsFalse(model.ShouldRunSolver(Debounce * 1.1, true));
            Assert.IsTrue(model.ShouldRunSolver(Debounce * 2.0, true));
        }

        [Test]
        public void ShouldRunSolver_DraftNotSolvable_False()
        {
            var model = new LivePanelModel();
            model.Observe(1, Draft("AAAAAAAAAA").WithQueue("A20"), 0);

            Assert.IsFalse(model.ShouldRunSolver(Debounce * 10, true));
        }

        [Test]
        public void ShouldRunSolver_AfterRunOrFailureForThisVersion_False()
        {
            var ran = Level001Model(version: 1, now: 0);
            var failed = Level001Model(version: 1, now: 0);

            ran.RecordRun(1, LevelSolver.Pressure(Level001(), Config, new IPolicy[] { new FrontFirstPolicy() }), 5);
            failed.RecordFailure(1, "boom", 5);

            Assert.IsFalse(ran.ShouldRunSolver(Debounce * 10, true));
            Assert.IsFalse(failed.ShouldRunSolver(Debounce * 10, true));
            Assert.AreEqual("boom", failed.LastResult.Error);
        }

        [Test]
        public void IsOutdated_ResultForAnOlderVersion_TrueUntilTheNextRun()
        {
            var model = Level001Model(version: 1, now: 0);
            var report = LevelSolver.Pressure(Level001(), Config, new IPolicy[] { new FrontFirstPolicy() });
            model.RecordRun(1, report, 5);

            Assert.IsFalse(model.IsOutdated);

            model.Observe(2, LevelDraft.FromLevel(Level001()), 1);

            Assert.IsTrue(model.IsOutdated);
            Assert.AreEqual(1, model.LastResult.Version);

            model.RecordRun(2, report, 5);

            Assert.IsFalse(model.IsOutdated);
        }

        [Test]
        public void IsOutdated_NoResultYet_False()
        {
            Assert.IsFalse(Level001Model(version: 1, now: 0).IsOutdated);
        }

        [Test]
        public void SolverResult_ElapsedAboveThreshold_IsSlow()
        {
            var model = Level001Model(version: 1, now: 0);

            model.RecordFailure(1, "x", LivePanelModel.SlowRunMilliseconds + 1);

            Assert.IsTrue(model.LastResult.IsSlow);

            model.RecordFailure(1, "x", LivePanelModel.SlowRunMilliseconds);

            Assert.IsFalse(model.LastResult.IsSlow);
        }

        [Test]
        public void RowsOf_Level001DefaultPolicies_HeaderColorsAndOneWonRowPerRun()
        {
            var report = LevelSolver.Pressure(Level001(), Config);

            var rows = LivePanelModel.RowsOf(report);

            Assert.AreEqual(1 + 2 + report.Runs.Count, rows.Count);
            Assert.AreEqual(SolverRowKind.Header, rows[0].Kind);
            Assert.AreEqual(SolverRowKind.Color, rows[1].Kind);
            Assert.AreEqual(SolverRowKind.Color, rows[2].Kind);
            for (var i = 0; i < report.Runs.Count; i++)
            {
                Assert.AreEqual(SolverRowKind.RunWon, rows[3 + i].Kind, rows[3 + i].Text);
            }

            CollectionAssert.AreEqual(report.ToText().TrimEnd('\n').Split('\n'), rows.Select(r => r.Text).ToArray());
        }

        [Test]
        public void RowsOf_LostRun_RunFailedRowWithLossReason()
        {
            var report = LevelSolver.Pressure(RingLevel(trays: 1, slots: 1), Config, new IPolicy[] { new FrontFirstPolicy() });

            var rows = LivePanelModel.RowsOf(report);

            var run = rows.Last();
            Assert.AreEqual(SolverRowKind.RunFailed, run.Kind);
            StringAssert.EndsWith(" loss Stall", run.Text);
        }

        // D21: a HIT DEMAND MISMATCH line is its own row kind, shown in red.
        [Test]
        public void RowsOf_HitDemandMismatch_MismatchRowLast()
        {
            var level = TinyLevel();
            var real = PlayRunner.Run(level, Config, new FrontFirstPolicy(), 1000);
            var broken = WithHits(real, real.Hits - 1);
            var report = new PressureReport(level, StaticMetrics.Compute(level), new[] { real, broken });

            var rows = LivePanelModel.RowsOf(report);

            Assert.AreEqual(SolverRowKind.Mismatch, rows.Last().Kind);
            StringAssert.StartsWith(PressureReport.HitDemandMismatchPrefix, rows.Last().Text);
            Assert.AreEqual(1, rows.Count(r => r.Kind == SolverRowKind.Mismatch));
            Assert.AreEqual(2, rows.Count(r => r.Kind == SolverRowKind.RunWon));
        }

        [Test]
        public void RecordRun_Level001DefaultPolicies_KeepsReportAllWon()
        {
            var model = Level001Model(version: 1, now: 0);
            var report = LevelSolver.Pressure(Level001(), Config);

            model.RecordRun(1, report, 5);

            Assert.AreSame(report, model.LastResult.Report);
            Assert.AreEqual(report.Runs.Count, model.LastResult.RunCount);
            Assert.AreEqual(report.Runs.Count, model.LastResult.WonRuns);
            Assert.AreEqual(SolverVerdict.AllWon, model.LastResult.Verdict);
        }

        [Test]
        public void RecordRun_OneWonOneLost_SomeLost()
        {
            var level = TinyLevel();
            var won = PlayRunner.Run(level, Config, new FrontFirstPolicy(), 1000);
            var lost = LevelSolver.Pressure(RingLevel(trays: 1, slots: 1), Config, new IPolicy[] { new FrontFirstPolicy() }).Runs[0];
            var model = Level001Model(version: 1, now: 0);

            model.RecordRun(1, new PressureReport(level, StaticMetrics.Compute(level), new[] { won, lost }), 5);

            Assert.AreEqual(1, model.LastResult.WonRuns);
            Assert.AreEqual(SolverVerdict.SomeLost, model.LastResult.Verdict);
        }

        [Test]
        public void RecordRun_EveryRunLost_NoneWon()
        {
            var model = Level001Model(version: 1, now: 0);
            var report = LevelSolver.Pressure(RingLevel(trays: 1, slots: 1), Config, new IPolicy[] { new FrontFirstPolicy() });

            model.RecordRun(1, report, 5);

            Assert.AreEqual(0, model.LastResult.WonRuns);
            Assert.AreEqual(SolverVerdict.NoneWon, model.LastResult.Verdict);
        }

        [Test]
        public void RecordFailure_Always_NoReportNoRunsNoneWon()
        {
            var model = Level001Model(version: 1, now: 0);

            model.RecordFailure(1, "boom", 5);

            Assert.IsNull(model.LastResult.Report);
            Assert.AreEqual(0, model.LastResult.RunCount);
            Assert.AreEqual(SolverVerdict.NoneWon, model.LastResult.Verdict);
        }

        private static LivePanelModel Level001Model(int version, double now)
        {
            var model = new LivePanelModel();
            model.Observe(version, LevelDraft.FromLevel(Level001()), now);
            return model;
        }

        private static (string, int?, int) Values(DemandRow row) => (row.Name, row.HitDemand, row.QueueAmmo);

        // A copy of a real run with its hit count replaced and the D21 cross-check failed.
        private static PlayResult WithHits(PlayResult r, int hits) => new PlayResult(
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
            false,
            r.Inputs,
            r.Events);
    }
}
