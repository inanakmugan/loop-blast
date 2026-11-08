using System;
using System.Collections.Generic;
using System.Text;
using LoopBlast.Core;

namespace LoopBlast.Solver
{
    /// <summary>
    /// The difficulty readout of one level: static metrics plus the recorded
    /// policy runs, rendered as plain text that the editor panel shows and the
    /// tests compare. The text is deterministic: palette order for Colors, run
    /// order as given, invariant culture, LF line endings, "-" for no value.
    /// </summary>
    public sealed class PressureReport
    {
        /// <summary>Start of the line printed for every run whose <see cref="PlayResult.HitDemandMatches"/> is false (D21).</summary>
        public const string HitDemandMismatchPrefix = "HIT DEMAND MISMATCH";

        private const string NoValue = "-";

        /// <summary>Written after the policy name of a baseline run (D63).</summary>
        public const string BaselineLabel = "baseline";

        /// <summary>The level the report is about.</summary>
        public LevelData Level { get; }

        /// <summary>Metrics from the Board and Queue alone.</summary>
        public StaticMetrics Static { get; }

        /// <summary>One result per policy, in the order the policies were given.</summary>
        public IReadOnlyList<PlayResult> Runs { get; }

        /// <summary>Bundles the parts; the runs are copied.</summary>
        public PressureReport(LevelData level, StaticMetrics staticMetrics, IReadOnlyList<PlayResult> runs)
        {
            Level = level ?? throw new ArgumentNullException(nameof(level));
            Static = staticMetrics ?? throw new ArgumentNullException(nameof(staticMetrics));
            if (runs == null)
            {
                throw new ArgumentNullException(nameof(runs));
            }

            var copy = new PlayResult[runs.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = runs[i] ?? throw new ArgumentException($"Run {i} is null.", nameof(runs));
            }

            Runs = Array.AsReadOnly(copy);
        }

        /// <summary>
        /// A header line, one line per Color, one line per run, then one
        /// <see cref="HitDemandMismatchPrefix"/> line per run that failed the D21
        /// cross-check; every line ends with LF.
        /// </summary>
        public string ToText()
        {
            var s = Static;
            var text = new StringBuilder();
            Line(text, FormattableString.Invariant(
                $"level {Level.Id} \"{Level.Name}\" size {s.Width}x{s.Height} cubes {s.TotalCubes} colors {s.ColorCount} queue {s.QueueColumns} hidden {s.HiddenCount} links {s.LinkCount} trays {s.TrayCount} slots {s.SlotCount}"));

            foreach (var c in s.Colors)
            {
                Line(text, FormattableString.Invariant(
                    $"color {c.Color.Value} {c.Name} cubes {c.CubeCount} ammo {c.AmmoTotal} shooters {c.ShooterCount} exposed {c.ExposedAtStart} free {c.FreeCubes} depth {c.LayerDepth} maxDepth {c.MaxLayerDepth} frontAmmo {c.FrontAmmo} trapped {c.TrappedRemainder} trappedDepth {c.TrappedDepth}"));
            }

            foreach (var r in Runs)
            {
                var finale = r.FinaleTick.HasValue ? FormattableString.Invariant($"{r.FinaleTick.Value}") : NoValue;
                var loss = r.LossReason.HasValue ? r.LossReason.Value.ToString() : NoValue;
                // D63: a baseline run is labelled, and its Timeout reads "baseline timeout".
                var name = r.IsBaseline ? r.PolicyName + " " + BaselineLabel : r.PolicyName;
                Line(text, FormattableString.Invariant(
                    $"run {name} outcome {r.OutcomeText} ticks {r.Ticks} finale {finale} parks {r.Parks} maxSlots {r.MaxSlotsUsed} minTrays {r.MinFreeTrays} stallChecks {r.StallChecks} loss {loss}"));
            }

            foreach (var r in Runs)
            {
                if (!r.HitDemandMatches)
                {
                    Line(text, FormattableString.Invariant(
                        $"{HitDemandMismatchPrefix} run {r.PolicyName} hits {r.Hits} demand {HitDemand.Total(Level)}"));
                }
            }

            return text.ToString();
        }

        private static void Line(StringBuilder text, string line) => text.Append(line).Append('\n');
    }
}
