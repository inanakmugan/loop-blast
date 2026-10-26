using System;
using System.Collections.Generic;
using UnityEngine;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// Geometry of the queue grid in the window: a header row, then each column
    /// as cells front to back with a "+" placeholder after its last Shooter.
    /// Drawing, clicking and drag-and-drop all use these numbers, so the drop
    /// indicator is exactly where a drop lands. Pure math, testable without GUI.
    /// </summary>
    public sealed class QueueGridLayout
    {
        private readonly int[] lengths;

        /// <summary>Top-left corner of the grid.</summary>
        public Vector2 Origin { get; }

        /// <summary>Side of one square cell.</summary>
        public float CellSize { get; }

        /// <summary>Gap after each cell, horizontally and vertically.</summary>
        public float Spacing { get; }

        /// <summary>Height of the column header row above the cells.</summary>
        public float HeaderHeight { get; }

        /// <summary>Number of columns.</summary>
        public int ColumnCount => lengths.Length;

        /// <summary>Horizontal distance from one column to the next.</summary>
        public float ColumnPitch => CellSize + Spacing;

        /// <summary>Vertical distance from one row to the next.</summary>
        public float RowPitch => CellSize + Spacing;

        /// <summary>Total width of the grid.</summary>
        public float Width => ColumnCount * ColumnPitch;

        /// <summary>Total height: the header and the longest column with its placeholder.</summary>
        public float Height
        {
            get
            {
                var rows = 0;
                foreach (var length in lengths)
                {
                    rows = Math.Max(rows, length + 1);
                }

                return HeaderHeight + rows * RowPitch;
            }
        }

        /// <summary>The rect the whole grid covers.</summary>
        public Rect Bounds => new Rect(Origin.x, Origin.y, Width, Height);

        /// <summary>Lays out columns holding <paramref name="columnLengths"/> Shooters each.</summary>
        public QueueGridLayout(Vector2 origin, IReadOnlyList<int> columnLengths, float cellSize, float spacing, float headerHeight)
        {
            if (columnLengths == null)
            {
                throw new ArgumentNullException(nameof(columnLengths));
            }

            if (cellSize <= 0f || spacing < 0f || headerHeight < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(cellSize), "Cell size must be positive, spacing and header height not negative.");
            }

            lengths = new int[columnLengths.Count];
            for (var c = 0; c < lengths.Length; c++)
            {
                lengths[c] = columnLengths[c] >= 0 ? columnLengths[c] : throw new ArgumentOutOfRangeException(nameof(columnLengths), $"Column {c} has a negative length.");
            }

            Origin = origin;
            CellSize = cellSize;
            Spacing = spacing;
            HeaderHeight = headerHeight;
        }

        /// <summary>Number of Shooters in <paramref name="column"/>; its placeholder is at this row.</summary>
        public int Length(int column) => lengths[column];

        /// <summary>The header label rect of <paramref name="column"/>.</summary>
        public Rect HeaderRect(int column) => new Rect(Origin.x + column * ColumnPitch, Origin.y, CellSize, HeaderHeight);

        /// <summary>The rect of (column, row); row equal to the column's length is its placeholder.</summary>
        public Rect CellRect(int column, int row) =>
            new Rect(Origin.x + column * ColumnPitch, Origin.y + HeaderHeight + row * RowPitch, CellSize, CellSize);

        /// <summary>
        /// The Shooter or placeholder cell under <paramref name="point"/>; false in
        /// a gap, the header, or outside the grid.
        /// </summary>
        public bool TryCellAt(Vector2 point, out int column, out int row)
        {
            column = -1;
            row = -1;
            if (!TryColumnAt(point.x, out var c))
            {
                return false;
            }

            for (var r = 0; r <= lengths[c]; r++)
            {
                if (CellRect(c, r).Contains(point))
                {
                    column = c;
                    row = r;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Where a dragged Shooter released at <paramref name="point"/> would be
        /// inserted: the column under the point and the row it would take, 0..length.
        /// The upper half of a cell inserts before it, the lower half after it;
        /// the header inserts at the front; below the last Shooter, including the
        /// placeholder, appends. False outside the grid, which cancels a drop.
        /// </summary>
        public bool TryDropAt(Vector2 point, out int column, out int insertRow)
        {
            column = -1;
            insertRow = -1;
            if (!Bounds.Contains(point) || !TryColumnAt(point.x, out var c))
            {
                return false;
            }

            // The insert row is the number of cell centres above the point.
            var rowsTop = Origin.y + HeaderHeight;
            var row = (int)Math.Floor((point.y - rowsTop - CellSize / 2f) / RowPitch) + 1;
            column = c;
            insertRow = Math.Max(0, Math.Min(lengths[c], row));
            return true;
        }

        /// <summary>The drop indicator: a horizontal line of <paramref name="thickness"/> in the gap above (column, insertRow).</summary>
        public Rect IndicatorRect(int column, int insertRow, float thickness)
        {
            var y = Origin.y + HeaderHeight + insertRow * RowPitch - Spacing / 2f - thickness / 2f;
            return new Rect(Origin.x + column * ColumnPitch, y, CellSize, thickness);
        }

        /// <summary>
        /// The QueueTools.Move target row for moving (fromColumn, fromRow) to
        /// insert position (dropColumn, insertRow). False when the drop leaves the
        /// Shooter where it is (its own position, or right after itself).
        /// </summary>
        public static bool MoveTarget(int fromColumn, int fromRow, int dropColumn, int insertRow, out int toRow)
        {
            if (dropColumn != fromColumn)
            {
                toRow = insertRow;
                return true;
            }

            if (insertRow == fromRow || insertRow == fromRow + 1)
            {
                toRow = fromRow;
                return false;
            }

            // Move's row counts after the Shooter has left its place, which shifts later rows up by one.
            toRow = insertRow > fromRow ? insertRow - 1 : insertRow;
            return true;
        }

        // A column owns its cell and the gap to its right.
        private bool TryColumnAt(float x, out int column)
        {
            column = (int)Math.Floor((x - Origin.x) / ColumnPitch);
            return column >= 0 && column < ColumnCount;
        }
    }
}
