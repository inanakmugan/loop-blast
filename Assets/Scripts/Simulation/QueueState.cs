using System;
using System.Collections.Generic;
using LoopBlast.Core;

namespace LoopBlast.Simulation
{
    /// <summary>
    /// The Queue during play: per column an ordered list of
    /// <see cref="QueueEntry"/>, front at index 0. Launching, Hand picks and Super
    /// Shooter removal take entries out and the column closes up; Shuffle
    /// reorders them. Links refer to entries, so a link keeps its members
    /// wherever they are. Whether a front group can launch is
    /// <see cref="QueueRules.IsGroupLaunchable"/> on the entries' current
    /// positions (D20, MECHANICS 5.2). An entry is revealed once it has been the
    /// front of its column (5.1).
    /// </summary>
    public sealed class QueueState
    {
        private static readonly IReadOnlyList<QueueCell> NoCells = Array.AsReadOnly(new QueueCell[0]);

        private readonly List<QueueEntry>[] columns;
        private readonly IReadOnlyList<QueueEntry>[] readOnlyColumns;
        private readonly List<QueueEntry> entries = new List<QueueEntry>();
        private readonly Dictionary<int, List<QueueEntry>> links = new Dictionary<int, List<QueueEntry>>();
        private readonly int[] frontRows;
        private readonly IReadOnlyList<QueueCell>[] frontGroups;

        /// <summary>Number of columns.</summary>
        public int ColumnCount => columns.Length;

        /// <summary>Shooters still in the Queue.</summary>
        public int Remaining => entries.Count;

        /// <summary>Every entry still in the Queue, in Id order.</summary>
        public IReadOnlyList<QueueEntry> Entries { get; }

        /// <summary>
        /// Builds the play Queue from <paramref name="layout"/>. Entries at the
        /// front of their column start revealed; the simulation reports hidden
        /// ones in its initial events.
        /// </summary>
        public QueueState(QueueLayout layout)
        {
            if (layout == null)
            {
                throw new ArgumentNullException(nameof(layout));
            }

            columns = new List<QueueEntry>[layout.ColumnCount];
            readOnlyColumns = new IReadOnlyList<QueueEntry>[layout.ColumnCount];
            frontRows = new int[layout.ColumnCount];
            frontGroups = new IReadOnlyList<QueueCell>[layout.ColumnCount];
            for (var column = 0; column < columns.Length; column++)
            {
                columns[column] = new List<QueueEntry>();
                readOnlyColumns[column] = columns[column].AsReadOnly();
            }

            // Cells are sorted by column, then row, so each column fills in order
            // and every link list is sorted the same way.
            for (var i = 0; i < layout.Cells.Count; i++)
            {
                var entry = new QueueEntry(i, layout.Cells[i]);
                entries.Add(entry);
                columns[entry.Column].Add(entry);
                if (entry.LinkId.HasValue)
                {
                    if (!links.TryGetValue(entry.LinkId.Value, out var members))
                    {
                        members = new List<QueueEntry>();
                        links.Add(entry.LinkId.Value, members);
                    }

                    members.Add(entry);
                }
            }

            for (var column = 0; column < columns.Length; column++)
            {
                if (columns[column].Count > 0)
                {
                    columns[column][0].IsRevealed = true;
                }
            }

            Entries = entries.AsReadOnly();
        }

        /// <summary>Entries in <paramref name="column"/>; throws for a column outside the Queue.</summary>
        public int RowCount(int column)
        {
            RequireColumn(column);
            return columns[column].Count;
        }

        /// <summary>The entries of <paramref name="column"/>, front first.</summary>
        public IReadOnlyList<QueueEntry> Column(int column)
        {
            RequireColumn(column);
            return readOnlyColumns[column];
        }

        /// <summary>The entry at (column, row), or null when there is none. Never throws.</summary>
        public QueueEntry EntryAt(int column, int row)
        {
            if (column < 0 || column >= columns.Length || row < 0 || row >= columns[column].Count)
            {
                return null;
            }

            return columns[column][row];
        }

        /// <summary>The selectable entry of <paramref name="column"/>, or null when the column is empty.</summary>
        public QueueEntry Front(int column)
        {
            RequireColumn(column);
            return columns[column].Count > 0 ? columns[column][0] : null;
        }

        /// <summary>
        /// <paramref name="entry"/> and its link members, sorted by column then
        /// row, or just the entry when it is unlinked. A copy: later Queue changes
        /// do not alter it.
        /// </summary>
        public IReadOnlyList<QueueEntry> GroupOf(QueueEntry entry)
        {
            if (entry == null)
            {
                throw new ArgumentNullException(nameof(entry));
            }

            return Array.AsReadOnly(entry.LinkId.HasValue ? links[entry.LinkId.Value].ToArray() : new[] { entry });
        }

        /// <summary>
        /// The front entry of <paramref name="column"/> together with its link
        /// members (sorted by column, then row) as cells at their current
        /// positions, or just the front cell when it is unlinked; empty when the
        /// column is empty. Cached until the Queue next changes.
        /// </summary>
        public IReadOnlyList<QueueCell> FrontGroup(int column)
        {
            RequireColumn(column);
            if (frontGroups[column] != null)
            {
                return frontGroups[column];
            }

            var front = columns[column].Count > 0 ? columns[column][0] : null;
            IReadOnlyList<QueueCell> group;
            if (front == null)
            {
                group = NoCells;
            }
            else if (front.LinkId.HasValue)
            {
                var members = links[front.LinkId.Value];
                var cells = new QueueCell[members.Count];
                for (var k = 0; k < cells.Length; k++)
                {
                    cells[k] = members[k].ToCell();
                }

                group = Array.AsReadOnly(cells);
            }
            else
            {
                group = Array.AsReadOnly(new[] { front.ToCell() });
            }

            frontGroups[column] = group;
            return group;
        }

        /// <summary>
        /// True when the column has a front Shooter that is not Locked and its
        /// group passes <see cref="QueueRules.IsGroupLaunchable"/> for the current
        /// positions. Policies and the view ask this, so a Locked front is never
        /// offered.
        /// </summary>
        public bool IsFrontGroupLaunchable(int column)
        {
            var front = Front(column);
            return front != null && !front.IsLocked && QueueRules.IsGroupLaunchable(FrontGroup(column), frontRows);
        }

        /// <summary>Entries Shuffle may move: every entry that is neither linked nor Locked (D17, D36).</summary>
        public int MovableCount
        {
            get
            {
                var count = 0;
                for (var i = 0; i < entries.Count; i++)
                {
                    if (IsMovable(entries[i]))
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>Locked entries still in the Queue, wherever they are.</summary>
        public int LockedCount
        {
            get
            {
                var count = 0;
                for (var i = 0; i < entries.Count; i++)
                {
                    if (entries[i].IsLocked)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        // Takes the given entries out of the Queue and closes up their columns.
        // Links left with one member dissolve. Adds each affected column once, in
        // ascending order, to changedColumns, and each entry that is now the
        // unrevealed front of its column to revealed, in column order.
        internal void Remove(IReadOnlyList<QueueEntry> removed, List<int> changedColumns, List<QueueEntry> revealed)
        {
            var isChanged = new bool[columns.Length];
            for (var i = 0; i < removed.Count; i++)
            {
                var entry = removed[i];
                if (!columns[entry.Column].Remove(entry))
                {
                    throw new InvalidOperationException($"Queue entry {entry.Id} is not in column {entry.Column}.");
                }

                entries.Remove(entry);
                isChanged[entry.Column] = true;
                if (entry.LinkId.HasValue)
                {
                    var members = links[entry.LinkId.Value];
                    members.Remove(entry);
                    if (members.Count == 0)
                    {
                        links.Remove(entry.LinkId.Value);
                    }
                }
            }

            // Dissolve after all removals, so a group removed whole is never half-dissolved.
            List<int> dissolved = null;
            foreach (var pair in links)
            {
                if (pair.Value.Count == 1)
                {
                    (dissolved ??= new List<int>()).Add(pair.Key);
                }
            }

            if (dissolved != null)
            {
                foreach (var linkId in dissolved)
                {
                    links[linkId][0].LinkId = null;
                    links.Remove(linkId);
                }
            }

            for (var column = 0; column < columns.Length; column++)
            {
                if (!isChanged[column])
                {
                    continue;
                }

                Renumber(column);
                changedColumns.Add(column);
            }

            RevealFronts(revealed);
            Invalidate();
        }

        // Shows a hidden entry's Color and Ammo (Hand pick).
        internal void Reveal(QueueEntry entry) => entry.IsRevealed = true;

        // A Key arrived: the entry is no longer Locked (D35).
        internal void Unlock(QueueEntry entry)
        {
            entry.IsLocked = false;
            Invalidate();
        }

        // Permutes every movable entry across the movable positions with a
        // Fisher-Yates pass on rng, both taken in (column, row) order. An identity
        // result is replaced by a rotation by one, so an accepted Shuffle always
        // moves something. Column lengths, linked entries and Locked entries
        // never change (D36).
        internal void Shuffle(Random rng, List<ShuffleMove> moves, List<QueueEntry> revealed)
        {
            var movable = new List<QueueEntry>();
            for (var column = 0; column < columns.Length; column++)
            {
                for (var row = 0; row < columns[column].Count; row++)
                {
                    if (IsMovable(columns[column][row]))
                    {
                        movable.Add(columns[column][row]);
                    }
                }
            }

            var count = movable.Count;
            var target = new int[count];
            for (var k = 0; k < count; k++)
            {
                target[k] = k;
            }

            for (var i = count - 1; i > 0; i--)
            {
                var j = rng.Next(i + 1);
                (target[i], target[j]) = (target[j], target[i]);
            }

            var isIdentity = true;
            for (var k = 0; k < count; k++)
            {
                if (target[k] != k)
                {
                    isIdentity = false;
                    break;
                }
            }

            if (isIdentity)
            {
                for (var k = 0; k < count; k++)
                {
                    target[k] = (k + 1) % count;
                }
            }

            var fromColumn = new int[count];
            var fromRow = new int[count];
            for (var k = 0; k < count; k++)
            {
                fromColumn[k] = movable[k].Column;
                fromRow[k] = movable[k].Row;
            }

            for (var k = 0; k < count; k++)
            {
                var entry = movable[k];
                var toColumn = fromColumn[target[k]];
                var toRow = fromRow[target[k]];
                entry.Column = toColumn;
                entry.Row = toRow;
                columns[toColumn][toRow] = entry;
                moves.Add(new ShuffleMove(entry.Id, fromColumn[k], fromRow[k], toColumn, toRow));
            }

            RevealFronts(revealed);
            Invalidate();
        }

        // The current Queue as a layout with every front at row 0, for the stall
        // search (which works on an immutable layout and front indices). Entries
        // whose id is in openingEntryIds (a Key is flying to them) are written
        // unlocked: their Lock is as good as open (D36).
        internal QueueLayout ToLayout(ICollection<int> openingEntryIds = null)
        {
            var cells = new QueueCell[entries.Count];
            for (var i = 0; i < cells.Length; i++)
            {
                var cell = entries[i].ToCell();
                if (cell.Shooter.IsLocked && openingEntryIds != null && openingEntryIds.Contains(entries[i].Id))
                {
                    cell = new QueueCell(cell.Column, cell.Row, cell.Shooter.WithLocked(false), cell.LinkId);
                }

                cells[i] = cell;
            }

            return new QueueLayout(columns.Length, cells);
        }

        private static bool IsMovable(QueueEntry entry) => !entry.LinkId.HasValue && !entry.IsLocked;

        private void Renumber(int column)
        {
            var list = columns[column];
            for (var row = 0; row < list.Count; row++)
            {
                list[row].Row = row;
            }
        }

        private void RevealFronts(List<QueueEntry> revealed)
        {
            for (var column = 0; column < columns.Length; column++)
            {
                if (columns[column].Count > 0 && !columns[column][0].IsRevealed)
                {
                    columns[column][0].IsRevealed = true;
                    revealed.Add(columns[column][0]);
                }
            }
        }

        private void Invalidate()
        {
            for (var column = 0; column < frontGroups.Length; column++)
            {
                frontGroups[column] = null;
            }
        }

        private void RequireColumn(int column)
        {
            if (column < 0 || column >= columns.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(column), column, $"Queue has columns 0..{columns.Length - 1}.");
            }
        }
    }
}
