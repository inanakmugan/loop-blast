using System;
using System.Collections.Generic;

namespace LoopBlast.Core
{
    /// <summary>
    /// A Queue cell: its column, its row (0 is the front row), the Shooter it
    /// shows and the link group it belongs to, if any (MECHANICS 5.2). A cell is
    /// either one Shooter or a Shooter Tube (MECHANICS 5.4, D41, D45): an
    /// ordered list of Shooters of which only the first is shown.
    /// </summary>
    public readonly struct QueueCell
    {
        private static readonly IReadOnlyList<ShooterDef> NoTube = Array.AsReadOnly(new ShooterDef[0]);

        private readonly IReadOnlyList<ShooterDef> tube;

        /// <summary>Queue column, 0 is leftmost. Never negative.</summary>
        public int Column { get; }

        /// <summary>Row within the column, 0 is the front (selectable) row. Never negative.</summary>
        public int Row { get; }

        /// <summary>The Shooter waiting in this cell; for a Tube, the shown one (the first of <see cref="TubeContents"/>).</summary>
        public ShooterDef Shooter { get; }

        /// <summary>Link group id shared by linked members, or null when unlinked. Never negative.</summary>
        public int? LinkId { get; }

        /// <summary>
        /// Every Shooter of a Tube in the order they come out, the shown one
        /// first; empty for an ordinary cell. A valid level has at least 2
        /// (TubeTooShort); a single member is representable so the validator
        /// and the level editor can report it.
        /// </summary>
        public IReadOnlyList<ShooterDef> TubeContents => tube ?? NoTube;

        /// <summary>True when the cell is a Tube.</summary>
        public bool IsTube => TubeContents.Count > 0;

        /// <summary>True when the cell holds a Hammer (D56) rather than a Shooter: <see cref="ShooterDef.IsHammer"/> of the shown entry.</summary>
        public bool IsHammer => Shooter.IsHammer;

        /// <summary>Creates an ordinary queue cell; throws for a negative column, row or link id.</summary>
        public QueueCell(int column, int row, ShooterDef shooter, int? linkId)
        {
            Validate(column, row, linkId);
            Column = column;
            Row = row;
            Shooter = shooter;
            LinkId = linkId;
            tube = null;
        }

        /// <summary>
        /// Creates a Tube cell showing the first of <paramref name="tubeContents"/>
        /// (copied). Throws for a negative column, row or link id, or an empty list.
        /// </summary>
        public QueueCell(int column, int row, IReadOnlyList<ShooterDef> tubeContents, int? linkId)
        {
            Validate(column, row, linkId);
            if (tubeContents == null)
            {
                throw new ArgumentNullException(nameof(tubeContents));
            }

            if (tubeContents.Count == 0)
            {
                throw new ArgumentException($"Tube at queue cell (column {column}, row {row}) has no Shooters.", nameof(tubeContents));
            }

            var copy = new ShooterDef[tubeContents.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = tubeContents[i];
            }

            Column = column;
            Row = row;
            Shooter = copy[0];
            LinkId = linkId;
            tube = Array.AsReadOnly(copy);
        }

        private static void Validate(int column, int row, int? linkId)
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
        }
    }
}
