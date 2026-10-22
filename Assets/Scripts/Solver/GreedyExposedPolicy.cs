using System;
using System.Collections.Generic;
using LoopBlast.Simulation;

namespace LoopBlast.Solver
{
    /// <summary>
    /// A player who looks at the Board: launches the candidate whose Color has
    /// the most exposed Cubes right now, parked before Queue on ties. When
    /// every candidate is blind it launches the leftmost front group only if
    /// the Slots could absorb its return (or in Finale, where nothing parks).
    /// </summary>
    public sealed class GreedyExposedPolicy : IPolicy
    {
        /// <summary>Fewest free Slots for a blind launch outside Finale, so a parked return cannot overflow at once.</summary>
        public const int BlindLaunchMinFreeSlots = 2;

        private readonly PolicyCandidates candidates = new PolicyCandidates();

        /// <inheritdoc />
        public string Name => "GreedyExposed";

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

            candidates.Collect(state, true);
            var best = candidates.BestExposed();
            if (best >= 0)
            {
                return PolicyCandidates.Tap(candidates.List[best].Input);
            }

            var blind = candidates.LeftmostQueue();
            if (blind < 0)
            {
                return PolicyCandidates.NoInputs;
            }

            var candidate = candidates.List[blind];
            var isAllowed = state.Phase == SimPhase.Finale
                || state.FreeSlots >= Math.Max(BlindLaunchMinFreeSlots, candidate.MemberCount);
            return isAllowed ? PolicyCandidates.Tap(candidate.Input) : PolicyCandidates.NoInputs;
        }
    }
}
