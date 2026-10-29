using System;
using System.Collections.Generic;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// Collects one mouse stroke on the board canvas so the window can preview
    /// it while dragging and apply it as a single undo step on release. Pencil
    /// and Eraser strokes gather every cell entered, in order, without
    /// duplicates and with their mirror cells; Surprise strokes do the same
    /// without mirrors. A fast drag that skips cells is
    /// filled in along a straight line. Rectangle, Element and Select (rectangle
    /// selection) strokes keep the press and current corner, without mirrors.
    /// Cells outside the board are dropped.
    /// </summary>
    public sealed class StrokeBuilder
    {
        private readonly List<(int X, int Y)> cells = new List<(int X, int Y)>();
        private readonly HashSet<(int X, int Y)> seen = new HashSet<(int X, int Y)>();
        private int width;
        private int height;
        private Symmetry symmetry;
        private (int X, int Y) last;

        /// <summary>True between <see cref="Begin"/> and <see cref="End"/>.</summary>
        public bool IsActive { get; private set; }

        /// <summary>The tool of the stroke in progress.</summary>
        public BoardTool Tool { get; private set; }

        /// <summary>True when the stroke empties cells (Eraser, or any right-button drag).</summary>
        public bool IsErase { get; private set; }

        /// <summary>True for strokes that span a rectangle between press and current cell (Rectangle, Element, Select).</summary>
        public bool IsRectangleShaped => Tool == BoardTool.Rectangle || Tool == BoardTool.Element || Tool == BoardTool.Select;

        /// <summary>The press cell; for Rectangle the first corner.</summary>
        public (int X, int Y) Start { get; private set; }

        /// <summary>The cell the drag is over now; for Rectangle the second corner.</summary>
        public (int X, int Y) Current { get; private set; }

        /// <summary>Pencil and Eraser: every board cell of the stroke in the order first reached, mirrors included.</summary>
        public IReadOnlyList<(int X, int Y)> Cells => cells;

        /// <summary>
        /// Starts a stroke at <paramref name="start"/>. Fill is a single click and
        /// has no stroke, so it is rejected. A right-button stroke passes Eraser.
        /// </summary>
        public void Begin(BoardTool tool, Symmetry symmetry, int boardWidth, int boardHeight, (int X, int Y) start)
        {
            if (tool == BoardTool.Fill)
            {
                throw new ArgumentException("Fill applies on click and has no stroke.", nameof(tool));
            }

            if (boardWidth < 1 || boardHeight < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(boardWidth), $"Board must be at least 1x1, got {boardWidth}x{boardHeight}.");
            }

            cells.Clear();
            seen.Clear();
            Tool = tool;
            IsErase = tool == BoardTool.Eraser;
            // Surprise strokes toggle exactly the Cells entered (Module 15 plan answer).
            this.symmetry = tool == BoardTool.Surprise ? Symmetry.Off : symmetry;
            width = boardWidth;
            height = boardHeight;
            Start = start;
            Current = start;
            last = start;
            IsActive = true;
            if (!IsRectangleShaped)
            {
                AddWithMirrors(start);
            }
        }

        /// <summary>
        /// The drag reached <paramref name="cell"/>. Pencil and Eraser add every
        /// cell on the line from the previous cell; Rectangle moves its second corner.
        /// </summary>
        public void Add((int X, int Y) cell)
        {
            if (!IsActive)
            {
                throw new InvalidOperationException("Add called without Begin.");
            }

            Current = cell;
            if (IsRectangleShaped)
            {
                return;
            }

            foreach (var step in Line(last, cell))
            {
                AddWithMirrors(step);
            }

            last = cell;
        }

        /// <summary>Rectangle: the cells the rectangle would paint, clipped to the board, for the preview.</summary>
        public IReadOnlyList<(int X, int Y)> RectangleCells(bool filled)
        {
            var result = new List<(int X, int Y)>();
            var x0 = Math.Max(0, Math.Min(Start.X, Current.X));
            var x1 = Math.Min(width - 1, Math.Max(Start.X, Current.X));
            var y0 = Math.Max(0, Math.Min(Start.Y, Current.Y));
            var y1 = Math.Min(height - 1, Math.Max(Start.Y, Current.Y));
            var left = Math.Min(Start.X, Current.X);
            var right = Math.Max(Start.X, Current.X);
            var top = Math.Min(Start.Y, Current.Y);
            var bottom = Math.Max(Start.Y, Current.Y);
            for (var y = y0; y <= y1; y++)
            {
                for (var x = x0; x <= x1; x++)
                {
                    if (filled || x == left || x == right || y == top || y == bottom)
                    {
                        result.Add((x, y));
                    }
                }
            }

            return result;
        }

        /// <summary>Finishes the stroke; the collected cells stay readable until the next Begin.</summary>
        public void End() => IsActive = false;

        private void AddWithMirrors((int X, int Y) cell)
        {
            if (!IsInside(cell))
            {
                return;
            }

            AddCell(cell);
            var mirrorX = width - 1 - cell.X;
            var mirrorY = height - 1 - cell.Y;
            if (symmetry == Symmetry.Vertical || symmetry == Symmetry.Both)
            {
                AddCell((mirrorX, cell.Y));
            }

            if (symmetry == Symmetry.Horizontal || symmetry == Symmetry.Both)
            {
                AddCell((cell.X, mirrorY));
            }

            if (symmetry == Symmetry.Both)
            {
                AddCell((mirrorX, mirrorY));
            }
        }

        private void AddCell((int X, int Y) cell)
        {
            if (seen.Add(cell))
            {
                cells.Add(cell);
            }
        }

        private bool IsInside((int X, int Y) cell) => cell.X >= 0 && cell.X < width && cell.Y >= 0 && cell.Y < height;

        // Bresenham from a to b, both ends included.
        private static IEnumerable<(int X, int Y)> Line((int X, int Y) a, (int X, int Y) b)
        {
            var dx = Math.Abs(b.X - a.X);
            var dy = -Math.Abs(b.Y - a.Y);
            var sx = a.X < b.X ? 1 : -1;
            var sy = a.Y < b.Y ? 1 : -1;
            var error = dx + dy;
            var x = a.X;
            var y = a.Y;
            while (true)
            {
                yield return (x, y);
                if (x == b.X && y == b.Y)
                {
                    yield break;
                }

                var doubled = 2 * error;
                if (doubled >= dy)
                {
                    error += dy;
                    x += sx;
                }

                if (doubled <= dx)
                {
                    error += dx;
                    y += sy;
                }
            }
        }
    }
}
