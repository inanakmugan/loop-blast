namespace LoopBlast.Simulation
{
    /// <summary>
    /// A Hammer in the air (D56): it left the Queue and lands on the Plank on
    /// <see cref="ArrivalTick"/>, when the Plank's count drops by 1. Immutable.
    /// </summary>
    public readonly struct HammerFlight
    {
        /// <summary>The Hammer's Queue entry id; the entry is no longer in the Queue.</summary>
        public int EntryId { get; }

        /// <summary>The tick it lands: departure tick + HammerFlightTicks.</summary>
        public int ArrivalTick { get; }

        /// <summary>Creates a flight.</summary>
        public HammerFlight(int entryId, int arrivalTick)
        {
            EntryId = entryId;
            ArrivalTick = arrivalTick;
        }
    }
}
