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
        PhaseNotAccepting,

        /// <summary>Add Tray: the Tray total is already <see cref="BoosterRules.MaxTrayCount"/>.</summary>
        TrayCapReached,

        /// <summary>Hand: no Queue entry at the given (column, row).</summary>
        NoQueueEntry,

        /// <summary>
        /// Launch from the Queue or Hand: the entry is under a Lock, also while a
        /// Key flies to it (D29, D35, D36). Nothing is spent.
        /// </summary>
        EntryLocked,

        /// <summary>Shuffle: fewer than <see cref="BoosterRules.MinShuffleMovable"/> entries can move.</summary>
        NotEnoughMovable,

        /// <summary>
        /// Super Shooter: the Color has no Cubes on the Board (or is not a palette
        /// Color). Elements of the Color alone do not qualify (D40).
        /// </summary>
        ColorNotOnBoard,

        /// <summary>Hand: the picked entry has 0 Ammo left after a Super Shooter (D40). Nothing is spent.</summary>
        EntryHasNoAmmo,

        /// <summary>
        /// Launch from the Queue: the column's front is a Hammer (D56), which
        /// leaves by itself; only possible on the tick a Hammer comes to the
        /// front behind another one.
        /// </summary>
        FrontIsHammer,

        /// <summary>Launch from the temporary Slot row: the index is out of range or the cell holds no Shooter (D25).</summary>
        TemporarySlotEmpty,

        /// <summary>Continue: the level is not Lost, so there is nothing to continue (D25).</summary>
        NotLost
    }
}
