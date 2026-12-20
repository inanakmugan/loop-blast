using System;
using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Simulation;
using LoopBlast.Solver;

namespace LoopBlast.EditorTools.Capture
{
    /// <summary>
    /// The fixed input list of the portfolio's play shots (Module 51): a headless run of the level under a seeded random
    /// policy, so the same level, config and seed give the same list on every run. The seed is chosen for a Finale that
    /// starts with much of the picture still standing, which the greedy policies do not reach.
    /// </summary>
    public sealed class PortfolioScript
    {
        private PortfolioScript(IReadOnlyList<(int Tick, SimInput Input)> inputs, int finaleTick, int wonTick)
        {
            Inputs = inputs;
            FinaleTick = finaleTick;
            WonTick = wonTick;
        }

        /// <summary>Every input with the tick it is applied at, sorted by tick.</summary>
        public IReadOnlyList<(int Tick, SimInput Input)> Inputs { get; }

        /// <summary>The tick the Finale starts.</summary>
        public int FinaleTick { get; }

        /// <summary>The tick the level is won.</summary>
        public int WonTick { get; }

        /// <summary>Records the list; false with the reason when the run does not win through a Finale.</summary>
        public static bool TryRecord(LevelData level, SimConfigData config, int policySeed, int policyPercent, out PortfolioScript script, out string error)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }

            var result = LevelSolver.Playable(level, config, new RandomPolicy(policySeed, policyPercent));
            if (result.WonTick == null || result.FinaleTick == null)
            {
                script = null;
                error = $"the recorded run of {level.Id} ends in {result.Outcome}, not in a win; change portfolioPolicySeed in the capture config";
                return false;
            }

            script = new PortfolioScript(result.Inputs, result.FinaleTick.Value, result.WonTick.Value);
            error = null;
            return true;
        }
    }
}
