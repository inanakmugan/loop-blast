using System;
using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Simulation;

namespace LoopBlast.Solver
{
    /// <summary>
    /// The solver's front door: three separate questions with three APIs (D5),
    /// so "well formed", "playable by this policy" and "how hard" are never
    /// blurred. This is what the level editor's live panel calls.
    /// </summary>
    public static class LevelSolver
    {
        /// <summary>Tick budget per run: ten minutes at 60 ticks per second.</summary>
        public const int DefaultMaxTicks = 60 * 600;

        /// <summary>Structural and invariant errors; empty when the level is valid. Never throws for bad data.</summary>
        public static IReadOnlyList<ValidationError> Validate(LevelData level) => LevelValidator.Validate(level);

        /// <summary>Replays <paramref name="policy"/> once. Throws ArgumentException for an invalid level.</summary>
        public static PlayResult Playable(LevelData level, SimConfigData config, IPolicy policy, int maxTicks = DefaultMaxTicks) =>
            PlayRunner.Run(level, config, policy, maxTicks);

        /// <summary>
        /// Static metrics plus one run per policy (<see cref="DefaultPolicies"/>
        /// when null). Throws ArgumentException listing the validator codes when
        /// the level is invalid, so metrics are never computed for a broken level.
        /// </summary>
        public static PressureReport Pressure(
            LevelData level,
            SimConfigData config,
            IReadOnlyList<IPolicy> policies = null,
            int maxTicks = DefaultMaxTicks)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }

            var errors = Validate(level);
            if (errors.Count > 0)
            {
                var codes = new string[errors.Count];
                for (var i = 0; i < errors.Count; i++)
                {
                    codes[i] = errors[i].Code;
                }

                throw new ArgumentException(
                    $"Level '{level.Id}' is invalid; no pressure report: {string.Join(", ", codes)}.", nameof(level));
            }

            policies = policies ?? DefaultPolicies();
            var runs = new PlayResult[policies.Count];
            for (var i = 0; i < runs.Length; i++)
            {
                runs[i] = PlayRunner.Run(level, config, policies[i], maxTicks);
            }

            return new PressureReport(level, StaticMetrics.Compute(level), runs);
        }

        /// <summary>FrontFirst, GreedyExposed, Patient(2,1), Random(1), Random(2), Random(3); new instances on every call.</summary>
        public static IReadOnlyList<IPolicy> DefaultPolicies() => Array.AsReadOnly(new IPolicy[]
        {
            new FrontFirstPolicy(),
            new GreedyExposedPolicy(),
            new PatientPolicy(),
            new RandomPolicy(1),
            new RandomPolicy(2),
            new RandomPolicy(3)
        });
    }
}
