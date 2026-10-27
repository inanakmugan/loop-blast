using System;

namespace LoopBlast.Simulation
{
    /// <summary>Where one Queue entry was and where Shuffle put it.</summary>
    public readonly struct ShuffleMove : IEquatable<ShuffleMove>
    {
        /// <summary>The moved entry's <see cref="QueueEntry.Id"/>.</summary>
        public int EntryId { get; }

        /// <summary>Column before the Shuffle.</summary>
        public int FromColumn { get; }

        /// <summary>Row before the Shuffle.</summary>
        public int FromRow { get; }

        /// <summary>Column after the Shuffle.</summary>
        public int ToColumn { get; }

        /// <summary>Row after the Shuffle.</summary>
        public int ToRow { get; }

        /// <summary>Creates a move record.</summary>
        public ShuffleMove(int entryId, int fromColumn, int fromRow, int toColumn, int toRow)
        {
            EntryId = entryId;
            FromColumn = fromColumn;
            FromRow = fromRow;
            ToColumn = toColumn;
            ToRow = toRow;
        }

        /// <summary>True when every field matches.</summary>
        public bool Equals(ShuffleMove other) =>
            EntryId == other.EntryId && FromColumn == other.FromColumn && FromRow == other.FromRow &&
            ToColumn == other.ToColumn && ToRow == other.ToRow;

        /// <summary>True when <paramref name="obj"/> is an equal ShuffleMove.</summary>
        public override bool Equals(object obj) => obj is ShuffleMove other && Equals(other);

        /// <summary>Hash consistent with <see cref="Equals(ShuffleMove)"/>.</summary>
        public override int GetHashCode() => HashCode.Combine(EntryId, FromColumn, FromRow, ToColumn, ToRow);

        /// <summary>Formats as "Id:(c,r)->(c,r)".</summary>
        public override string ToString() => $"{EntryId}:({FromColumn},{FromRow})->({ToColumn},{ToRow})";
    }
}
