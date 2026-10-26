using LoopBlast.Core;

namespace LoopBlast.Simulation
{
    /// <summary>
    /// Something the view must show, stamped with the tick it happened in. The
    /// event stream is the only channel from simulation to presentation, and its
    /// value equality is what the determinism tests compare.
    /// </summary>
    /// <param name="Tick">The tick during which the event happened.</param>
    public abstract record SimEvent(int Tick);

    /// <summary>A Shooter left the Queue or a Slot and took a Tray; it rides once its entry tick comes.</summary>
    /// <param name="Tick">Tick of the tap.</param>
    /// <param name="ShooterId">The launched Shooter.</param>
    /// <param name="GroupId">Its group; linked members share one.</param>
    /// <param name="Color">The Shooter's Color.</param>
    /// <param name="Ammo">Ammo at launch.</param>
    /// <param name="FromSlot">The Slot it left, or null when launched from the Queue.</param>
    public sealed record ShooterLaunched(int Tick, int ShooterId, int GroupId, ColorId Color, int Ammo, int? FromSlot) : SimEvent(Tick);

    /// <summary>
    /// A launched Shooter is now on the Conveyor: a leader at position 0, a linked
    /// follower exactly TrayGapUnits behind the member ahead of it.
    /// </summary>
    /// <param name="Tick">Tick of entry.</param>
    /// <param name="ShooterId">The entering Shooter.</param>
    public sealed record ShooterEntered(int Tick, int ShooterId) : SimEvent(Tick);

    /// <summary>A shot hit a Cube of the Shooter's Color; the projectile is visual only (I2).</summary>
    /// <param name="Tick">Tick of the shot.</param>
    /// <param name="ShooterId">The firing Shooter.</param>
    /// <param name="Cell">The destroyed Cube.</param>
    /// <param name="Color">Its Color.</param>
    /// <param name="AmmoLeft">The Shooter's Ammo after the shot.</param>
    public sealed record CubeDestroyed(int Tick, int ShooterId, Coord Cell, ColorId Color, int AmmoLeft) : SimEvent(Tick);

    /// <summary>A Shooter finished its lap with Ammo (or with a linked partner that has Ammo) and parked.</summary>
    /// <param name="Tick">Tick of parking.</param>
    /// <param name="ShooterId">The parked Shooter.</param>
    /// <param name="SlotIndex">Its Slot.</param>
    /// <param name="Ammo">Its remaining Ammo, shown above its head.</param>
    public sealed record ShooterParked(int Tick, int ShooterId, int SlotIndex, int Ammo) : SimEvent(Tick);

    /// <summary>
    /// A spent Shooter left the Conveyor and returned its Tray, on the tick of the
    /// hit that spent its group's last Ammo, wherever it was (an unlinked Shooter
    /// is a group of one).
    /// </summary>
    /// <param name="Tick">Tick of vanishing.</param>
    /// <param name="ShooterId">The vanished Shooter.</param>
    public sealed record ShooterVanished(int Tick, int ShooterId) : SimEvent(Tick);

    /// <summary>A parked Shooter moved left because Slots below it emptied.</summary>
    /// <param name="Tick">Tick of the shift.</param>
    /// <param name="FromIndex">Slot before the shift.</param>
    /// <param name="ToIndex">Slot after the shift.</param>
    /// <param name="ShooterId">The moved Shooter.</param>
    public sealed record SlotsShifted(int Tick, int FromIndex, int ToIndex, int ShooterId) : SimEvent(Tick);

    /// <summary>A Surprise Shooter reached the front row and shows its Color and Ammo (MECHANICS 5.1).</summary>
    /// <param name="Tick">Tick of the reveal.</param>
    /// <param name="Column">Queue column.</param>
    /// <param name="Row">Queue row.</param>
    /// <param name="Color">The revealed Color.</param>
    /// <param name="Ammo">The revealed Ammo.</param>
    public sealed record ShooterRevealed(int Tick, int Column, int Row, ColorId Color, int Ammo) : SimEvent(Tick);

    /// <summary>A Queue column moved up by one after its front Shooter launched.</summary>
    /// <param name="Tick">Tick of the launch.</param>
    /// <param name="Column">Queue column.</param>
    /// <param name="NewFrontIndex">Row of the new front cell; equal to the row count when the column is empty.</param>
    public sealed record QueueAdvanced(int Tick, int Column, int NewFrontIndex) : SimEvent(Tick);

    /// <summary>The Slots-full warning turned on or off (MECHANICS section 7).</summary>
    /// <param name="Tick">Tick of the change.</param>
    /// <param name="Active">True when every Slot is now occupied.</param>
    public sealed record SlotsFullWarning(int Tick, bool Active) : SimEvent(Tick);

    /// <summary>Finale started; the Conveyor speed changes from the next tick's movement (MECHANICS section 8).</summary>
    /// <param name="Tick">Tick of the switch.</param>
    public sealed record FinaleEntered(int Tick) : SimEvent(Tick);

    /// <summary>The Board is empty; the level is won.</summary>
    /// <param name="Tick">Tick of the last hit.</param>
    public sealed record Won(int Tick) : SimEvent(Tick);

    /// <summary>The level is lost.</summary>
    /// <param name="Tick">Tick of the loss.</param>
    /// <param name="Reason">Why it was lost.</param>
    public sealed record Lost(int Tick, LossReason Reason) : SimEvent(Tick);

    /// <summary>An input was ignored; state is unchanged by it.</summary>
    /// <param name="Tick">Tick the input was applied at.</param>
    /// <param name="Input">The rejected input.</param>
    /// <param name="Reason">Why it was rejected.</param>
    public sealed record InputRejected(int Tick, SimInput Input, InputRejectReason Reason) : SimEvent(Tick);
}
