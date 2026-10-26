using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace LoopBlast.Core
{
    /// <summary>
    /// The starting Queue: a fixed number of columns, each a contiguous stack of
    /// Shooters from the front row (row 0) back. Structure is checked here. Links
    /// may join any cells (D20); whether a group can launch is
    /// <see cref="QueueRules.IsGroupLaunchable"/>'s call.
    /// </summary>
    public sealed class QueueLayout
    {
        /// <summary>Fewest Queue columns a level can have.</summary>
        public const int MinColumnCount = 1;

        /// <summary>
        /// Most Queue columns a level can have. The reference shows up to 5
        /// (MECHANICS section 5); its maximum is OPEN, so 6 leaves room (D20).
        /// </summary>
        public const int MaxColumnCount = 6;

        private readonly QueueCell[] sortedCells;
        private readonly int[] columnStart;
        private readonly int[] rowCounts;

        /// <summary>Number of columns, <see cref="MinColumnCount"/>..<see cref="MaxColumnCount"/>.</summary>
        public int ColumnCount { get; }

        /// <summary>All cells, sorted by column, then row.</summary>
        public IReadOnlyList<QueueCell> Cells { get; }

        /// <summary>The selectable cells: row 0 of every non-empty column, in column order.</summary>
        public IReadOnlyList<QueueCell> FrontRow { get; }

        /// <summary>Link groups by LinkId; each has at least 2 members, sorted by column, then row.</summary>
        public IReadOnlyDictionary<int, IReadOnlyList<QueueCell>> Links { get; }

        /// <summary>
        /// Creates a layout. Throws ArgumentException naming the queue position for
        /// a column outside 0..columnCount-1, a duplicate (column, row), a column
        /// whose rows are not contiguous from 0, or a LinkId with fewer than 2 members.
        /// </summary>
        public QueueLayout(int columnCount, IReadOnlyList<QueueCell> cells)
        {
            if (columnCount < MinColumnCount || columnCount > MaxColumnCount)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(columnCount), columnCount, $"Queue column count must be {MinColumnCount}..{MaxColumnCount}.");
            }

            if (cells == null)
            {
                throw new ArgumentNullException(nameof(cells));
            }

            ColumnCount = columnCount;
            sortedCells = new QueueCell[cells.Count];
            var seen = new HashSet<(int, int)>();
            for (var i = 0; i < cells.Count; i++)
            {
                var cell = cells[i];
                if (cell.Column >= columnCount)
                {
                    throw new ArgumentException(
                        $"Queue cell (column {cell.Column}, row {cell.Row}) is outside the {columnCount} queue columns.", nameof(cells));
                }

                if (!seen.Add((cell.Column, cell.Row)))
                {
                    throw new ArgumentException($"Duplicate queue cell (column {cell.Column}, row {cell.Row}).", nameof(cells));
                }

                sortedCells[i] = cell;
            }

            Array.Sort(sortedCells, CompareByPosition);

            columnStart = new int[columnCount];
            rowCounts = new int[columnCount];
            var front = new List<QueueCell>();
            var links = new Dictionary<int, List<QueueCell>>();
            for (var i = 0; i < sortedCells.Length; i++)
            {
                var cell = sortedCells[i];
                if (cell.Row != rowCounts[cell.Column])
                {
                    throw new ArgumentException(
                        $"Queue column {cell.Column} has a gap: row {cell.Row} follows {rowCounts[cell.Column]} rows; rows must be contiguous from 0.",
                        nameof(cells));
                }

                if (cell.Row == 0)
                {
                    columnStart[cell.Column] = i;
                    front.Add(cell);
                }

                rowCounts[cell.Column]++;

                if (cell.LinkId.HasValue)
                {
                    if (!links.TryGetValue(cell.LinkId.Value, out var members))
                    {
                        members = new List<QueueCell>();
                        links.Add(cell.LinkId.Value, members);
                    }

                    members.Add(cell);
                }
            }

            var readOnlyLinks = new Dictionary<int, IReadOnlyList<QueueCell>>();
            foreach (var pair in links)
            {
                if (pair.Value.Count < 2)
                {
                    var only = pair.Value[0];
                    throw new ArgumentException(
                        $"Link {pair.Key} has only one member, (column {only.Column}, row {only.Row}); links need at least 2.",
                        nameof(cells));
                }

                readOnlyLinks.Add(pair.Key, pair.Value.AsReadOnly());
            }

            Cells = Array.AsReadOnly(sortedCells);
            FrontRow = front.AsReadOnly();
            Links = new ReadOnlyDictionary<int, IReadOnlyList<QueueCell>>(readOnlyLinks);
        }

        /// <summary>Number of Shooters in <paramref name="column"/>; throws for a column outside the layout.</summary>
        public int RowCount(int column)
        {
            RequireColumn(column);
            return rowCounts[column];
        }

        /// <summary>
        /// The cell at (column, row), or null when that column has no such row.
        /// Throws for a column outside the layout.
        /// </summary>
        public QueueCell? Get(int column, int row)
        {
            RequireColumn(column);
            if (row < 0 || row >= rowCounts[column])
            {
                return null;
            }

            return sortedCells[columnStart[column] + row];
        }

        private void RequireColumn(int column)
        {
            if (column < 0 || column >= ColumnCount)
            {
                throw new ArgumentOutOfRangeException(nameof(column), column, $"Queue has columns 0..{ColumnCount - 1}.");
            }
        }

        private static int CompareByPosition(QueueCell a, QueueCell b)
        {
            var byColumn = a.Column.CompareTo(b.Column);
            return byColumn != 0 ? byColumn : a.Row.CompareTo(b.Row);
        }
    }
}
