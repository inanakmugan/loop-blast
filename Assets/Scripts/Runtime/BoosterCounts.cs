using LoopBlast.Meta;
using LoopBlast.Simulation;
using LoopBlast.UI;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The booster counts of the level in progress. A use is reserved when its
    /// input is sent and spent only when the simulation accepts it (its
    /// confirming event); a rejection releases the reservation. Every input
    /// gets exactly one of the two in the tick it is applied, so the shown
    /// count can never go below what is really left. Module 32: a level starts
    /// from the strip's counts (the saved inventory or the development counts),
    /// and a purchase during the level sets a count anew.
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

        /// <summary>Starts a level: every count from <paramref name="strip"/>'s start counts, nothing in flight.</summary>
        public void Reset(BoosterStripPresenter strip)
        {
            for (var i = 0; i < counts.Length; i++)
            {
                counts[i] = strip.StartCount(BoosterKinds.IdOf((BoosterKind)i));
                inFlight[i] = 0;
            }
        }

        /// <summary>A purchase changed the inventory: <paramref name="kind"/> now has <paramref name="count"/> (uses in flight stay reserved).</summary>
        public void SetCount(BoosterKind kind, int count) => counts[(int)kind] = count < 0 ? 0 : count;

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
        public bool Handle(SimEvent simEvent) => Handle(simEvent, out _);

        /// <summary>
        /// As <see cref="Handle(SimEvent)"/>; <paramref name="spent"/> is the booster whose use the event
        /// confirmed (and spent here), else null.
        /// </summary>
        public bool Handle(SimEvent simEvent, out BoosterKind? spent)
        {
            spent = null;
            var accepted = BoosterKinds.AcceptedBy(simEvent);
            if (accepted.HasValue && inFlight[(int)accepted.Value] > 0)
            {
                inFlight[(int)accepted.Value]--;
                counts[(int)accepted.Value]--;
                spent = accepted;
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
