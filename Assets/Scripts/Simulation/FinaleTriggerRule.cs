namespace LoopBlast.Simulation
{
    /// <summary>
    /// Selects which condition switches the simulation into Finale
    /// (MECHANICS section 8). Configurable so the alternatives can be compared
    /// in play without code changes. Values are explicit because the SimConfig
    /// asset stores them as numbers.
    /// </summary>
    public enum FinaleTriggerRule
    {
        /// <summary>
        /// Finale starts when the remaining Shooters (Queue + Slots + Conveyor)
        /// number at most the Tray count. Verified reference behaviour, kept for
        /// comparison; superseded as the default by D19.
        /// </summary>
        RemainingAtMostTrays = 0,

        /// <summary>Finale starts when the Queue is empty. Kept for experiments.</summary>
        QueueEmpty = 1,

        /// <summary>
        /// Finale starts when the remaining Shooters (Queue + Slots + Conveyor)
        /// number at most the level's Slot count. The Loop Blast default (D19):
        /// Add Tray no longer pulls the Finale earlier.
        /// </summary>
        RemainingAtMostSlots = 2
    }
}
