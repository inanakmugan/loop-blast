using LoopBlast.Core;

namespace LoopBlast.Simulation
{
    /// <summary>Where a launched Shooter is.</summary>
    public enum ShooterLocation
    {
        /// <summary>Launched and holding a Tray, waiting until the member ahead is one Tray gap along the lap.</summary>
        Pending,

        /// <summary>Riding the Conveyor.</summary>
        OnConveyor,

        /// <summary>In a Slot; holds no Tray.</summary>
        Parked,

        /// <summary>Spent and removed; never comes back.</summary>
        Gone,

        /// <summary>
        /// In the temporary Slot row opened by a continue (D25); holds no Tray and
        /// no normal Slot. It can be relaunched, but nothing ever parks here.
        /// </summary>
        InTemporaryRow
    }

    /// <summary>
    /// A Shooter after it has left the Queue. Instances are created at first
    /// launch and kept until the end of the level, so ids are stable for the
    /// view across parks and relaunches. Read-only outside the simulation.
    /// </summary>
    public sealed class ShooterInstance
    {
        /// <summary>Assigned at first launch, increasing from 0; also the index in <see cref="SimState.Shooters"/>.</summary>
        public int Id { get; }

        /// <summary>The only Color this Shooter can hit.</summary>
        public ColorId Color { get; }

        /// <summary>Hits left; each destroys exactly one Cube (I2).</summary>
        public int Ammo { get; internal set; }

        /// <summary>The group this Shooter launches and parks with.</summary>
        public int GroupId { get; }

        /// <summary>Where the Shooter is now.</summary>
        public ShooterLocation Location { get; internal set; }

        /// <summary>
        /// Lap position in units; meaningful only while OnConveyor. Normally in
        /// [0, LapUnits). In Normal, a member that has reached lap end keeps
        /// advancing past LapUnits, without firing, until its whole group has
        /// arrived, so linked members never close up (rigid group, D20).
        /// </summary>
        public int Position { get; internal set; }

        /// <summary>Slot index while Parked, otherwise -1.</summary>
        public int SlotIndex { get; internal set; } = -1;

        /// <summary>Cell index in the temporary Slot row while InTemporaryRow, otherwise -1 (D25).</summary>
        public int TemporaryIndex { get; internal set; } = -1;

        /// <summary>Tick of the most recent park, or -1 if never parked.</summary>
        public int ParkedAtTick { get; internal set; } = -1;

        // Id of the group member directly ahead on the Conveyor, -1 for the
        // leader. A Pending member enters TrayGapUnits behind it.
        internal int AheadId { get; set; } = -1;

        // Index of the last lap segment entered this lap; -1 before segment 0.
        internal int LastSegment { get; set; } = -1;

        // In Normal, true once past lap end, until the rest of the group arrives.
        internal bool IsAtLapEnd { get; set; }

        internal ShooterInstance(int id, ColorId color, int ammo, int groupId)
        {
            Id = id;
            Color = color;
            Ammo = ammo;
            GroupId = groupId;
        }
    }
}
