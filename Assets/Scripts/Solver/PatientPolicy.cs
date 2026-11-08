using System;
using System.Collections.Generic;
using System.Globalization;
using LoopBlast.Simulation;

namespace LoopBlast.Solver
{
    /// <summary>
    /// A careful player: picks like <see cref="GreedyExposedPolicy"/>, but
    /// launches blind (no Color of the group exposed) only with Slot and Tray
    /// headroom to spare: at least <see cref="MinFreeSlots"/> free Slots and
    /// more than <see cref="MinFreeTrays"/> Trays left after the launch.
    /// </summary>
    public sealed class PatientPolicy : IPolicy
    {
        private readonly PolicyCandidates candidates = new PolicyCandidates();

        /// <summary>A blind launch needs at least this many free Slots.</summary>
        public int MinFreeSlots { get; }

        /// <summary>A blind launch must leave strictly more than this many free Trays.</summary>
        public int MinFreeTrays { get; }

        /// <inheritdoc />
        public string Name { get; }

        /// <summary>Creates the policy; thresholds must not be negative.</summary>
        public PatientPolicy(int minFreeSlots = 2, int minFreeTrays = 1)
        {
            if (minFreeSlots < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(minFreeSlots), minFreeSlots, "Must not be negative.");
            }

            if (minFreeTrays < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(minFreeTrays), minFreeTrays, "Must not be negative.");
            }

            MinFreeSlots = minFreeSlots;
            MinFreeTrays = minFreeTrays;
            Name = string.Format(CultureInfo.InvariantCulture, "Patient({0},{1})", minFreeSlots, minFreeTrays);
        }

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
            var isAllowed = state.FreeSlots >= MinFreeSlots && state.FreeTrays - candidate.MemberCount > MinFreeTrays;
            return isAllowed ? PolicyCandidates.Tap(candidate.Input) : PolicyCandidates.NoInputs;
        }
    }
}
