using System;
using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Runtime;
using LoopBlast.Solver;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>How a solver row is shown.</summary>
    public enum SolverRowKind
    {
        /// <summary>The report's level line.</summary>
        Header,

        /// <summary>Static metrics of one Color.</summary>
        Color,

        /// <summary>A policy run that won.</summary>
        RunWon,

        /// <summary>A policy run that was lost or timed out.</summary>
        RunFailed,

        /// <summary>A HIT DEMAND MISMATCH line (D21), shown in red.</summary>
        Mismatch
    }

    /// <summary>One line of the solver readout.</summary>
    public readonly struct SolverRow
    {
        /// <summary>What the line is about.</summary>
        public SolverRowKind Kind { get; }

        /// <summary>The line as PressureReport wrote it.</summary>
        public string Text { get; }

        /// <summary>Pairs a line with its kind.</summary>
        public SolverRow(SolverRowKind kind, string text)
        {
            Kind = kind;
            Text = text;
        }
    }

    /// <summary>One line of the demand readout: a Color's Hit Demand next to its queue Ammo.</summary>
    public readonly struct DemandRow
    {
        /// <summary>Palette name.</summary>
        public string Name { get; }

        /// <summary>Board Hit Demand of the Color, or null when the board does not build.</summary>
        public int? HitDemand { get; }

        /// <summary>Total queue Ammo of the Color.</summary>
        public int QueueAmmo { get; }

        /// <summary>Bundles the values.</summary>
        public DemandRow(string name, int? hitDemand, int queueAmmo)
        {
            Name = name;
            HitDemand = hitDemand;
            QueueAmmo = queueAmmo;
        }
    }

    /// <summary>How the policy runs of one solver result went, for the summary line's colour.</summary>
    public enum SolverVerdict
    {
        /// <summary>Every run won.</summary>
        AllWon,

        /// <summary>At least one run won and at least one did not.</summary>
        SomeLost,

        /// <summary>No run won, or there were no runs.</summary>
        NoneWon
    }

    /// <summary>The last solver run: the draft version it was computed for, its report or failure, and its duration.</summary>
    public sealed class SolverResult
    {
        /// <summary>Session version of the draft the solver ran on.</summary>
        public int Version { get; }

        /// <summary>The report the panel's tables are built from; null when the run failed.</summary>
        public PressureReport Report { get; }

        /// <summary>The report as rows; empty when the run failed.</summary>
        public IReadOnlyList<SolverRow> Rows { get; }

        /// <summary>Number of policy runs; 0 when the run failed.</summary>
        public int RunCount => Report?.Runs.Count ?? 0;

        /// <summary>Number of policy runs whose outcome is Won.</summary>
        public int WonRuns
        {
            get
            {
                var won = 0;
                if (Report != null)
                {
                    foreach (var run in Report.Runs)
                    {
                        if (run.Outcome == PlayOutcome.Won)
                        {
                            won++;
                        }
                    }
                }

                return won;
            }
        }

        /// <summary>All runs won, some lost, or none won (also when there are no runs).</summary>
        public SolverVerdict Verdict =>
            RunCount > 0 && WonRuns == RunCount ? SolverVerdict.AllWon : WonRuns > 0 ? SolverVerdict.SomeLost : SolverVerdict.NoneWon;

        /// <summary>Why the run failed, or null.</summary>
        public string Error { get; }

        /// <summary>Wall time of the run in milliseconds.</summary>
        public double ElapsedMilliseconds { get; }

        /// <summary>True when the run took longer than <see cref="LivePanelModel.SlowRunMilliseconds"/>.</summary>
        public bool IsSlow => ElapsedMilliseconds > LivePanelModel.SlowRunMilliseconds;

        internal SolverResult(int version, PressureReport report, IReadOnlyList<SolverRow> rows, string error, double elapsedMilliseconds)
        {
            Version = version;
            Report = report;
            Rows = rows;
            Error = error;
            ElapsedMilliseconds = elapsedMilliseconds;
        }
    }

    /// <summary>
    /// What the live panel shows for a draft version: build problems,
    /// validator lines, the demand readout, and the last solver result with
    /// the version it belongs to. It also decides when the debounced solver
    /// run is due. Times are passed in as seconds, so tests need no clock.
    /// </summary>
    public sealed class LivePanelModel
    {
        /// <summary>Quiet time after the last edit before the automatic solver run.</summary>
        public const double DebounceSeconds = 0.75;

        /// <summary>A solver run longer than this is flagged as slow in the panel.</summary>
        public const double SlowRunMilliseconds = 300;

        private static readonly IReadOnlyList<string> None = Array.AsReadOnly(new string[0]);

        private readonly CountFitRule? countRule;
        private int observedVersion = -1;
        private int attemptedVersion = -1;
        private double lastChangeTime;

        /// <summary>A panel without count warnings.</summary>
        public LivePanelModel()
        {
        }

        /// <summary>
        /// A panel that also lists the count warnings of <see cref="CountFitWarnings"/> under
        /// <paramref name="countRule"/>; null lists none (the window could not load the game's assets).
        /// </summary>
        public LivePanelModel(CountFitRule? countRule)
        {
            this.countRule = countRule;
        }

        /// <summary>True when the panel checks counts; false when the window had no rule to give it.</summary>
        public bool ChecksCounts => countRule.HasValue;

        /// <summary>Count warnings of the observed draft (Module 28 follow-up); never errors, and empty without a rule.</summary>
        public IReadOnlyList<string> CountWarnings { get; private set; } = None;

        /// <summary>The draft version last observed.</summary>
        public int Version => observedVersion;

        /// <summary>TryBuild problems of the observed draft; empty when it builds.</summary>
        public IReadOnlyList<string> BuildProblems { get; private set; } = None;

        /// <summary>Validator errors as "Code: Message" lines; empty when the draft does not build or is valid.</summary>
        public IReadOnlyList<string> ValidatorLines { get; private set; } = None;

        /// <summary>Hit Demand next to queue Ammo, one row per palette Color.</summary>
        public IReadOnlyList<DemandRow> Demand { get; private set; } = Array.AsReadOnly(new DemandRow[0]);

        /// <summary>Keys on the draft's board (D35).</summary>
        public int KeyCount { get; private set; }

        /// <summary>Locked Shooters in the draft's queue (D35).</summary>
        public int LockCount { get; private set; }

        /// <summary>The "Keys N / Locks M" line; the validator reports a difference as KeyLockCountMismatch.</summary>
        public string KeysAndLocksLine => $"Keys {KeyCount} / Locks {LockCount}";

        /// <summary>Hammers in the draft's queue (D56).</summary>
        public int HammerCount { get; private set; }

        /// <summary>The first Plank's count, or null when the draft has no Plank (D56).</summary>
        public int? PlankCount { get; private set; }

        /// <summary>True when the draft has a Plank or a Hammer, so the panel shows <see cref="HammersLine"/>.</summary>
        public bool HasHammersLine => HammerCount > 0 || PlankCount.HasValue;

        /// <summary>True when the Hammers match the Plank's count; the validator reports a difference as HammerCountMismatch.</summary>
        public bool AreHammersMatched => PlankCount.HasValue && HammerCount == PlankCount.Value;

        /// <summary>The "Hammers N / Plank count M" line (or "/ no Plank").</summary>
        public string HammersLine => PlankCount.HasValue ? $"Hammers {HammerCount} / Plank count {PlankCount.Value}" : $"Hammers {HammerCount} / no Plank";

        /// <summary>The built level, or null when the draft does not build.</summary>
        public LevelData Level { get; private set; }

        /// <summary>True when the draft builds and the validator finds nothing: the solver may run.</summary>
        public bool IsSolvable => Level != null && ValidatorLines.Count == 0;

        /// <summary>The last solver run, or null before the first one.</summary>
        public SolverResult LastResult { get; private set; }

        /// <summary>True when a result exists but was computed for another version.</summary>
        public bool IsOutdated => LastResult != null && LastResult.Version != observedVersion;

        /// <summary>
        /// Brings the panel up to <paramref name="version"/>. A new version
        /// recomputes everything and restarts the debounce at <paramref name="now"/>;
        /// the same version again does nothing.
        /// </summary>
        public void Observe(int version, LevelDraft draft, double now)
        {
            if (draft == null)
            {
                throw new ArgumentNullException(nameof(draft));
            }

            if (version == observedVersion)
            {
                return;
            }

            observedVersion = version;
            lastChangeTime = now;
            var build = draft.TryBuild();
            BuildProblems = build.Problems;
            Level = build.Level;
            ValidatorLines = build.Succeeded ? Lines(LevelValidator.Validate(build.Level)) : None;
            Demand = DemandOf(draft);
            CountKeysAndLocks(draft);
            CountWarnings = countRule.HasValue ? CountFitWarnings.For(draft, countRule.Value) : None;
        }

        private void CountKeysAndLocks(LevelDraft draft)
        {
            var keys = 0;
            int? plankCount = null;
            foreach (var element in draft.Elements)
            {
                if (element.Type == ElementType.Key)
                {
                    keys++;
                }
                else if (element.Type == ElementType.Plank && !plankCount.HasValue)
                {
                    plankCount = element.HitCount;
                }
            }

            var locks = 0;
            for (var c = 0; c < draft.ColumnCount; c++)
            {
                foreach (var shooter in draft.Column(c))
                {
                    // A Locked Hammer is HammerFlagsInvalid, not a Lock (D56).
                    if (shooter.IsLocked && !shooter.IsHammer)
                    {
                        locks++;
                    }
                }
            }

            KeyCount = keys;
            LockCount = locks;
            HammerCount = draft.HammerCount;
            PlankCount = plankCount;
        }

        /// <summary>
        /// True when the automatic run is due: <paramref name="isAuto"/> is on,
        /// the draft is solvable, this version has not been run or attempted,
        /// and <see cref="DebounceSeconds"/> have passed since it appeared.
        /// </summary>
        public bool ShouldRunSolver(double now, bool isAuto) =>
            isAuto && IsSolvable && attemptedVersion != observedVersion && now - lastChangeTime >= DebounceSeconds;

        /// <summary>Stores a finished run for <paramref name="version"/>.</summary>
        public void RecordRun(int version, PressureReport report, double elapsedMilliseconds)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            attemptedVersion = version;
            LastResult = new SolverResult(version, report, RowsOf(report), null, elapsedMilliseconds);
        }

        /// <summary>Stores a run for <paramref name="version"/> that failed with <paramref name="error"/>; it is not retried automatically.</summary>
        public void RecordFailure(int version, string error, double elapsedMilliseconds)
        {
            attemptedVersion = version;
            LastResult = new SolverResult(version, null, Array.AsReadOnly(new SolverRow[0]), error, elapsedMilliseconds);
        }

        /// <summary>
        /// The report text split into lines, each tagged with its kind: the
        /// header, one line per Color, one per run, then the mismatch lines, in
        /// the order <see cref="PressureReport.ToText"/> writes them.
        /// </summary>
        public static IReadOnlyList<SolverRow> RowsOf(PressureReport report)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            var lines = report.ToText().TrimEnd('\n').Split('\n');
            var colorCount = report.Static.Colors.Count;
            var rows = new SolverRow[lines.Length];
            for (var i = 0; i < lines.Length; i++)
            {
                rows[i] = new SolverRow(KindOf(report, i, colorCount, lines[i]), lines[i]);
            }

            return Array.AsReadOnly(rows);
        }

        private static SolverRowKind KindOf(PressureReport report, int line, int colorCount, string text)
        {
            if (text.StartsWith(PressureReport.HitDemandMismatchPrefix, StringComparison.Ordinal))
            {
                return SolverRowKind.Mismatch;
            }

            if (line == 0)
            {
                return SolverRowKind.Header;
            }

            if (line <= colorCount)
            {
                return SolverRowKind.Color;
            }

            var run = line - 1 - colorCount;
            return run < report.Runs.Count && report.Runs[run].Outcome == PlayOutcome.Won ? SolverRowKind.RunWon : SolverRowKind.RunFailed;
        }

        private static IReadOnlyList<string> Lines(IReadOnlyList<ValidationError> errors)
        {
            var lines = new string[errors.Count];
            for (var i = 0; i < lines.Length; i++)
            {
                lines[i] = errors[i].ToString();
            }

            return Array.AsReadOnly(lines);
        }

        private static IReadOnlyList<DemandRow> DemandOf(LevelDraft draft)
        {
            var paletteCount = draft.Palette.Count;
            int[] demand = null;
            if (draft.TryBuildBoard(out var board, out _) && draft.TryBuildElements(out var elements, out _))
            {
                demand = HitDemand.PerColor(board, elements, paletteCount);
            }

            var ammo = new int[paletteCount];
            for (var c = 0; c < draft.ColumnCount; c++)
            {
                foreach (var shooter in draft.Column(c))
                {
                    if (shooter.ColorIndex >= 0 && shooter.ColorIndex < paletteCount)
                    {
                        ammo[shooter.ColorIndex] += shooter.Ammo;
                    }

                    // Every Shooter of a Tube counts for I1 (D45); member 0 is the cell's own.
                    for (var k = 1; k < shooter.TubeMembers.Count; k++)
                    {
                        var member = shooter.TubeMembers[k];
                        if (member.ColorIndex >= 0 && member.ColorIndex < paletteCount)
                        {
                            ammo[member.ColorIndex] += member.Ammo;
                        }
                    }
                }
            }

            var rows = new DemandRow[paletteCount];
            for (var i = 0; i < paletteCount; i++)
            {
                rows[i] = new DemandRow(draft.Palette[i].Name, demand?[i], ammo[i]);
            }

            return Array.AsReadOnly(rows);
        }
    }
}
