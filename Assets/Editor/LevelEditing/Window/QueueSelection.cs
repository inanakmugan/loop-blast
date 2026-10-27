using System;
using System.Collections.Generic;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// The queue cells selected in the window. A cell is (column, row); row may
    /// equal the column's length, which is the placeholder at the end of the
    /// column where Insert appends. The last cell selected is the primary one,
    /// whose fields the window edits; all selected Shooters together are what
    /// Link joins.
    /// </summary>
    public sealed class QueueSelection
    {
        private readonly List<(int Column, int Row)> cells = new List<(int Column, int Row)>();

        /// <summary>Selected cells in the order they were selected.</summary>
        public IReadOnlyList<(int Column, int Row)> Cells => cells;

        /// <summary>True when nothing is selected.</summary>
        public bool IsEmpty => cells.Count == 0;

        /// <summary>The cell selected last; throws when nothing is selected.</summary>
        public (int Column, int Row) Primary =>
            cells.Count > 0 ? cells[cells.Count - 1] : throw new InvalidOperationException("Nothing is selected.");

        /// <summary>A plain click: <paramref name="cell"/> becomes the only selected cell.</summary>
        public void Select((int Column, int Row) cell)
        {
            cells.Clear();
            cells.Add(cell);
        }

        /// <summary>A Ctrl-click: adds <paramref name="cell"/> and makes it primary; an already selected cell just becomes primary.</summary>
        public void Add((int Column, int Row) cell)
        {
            cells.Remove(cell);
            cells.Add(cell);
        }

        /// <summary>Deselects everything.</summary>
        public void Clear() => cells.Clear();

        /// <summary>True when <paramref name="cell"/> is selected.</summary>
        public bool Contains((int Column, int Row) cell) => cells.Contains(cell);

        /// <summary>
        /// Drops cells that no longer exist in <paramref name="draft"/> (a
        /// removed column or a row beyond the column's placeholder), for example
        /// after an undo or a queue edit.
        /// </summary>
        public void Clamp(LevelDraft draft)
        {
            if (draft == null)
            {
                throw new ArgumentNullException(nameof(draft));
            }

            cells.RemoveAll(cell => cell.Column < 0 || cell.Column >= draft.ColumnCount || cell.Row < 0 || cell.Row > draft.Column(cell.Column).Count);
        }

        /// <summary>
        /// Follows a deleted queue column: cells in <paramref name="column"/> are
        /// dropped, cells in the columns to its right move one column left, and
        /// the selection order (and so the primary cell) is kept.
        /// </summary>
        public void RemoveColumn(int column)
        {
            cells.RemoveAll(cell => cell.Column == column);
            for (var i = 0; i < cells.Count; i++)
            {
                if (cells[i].Column > column)
                {
                    cells[i] = (cells[i].Column - 1, cells[i].Row);
                }
            }
        }

        /// <summary>The selected cells that hold a Shooter (not placeholders), in selection order.</summary>
        public IReadOnlyList<(int Column, int Row)> Shooters(LevelDraft draft)
        {
            if (draft == null)
            {
                throw new ArgumentNullException(nameof(draft));
            }

            var result = new List<(int Column, int Row)>();
            foreach (var cell in cells)
            {
                if (IsShooter(draft, cell))
                {
                    result.Add(cell);
                }
            }

            return result.AsReadOnly();
        }

        /// <summary>True when <paramref name="cell"/> holds a Shooter of <paramref name="draft"/>.</summary>
        public static bool IsShooter(LevelDraft draft, (int Column, int Row) cell) =>
            cell.Column >= 0 && cell.Column < draft.ColumnCount && cell.Row >= 0 && cell.Row < draft.Column(cell.Column).Count;
    }
}
