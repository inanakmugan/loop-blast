using System;
using System.Collections.Generic;
using LoopBlast.Core;

namespace LoopBlast.Simulation
{
    /// <summary>
    /// The Queue during play: the level's immutable layout plus a cursor per
    /// column. Only the front cell of each column is selectable (MECHANICS 5);
    /// a linked group is launchable only when every member is at its column's
    /// front, which is exactly "horizontal and fully exposed" (5.2). A hidden
    /// cell counts as revealed once it has been the front of its column (5.1).
    /// </summary>
    public sealed class QueueState
    {
        private static readonly IReadOnlyList<QueueCell> NoCells = Array.AsReadOnly(new QueueCell[0]);

        private readonly int[] frontIndex;
        private readonly IReadOnlyList<QueueCell>[][] groupOf;

        /// <summary>The level's starting Queue.</summary>
        public QueueLayout Layout { get; }

        /// <summary>Number of columns.</summary>
        public int ColumnCount => Layout.ColumnCount;

        /// <summary>Shooters not yet launched.</summary>
        public int Remaining { get; private set; }

        /// <summary>Wraps <paramref name="layout"/> with every column at row 0.</summary>
        public QueueState(QueueLayout layout)
        {
            Layout = layout ?? throw new ArgumentNullException(nameof(layout));
            frontIndex = new int[layout.ColumnCount];
            Remaining = layout.Cells.Count;
            groupOf = new IReadOnlyList<QueueCell>[layout.ColumnCount][];
            for (var column = 0; column < layout.ColumnCount; column++)
            {
                var rows = layout.RowCount(column);
                groupOf[column] = new IReadOnlyList<QueueCell>[rows];
                for (var row = 0; row < rows; row++)
                {
                    var cell = layout.Get(column, row).Value;
                    groupOf[column][row] = cell.LinkId.HasValue
                        ? layout.Links[cell.LinkId.Value]
                        : Array.AsReadOnly(new[] { cell });
                }
            }
        }

        /// <summary>Cells of <paramref name="column"/> already launched; the front cell's row.</summary>
        public int FrontIndex(int column)
        {
            RequireColumn(column);
            return frontIndex[column];
        }

        /// <summary>The selectable cell of <paramref name="column"/>, or null when the column is empty.</summary>
        public QueueCell? Front(int column)
        {
            RequireColumn(column);
            return Layout.Get(column, frontIndex[column]);
        }

        /// <summary>True when (column, row) is the current front of its column.</summary>
        public bool IsFront(int column, int row)
        {
            RequireColumn(column);
            return row == frontIndex[column] && row < Layout.RowCount(column);
        }

        /// <summary>
        /// True when the cell's Color and Ammo may be shown: it is not hidden, or it
        /// has reached the front of its column. Launched cells stay revealed.
        /// </summary>
        public bool IsRevealed(int column, int row)
        {
            var cell = Layout.Get(column, row);
            if (!cell.HasValue)
            {
                throw new ArgumentOutOfRangeException(nameof(row), row, $"Queue column {column} has no row {row}.");
            }

            return !cell.Value.Shooter.Hidden || row <= frontIndex[column];
        }

        /// <summary>
        /// The front cell of <paramref name="column"/> together with its link
        /// members (sorted by column, then row), or just the front cell when it is
        /// unlinked; empty when the column is empty. Allocation-free.
        /// </summary>
        public IReadOnlyList<QueueCell> FrontGroup(int column)
        {
            RequireColumn(column);
            var row = frontIndex[column];
            return row < groupOf[column].Length ? groupOf[column][row] : NoCells;
        }

        /// <summary>True when the column has a front Shooter and every member of its group is at the front of its own column.</summary>
        public bool IsFrontGroupLaunchable(int column)
        {
            var group = FrontGroup(column);
            if (group.Count == 0)
            {
                return false;
            }

            for (var i = 0; i < group.Count; i++)
            {
                if (frontIndex[group[i].Column] != group[i].Row)
                {
                    return false;
                }
            }

            return true;
        }

        // The cell (column, row) and its link members, for any cell of the layout.
        internal IReadOnlyList<QueueCell> GroupOf(int column, int row) => groupOf[column][row];

        // Launches the front cell of column; returns the new front cell, if any.
        internal QueueCell? Advance(int column)
        {
            frontIndex[column]++;
            Remaining--;
            return Layout.Get(column, frontIndex[column]);
        }

        private void RequireColumn(int column)
        {
            if (column < 0 || column >= frontIndex.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(column), column, $"Queue has columns 0..{frontIndex.Length - 1}.");
            }
        }
    }
}
