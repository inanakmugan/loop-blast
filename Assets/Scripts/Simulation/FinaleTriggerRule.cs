namespace LoopBlast.Simulation
{
    /// <summary>
    /// Selects which condition switches the simulation into Finale
    /// (MECHANICS section 8). Configurable so the alternative can be compared
    /// in play without code changes.
    /// </summary>
    public enum FinaleTriggerRule
    {
        /// <summary>
        /// Finale starts when the remaining Shooters (Queue + Slots + Conveyor)
        /// number at most the Tray count. Verified reference behaviour; the default.
        /// </summary>
        RemainingAtMostTrays,

        /// <summary>Finale starts when the Queue is empty. Kept for experiments.</summary>
        QueueEmpty
    }
}
