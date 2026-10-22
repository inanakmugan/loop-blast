using System;
using System.Collections.Generic;
using System.Globalization;
using LoopBlast.Simulation;

namespace LoopBlast.Solver
{
    /// <summary>
    /// A careful player: picks like <see cref="GreedyExposedPolicy"/>, but
    /// waits out the park delay of a parked Shooter whose Color is exposed
    /// instead of spending a Tray elsewhere, and launches blind only with
    /// Slot and Tray headroom to spare.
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
            if (IsWaitingForParkDelay(state))
            {
                return PolicyCandidates.NoInputs;
            }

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

        // A parked Shooter with an exposed Color that is still inside its park delay.
        private bool IsWaitingForParkDelay(SimState state)
        {
            for (var slot = 0; slot < state.SlotCount; slot++)
            {
                var shooter = state.ParkedAt(slot);
                if (shooter != null
                    && state.Tick - shooter.ParkedAtTick < state.ParkDelayTicks
                    && candidates.ExposedCubes(shooter.Color) > 0)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
