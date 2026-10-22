namespace LoopBlast.Simulation
{
    /// <summary>The level's lifecycle; Won and Lost are terminal.</summary>
    public enum SimPhase
    {
        /// <summary>Regular play: Shooters park at lap end.</summary>
        Normal,

        /// <summary>Exit closed, double speed, always ends in a win (MECHANICS section 8).</summary>
        Finale,

        /// <summary>The Board is empty.</summary>
        Won,

        /// <summary>The level ended in a loss; see <see cref="LossReason"/>.</summary>
        Lost
    }
}
