using System.Collections.Generic;
using System.Globalization;
using System.Text;
using LoopBlast.Core;

namespace LoopBlast.Solver
{
    /// <summary>
    /// How hard a level is for a careful player, from <see cref="LookaheadPolicy"/>
    /// runs: whether the clean line wins, how often a careful player who
    /// sometimes picks a wrong option loses (the headline number), how many
    /// options lose at each decision, how many first moves still win, and how
    /// far the clean line beats GreedyExposed. Immutable.
    /// </summary>
    public sealed class DifficultyReport
    {
        /// <summary>The level measured.</summary>
        public LevelData Level { get; }

        /// <summary>The settings the measure ran with.</summary>
        public DifficultySettings Settings { get; }

        /// <summary>The clean Lookahead run (no slips).</summary>
        public PlayResult Clean { get; }

        /// <summary>The GreedyExposed run the gap is measured against.</summary>
        public PlayResult Greedy { get; }

        /// <summary>Decision points of the clean run.</summary>
        public IReadOnlyList<LookaheadDecision> Decisions { get; }

        /// <summary>Slip runs that ended Won, out of <see cref="DifficultySettings.SlipRuns"/>.</summary>
        public int SlipWins { get; }

        /// <summary>
        /// Percent of slip runs that did not win (0..100). The headline
        /// difficulty: the chance that a careful player who takes a random other
        /// option at <see cref="DifficultySettings.SlipPercent"/> of decisions loses.
        /// </summary>
        public int MistakeLossPercent { get; }

        /// <summary>Clean-run decisions where at most half the options survive the horizon (<see cref="LookaheadDecision.IsCritical"/>).</summary>
        public int CriticalDecisions { get; }

        /// <summary>Mean over clean-run decisions of the share of options that lose within the horizon, in percent (0..100).</summary>
        public int LosingOptionPercent { get; }

        /// <summary>Options at the first decision whose clean continuation wins.</summary>
        public int WinningFirstMoves { get; }

        /// <summary>Options at the first decision (legal taps plus waiting); 0 when the run had no decision.</summary>
        public int FirstMoveOptions { get; }

        internal DifficultyReport(
            LevelData level,
            DifficultySettings settings,
            PlayResult clean,
            PlayResult greedy,
            IReadOnlyList<LookaheadDecision> decisions,
            int slipWins,
            int winningFirstMoves,
            int firstMoveOptions)
        {
            Level = level;
            Settings = settings;
            Clean = clean;
            Greedy = greedy;
            Decisions = decisions;
            SlipWins = slipWins;
            WinningFirstMoves = winningFirstMoves;
            FirstMoveOptions = firstMoveOptions;
            MistakeLossPercent = settings.SlipRuns == 0 ? 0 : (settings.SlipRuns - slipWins) * 100 / settings.SlipRuns;

            var critical = 0;
            long losingShareSum = 0;
            for (var i = 0; i < decisions.Count; i++)
            {
                var d = decisions[i];
                if (d.IsCritical)
                {
                    critical++;
                }

                losingShareSum += (long)(d.OptionCount - d.SurvivingCount) * 100 / d.OptionCount;
            }

            CriticalDecisions = critical;
            LosingOptionPercent = decisions.Count == 0 ? 0 : (int)(losingShareSum / decisions.Count);
        }

        /// <summary>
        /// Plain text in the style of <see cref="PressureReport.ToText"/>: one
        /// line per group of numbers, invariant culture, LF endings.
        /// </summary>
        public string ToText()
        {
            var text = new StringBuilder();
            Line(text, "difficulty {0} lookahead {1} ticks {2} parks {3} maxSlots {4}",
                Level.Id, Clean.Outcome, Clean.Ticks, Clean.Parks, Clean.MaxSlotsUsed);
            Line(text, "mistakeLoss {0}% slips {1}% wins {2}/{3}",
                MistakeLossPercent, Settings.SlipPercent, SlipWins, Settings.SlipRuns);
            Line(text, "decisions {0} critical {1} losingOptions {2}%",
                Decisions.Count, CriticalDecisions, LosingOptionPercent);
            Line(text, "firstMoves winning {0}/{1}", WinningFirstMoves, FirstMoveOptions);
            Line(text, "greedy {0} ticks {1} parks {2} maxSlots {3}",
                Greedy.Outcome, Greedy.Ticks, Greedy.Parks, Greedy.MaxSlotsUsed);
            return text.ToString();
        }

        private static void Line(StringBuilder text, string format, params object[] args) =>
            text.Append(string.Format(CultureInfo.InvariantCulture, format, args)).Append('\n');
    }
}
