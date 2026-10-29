using LoopBlast.Core;

namespace LoopBlast.Simulation
{
    /// <summary>
    /// One Shooter waiting in the Queue during play. Entries keep their identity
    /// while the Queue changes around them (launch, Hand pick, Shuffle, an entry
    /// at 0 Ammo vanishing at the front), so the view keys its Queue Bots by
    /// <see cref="Id"/>. Read-only outside the simulation;
    /// <see cref="QueueState"/> keeps the position current.
    /// </summary>
    public sealed class QueueEntry
    {
        /// <summary>Index of the entry's starting cell in the layout's Cells (sorted by column, then row); stable for the level.</summary>
        public int Id { get; }

        /// <summary>
        /// Color, starting Ammo, the Hidden flag and the starting lock flag from
        /// the level; <see cref="Ammo"/> and <see cref="IsLocked"/> are the current ones.
        /// </summary>
        public ShooterDef Shooter { get; }

        /// <summary>
        /// Current Ammo: the starting Ammo until Super Shooter takes some (D40).
        /// An entry at 0 keeps its cell and vanishes, without a Tray, when it
        /// reaches the front row.
        /// </summary>
        public int Ammo { get; internal set; }

        /// <summary>
        /// The link group the entry launches with, or null when unlinked. Becomes
        /// null when its link is left with a single member.
        /// </summary>
        public int? LinkId { get; internal set; }

        /// <summary>
        /// True when Color and Ammo may be shown: the Shooter is not hidden, has
        /// been at the front of its column, or was picked by Hand. Never turns
        /// back to false (a revealed entry shuffled back stays revealed).
        /// </summary>
        public bool IsRevealed { get; internal set; }

        /// <summary>
        /// True while a Lock covers the entry (MECHANICS 5.3): it cannot be
        /// launched, picked or shuffled, and the view hides its Color and Ammo.
        /// Stays true while a Key flies to it; turns false on LockOpened and
        /// never back.
        /// </summary>
        public bool IsLocked { get; internal set; }

        /// <summary>Current Queue column.</summary>
        public int Column { get; internal set; }

        /// <summary>Current row in the column; 0 is the front.</summary>
        public int Row { get; internal set; }

        internal QueueEntry(int id, QueueCell cell)
        {
            Id = id;
            Shooter = cell.Shooter;
            Ammo = cell.Shooter.Ammo;
            LinkId = cell.LinkId;
            IsRevealed = !cell.Shooter.Hidden;
            IsLocked = cell.Shooter.IsLocked;
            Column = cell.Column;
            Row = cell.Row;
        }

        /// <summary>
        /// The entry as a QueueCell at its current position, with its current
        /// lock state and its current Ammo, for <see cref="QueueRules"/> and the
        /// stall search. A QueueCell cannot hold 0 Ammo, so an entry at 0 keeps
        /// its starting Ammo in the cell: callers that care read <see cref="Ammo"/>.
        /// </summary>
        public QueueCell ToCell()
        {
            var ammo = Ammo > 0 ? Ammo : Shooter.Ammo;
            return new QueueCell(Column, Row, new ShooterDef(Shooter.Color, ammo, Shooter.Hidden, IsLocked), LinkId);
        }
    }
}
