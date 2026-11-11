using System;
using System.Collections.Generic;

namespace LoopBlast.Simulation
{
    /// <summary>
    /// Everything about a level in progress. The single mutable object of the
    /// simulation: public members only read, and only <see cref="Sim"/> changes
    /// it, one tick at a time. The view should animate from events, not by
    /// diffing this state; it is exposed for policies, tests and HUD counters.
    /// </summary>
    public sealed class SimState
    {
        private readonly List<ShooterInstance> shooters = new List<ShooterInstance>();
        private readonly List<ShooterGroup> groups = new List<ShooterGroup>();
        private readonly int[] slots;
        private readonly List<KeyInstance> keys = new List<KeyInstance>();
        private readonly List<KeyInstance> waitingKeys = new List<KeyInstance>();
        private readonly List<HammerFlight> hammerFlights = new List<HammerFlight>();

        // D25: shooter id per temporary Slot cell, -1 when the cell was emptied.
        private readonly List<int> temporaryRow = new List<int>();
        private int temporaryOccupied;

        /// <summary>The tick the next <see cref="Sim.Step"/> will process.</summary>
        public int Tick { get; internal set; }

        /// <summary>Current phase.</summary>
        public SimPhase Phase { get; internal set; } = SimPhase.Normal;

        /// <summary>Why the level was lost, or null when it was not.</summary>
        public LossReason? LossReason { get; internal set; }

        /// <summary>Position units per tick: <see cref="LapGeometry.UnitsPerTick"/> in Normal, more in Finale.</summary>
        public int Speed { get; internal set; }

        /// <summary>Tray total: the level's, plus one per accepted Add Tray.</summary>
        public int TrayCount { get; internal set; }

        /// <summary>Accepted Shuffles so far this level; part of the next Shuffle's seed.</summary>
        public int ShufflesUsed { get; internal set; }

        /// <summary>Trays not held by a Pending or OnConveyor Shooter.</summary>
        public int FreeTrays => TrayCount - TraysInUse;

        /// <summary>Slot count from the level.</summary>
        public int SlotCount => slots.Length;

        /// <summary>Slots not holding a Shooter.</summary>
        public int FreeSlots => slots.Length - ParkedCount;

        /// <summary>True while the Slots-full warning is showing.</summary>
        public bool SlotsFullWarningActive { get; internal set; }

        /// <summary>Ticks from parking until a Shooter can be relaunched.</summary>
        public int ParkDelayTicks { get; }

        /// <summary>Ticks since the last hit on a Cube or element, reset when the stall check runs.</summary>
        public int TicksSinceLastHit { get; internal set; }

        /// <summary>How many times the stall detector has run this level; the solver reports it as a pressure signal.</summary>
        public int StallChecks { get; internal set; }

        /// <summary>Every Shooter launched so far, indexed by Id.</summary>
        public IReadOnlyList<ShooterInstance> Shooters { get; }

        /// <summary>Every group launched so far, indexed by GroupId.</summary>
        public IReadOnlyList<ShooterGroup> Groups { get; }

        /// <summary>The Board with destroyed Cubes and removed elements gone; holds each element's hits left.</summary>
        public BoardView BoardView { get; }

        /// <summary>The Queue entries still waiting, per column.</summary>
        public QueueState Queue { get; }

        /// <summary>The lap segments of this level.</summary>
        public LapGeometry Lap { get; }

        /// <summary>The configuration this level runs with.</summary>
        public SimConfigData Config { get; }

        /// <summary>Every Key of the level, in element id order, whatever its phase.</summary>
        public IReadOnlyList<KeyInstance> Keys { get; }

        /// <summary>Released Keys still waiting for a free front-row Lock, in release order (D35).</summary>
        public IReadOnlyList<KeyInstance> WaitingKeys { get; }

        internal List<KeyInstance> WaitingKeyList => waitingKeys;

        /// <summary>
        /// The element id of the level's Plank (D56), or -1 when it has none. The
        /// Plank stays named here after it broke; ask the BoardView whether it is removed.
        /// </summary>
        public int PlankId { get; internal set; } = -1;

        /// <summary>Hammers that left the Queue and have not landed yet, in departure order (D56).</summary>
        public IReadOnlyList<HammerFlight> HammerFlights { get; }

        internal List<HammerFlight> HammerFlightList => hammerFlights;

        internal int TraysInUse { get; set; }

        internal int ParkedCount { get; set; }

        // Shooters that are not Gone; used by the Finale trigger.
        internal int AliveCount { get; set; }

        /// <summary>Continues applied so far this level (D25); Meta prices the next one from its own count.</summary>
        public int ContinuesUsed { get; internal set; }

        /// <summary>
        /// True while the temporary Slot row opened by a continue holds at least
        /// one Shooter (D25). It closes when its last Shooter leaves.
        /// </summary>
        public bool IsTemporaryRowOpen => temporaryOccupied > 0;

        /// <summary>Cells of the temporary Slot row, empty ones included; 0 while it is closed.</summary>
        public int TemporaryRowLength => temporaryRow.Count;

        // The phase the level was in when it was lost; a continue returns to it.
        internal SimPhase PhaseBeforeLoss { get; set; } = SimPhase.Normal;

        // The group whose lap end found too few free Slots, or -1 (D25).
        internal int LosingGroupId { get; set; } = -1;

        internal SimState(BoardView board, QueueState queue, LapGeometry lap, SimConfigData config, int trayCount, int slotCount, int parkDelayTicks)
        {
            BoardView = board;
            Queue = queue;
            Lap = lap;
            Config = config;
            TrayCount = trayCount;
            slots = new int[slotCount];
            for (var i = 0; i < slots.Length; i++)
            {
                slots[i] = -1;
            }

            ParkDelayTicks = parkDelayTicks;
            Speed = LapGeometry.UnitsPerTick;
            Shooters = shooters.AsReadOnly();
            Groups = groups.AsReadOnly();
            Keys = keys.AsReadOnly();
            WaitingKeys = waitingKeys.AsReadOnly();
            HammerFlights = hammerFlights.AsReadOnly();
        }

        /// <summary>The Shooter parked in <paramref name="slot"/>, or null when empty. Throws outside 0..SlotCount-1.</summary>
        public ShooterInstance ParkedAt(int slot)
        {
            if (slot < 0 || slot >= slots.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(slot), slot, $"Slots are 0..{slots.Length - 1}.");
            }

            var id = slots[slot];
            return id < 0 ? null : shooters[id];
        }

        /// <summary>
        /// True when tapping <paramref name="slot"/> now would relaunch: the phase
        /// accepts input, the Slot is occupied, the park delay has passed, and the
        /// whole group fits on the free Trays. Out-of-range slots are false.
        /// </summary>
        public bool CanRelaunch(int slot)
        {
            if (Phase == SimPhase.Won || Phase == SimPhase.Lost || slot < 0 || slot >= slots.Length || slots[slot] < 0)
            {
                return false;
            }

            var shooter = shooters[slots[slot]];
            return Tick - shooter.ParkedAtTick >= ParkDelayTicks && groups[shooter.GroupId].MemberCount <= FreeTrays;
        }

        /// <summary>
        /// The Shooter in cell <paramref name="index"/> of the temporary Slot row,
        /// or null when that cell is empty. Throws outside 0..TemporaryRowLength-1.
        /// </summary>
        public ShooterInstance InTemporaryRowAt(int index)
        {
            if (index < 0 || index >= temporaryRow.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, $"The temporary row has {temporaryRow.Count} cells.");
            }

            var id = temporaryRow[index];
            return id < 0 ? null : shooters[id];
        }

        /// <summary>
        /// True when tapping temporary cell <paramref name="index"/> now would
        /// relaunch: as <see cref="CanRelaunch"/>, the whole group, wherever its
        /// members sit, fits on the free Trays. Out-of-range cells are false.
        /// </summary>
        public bool CanRelaunchFromTemporaryRow(int index)
        {
            if (Phase == SimPhase.Won || Phase == SimPhase.Lost || index < 0 || index >= temporaryRow.Count || temporaryRow[index] < 0)
            {
                return false;
            }

            var shooter = shooters[temporaryRow[index]];
            return Tick - shooter.ParkedAtTick >= ParkDelayTicks && groups[shooter.GroupId].MemberCount <= FreeTrays;
        }

        /// <summary>
        /// True when the level is lost to a stall ("Locked") and a continue would
        /// open at least one front-row Lock (D25): some Queue column's front entry
        /// is Locked and no Key is already flying to it. Read only; the result
        /// flow offers the Locked continue only then, so a continue that could open
        /// nothing (a plain soft-lock, MECHANICS 7.1) is never sold.
        /// </summary>
        public bool CanContinueStall
        {
            get
            {
                if (Phase != SimPhase.Lost || LossReason != global::LoopBlast.Simulation.LossReason.Stall)
                {
                    return false;
                }

                for (var column = 0; column < Queue.ColumnCount; column++)
                {
                    var front = Queue.Front(column);
                    if (front != null && front.IsLocked && !IsKeyFlyingTo(front.Id))
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        private bool IsKeyFlyingTo(int entryId)
        {
            for (var i = 0; i < keys.Count; i++)
            {
                if (keys[i].Phase == KeyPhase.Flying && keys[i].TargetEntryId == entryId)
                {
                    return true;
                }
            }

            return false;
        }

        internal int TemporaryOccupant(int index) => temporaryRow[index];

        // Appends a cell holding shooterId; returns its index.
        internal int AppendTemporary(int shooterId)
        {
            temporaryRow.Add(shooterId);
            temporaryOccupied++;
            return temporaryRow.Count - 1;
        }

        // Empties a cell; the cells keep their indices until the row closes.
        internal void ClearTemporary(int index)
        {
            temporaryRow[index] = -1;
            temporaryOccupied--;
        }

        // Called when the last occupant has left: the row is closed and a later continue starts at cell 0.
        internal void CloseTemporaryRow() => temporaryRow.Clear();

        internal int SlotOccupant(int slot) => slots[slot];

        internal void SetSlot(int slot, int shooterId) => slots[slot] = shooterId;

        internal void AddShooter(ShooterInstance shooter) => shooters.Add(shooter);

        internal void AddGroup(ShooterGroup group) => groups.Add(group);

        internal void AddKey(KeyInstance key) => keys.Add(key);
    }
}
