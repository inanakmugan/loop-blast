using System;
using System.Collections.Generic;
using LoopBlast.Core;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// Board selection operations for <see cref="DraftEditor.Apply"/>. Move and
    /// Paste overwrite whatever the target holds that is not being placed: the
    /// placed rectangle replaces the Cubes it covers (its empty Cells included),
    /// and an element touched by even one target Cell is removed whole, because
    /// elements are never cut; a Snake counts only its path Cells, as target and
    /// as touched element. Ice is never touched by a placed Cell rectangle,
    /// since Cubes may lie under it, and a moved or pasted Ice keeps the Cubes
    /// at its target and leaves those at its source (D46). Only targets off the board are
    /// rejected; a rejection throws, so the step rolls back.
    /// </summary>
    public static class SelectionTools
    {
        /// <summary>Empties the selected Cells' Cubes and removes the selected elements.</summary>
        public static void Delete(LevelDraft draft, BoardSelection selection)
        {
            var selected = RequireMatching(draft, selection);
            if (selection.Cells.HasValue)
            {
                ClearRect(draft, selection.Cells.Value);
            }

            for (var i = selected.Count - 1; i >= 0; i--)
            {
                draft.ElementList.RemoveAt(selected[i]);
            }
        }

        /// <summary>
        /// Moves the selected Cubes and elements together by (dx, dy) and returns
        /// how many other elements the target removed. The remaining elements
        /// keep their order. Throws when any target Cell is off the board.
        /// </summary>
        public static int Move(LevelDraft draft, BoardSelection selection, int dx, int dy)
        {
            var selected = RequireMatching(draft, selection);
            if (selection.IsEmpty)
            {
                throw new InvalidOperationException("Nothing is selected.");
            }

            if (selection.Cells.HasValue)
            {
                RequireOnBoard(draft, Shift(selection.Cells.Value, dx, dy));
            }

            foreach (var index in selected)
            {
                RequireOnBoard(draft, Shift(BoardSelection.RectOf(draft.Elements[index]), dx, dy));
            }

            var touched = TouchedElements(draft, selection, dx, dy);
            if (selection.Cells.HasValue)
            {
                var source = selection.Cells.Value;
                var values = ReadRect(draft, source);
                var flags = ReadFlags(draft, source);
                ClearRect(draft, source);
                WriteRect(draft, values, flags, source.X + dx, source.Y + dy);
            }

            var kept = new List<DraftElement>();
            var moved = new List<DraftElement>();
            for (var i = 0; i < draft.Elements.Count; i++)
            {
                var element = draft.Elements[i];
                if (Contains(touched, i))
                {
                    continue;
                }

                if (Contains(selected, i))
                {
                    element = element.WithPosition(element.X + dx, element.Y + dy);
                    moved.Add(element);
                }

                kept.Add(element);
            }

            draft.ElementList.Clear();
            draft.ElementList.AddRange(kept);
            foreach (var element in moved)
            {
                ElementTools.ClearCubesUnder(draft, element);
            }

            return touched.Count;
        }

        /// <summary>
        /// Indices, ascending, of the elements outside the selection that a Move by
        /// (dx, dy) would remove: those touched by the moved Cell rectangle or a
        /// moved element. Target Cells off the board are not checked here.
        /// </summary>
        public static IReadOnlyList<int> TouchedElements(LevelDraft draft, BoardSelection selection, int dx, int dy)
        {
            var selected = RequireMatching(draft, selection);
            (int X, int Y, int Width, int Height)? cellTarget = null;
            if (selection.Cells.HasValue)
            {
                cellTarget = Shift(selection.Cells.Value, dx, dy);
            }

            var elementTargets = new List<DraftElement>();
            foreach (var index in selected)
            {
                var element = draft.Elements[index];
                elementTargets.Add(element.WithPosition(element.X + dx, element.Y + dy));
            }

            return Touching(draft, cellTarget, elementTargets, selected);
        }

        /// <summary>The selection as a clipboard. Throws when nothing is selected.</summary>
        public static SelectionClipboard Copy(LevelDraft draft, BoardSelection selection)
        {
            var selected = RequireMatching(draft, selection);
            var bounds = selection.Bounds ?? throw new InvalidOperationException("Nothing is selected.");
            (int X, int Y, int Width, int Height)? cells = null;
            int[,] cubes = null;
            bool[,] surprise = null;
            if (selection.Cells.HasValue)
            {
                var rect = selection.Cells.Value;
                cells = (rect.X - bounds.X, rect.Y - bounds.Y, rect.Width, rect.Height);
                cubes = ReadRect(draft, rect);
                surprise = ReadFlags(draft, rect);
            }

            var elements = new List<DraftElement>();
            foreach (var index in selected)
            {
                var element = draft.Elements[index];
                elements.Add(element.WithPosition(element.X - bounds.X, element.Y - bounds.Y));
            }

            return new SelectionClipboard(bounds.X, bounds.Y, bounds.Width, bounds.Height, cells, cubes, surprise, elements.AsReadOnly());
        }

        /// <summary>
        /// Places <paramref name="clipboard"/> with its top-left at (x, y) and
        /// returns how many elements the target removed. Throws when any target
        /// Cell is off the board or the clipboard uses a colour index that is not
        /// in the palette.
        /// </summary>
        public static int Paste(LevelDraft draft, SelectionClipboard clipboard, int x, int y)
        {
            RequireClipboard(draft, clipboard);
            if (clipboard.Cells.HasValue)
            {
                var cells = clipboard.Cells.Value;
                for (var cy = 0; cy < cells.Height; cy++)
                {
                    for (var cx = 0; cx < cells.Width; cx++)
                    {
                        var value = clipboard.CubeAt(cx, cy);
                        if (value != LevelDraft.EmptyCell)
                        {
                            RequirePaletteIndex(draft, value);
                        }
                    }
                }
            }

            foreach (var element in clipboard.Elements)
            {
                // Keys have no Color to check.
                if (element.HasColor)
                {
                    RequirePaletteIndex(draft, element.ColorIndex);
                }

                // Every stage of a Pipe chain needs its Color too (D47).
                foreach (var stage in element.Stages)
                {
                    RequirePaletteIndex(draft, stage.ColorIndex);
                }
            }

            if (clipboard.Cells.HasValue)
            {
                RequireOnBoard(draft, Shift(clipboard.Cells.Value, x, y));
            }

            foreach (var element in PlacedElements(clipboard, x, y))
            {
                RequireOnBoard(draft, BoardSelection.RectOf(element));
            }

            var touched = PasteTouched(draft, clipboard, x, y);
            if (clipboard.Cells.HasValue)
            {
                var cells = clipboard.Cells.Value;
                var values = new int[cells.Width, cells.Height];
                var flags = new bool[cells.Width, cells.Height];
                for (var cy = 0; cy < cells.Height; cy++)
                {
                    for (var cx = 0; cx < cells.Width; cx++)
                    {
                        values[cx, cy] = clipboard.CubeAt(cx, cy);
                        flags[cx, cy] = clipboard.IsSurpriseAt(cx, cy);
                    }
                }

                WriteRect(draft, values, flags, cells.X + x, cells.Y + y);
            }

            for (var i = touched.Count - 1; i >= 0; i--)
            {
                draft.ElementList.RemoveAt(touched[i]);
            }

            foreach (var element in clipboard.Elements)
            {
                var placed = element.WithPosition(element.X + x, element.Y + y);
                draft.ElementList.Add(placed);
                ElementTools.ClearCubesUnder(draft, placed);
            }

            return touched.Count;
        }

        /// <summary>Indices, ascending, of the elements a Paste at (x, y) would remove.</summary>
        public static IReadOnlyList<int> PasteTouched(LevelDraft draft, SelectionClipboard clipboard, int x, int y)
        {
            RequireClipboard(draft, clipboard);
            (int X, int Y, int Width, int Height)? cellTarget = null;
            if (clipboard.Cells.HasValue)
            {
                cellTarget = Shift(clipboard.Cells.Value, x, y);
            }

            return Touching(draft, cellTarget, PlacedElements(clipboard, x, y), Array.Empty<int>());
        }

        private static List<DraftElement> PlacedElements(SelectionClipboard clipboard, int x, int y)
        {
            var placed = new List<DraftElement>();
            foreach (var element in clipboard.Elements)
            {
                placed.Add(element.WithPosition(element.X + x, element.Y + y));
            }

            return placed;
        }

        // Elements outside excluded that share a Cell with the Cell rectangle or with a placed element; a Snake
        // is touched only on its path, never by its bounding rectangle alone (Module 17).
        private static IReadOnlyList<int> Touching(
            LevelDraft draft, (int X, int Y, int Width, int Height)? cellTarget, IReadOnlyList<DraftElement> elementTargets, IReadOnlyList<int> excluded)
        {
            var result = new List<int>();
            for (var i = 0; i < draft.Elements.Count; i++)
            {
                if (Contains(excluded, i))
                {
                    continue;
                }

                var element = draft.Elements[i];
                var isTouched = cellTarget.HasValue && TouchesRect(element, cellTarget.Value);
                for (var t = 0; !isTouched && t < elementTargets.Count; t++)
                {
                    isTouched = ElementTools.Overlaps(element, elementTargets[t]);
                }

                if (isTouched)
                {
                    result.Add(i);
                }
            }

            return result.AsReadOnly();
        }

        // Cubes may lie under Ice (D46), so a placed Cell rectangle never removes an Ice it lands under.
        private static bool TouchesRect(DraftElement element, (int X, int Y, int Width, int Height) rect)
        {
            if (ElementRules.SharesCellsWithCubes(element.Type) || !BoardSelection.Intersects(BoardSelection.RectOf(element), rect))
            {
                return false;
            }

            if (!element.IsSnake)
            {
                return true;
            }

            foreach (var cell in element.Path)
            {
                if (cell.X >= rect.X && cell.X < rect.X + rect.Width && cell.Y >= rect.Y && cell.Y < rect.Y + rect.Height)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool Contains(IReadOnlyList<int> list, int value)
        {
            for (var i = 0; i < list.Count; i++)
            {
                if (list[i] == value)
                {
                    return true;
                }
            }

            return false;
        }

        private static (int X, int Y, int Width, int Height) Shift((int X, int Y, int Width, int Height) rect, int dx, int dy) =>
            (rect.X + dx, rect.Y + dy, rect.Width, rect.Height);

        private static int[,] ReadRect(LevelDraft draft, (int X, int Y, int Width, int Height) rect)
        {
            var values = new int[rect.Width, rect.Height];
            for (var y = 0; y < rect.Height; y++)
            {
                for (var x = 0; x < rect.Width; x++)
                {
                    values[x, y] = draft[rect.X + x, rect.Y + y];
                }
            }

            return values;
        }

        // The Surprise flags of a Cell rectangle; they travel with the Cubes (Module 15).
        private static bool[,] ReadFlags(LevelDraft draft, (int X, int Y, int Width, int Height) rect)
        {
            var flags = new bool[rect.Width, rect.Height];
            for (var y = 0; y < rect.Height; y++)
            {
                for (var x = 0; x < rect.Width; x++)
                {
                    flags[x, y] = draft.IsSurprise(rect.X + x, rect.Y + y);
                }
            }

            return flags;
        }

        private static void WriteRect(LevelDraft draft, int[,] values, bool[,] flags, int left, int top)
        {
            for (var y = 0; y < values.GetLength(1); y++)
            {
                for (var x = 0; x < values.GetLength(0); x++)
                {
                    draft.SetCell(left + x, top + y, values[x, y]);
                    draft.SetSurprise(left + x, top + y, flags[x, y] && values[x, y] != LevelDraft.EmptyCell);
                }
            }
        }

        private static void ClearRect(LevelDraft draft, (int X, int Y, int Width, int Height) rect)
        {
            for (var y = rect.Y; y < rect.Y + rect.Height; y++)
            {
                for (var x = rect.X; x < rect.X + rect.Width; x++)
                {
                    draft.SetCell(x, y, LevelDraft.EmptyCell);
                }
            }
        }

        private static void RequireOnBoard(LevelDraft draft, (int X, int Y, int Width, int Height) rect)
        {
            if (rect.X < 0 || rect.Y < 0 || rect.X + rect.Width > draft.Width || rect.Y + rect.Height > draft.Height)
            {
                throw new ArgumentException(
                    $"Target {rect.Width}x{rect.Height} at ({rect.X}, {rect.Y}) is off the {draft.Width}x{draft.Height} board.");
            }
        }

        private static void RequirePaletteIndex(LevelDraft draft, int color)
        {
            if (color < 0 || color >= draft.Palette.Count)
            {
                throw new ArgumentException($"Clipboard uses color index {color}, which is not in the {draft.Palette.Count}-entry palette.");
            }
        }

        // The selected element indices; throws when the selection does not fit this draft (resized board, a
        // selected element gone), which the window prevents by clamping after every draft change.
        private static IReadOnlyList<int> RequireMatching(LevelDraft draft, BoardSelection selection)
        {
            if (draft == null)
            {
                throw new ArgumentNullException(nameof(draft));
            }

            if (selection == null)
            {
                throw new ArgumentNullException(nameof(selection));
            }

            if (!selection.MatchesDraft(draft))
            {
                throw new InvalidOperationException("The selection no longer matches the board; select again.");
            }

            if (selection.Cells.HasValue)
            {
                var rect = selection.Cells.Value;
                if (rect.X < 0 || rect.Y < 0 || rect.X + rect.Width > draft.Width || rect.Y + rect.Height > draft.Height)
                {
                    throw new InvalidOperationException("The selection no longer matches the board; select again.");
                }
            }

            return selection.ElementIndices(draft);
        }

        private static void RequireClipboard(LevelDraft draft, SelectionClipboard clipboard)
        {
            if (draft == null)
            {
                throw new ArgumentNullException(nameof(draft));
            }

            if (clipboard == null)
            {
                throw new ArgumentNullException(nameof(clipboard));
            }
        }
    }
}
