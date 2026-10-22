using System;

namespace LoopBlast.Core
{
    /// <summary>
    /// A Shooter placed in the Queue: its column, its row (0 is the front row),
    /// and the link group it belongs to, if any (MECHANICS 5.2).
    /// </summary>
    public readonly struct QueueCell
    {
        /// <summary>Queue column, 0 is leftmost. Never negative.</summary>
        public int Column { get; }

        /// <summary>Row within the column, 0 is the front (selectable) row. Never negative.</summary>
        public int Row { get; }

        /// <summary>The Shooter waiting in this cell.</summary>
        public ShooterDef Shooter { get; }

        /// <summary>Link group id shared by linked members, or null when unlinked. Never negative.</summary>
        public int? LinkId { get; }

        /// <summary>Creates a queue cell; throws for a negative column, row or link id.</summary>
        public QueueCell(int column, int row, ShooterDef shooter, int? linkId)
        {
            if (column < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(column), column, $"Queue cell column must not be negative (row {row}).");
            }

            if (row < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(row), row, $"Queue cell row must not be negative (column {column}).");
            }

            if (linkId < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(linkId), linkId, $"Queue cell (column {column}, row {row}) has a negative link id.");
            }

            Column = column;
            Row = row;
            Shooter = shooter;
            LinkId = linkId;
        }
    }
}
