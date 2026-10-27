using LoopBlast.Core;

namespace LoopBlast.Simulation
{
    /// <summary>
    /// One Shooter waiting in the Queue during play. Entries keep their identity
    /// while the Queue changes around them (launch, Hand pick, Shuffle, Super
    /// Shooter removal), so the view keys its Queue Bots by <see cref="Id"/>.
    /// Read-only outside the simulation; <see cref="QueueState"/> keeps the
    /// position current.
    /// </summary>
    public sealed class QueueEntry
    {
        /// <summary>Index of the entry's starting cell in the layout's Cells (sorted by column, then row); stable for the level.</summary>
        public int Id { get; }

        /// <summary>Color, Ammo and the Hidden flag from the level.</summary>
        public ShooterDef Shooter { get; }

        /// <summary>
        /// The link group the entry launches with, or null when unlinked. Becomes
        /// null when Super Shooter leaves its link with a single member.
        /// </summary>
        public int? LinkId { get; internal set; }

        /// <summary>
        /// True when Color and Ammo may be shown: the Shooter is not hidden, has
        /// been at the front of its column, or was picked by Hand. Never turns
        /// back to false (a revealed entry shuffled back stays revealed).
        /// </summary>
        public bool IsRevealed { get; internal set; }

        /// <summary>Current Queue column.</summary>
        public int Column { get; internal set; }

        /// <summary>Current row in the column; 0 is the front.</summary>
        public int Row { get; internal set; }

        internal QueueEntry(int id, QueueCell cell)
        {
            Id = id;
            Shooter = cell.Shooter;
            LinkId = cell.LinkId;
            IsRevealed = !cell.Shooter.Hidden;
            Column = cell.Column;
            Row = cell.Row;
        }

        /// <summary>The entry as a QueueCell at its current position, for <see cref="QueueRules"/>.</summary>
        public QueueCell ToCell() => new QueueCell(Column, Row, Shooter, LinkId);
    }
}
