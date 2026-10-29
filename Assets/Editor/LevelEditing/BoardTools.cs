using System;
using System.Collections.Generic;
using LoopBlast.Core;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>Where the old picture sits inside a resized board.</summary>
    public enum ResizeAnchor
    {
        TopLeft,
        Top,
        TopRight,
        Left,
        Center,
        Right,
        BottomLeft,
        Bottom,
        BottomRight
    }

    /// <summary>The mirror line(s) of <see cref="BoardTools.SymmetricPencil"/>.</summary>
    public enum SymmetryAxis
    {
        /// <summary>Mirror left-right across the vertical centre line.</summary>
        Vertical,

        /// <summary>Mirror top-bottom across the horizontal centre line.</summary>
        Horizontal,

        /// <summary>Both lines: four cells.</summary>
        Both
    }

    /// <summary>
    /// Board painting operations for <see cref="DraftEditor.Apply"/>. Cells
    /// outside the board are ignored, never thrown for, so a drag that leaves the
    /// board is harmless. A color that is not a palette index throws, so the
    /// step rolls back.
    /// </summary>
    public static class BoardTools
    {
        /// <summary>Paints one cell; an element Cell is skipped.</summary>
        public static void Pencil(LevelDraft draft, int x, int y, int color)
        {
            RequireColor(draft, color);
            PaintCube(draft, x, y, color);
        }

        /// <summary>Empties one cell.</summary>
        public static void Erase(LevelDraft draft, int x, int y)
        {
            RequireDraft(draft);
            if (draft.IsInside(x, y))
            {
                draft.SetCell(x, y, LevelDraft.EmptyCell);
            }
        }

        /// <summary>
        /// An erase stroke that also removes elements (the right mouse button):
        /// every Cube on <paramref name="cells"/> is emptied, and every element
        /// touched by even one of them is removed whole, since elements are
        /// rectangles and are never cut. Returns the removed element count. Cells
        /// outside the board are ignored.
        /// </summary>
        public static int EraseWithElements(LevelDraft draft, IReadOnlyList<(int X, int Y)> cells)
        {
            var touched = ElementsOnCells(draft, cells);
            for (var i = touched.Count - 1; i >= 0; i--)
            {
                draft.ElementList.RemoveAt(touched[i]);
            }

            foreach (var cell in cells)
            {
                Erase(draft, cell.X, cell.Y);
            }

            return touched.Count;
        }

        /// <summary>
        /// Indices, ascending, of the elements covering at least one of
        /// <paramref name="cells"/>: what <see cref="EraseWithElements"/> removes,
        /// and what the window outlines in red while the stroke is dragged.
        /// </summary>
        public static IReadOnlyList<int> ElementsOnCells(LevelDraft draft, IReadOnlyList<(int X, int Y)> cells)
        {
            RequireDraft(draft);
            if (cells == null)
            {
                throw new ArgumentNullException(nameof(cells));
            }

            var result = new List<int>();
            for (var i = 0; i < draft.Elements.Count; i++)
            {
                foreach (var cell in cells)
                {
                    if (draft.Elements[i].Contains(cell.X, cell.Y))
                    {
                        result.Add(i);
                        break;
                    }
                }
            }

            return result.AsReadOnly();
        }

        /// <summary>
        /// Paints the 4-connected region of cells that hold the same value as
        /// (x, y); an empty region is a region like any other. Element Cells are
        /// walls: never part of a region, and a click on one does nothing.
        /// </summary>
        public static void Fill(LevelDraft draft, int x, int y, int color)
        {
            RequireColor(draft, color);
            if (!draft.IsInside(x, y) || draft.ElementAt(x, y) >= 0)
            {
                return;
            }

            var target = draft[x, y];
            if (target == color)
            {
                return;
            }

            var pending = new Stack<(int X, int Y)>();
            pending.Push((x, y));
            while (pending.Count > 0)
            {
                var (cx, cy) = pending.Pop();
                if (!draft.IsInside(cx, cy) || draft[cx, cy] != target || draft.ElementAt(cx, cy) >= 0)
                {
                    continue;
                }

                draft.SetCell(cx, cy, color);
                pending.Push((cx + 1, cy));
                pending.Push((cx - 1, cy));
                pending.Push((cx, cy + 1));
                pending.Push((cx, cy - 1));
            }
        }

        /// <summary>
        /// Paints the rectangle with corners (x0, y0) and (x1, y1), inclusive, in
        /// either order: every cell when <paramref name="filled"/>, else its border.
        /// The part outside the board and element Cells are skipped.
        /// </summary>
        public static void Rectangle(LevelDraft draft, int x0, int y0, int x1, int y1, int color, bool filled)
        {
            RequireColor(draft, color);
            var left = Math.Min(x0, x1);
            var right = Math.Max(x0, x1);
            var top = Math.Min(y0, y1);
            var bottom = Math.Max(y0, y1);
            for (var y = Math.Max(top, 0); y <= Math.Min(bottom, draft.Height - 1); y++)
            {
                for (var x = Math.Max(left, 0); x <= Math.Min(right, draft.Width - 1); x++)
                {
                    var isBorder = x == left || x == right || y == top || y == bottom;
                    if (filled || isBorder)
                    {
                        PaintCube(draft, x, y, color);
                    }
                }
            }
        }

        /// <summary>
        /// Changes the board size. The old picture keeps its place at
        /// <paramref name="anchor"/>; new cells are empty and cut cells are
        /// dropped. Elements move with the picture; one that no longer fits
        /// entirely is dropped. With a centred anchor and an odd difference, the
        /// extra column or row added or cut is on the right or bottom. Throws for
        /// a size below 1x1.
        /// </summary>
        public static void Resize(LevelDraft draft, int newWidth, int newHeight, ResizeAnchor anchor)
        {
            RequireDraft(draft);
            if (newWidth < 1 || newHeight < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(newWidth), $"Board must be at least 1x1, got {newWidth}x{newHeight}.");
            }

            var offsetX = Offset(Column(anchor), draft.Width, newWidth);
            var offsetY = Offset(Row(anchor), draft.Height, newHeight);
            var grid = new int[newWidth, newHeight];
            var flags = new bool[newWidth, newHeight];
            LevelDraft.Fill(grid, LevelDraft.EmptyCell);
            for (var y = 0; y < draft.Height; y++)
            {
                for (var x = 0; x < draft.Width; x++)
                {
                    var nx = x + offsetX;
                    var ny = y + offsetY;
                    if (nx >= 0 && nx < newWidth && ny >= 0 && ny < newHeight)
                    {
                        grid[nx, ny] = draft[x, y];
                        flags[nx, ny] = draft.IsSurprise(x, y);
                    }
                }
            }

            draft.ReplaceCells(grid, flags);
            var elements = draft.ElementList;
            for (var i = elements.Count - 1; i >= 0; i--)
            {
                var moved = elements[i].WithPosition(elements[i].X + offsetX, elements[i].Y + offsetY);
                if (ElementTools.Fits(moved, newWidth, newHeight))
                {
                    elements[i] = moved;
                }
                else
                {
                    elements.RemoveAt(i);
                }
            }
        }

        /// <summary>Flips the board left-right, elements included; a horizontal Door's housing changes ends.</summary>
        public static void MirrorHorizontal(LevelDraft draft)
        {
            RequireDraft(draft);
            var grid = new int[draft.Width, draft.Height];
            var flags = new bool[draft.Width, draft.Height];
            for (var y = 0; y < draft.Height; y++)
            {
                for (var x = 0; x < draft.Width; x++)
                {
                    grid[draft.Width - 1 - x, y] = draft[x, y];
                    flags[draft.Width - 1 - x, y] = draft.IsSurprise(x, y);
                }
            }

            draft.ReplaceCells(grid, flags);
            var elements = draft.ElementList;
            for (var i = 0; i < elements.Count; i++)
            {
                elements[i] = elements[i].WithPosition(draft.Width - elements[i].X - elements[i].Width, elements[i].Y);
                if (elements[i].Type == ElementType.Door && elements[i].Width > 1)
                {
                    elements[i] = elements[i].WithHousingFlipped();
                }
            }
        }

        /// <summary>Flips the board top-bottom, elements included; a vertical Door's housing changes ends.</summary>
        public static void MirrorVertical(LevelDraft draft)
        {
            RequireDraft(draft);
            var grid = new int[draft.Width, draft.Height];
            var flags = new bool[draft.Width, draft.Height];
            for (var y = 0; y < draft.Height; y++)
            {
                for (var x = 0; x < draft.Width; x++)
                {
                    grid[x, draft.Height - 1 - y] = draft[x, y];
                    flags[x, draft.Height - 1 - y] = draft.IsSurprise(x, y);
                }
            }

            draft.ReplaceCells(grid, flags);
            var elements = draft.ElementList;
            for (var i = 0; i < elements.Count; i++)
            {
                elements[i] = elements[i].WithPosition(elements[i].X, draft.Height - elements[i].Y - elements[i].Height);
                if (elements[i].Type == ElementType.Door && elements[i].Height > 1)
                {
                    elements[i] = elements[i].WithHousingFlipped();
                }
            }
        }

        /// <summary>Empties the board: every Cube and every element.</summary>
        public static void Clear(LevelDraft draft)
        {
            RequireDraft(draft);
            var grid = new int[draft.Width, draft.Height];
            LevelDraft.Fill(grid, LevelDraft.EmptyCell);
            draft.ReplaceCells(grid);
            draft.ElementList.Clear();
        }

        /// <summary>
        /// Paints (x, y) and its mirror image across <paramref name="axis"/>. On an
        /// odd size the centre line mirrors onto itself. Ignored when (x, y) is
        /// outside the board; each element Cell among them is skipped.
        /// </summary>
        public static void SymmetricPencil(LevelDraft draft, int x, int y, int color, SymmetryAxis axis)
        {
            RequireColor(draft, color);
            if (!draft.IsInside(x, y))
            {
                return;
            }

            var mirrorX = draft.Width - 1 - x;
            var mirrorY = draft.Height - 1 - y;
            PaintCube(draft, x, y, color);
            if (axis == SymmetryAxis.Vertical || axis == SymmetryAxis.Both)
            {
                PaintCube(draft, mirrorX, y, color);
            }

            if (axis == SymmetryAxis.Horizontal || axis == SymmetryAxis.Both)
            {
                PaintCube(draft, x, mirrorY, color);
            }

            if (axis == SymmetryAxis.Both)
            {
                PaintCube(draft, mirrorX, mirrorY, color);
            }
        }

        /// <summary>Every cell of color <paramref name="from"/> becomes <paramref name="to"/>.</summary>
        public static void ReplaceColor(LevelDraft draft, int from, int to)
        {
            RequireColor(draft, from);
            RequireColor(draft, to);
            for (var y = 0; y < draft.Height; y++)
            {
                for (var x = 0; x < draft.Width; x++)
                {
                    if (draft[x, y] == from)
                    {
                        draft.SetCell(x, y, to);
                    }
                }
            }
        }

        /// <summary>
        /// Replaces the whole board, size included, with a copy of
        /// <paramref name="grid"/> (indexed [x, y], row 0 at the top): how an
        /// imported picture lands in the draft. A Surprise flag stays on a Cell
        /// that still holds a Cube and is dropped elsewhere. Elements stay: one that no longer
        /// fits the new size is dropped, and the Cubes under the others are
        /// dropped. Throws for a size below 1x1 or a value that is neither
        /// <see cref="LevelDraft.EmptyCell"/> nor a palette index.
        /// </summary>
        public static void SetCells(LevelDraft draft, int[,] grid)
        {
            RequireDraft(draft);
            if (grid == null)
            {
                throw new ArgumentNullException(nameof(grid));
            }

            if (grid.GetLength(0) < 1 || grid.GetLength(1) < 1)
            {
                throw new ArgumentException($"Board must be at least 1x1, got {grid.GetLength(0)}x{grid.GetLength(1)}.", nameof(grid));
            }

            for (var y = 0; y < grid.GetLength(1); y++)
            {
                for (var x = 0; x < grid.GetLength(0); x++)
                {
                    var value = grid[x, y];
                    if (value != LevelDraft.EmptyCell && (value < 0 || value >= draft.Palette.Count))
                    {
                        throw new ArgumentException(
                            $"Cell ({x}, {y}) uses color index {value}, which is not in the {draft.Palette.Count}-entry palette.", nameof(grid));
                    }
                }
            }

            // A Surprise flag stays where the new picture still has a Cube, like painting (Module 15).
            var flags = new bool[grid.GetLength(0), grid.GetLength(1)];
            for (var y = 0; y < Math.Min(draft.Height, flags.GetLength(1)); y++)
            {
                for (var x = 0; x < Math.Min(draft.Width, flags.GetLength(0)); x++)
                {
                    flags[x, y] = draft.IsSurprise(x, y);
                }
            }

            draft.ReplaceCells((int[,])grid.Clone(), flags);
            var elements = draft.ElementList;
            for (var i = elements.Count - 1; i >= 0; i--)
            {
                if (ElementTools.Fits(elements[i], draft.Width, draft.Height))
                {
                    ElementTools.ClearCubesUnder(draft, elements[i]);
                }
                else
                {
                    elements.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// A Surprise tool stroke (Module 15): the first Cell of
        /// <paramref name="cells"/> that holds a Cube decides whether the stroke
        /// sets or clears the flag, and every Cube of the stroke gets that value.
        /// Empty Cells, element Cells and Cells off the board are skipped. Returns
        /// the number of Cubes changed.
        /// </summary>
        public static int ToggleSurprise(LevelDraft draft, IReadOnlyList<(int X, int Y)> cells)
        {
            RequireDraft(draft);
            if (cells == null)
            {
                throw new ArgumentNullException(nameof(cells));
            }

            bool? value = null;
            var changed = 0;
            foreach (var cell in cells)
            {
                if (!draft.IsInside(cell.X, cell.Y) || draft[cell.X, cell.Y] == LevelDraft.EmptyCell || draft.ElementAt(cell.X, cell.Y) >= 0)
                {
                    continue;
                }

                if (!value.HasValue)
                {
                    value = !draft.IsSurprise(cell.X, cell.Y);
                }

                if (draft.IsSurprise(cell.X, cell.Y) != value.Value)
                {
                    draft.SetSurprise(cell.X, cell.Y, value.Value);
                    changed++;
                }
            }

            return changed;
        }

        // Sets one Cube unless (x, y) is off the board or an element Cell.
        private static void PaintCube(LevelDraft draft, int x, int y, int color)
        {
            if (draft.IsInside(x, y) && draft.ElementAt(x, y) < 0)
            {
                draft.SetCell(x, y, color);
            }
        }

        private static void RequireDraft(LevelDraft draft)
        {
            if (draft == null)
            {
                throw new ArgumentNullException(nameof(draft));
            }
        }

        private static void RequireColor(LevelDraft draft, int color)
        {
            RequireDraft(draft);
            if (color < 0 || color >= draft.Palette.Count)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(color), color, $"Color index {color} is not in the {draft.Palette.Count}-entry palette.");
            }
        }

        // -1 anchors left/top, 0 centre, 1 right/bottom.
        private static int Column(ResizeAnchor anchor)
        {
            switch (anchor)
            {
                case ResizeAnchor.TopLeft:
                case ResizeAnchor.Left:
                case ResizeAnchor.BottomLeft:
                    return -1;
                case ResizeAnchor.TopRight:
                case ResizeAnchor.Right:
                case ResizeAnchor.BottomRight:
                    return 1;
                default:
                    return 0;
            }
        }

        private static int Row(ResizeAnchor anchor)
        {
            switch (anchor)
            {
                case ResizeAnchor.TopLeft:
                case ResizeAnchor.Top:
                case ResizeAnchor.TopRight:
                    return -1;
                case ResizeAnchor.BottomLeft:
                case ResizeAnchor.Bottom:
                case ResizeAnchor.BottomRight:
                    return 1;
                default:
                    return 0;
            }
        }

        private static int Offset(int side, int oldSize, int newSize)
        {
            var difference = newSize - oldSize;
            if (side < 0)
            {
                return 0;
            }

            // Truncation toward zero puts the odd cell on the right or bottom both
            // when growing (+3 -> 1 before, 2 after) and when shrinking (-3 -> 1 cut before, 2 after).
            return side > 0 ? difference : difference / 2;
        }
    }
}
