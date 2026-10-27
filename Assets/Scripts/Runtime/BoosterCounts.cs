using LoopBlast.Simulation;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The booster counts of the level in progress. A use is reserved when its
    /// input is sent and spent only when the simulation accepts it (its
    /// confirming event); a rejection releases the reservation. Every input
    /// gets exactly one of the two in the tick it is applied, so the shown
    /// count can never go below what is really left.
    /// </summary>
    public sealed class BoosterCounts
    {
        private readonly int[] counts = new int[BoosterKinds.Count];
        private readonly int[] inFlight = new int[BoosterKinds.Count];

        /// <summary>Starts a level: every count from <paramref name="initial"/>, nothing in flight.</summary>
        public void Reset(DevBoosterCounts initial)
        {
            for (var i = 0; i < counts.Length; i++)
            {
                counts[i] = initial.Get((BoosterKind)i);
                inFlight[i] = 0;
            }
        }

        /// <summary>Uses left that are not already sent; this is what the bar shows.</summary>
        public int Available(BoosterKind kind) => counts[(int)kind] - inFlight[(int)kind];

        /// <summary>Reserves one use of <paramref name="kind"/> before its input is sent; false when none is available.</summary>
        public bool TryReserve(BoosterKind kind)
        {
            if (Available(kind) <= 0)
            {
                return false;
            }

            inFlight[(int)kind]++;
            return true;
        }

        /// <summary>
        /// Spends on an accepting event, releases on a rejection of a booster
        /// input; ignores everything else. True when a count changed.
        /// </summary>
        public bool Handle(SimEvent simEvent)
        {
            var accepted = BoosterKinds.AcceptedBy(simEvent);
            if (accepted.HasValue && inFlight[(int)accepted.Value] > 0)
            {
                inFlight[(int)accepted.Value]--;
                counts[(int)accepted.Value]--;
                return true;
            }

            var rejected = BoosterKinds.RejectedBy(simEvent);
            if (rejected.HasValue && inFlight[(int)rejected.Value] > 0)
            {
                inFlight[(int)rejected.Value]--;
                return true;
            }

            return false;
        }
    }
}
