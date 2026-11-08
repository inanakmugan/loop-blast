using System;

namespace LoopBlast.Solver
{
    /// <summary>What the difficulty measure runs: the Lookahead settings, the slip chance and how many slip runs.</summary>
    public sealed class DifficultySettings
    {
        /// <summary>Default <see cref="SlipPercent"/>: three decisions in ten go to a random other option.</summary>
        public const int DefaultSlipPercent = 30;

        /// <summary>Default <see cref="SlipRuns"/>: seeds 1 to 20, enough to separate 0%, 25% and 50%.</summary>
        public const int DefaultSlipRuns = 20;

        /// <summary>The settings the editor and tests use unless they say otherwise.</summary>
        public static DifficultySettings Default { get; } = new DifficultySettings();

        /// <summary>Settings of the clean run; slip runs use the same with slips added.</summary>
        public LookaheadSettings Lookahead { get; }

        /// <summary>Chance, 1..100, that a slip run takes a random other option at a decision.</summary>
        public int SlipPercent { get; }

        /// <summary>Number of slip runs, seeds 1..SlipRuns; 0 skips them.</summary>
        public int SlipRuns { get; }

        /// <summary>Tick budget of every run, or null for <see cref="LevelSolver.DefaultMaxTicks"/> of the config the measure runs with.</summary>
        public int? MaxTicks { get; }

        /// <summary>The tick budget of every run under <paramref name="config"/>.</summary>
        public int MaxTicksFor(LoopBlast.Simulation.SimConfigData config) => MaxTicks ?? LevelSolver.DefaultMaxTicks(config);

        /// <summary>Creates settings; the slip chance must be 1..100, the run count not negative, and the clean run must not slip.</summary>
        public DifficultySettings(
            LookaheadSettings lookahead = null,
            int slipPercent = DefaultSlipPercent,
            int slipRuns = DefaultSlipRuns,
            int? maxTicks = null)
        {
            if (slipPercent < 1 || slipPercent > 100)
            {
                throw new ArgumentOutOfRangeException(nameof(slipPercent), slipPercent, "Must be 1..100.");
            }

            if (slipRuns < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(slipRuns), slipRuns, "Must not be negative.");
            }

            if (maxTicks <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxTicks), maxTicks, "Must be positive.");
            }

            Lookahead = lookahead ?? LookaheadSettings.Default;
            if (Lookahead.SlipPercent != 0)
            {
                throw new ArgumentException("The clean run must not slip; pass Lookahead settings with SlipPercent 0.", nameof(lookahead));
            }

            SlipPercent = slipPercent;
            SlipRuns = slipRuns;
            MaxTicks = maxTicks;
        }
    }
}
