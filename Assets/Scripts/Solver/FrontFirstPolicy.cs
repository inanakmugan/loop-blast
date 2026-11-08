using System.Collections.Generic;
using LoopBlast.Simulation;

namespace LoopBlast.Solver
{
    /// <summary>
    /// The baseline player from Module 02: at most one tap per tick, only when
    /// a Tray is free; relaunch the lowest relaunchable Slot, else launch the
    /// leftmost launchable front group that fits. It ignores the Board, so it
    /// shows how a level plays for someone who taps without looking. A baseline
    /// (D63): it cycles on some Hard levels, so its Timeouts are not level problems.
    /// </summary>
    public sealed class FrontFirstPolicy : IBaselinePolicy
    {
        private readonly PolicyCandidates candidates = new PolicyCandidates();

        /// <inheritdoc />
        public string Name => "FrontFirst";

        /// <inheritdoc />
        public void Reset()
        {
        }

        /// <inheritdoc />
        public IReadOnlyList<SimInput> Decide(SimState state)
        {
            if (!PolicyCandidates.IsAccepting(state) || state.FreeTrays == 0)
            {
                return PolicyCandidates.NoInputs;
            }

            candidates.Collect(state, false);
            return candidates.List.Count > 0
                ? PolicyCandidates.Tap(candidates.List[0].Input)
                : PolicyCandidates.NoInputs;
        }
    }
}
