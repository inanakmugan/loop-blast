using System;
using System.Collections.Generic;
using System.Globalization;
using LoopBlast.Core;
using LoopBlast.Simulation;

namespace LoopBlast.Solver
{
    /// <summary>Runs the difficulty measure; see <see cref="DifficultyReport"/> for what each number means.</summary>
    public static class DifficultyMeasure
    {
        /// <summary>
        /// One clean Lookahead run, one GreedyExposed run, one clean
        /// continuation per first-decision option and <see cref="DifficultySettings.SlipRuns"/>
        /// slip runs (seeds 1..SlipRuns). Throws ArgumentException listing the
        /// validator codes for an invalid level. Deterministic.
        /// </summary>
        public static DifficultyReport Measure(LevelData level, SimConfigData config, DifficultySettings settings = null)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }

            settings = settings ?? DifficultySettings.Default;
            var errors = LevelSolver.Validate(level);
            if (errors.Count > 0)
            {
                var codes = new string[errors.Count];
                for (var i = 0; i < errors.Count; i++)
                {
                    codes[i] = errors[i].Code;
                }

                throw new ArgumentException(
                    $"Level '{level.Id}' is invalid; no difficulty report: {string.Join(", ", codes)}.", nameof(level));
            }

            var policy = new LookaheadPolicy(level, config, settings.Lookahead);
            var clean = PlayRunner.Run(level, config, policy, settings.MaxTicksFor(config));
            var decisions = new List<LookaheadDecision>(policy.Decisions).AsReadOnly();
            var greedy = PlayRunner.Run(level, config, new GreedyExposedPolicy(), settings.MaxTicksFor(config));

            var firstOptions = decisions.Count == 0 ? 0 : decisions[0].OptionCount;
            var winningFirst = 0;
            for (var option = 0; option < firstOptions; option++)
            {
                var forced = new FirstMovePolicy(level, config, settings.Lookahead, decisions[0].Tick, option);
                if (PlayRunner.Run(level, config, forced, settings.MaxTicksFor(config)).Outcome == PlayOutcome.Won)
                {
                    winningFirst++;
                }
            }

            var slipWins = 0;
            for (var seed = 1; seed <= settings.SlipRuns; seed++)
            {
                var slipping = new LookaheadPolicy(level, config, settings.Lookahead.WithSlips(settings.SlipPercent, seed));
                if (PlayRunner.Run(level, config, slipping, settings.MaxTicksFor(config)).Outcome == PlayOutcome.Won)
                {
                    slipWins++;
                }
            }

            return new DifficultyReport(level, settings, clean, greedy, decisions, slipWins, winningFirst, firstOptions);
        }

        // Plays one fixed option at the clean run's first decision tick, Lookahead before and after it.
        private sealed class FirstMovePolicy : IPolicy
        {
            private readonly LookaheadPolicy lookahead;
            private readonly PolicyCandidates candidates = new PolicyCandidates();
            private readonly int tick;
            private readonly int option;

            public FirstMovePolicy(LevelData level, SimConfigData config, LookaheadSettings settings, int tick, int option)
            {
                lookahead = new LookaheadPolicy(level, config, settings);
                this.tick = tick;
                this.option = option;
            }

            public string Name => lookahead.Name + " first " + option.ToString(CultureInfo.InvariantCulture);

            public void Reset() => lookahead.Reset();

            public IReadOnlyList<SimInput> Decide(SimState state)
            {
                if (state.Tick != tick)
                {
                    return lookahead.Decide(state);
                }

                // Same option order as LookaheadPolicy: candidates in list order, waiting last.
                candidates.Collect(state, false);
                var input = option < candidates.List.Count ? candidates.List[option].Input : (SimInput?)null;
                return lookahead.Force(state, input);
            }
        }
    }
}
