using System.Collections.Generic;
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
    /// <param name="FromSlot">The Slot it left, or null when launched from the Queue or the temporary Slot row.</param>
    /// <param name="FromTemporarySlot">The temporary Slot row cell it left (D25), or null.</param>
    public sealed record ShooterLaunched(int Tick, int ShooterId, int GroupId, ColorId Color, int Ammo, int? FromSlot, int? FromTemporarySlot = null) : SimEvent(Tick);

    /// <summary>
    /// A launched Shooter is now on the Conveyor: a leader at position 0, a linked
    /// follower exactly TrayGapUnits behind the member ahead of it.
    /// </summary>
    /// <param name="Tick">Tick of entry.</param>
    /// <param name="ShooterId">The entering Shooter.</param>
    public sealed record ShooterEntered(int Tick, int ShooterId) : SimEvent(Tick);

    /// <summary>
    /// A shot hit a Cube of the Shooter's Color; the projectile is visual only
    /// (I2). Super Shooter emits it with ShooterId -1 and AmmoLeft 0.
    /// </summary>
    /// <param name="Tick">Tick of the shot.</param>
    /// <param name="ShooterId">The firing Shooter, or -1 for Super Shooter.</param>
    /// <param name="Cell">The destroyed Cube.</param>
    /// <param name="Color">Its Color.</param>
    /// <param name="AmmoLeft">The Shooter's Ammo after the shot.</param>
    public sealed record CubeDestroyed(int Tick, int ShooterId, Coord Cell, ColorId Color, int AmmoLeft) : SimEvent(Tick);

    /// <summary>
    /// A Pipe put a destroyed Cube of its current stage's Color back (D38,
    /// D47): right after that Cube's CubeDestroyed in the same tick, the Cell
    /// holds a Cube again and the stage and the total dropped by 1. The Pipe is
    /// the nearest live one showing the Color (BoardView.NearestLivePipe). When
    /// StageLeft is 0, PipeStageChanged follows in the same tick, or
    /// ElementRemoved when TotalLeft is 0.
    /// </summary>
    /// <param name="Tick">Tick of the refill.</param>
    /// <param name="Cell">The refilled Cell.</param>
    /// <param name="Color">The Cube's Color, the Pipe's current stage Color.</param>
    /// <param name="PipeElementId">The Pipe.</param>
    /// <param name="StageLeft">The current stage's capacity after the refill.</param>
    /// <param name="TotalLeft">The Pipe's capacity over all its stages after the refill; the number it shows.</param>
    public sealed record CubeRefilled(int Tick, Coord Cell, ColorId Color, int PipeElementId, int StageLeft, int TotalLeft) : SimEvent(Tick);

    /// <summary>
    /// A Pipe moved on to a later stage (D47) and refills
    /// <paramref name="NewColor"/> from now on: right after the CubeRefilled
    /// that emptied its stage, or in a Super Shooter tick after the sweep's
    /// CubeDestroyed events when the sweep drained its stages of the chosen
    /// Colour (then once per Pipe whose total dropped, NewColor possibly
    /// unchanged). A Pipe with no stage left gets ElementRemoved instead.
    /// </summary>
    /// <param name="Tick">Tick of the change.</param>
    /// <param name="ElementId">The Pipe.</param>
    /// <param name="NewColor">The Colour of its current stage, the one it shows.</param>
    /// <param name="TotalLeft">Its capacity over all stages left, the number it shows; at least 1.</param>
    public sealed record PipeStageChanged(int Tick, int ElementId, ColorId NewColor, int TotalLeft) : SimEvent(Tick);

    /// <summary>
    /// A shot hit a Board Element that accepts the Shooter's Color (I2); one
    /// unit of its Hit Demand and one Ammo are spent. ElementRemoved follows in
    /// the same tick when HitsLeft is 0.
    /// </summary>
    /// <param name="Tick">Tick of the shot.</param>
    /// <param name="ShooterId">The firing Shooter.</param>
    /// <param name="ElementId">The element hit.</param>
    /// <param name="Cell">The element Cell the ray met.</param>
    /// <param name="HitsLeft">The element's hits left after the shot.</param>
    /// <param name="AmmoLeft">The Shooter's Ammo after the shot.</param>
    public sealed record ElementHit(int Tick, int ShooterId, int ElementId, Coord Cell, int HitsLeft, int AmmoLeft) : SimEvent(Tick);

    /// <summary>
    /// A Board Element left the Board and freed every Cell it covered: its last
    /// hit (right after the ElementHit with HitsLeft 0), or a Pipe's last refill
    /// (right after the CubeRefilled with TotalLeft 0). Super Shooter removes
    /// only a live Pipe whose every remaining stage has its Color, after its
    /// CubeDestroyed events (D40, D47).
    /// </summary>
    /// <param name="Tick">Tick of the removal.</param>
    /// <param name="ElementId">The removed element.</param>
    public sealed record ElementRemoved(int Tick, int ElementId) : SimEvent(Tick);

    /// <summary>
    /// A Door got shorter after a hit (D31, D37): it now occupies the
    /// <paramref name="NewLength"/> Cells nearest its housing and the Cells
    /// beyond are empty. Follows the ElementHit in the same tick; the last hit
    /// emits ElementRemoved instead, never a length of 0.
    /// </summary>
    /// <param name="Tick">Tick of the hit.</param>
    /// <param name="ElementId">The Door.</param>
    /// <param name="NewLength">Cells it occupies from now on, at least 1.</param>
    public sealed record DoorRetracted(int Tick, int ElementId, int NewLength) : SimEvent(Tick);

    /// <summary>
    /// A Snake pulled back one Cell after a hit (D44): the Cell at its head end
    /// is empty from now on, wherever the hit landed, and the next Cell of its
    /// path is the new head. Follows the ElementHit in the same tick; the last
    /// hit removes the nest with ElementRemoved instead, never a length of 0.
    /// </summary>
    /// <param name="Tick">Tick of the hit.</param>
    /// <param name="ElementId">The Snake.</param>
    /// <param name="FreedCell">The former head Cell, now empty.</param>
    /// <param name="NewLength">Cells it occupies from now on, at least 1 (the nest).</param>
    public sealed record SnakeRetracted(int Tick, int ElementId, Coord FreedCell, int NewLength) : SimEvent(Tick);

    /// <summary>
    /// A Key left the Board: after this tick's removals its row or column is
    /// clear to an edge (D30, D35). Its Cell is free from now on; no
    /// ElementRemoved is emitted for it. KeyFlying or KeyWaiting follows in the
    /// same tick unless the Key is discarded.
    /// </summary>
    /// <param name="Tick">Tick of the release.</param>
    /// <param name="KeyElementId">The Key's element id.</param>
    /// <param name="Cell">The Cell it left.</param>
    public sealed record KeyReleased(int Tick, int KeyElementId, Coord Cell) : SimEvent(Tick);

    /// <summary>
    /// A Surprise Cube shows its Color for good (D39). Emitted after the tick's
    /// removals, in the Key release pass, when one of its four lines to an edge
    /// holds nothing; and immediately before a CubeDestroyed that hits or Super
    /// Shooter removes a Cube still hidden, so the view never removes a hidden Cube.
    /// </summary>
    /// <param name="Tick">Tick of the reveal.</param>
    /// <param name="Cell">The Surprise Cell.</param>
    /// <param name="Color">The Cube's Color.</param>
    public sealed record SurpriseRevealed(int Tick, Coord Cell, ColorId Color) : SimEvent(Tick);

    /// <summary>
    /// A served Key found no free front-row Lock and waits; it is served again
    /// every tick and flies once a Lock reaches the front row. Emitted once each
    /// time a Key starts waiting.
    /// </summary>
    /// <param name="Tick">Tick the wait began.</param>
    /// <param name="KeyElementId">The Key's element id.</param>
    public sealed record KeyWaiting(int Tick, int KeyElementId) : SimEvent(Tick);

    /// <summary>
    /// A Key took the front-row Lock of <paramref name="Column"/> (D30, D35). The
    /// entry stays Locked until <paramref name="ArrivalTick"/>, when LockOpened
    /// follows; the view lands the Key on that tick.
    /// </summary>
    /// <param name="Tick">Tick of the pairing.</param>
    /// <param name="KeyElementId">The Key's element id.</param>
    /// <param name="EntryId">The Locked Queue entry it flies to.</param>
    /// <param name="Column">That entry's Queue column (it is in the front row).</param>
    /// <param name="ArrivalTick">The tick the Lock opens: pairing tick + KeyFlightTicks.</param>
    public sealed record KeyFlying(int Tick, int KeyElementId, int EntryId, int Column, int ArrivalTick) : SimEvent(Tick);

    /// <summary>
    /// A Key arrived and its Lock opened: the entry can be launched from this
    /// tick's inputs on, and its Color and Ammo may be shown. A continue after
    /// a "Locked" loss opens front-row Locks with no Key (D25): KeyElementId -1,
    /// right after its ContinueApplied.
    /// </summary>
    /// <param name="Tick">The arrival tick, or the continue tick.</param>
    /// <param name="KeyElementId">The Key that opened it, or -1 for a continue.</param>
    /// <param name="EntryId">The opened Queue entry.</param>
    /// <param name="Color">The entry's Color, shown from now on.</param>
    /// <param name="Ammo">The entry's Ammo, shown from now on.</param>
    public sealed record LockOpened(int Tick, int KeyElementId, int EntryId, ColorId Color, int Ammo) : SimEvent(Tick);

    /// <summary>
    /// A served Key had nothing left to open: no Locked entry without a Key on
    /// its way is in the Queue (D36). It disappears. Kept for safety: valid
    /// levels have as many Keys as Locks and Locks are never removed (D40).
    /// </summary>
    /// <param name="Tick">Tick of the discard.</param>
    /// <param name="KeyElementId">The Key's element id.</param>
    public sealed record KeyDiscarded(int Tick, int KeyElementId) : SimEvent(Tick);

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

    /// <summary>
    /// A Surprise Shooter shows its Color and Ammo: it reached the front row
    /// (MECHANICS 5.1) or was picked by Hand (D29).
    /// </summary>
    /// <param name="Tick">Tick of the reveal.</param>
    /// <param name="Column">Queue column at the reveal.</param>
    /// <param name="Row">Queue row at the reveal; 0 for a front-row reveal.</param>
    /// <param name="Color">The revealed Color.</param>
    /// <param name="Ammo">The revealed Ammo.</param>
    public sealed record ShooterRevealed(int Tick, int Column, int Row, ColorId Color, int Ammo) : SimEvent(Tick);

    /// <summary>
    /// The shown Shooter of a Tube left (launch, Hand pick, or a vanish at 0
    /// Ammo) and the next one with Ammo came out in the same cell; the column
    /// did not move (D41, D45). Follows the ShooterLaunched or ShooterRemoved
    /// of the Shooter that left. Shooters inside at 0 that were passed over
    /// are not reported; RemainingInside no longer counts them. When it is 0
    /// the Tube is gone and the entry is an ordinary one. A Tube with only
    /// Shooters at 0 left inside leaves the Queue with QueueChanged instead.
    /// </summary>
    /// <param name="Tick">Tick of the change.</param>
    /// <param name="EntryId">The Tube's Queue entry; it keeps its id.</param>
    /// <param name="ShownColor">Color of the Shooter now shown.</param>
    /// <param name="ShownAmmo">Its Ammo.</param>
    /// <param name="RemainingInside">Shooters still inside behind it.</param>
    /// <param name="VanishedColor">
    /// The Colour of the shown Shooter that left by vanishing at 0 Ammo (D40,
    /// D45), so the view can flash it before the next one rises (R4); null when
    /// it left by a launch or a Hand pick. A Tube is never hidden (TubeHidden),
    /// so the flash always shows this Colour.
    /// </param>
    public sealed record TubeAdvanced(
        int Tick, int EntryId, ColorId ShownColor, int ShownAmmo, int RemainingInside, ColorId? VanishedColor = null) : SimEvent(Tick);

    /// <summary>
    /// Entries left a Queue column (launch, Hand pick, or an entry at 0 Ammo
    /// vanishing at the front) and the column closed up. Emitted once per
    /// affected column per change, after the ShooterRemoved of the entries that
    /// vanished; the view re-lays the column out from QueueState and slides
    /// the entries that moved up (R4), never comparing rows itself.
    /// </summary>
    /// <param name="Tick">Tick of the change.</param>
    /// <param name="Column">Queue column.</param>
    /// <param name="FirstMovedRow">
    /// The topmost row taken out of the column in this change: every entry now
    /// at this row or behind it moved up. The column's entry count when only
    /// its last entries left, so nothing moved.
    /// </param>
    public sealed record QueueChanged(int Tick, int Column, int FirstMovedRow) : SimEvent(Tick);

    /// <summary>Add Tray was accepted (MECHANICS 9).</summary>
    /// <param name="Tick">Tick of the use.</param>
    /// <param name="Total">The new Tray total.</param>
    public sealed record TraysAdded(int Tick, int Total) : SimEvent(Tick);

    /// <summary>A Hand pick was accepted (D29); the group's launch events follow in the same tick.</summary>
    /// <param name="Tick">Tick of the use.</param>
    /// <param name="Column">Queue column of the picked entry.</param>
    /// <param name="Row">Queue row of the picked entry.</param>
    public sealed record HandUsed(int Tick, int Column, int Row) : SimEvent(Tick);

    /// <summary>
    /// Shuffle was accepted (D17). Lists every entry that took part, in (column,
    /// row) order of their old positions; an entry may keep its cell. Compares
    /// by the contents of <see cref="Moves"/>, so replays can be checked.
    /// </summary>
    /// <param name="Tick">Tick of the use.</param>
    /// <param name="Moves">Old and new position of every participating entry.</param>
    public sealed record Shuffled(int Tick, IReadOnlyList<ShuffleMove> Moves) : SimEvent(Tick)
    {
        /// <summary>True when the tick and every move match, in order.</summary>
        public bool Equals(Shuffled other)
        {
            if (other is null || Tick != other.Tick || Moves.Count != other.Moves.Count)
            {
                return false;
            }

            for (var i = 0; i < Moves.Count; i++)
            {
                if (!Moves[i].Equals(other.Moves[i]))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Hash consistent with <see cref="Equals(Shuffled)"/>.</summary>
        public override int GetHashCode()
        {
            var hash = Tick;
            for (var i = 0; i < Moves.Count; i++)
            {
                hash = unchecked(hash * 31 + Moves[i].GetHashCode());
            }

            return hash;
        }
    }

    /// <summary>
    /// Super Shooter was accepted for <paramref name="Color"/> (D40). In the
    /// same tick follow: SurpriseRevealed for hidden Cubes of the Color, its
    /// CubeDestroyed (ShooterId -1; Cubes under unbroken Ice are skipped and
    /// keep their Ammo, D42), then in Pipe id order for every live Pipe holding
    /// a stage of the Color: PipeStageChanged, or ElementRemoved when no stage
    /// is left (the drained capacity is deducted too, D47), ShooterAmmoChanged in deduction order,
    /// ShooterRemoved for unlinked launched Shooters left at 0, ShooterVanished
    /// for each member of a launched group left all at 0 (a linked member at 0
    /// otherwise stays with its group), SlotsShifted when a Slot freed, then
    /// ShooterRemoved and QueueChanged for Queue entries at 0 that vanish.
    /// </summary>
    /// <param name="Tick">Tick of the use.</param>
    /// <param name="Color">The swept Color.</param>
    public sealed record SuperShooterUsed(int Tick, ColorId Color) : SimEvent(Tick);

    /// <summary>
    /// Super Shooter took Ammo from a Shooter (D40). Exactly one id is set, as in
    /// <see cref="ShooterRemoved"/>. A hidden or Locked Queue entry keeps hiding
    /// its Ammo in the view. In a Tube, TubeIndex names the Shooter: 0 the
    /// shown one, k the k-th still inside (D45); the view shows only index 0.
    /// </summary>
    /// <param name="Tick">Tick of the use.</param>
    /// <param name="ShooterId">The launched Shooter (Pending, OnConveyor or Parked), or -1.</param>
    /// <param name="EntryId">The Queue entry, or -1.</param>
    /// <param name="Ammo">Its Ammo after the deduction; 0 or more.</param>
    /// <param name="TubeIndex">0 for the shown Shooter of a Tube and for every other Shooter; k for the k-th inside a Tube.</param>
    public sealed record ShooterAmmoChanged(int Tick, int ShooterId, int EntryId, int Ammo, int TubeIndex = 0) : SimEvent(Tick);

    /// <summary>
    /// A Shooter left at 0 Ammo by Super Shooter left without a hit (D40); the
    /// view flashes it. Exactly one id is set: an unlinked launched Shooter has
    /// its ShooterId and EntryId -1 (removed in the Super Shooter tick, Tray or
    /// Slot returned; a launched group left all at 0 gets ShooterVanished
    /// instead); a Queue entry has its EntryId and ShooterId -1 (an unlinked
    /// one when it is, or reaches, the front row unlocked; a linked one with
    /// its whole group once every member is at 0 and the group is launchable;
    /// never takes a Tray).
    /// </summary>
    /// <param name="Tick">Tick of the removal.</param>
    /// <param name="ShooterId">The launched Shooter, or -1.</param>
    /// <param name="EntryId">The Queue entry, or -1.</param>
    public sealed record ShooterRemoved(int Tick, int ShooterId, int EntryId) : SimEvent(Tick);

    /// <summary>
    /// The count of an unbroken Ice Block dropped (D42, D46): once per tick and
    /// Ice Block, after the input step and the firing, with the count left after
    /// every Cube destroyed in that tick (Shooter hits, refilled Cubes hit
    /// again, Super Shooter sweep). In element id order, each followed by
    /// <see cref="IceBroken"/> when it reached 0.
    /// </summary>
    /// <param name="Tick">Tick of the destructions.</param>
    /// <param name="ElementId">The Ice Block.</param>
    /// <param name="CountLeft">Its count now; 0 when it breaks.</param>
    public sealed record IceCountChanged(int Tick, int ElementId, int CountLeft) : SimEvent(Tick);

    /// <summary>
    /// An Ice Block reached 0 and broke (D42, D46): its Cells are open and the
    /// Cubes under it are ordinary from now on. Comes before the Key release and
    /// Surprise reveal of the same tick, which already see the Cells open.
    /// </summary>
    /// <param name="Tick">Tick of the break.</param>
    /// <param name="ElementId">The Ice Block.</param>
    public sealed record IceBroken(int Tick, int ElementId) : SimEvent(Tick);

    /// <summary>
    /// A Hammer left the Queue and flies to the Plank (D56): on the tick it was
    /// at the front of its column, or when Hand picked it. It needs no Tray.
    /// Comes before the QueueChanged of its column, so the view still finds
    /// its Queue cell; it lands on <paramref name="ArrivalTick"/>, when
    /// <see cref="PlankCountChanged"/> follows.
    /// </summary>
    /// <param name="Tick">Tick of the departure.</param>
    /// <param name="EntryId">The Hammer's Queue entry; it is no longer in the Queue.</param>
    /// <param name="Column">The Queue column it left.</param>
    /// <param name="ArrivalTick">The tick it lands: departure tick + HammerFlightTicks.</param>
    public sealed record HammerLaunched(int Tick, int EntryId, int Column, int ArrivalTick) : SimEvent(Tick);

    /// <summary>
    /// A Hammer landed and the Plank's count dropped by 1 (D56). One per
    /// landing, in departure order, after the Ice settle of the tick; followed
    /// by <see cref="PlankBroken"/> when it reached 0.
    /// </summary>
    /// <param name="Tick">The landing tick.</param>
    /// <param name="ElementId">The Plank.</param>
    /// <param name="CountLeft">Its count now; 0 when it breaks.</param>
    public sealed record PlankCountChanged(int Tick, int ElementId, int CountLeft) : SimEvent(Tick);

    /// <summary>
    /// The Plank reached 0 and broke (D56): its Cells are open and the Cubes
    /// under it are ordinary from now on. Comes before the Key release and
    /// Surprise reveal of the same tick, which already see the Cells open.
    /// </summary>
    /// <param name="Tick">Tick of the break.</param>
    /// <param name="ElementId">The Plank.</param>
    public sealed record PlankBroken(int Tick, int ElementId) : SimEvent(Tick);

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

    /// <summary>
    /// A continue was applied (D25): the level left Lost and returns to the
    /// phase it was lost in. The first event of its tick after any rejections of
    /// inputs listed before it; the continue's own effects follow.
    /// </summary>
    /// <param name="Tick">Tick of the continue.</param>
    /// <param name="Reason">The loss it continues from.</param>
    /// <param name="ContinueNumber">1 for the first continue of this level, 2 for the second, and so on.</param>
    public sealed record ContinueApplied(int Tick, LossReason Reason, int ContinueNumber) : SimEvent(Tick);

    /// <summary>
    /// The temporary Slot row above the normal Slots opened (D25), right before
    /// the first ShooterMovedToTemporaryRow of a continue that found it closed.
    /// </summary>
    /// <param name="Tick">Tick of the continue.</param>
    public sealed record TemporaryRowOpened(int Tick) : SimEvent(Tick);

    /// <summary>
    /// A parked Shooter moved up from a normal Slot into the temporary Slot row
    /// (D25). The moved Shooters are the rightmost parked ones, reported left to
    /// right; a linked group may be split between the rows. No Slot shifts:
    /// the freed Slots are the rightmost ones.
    /// </summary>
    /// <param name="Tick">Tick of the continue.</param>
    /// <param name="ShooterId">The moved Shooter.</param>
    /// <param name="FromSlot">The normal Slot it left; -1 for a member of the losing group that found no normal Slot.</param>
    /// <param name="ToIndex">Its cell in the temporary row.</param>
    public sealed record ShooterMovedToTemporaryRow(int Tick, int ShooterId, int FromSlot, int ToIndex) : SimEvent(Tick);

    /// <summary>
    /// The last Shooter left the temporary Slot row (relaunched, or removed by
    /// Super Shooter) and the row closed (D25); its cells are gone.
    /// </summary>
    /// <param name="Tick">Tick the row emptied.</param>
    public sealed record TemporaryRowClosed(int Tick) : SimEvent(Tick);

    /// <summary>An input was ignored; state is unchanged by it.</summary>
    /// <param name="Tick">Tick the input was applied at.</param>
    /// <param name="Input">The rejected input.</param>
    /// <param name="Reason">Why it was rejected.</param>
    public sealed record InputRejected(int Tick, SimInput Input, InputRejectReason Reason) : SimEvent(Tick);
}
