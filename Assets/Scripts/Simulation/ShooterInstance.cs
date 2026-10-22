using LoopBlast.Core;

namespace LoopBlast.Simulation
{
    /// <summary>Where a launched Shooter is.</summary>
    public enum ShooterLocation
    {
        /// <summary>Launched and holding a Tray, waiting for its linked-group spacing turn to enter.</summary>
        Pending,

        /// <summary>Riding the Conveyor.</summary>
        OnConveyor,

        /// <summary>In a Slot; holds no Tray.</summary>
        Parked,

        /// <summary>Spent and removed; never comes back.</summary>
        Gone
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

        /// <summary>Lap position in units, [0, LapUnits); meaningful only while OnConveyor.</summary>
        public int Position { get; internal set; }

        /// <summary>Slot index while Parked, otherwise -1.</summary>
        public int SlotIndex { get; internal set; } = -1;

        /// <summary>Tick of the most recent park, or -1 if never parked.</summary>
        public int ParkedAtTick { get; internal set; } = -1;

        // Tick at which a Pending Shooter enters the Conveyor.
        internal int EntryTick { get; set; }

        // Index of the last lap segment entered this lap; -1 before segment 0.
        internal int LastSegment { get; set; } = -1;

        // In Normal, true while waiting at the gate for the rest of the group.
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
