using System;
using System.Collections.Generic;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// What is selected on the board: a rectangle of Cells (Cubes or empty
    /// Cells), possibly none, plus a set of elements. Elements are remembered by
    /// their rectangle and <see cref="DraftElement.Anchor"/> rather than their
    /// index: elements never share a Cell, so the pair names exactly one element
    /// (two Snakes may share a bounding rectangle, never a Cell), and it survives
    /// index shifts, colour or hit count edits and a Snake's Reverse. Each
    /// selected element's Cells are kept too, so a Cell inside a selected
    /// Snake's rectangle but off its path is not selected. <see cref="SelectionTools"/>
    /// reads it; the window keeps one and calls <see cref="Clamp"/> whenever the draft changes.
    /// </summary>
    public sealed class BoardSelection
    {
        private readonly List<(int X, int Y, int Width, int Height)> elementRects = new List<(int X, int Y, int Width, int Height)>();
        private readonly List<(int X, int Y)> elementAnchors = new List<(int X, int Y)>();
        private readonly List<(int X, int Y)[]> elementCells = new List<(int X, int Y)[]>();
        private (int X, int Y, int Width, int Height)? cells;
        private int boardWidth;
        private int boardHeight;

        /// <summary>The selected Cell rectangle, or null when no Cells are selected.</summary>
        public (int X, int Y, int Width, int Height)? Cells => cells;

        /// <summary>Rectangles of the selected elements; a Snake's is its bounding rectangle.</summary>
        public IReadOnlyList<(int X, int Y, int Width, int Height)> ElementRects => elementRects;

        /// <summary>True when neither Cells nor elements are selected.</summary>
        public bool IsEmpty => !cells.HasValue && elementRects.Count == 0;

        /// <summary>The smallest rectangle covering the Cells and every selected element; null when empty.</summary>
        public (int X, int Y, int Width, int Height)? Bounds
        {
            get
            {
                if (IsEmpty)
                {
                    return null;
                }

                var left = int.MaxValue;
                var top = int.MaxValue;
                var right = int.MinValue;
                var bottom = int.MinValue;
                if (cells.HasValue)
                {
                    Grow(cells.Value, ref left, ref top, ref right, ref bottom);
                }

                foreach (var rect in elementRects)
                {
                    Grow(rect, ref left, ref top, ref right, ref bottom);
                }

                return (left, top, right - left, bottom - top);
            }
        }

        /// <summary>Selects the single Cell (x, y). Throws outside the board.</summary>
        public void SelectCell(LevelDraft draft, int x, int y)
        {
            RequireDraft(draft);
            if (!draft.IsInside(x, y))
            {
                throw new ArgumentOutOfRangeException(nameof(x), $"Cell ({x}, {y}) is outside the {draft.Width}x{draft.Height} board.");
            }

            Start(draft);
            cells = (x, y, 1, 1);
        }

        /// <summary>Selects element <paramref name="index"/> alone, without Cells.</summary>
        public void SelectElement(LevelDraft draft, int index)
        {
            RequireDraft(draft);
            if (index < 0 || index >= draft.Elements.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, $"Draft has elements 0..{draft.Elements.Count - 1}.");
            }

            Start(draft);
            AddElement(draft.Elements[index]);
        }

        /// <summary>
        /// Selects the rectangle with corners (x0, y0) and (x1, y1), inclusive, in
        /// either order, clipped to the board, plus every element lying fully
        /// inside it. A rectangle wholly off the board selects nothing.
        /// </summary>
        public void SelectRectangle(LevelDraft draft, int x0, int y0, int x1, int y1)
        {
            RequireDraft(draft);
            Start(draft);
            var left = Math.Max(0, Math.Min(x0, x1));
            var top = Math.Max(0, Math.Min(y0, y1));
            var right = Math.Min(draft.Width - 1, Math.Max(x0, x1));
            var bottom = Math.Min(draft.Height - 1, Math.Max(y0, y1));
            if (left > right || top > bottom)
            {
                return;
            }

            var rect = (left, top, right - left + 1, bottom - top + 1);
            cells = rect;
            foreach (var element in draft.Elements)
            {
                if (IsInside(RectOf(element), rect))
                {
                    AddElement(element);
                }
            }
        }

        /// <summary>Selects what pasting <paramref name="clipboard"/> with its top-left at (x, y) placed.</summary>
        public void SelectPasted(LevelDraft draft, SelectionClipboard clipboard, int x, int y)
        {
            RequireDraft(draft);
            if (clipboard == null)
            {
                throw new ArgumentNullException(nameof(clipboard));
            }

            Start(draft);
            if (clipboard.Cells.HasValue)
            {
                var rect = clipboard.Cells.Value;
                cells = (rect.X + x, rect.Y + y, rect.Width, rect.Height);
            }

            foreach (var element in clipboard.Elements)
            {
                AddElement(element.WithPosition(element.X + x, element.Y + y));
            }
        }

        /// <summary>Shifts everything selected by (dx, dy), after a move or nudge of the same content.</summary>
        public void Offset(int dx, int dy)
        {
            if (cells.HasValue)
            {
                var rect = cells.Value;
                cells = (rect.X + dx, rect.Y + dy, rect.Width, rect.Height);
            }

            for (var i = 0; i < elementRects.Count; i++)
            {
                var rect = elementRects[i];
                elementRects[i] = (rect.X + dx, rect.Y + dy, rect.Width, rect.Height);
                elementAnchors[i] = (elementAnchors[i].X + dx, elementAnchors[i].Y + dy);
                var shifted = elementCells[i];
                for (var c = 0; c < shifted.Length; c++)
                {
                    shifted[c] = (shifted[c].X + dx, shifted[c].Y + dy);
                }
            }
        }

        /// <summary>Deselects everything.</summary>
        public void Clear()
        {
            cells = null;
            elementRects.Clear();
            elementAnchors.Clear();
            elementCells.Clear();
        }

        /// <summary>
        /// Clears the whole selection when it no longer matches
        /// <paramref name="draft"/>: the board was resized, or a selected element
        /// is no longer at its rectangle (removed or moved, for example by an undo).
        /// </summary>
        public void Clamp(LevelDraft draft)
        {
            RequireDraft(draft);
            if (IsEmpty)
            {
                return;
            }

            if (draft.Width != boardWidth || draft.Height != boardHeight || !MatchesDraft(draft))
            {
                Clear();
            }
        }

        /// <summary>
        /// Deselects only the selected elements that are no longer in
        /// <paramref name="draft"/> (an erase stroke removed them), keeping the
        /// rest of the selection; unlike <see cref="Clamp"/>, which clears it all.
        /// </summary>
        public void DropMissingElements(LevelDraft draft)
        {
            RequireDraft(draft);
            for (var i = elementRects.Count - 1; i >= 0; i--)
            {
                if (IndexOf(draft, i) < 0)
                {
                    elementRects.RemoveAt(i);
                    elementAnchors.RemoveAt(i);
                    elementCells.RemoveAt(i);
                }
            }
        }

        /// <summary>True when every selected element is still at its rectangle in <paramref name="draft"/>.</summary>
        public bool MatchesDraft(LevelDraft draft)
        {
            RequireDraft(draft);
            for (var i = 0; i < elementRects.Count; i++)
            {
                if (IndexOf(draft, i) < 0)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>True when (x, y) is a selected Cell or a Cell of a selected element.</summary>
        public bool Contains(int x, int y)
        {
            if (cells.HasValue && ContainsCell(cells.Value, x, y))
            {
                return true;
            }

            for (var i = 0; i < elementRects.Count; i++)
            {
                if (!ContainsCell(elementRects[i], x, y))
                {
                    continue;
                }

                foreach (var cell in elementCells[i])
                {
                    if (cell.X == x && cell.Y == y)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>Current indices of the selected elements in <paramref name="draft"/>, ascending; missing ones are left out.</summary>
        public IReadOnlyList<int> ElementIndices(LevelDraft draft)
        {
            RequireDraft(draft);
            var result = new List<int>();
            for (var i = 0; i < elementRects.Count; i++)
            {
                var index = IndexOf(draft, i);
                if (index >= 0)
                {
                    result.Add(index);
                }
            }

            result.Sort();
            return result.AsReadOnly();
        }

        /// <summary>True when element <paramref name="index"/> of <paramref name="draft"/> is selected.</summary>
        public bool IsElementSelected(LevelDraft draft, int index)
        {
            RequireDraft(draft);
            if (index < 0 || index >= draft.Elements.Count)
            {
                return false;
            }

            var element = draft.Elements[index];
            for (var i = 0; i < elementRects.Count; i++)
            {
                if (elementRects[i] == RectOf(element) && elementAnchors[i] == element.Anchor)
                {
                    return true;
                }
            }

            return false;
        }

        internal static (int X, int Y, int Width, int Height) RectOf(DraftElement element) => (element.X, element.Y, element.Width, element.Height);

        internal static bool Intersects((int X, int Y, int Width, int Height) a, (int X, int Y, int Width, int Height) b) =>
            a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;

        private static bool IsInside((int X, int Y, int Width, int Height) inner, (int X, int Y, int Width, int Height) outer) =>
            inner.X >= outer.X && inner.Y >= outer.Y && inner.X + inner.Width <= outer.X + outer.Width && inner.Y + inner.Height <= outer.Y + outer.Height;

        private static bool ContainsCell((int X, int Y, int Width, int Height) rect, int x, int y) =>
            x >= rect.X && x < rect.X + rect.Width && y >= rect.Y && y < rect.Y + rect.Height;

        // The draft index of selected element entry, or -1 when no element has its rectangle and anchor.
        private int IndexOf(LevelDraft draft, int entry)
        {
            for (var i = 0; i < draft.Elements.Count; i++)
            {
                var element = draft.Elements[i];
                if (RectOf(element) == elementRects[entry] && element.Anchor == elementAnchors[entry])
                {
                    return i;
                }
            }

            return -1;
        }

        private void AddElement(DraftElement element)
        {
            elementRects.Add(RectOf(element));
            elementAnchors.Add(element.Anchor);
            var copy = new List<(int X, int Y)>(element.Cells).ToArray();
            elementCells.Add(copy);
        }

        private static void Grow((int X, int Y, int Width, int Height) rect, ref int left, ref int top, ref int right, ref int bottom)
        {
            left = Math.Min(left, rect.X);
            top = Math.Min(top, rect.Y);
            right = Math.Max(right, rect.X + rect.Width);
            bottom = Math.Max(bottom, rect.Y + rect.Height);
        }

        // Every Select* replaces the selection and records the board size it was made on.
        private void Start(LevelDraft draft)
        {
            Clear();
            boardWidth = draft.Width;
            boardHeight = draft.Height;
        }

        private static void RequireDraft(LevelDraft draft)
        {
            if (draft == null)
            {
                throw new ArgumentNullException(nameof(draft));
            }
        }
    }
}
