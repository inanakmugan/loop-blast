namespace LoopBlast.Simulation
{
    /// <summary>Why an input was ignored. Rejections never change state.</summary>
    public enum InputRejectReason
    {
        /// <summary>The Queue column is out of range or empty.</summary>
        NoFrontShooter,

        /// <summary>
        /// The front Shooter's link group fails the launch rule (D20, MECHANICS
        /// 5.2): some member is neither in its column's front row nor directly
        /// behind another member of the group in that column.
        /// </summary>
        GroupNotLaunchable,

        /// <summary>The group needs more free Trays than there are; a wait, never a loss.</summary>
        NotEnoughTrays,

        /// <summary>The Slot index is out of range or holds no Shooter.</summary>
        SlotEmpty,

        /// <summary>The parked Shooter is still inside its park delay.</summary>
        SlotNotReady,

        /// <summary>The level is already Won or Lost.</summary>
        PhaseNotAccepting
    }
}
