using System;
using System.Collections.Generic;
using LoopBlast.Core;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// Board Element operations for <see cref="DraftEditor.Apply"/>. An element
    /// always lies wholly on the board and never shares a Cell with another
    /// element; a change that would break that throws, so the step rolls back.
    /// Cubes under an element's new Cells are cleared in the same step, so the
    /// tools never produce an ElementOverlap with a Cube. Ice and the Plank are
    /// the exception: they lie over the Cubes, which stay (D46, D56), and still
    /// never share a Cell with another element.
    /// </summary>
    public static class ElementTools
    {
        /// <summary>Hit count of a new Hard Pixel (Module 10).</summary>
        public const int DefaultHardPixelHitCount = 6;

        /// <summary>A new Door's hit count per Cell of its length (D37: default 2 x length).</summary>
        public const int DoorHitCountPerCell = 2;

        /// <summary>Capacity of a new Pipe (Module 14), stored as its hit count.</summary>
        public const int DefaultPipeCapacity = 10;

        /// <summary>Count of a new Ice Block (Module 19), stored as its hit count.</summary>
        public const int DefaultIceCount = 20;

        /// <summary>Count of a new Plank (Module 25), stored as its hit count: the Hammers it needs.</summary>
        public const int DefaultPlankCount = 4;

        /// <summary>
        /// The square a Pipe drag from the press Cell to the current Cell places
        /// (D62): its side is the drag's longer side in Cells, clamped to
        /// <see cref="ElementRules.PipeMinSize"/>..<see cref="ElementRules.PipeMaxSize"/>,
        /// and it grows from the press Cell toward the drag, so the press Cell is
        /// one of its corners. A click gives the smallest Pipe with the press Cell
        /// as its top-left corner. Pure; nothing is checked against a board.
        /// </summary>
        public static (int X, int Y, int Width, int Height) PipeRect(int pressX, int pressY, int currentX, int currentY)
        {
            var dx = currentX - pressX;
            var dy = currentY - pressY;
            var side = Math.Max(Math.Abs(dx), Math.Abs(dy)) + 1;
            side = Math.Min(ElementRules.PipeMaxSize, Math.Max(ElementRules.PipeMinSize, side));
            var x = dx >= 0 ? pressX : pressX - side + 1;
            var y = dy >= 0 ? pressY : pressY - side + 1;
            return (x, y, side, side);
        }

        /// <summary>
        /// Adds the Pipe a drag from (pressX, pressY) to (currentX, currentY)
        /// places (<see cref="PipeRect"/>) with capacity
        /// <see cref="DefaultPipeCapacity"/>, and returns its index. Cubes under it
        /// are cleared in the same step. Throws when it does not fit on the board,
        /// overlaps another element or the color is not a palette index.
        /// </summary>
        public static int CreatePipe(LevelDraft draft, int color, int pressX, int pressY, int currentX, int currentY)
        {
            RequireColor(draft, color);
            var rect = PipeRect(pressX, pressY, currentX, currentY);
            var element = new DraftElement(ElementType.Pipe, color, rect.X, rect.Y, rect.Width, rect.Height, DefaultPipeCapacity);
            RequirePlaceable(draft, element, -1);
            draft.ElementList.Add(element);
            ClearCubesUnder(draft, element);
            return draft.Elements.Count - 1;
        }

        /// <summary>
        /// A click with the Pipe tool: the smallest Pipe with (x, y) as its
        /// top-left corner (<see cref="CreatePipe(LevelDraft, int, int, int, int, int)"/> with no drag).
        /// </summary>
        public static int CreatePipe(LevelDraft draft, int color, int x, int y) => CreatePipe(draft, color, x, y, x, y);

        /// <summary>
        /// Makes Pipe <paramref name="index"/> a square of <paramref name="size"/>
        /// Cells (D62), keeping its top-left corner and its stages. Cubes under
        /// new Cells are cleared in the same step; Cells it gives up stay empty.
        /// Throws when the size is outside 3..8, the Pipe would leave the board or
        /// overlap another element, or the element is not a Pipe.
        /// </summary>
        public static void SetPipeSize(LevelDraft draft, int index, int size)
        {
            var stages = StagesOf(draft, index);
            if (size < ElementRules.PipeMinSize || size > ElementRules.PipeMaxSize)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(size), size, $"A Pipe is a square of {ElementRules.PipeMinSize} to {ElementRules.PipeMaxSize} Cells (D62).");
            }

            var element = draft.Elements[index];
            var resized = DraftElement.Pipe(element.X, element.Y, size, size, stages);
            RequirePlaceable(draft, resized, index);
            draft.ElementList[index] = resized;
            ClearCubesUnder(draft, resized);
        }

        /// <summary>
        /// The Door a drag from the press Cell to the current Cell draws (D37):
        /// a 1-Cell-thick line along the drag's longer axis (horizontal on a
        /// tie), starting at the press Cell, which is the housing end. A click
        /// gives a 1x1 Door with the housing at the start. Pure; nothing is
        /// checked against a board.
        /// </summary>
        public static (int X, int Y, int Width, int Height, bool HousingAtStart) DoorLine(int pressX, int pressY, int currentX, int currentY)
        {
            var dx = currentX - pressX;
            var dy = currentY - pressY;
            if (Math.Abs(dx) >= Math.Abs(dy))
            {
                return (Math.Min(pressX, currentX), pressY, Math.Abs(dx) + 1, 1, dx >= 0);
            }

            return (pressX, Math.Min(pressY, currentY), 1, Math.Abs(dy) + 1, dy >= 0);
        }

        /// <summary>
        /// Adds the Door that a drag from (pressX, pressY) to (currentX, currentY)
        /// draws (<see cref="DoorLine"/>) with hit count <see cref="DoorHitCountPerCell"/>
        /// x length, and returns its index. Cubes under it are cleared in the same
        /// step. Throws when the line leaves the board, overlaps another element
        /// or the color is not a palette index.
        /// </summary>
        public static int CreateDoor(LevelDraft draft, int color, int pressX, int pressY, int currentX, int currentY)
        {
            RequireColor(draft, color);
            var line = DoorLine(pressX, pressY, currentX, currentY);
            var length = Math.Max(line.Width, line.Height);
            var element = new DraftElement(
                ElementType.Door, color, line.X, line.Y, line.Width, line.Height, DoorHitCountPerCell * length, line.HousingAtStart);
            RequirePlaceable(draft, element, -1);
            draft.ElementList.Add(element);
            ClearCubesUnder(draft, element);
            return draft.Elements.Count - 1;
        }

        /// <summary>Moves Door <paramref name="index"/>'s housing to its other end. Throws for an element that is not a Door.</summary>
        public static void FlipHousing(LevelDraft draft, int index)
        {
            RequireIndex(draft, index);
            var element = draft.Elements[index];
            if (element.Type != ElementType.Door)
            {
                throw new InvalidOperationException($"Element {index} ({element.Type}) is not a Door.");
            }

            draft.ElementList[index] = element.WithHousingFlipped();
        }

        /// <summary>
        /// Adds an element covering the rectangle with corners (x0, y0) and
        /// (x1, y1), inclusive, in either order, and returns its index. Throws
        /// when the rectangle leaves the board, overlaps another element or the
        /// color is not a palette index.
        /// </summary>
        public static int Create(LevelDraft draft, ElementType type, int color, int x0, int y0, int x1, int y1, int hitCount)
        {
            RequireColor(draft, color);
            var left = Math.Min(x0, x1);
            var top = Math.Min(y0, y1);
            var element = new DraftElement(type, color, left, top, Math.Abs(x1 - x0) + 1, Math.Abs(y1 - y0) + 1, hitCount);
            RequirePlaceable(draft, element, -1);
            draft.ElementList.Add(element);
            ClearCubesUnder(draft, element);
            return draft.Elements.Count - 1;
        }

        /// <summary>
        /// Adds a 1x1 Key at (x, y) and returns its index (D35). A Cube in the Cell
        /// is cleared in the same step. Throws when the Cell is off the board or
        /// already holds an element.
        /// </summary>
        public static int CreateKey(LevelDraft draft, int x, int y)
        {
            if (draft == null)
            {
                throw new ArgumentNullException(nameof(draft));
            }

            var element = DraftElement.Key(x, y);
            RequirePlaceable(draft, element, -1);
            draft.ElementList.Add(element);
            ClearCubesUnder(draft, element);
            return draft.Elements.Count - 1;
        }

        /// <summary>
        /// Adds a Wall covering the rectangle with corners (x0, y0) and (x1, y1),
        /// inclusive, in either order (a click is 1x1), and returns its index
        /// (D39). It has no Color and no hit count. Cubes under it are cleared in
        /// the same step. Throws when the rectangle leaves the board or overlaps
        /// another element.
        /// </summary>
        public static int CreateWall(LevelDraft draft, int x0, int y0, int x1, int y1)
        {
            if (draft == null)
            {
                throw new ArgumentNullException(nameof(draft));
            }

            var element = new DraftElement(
                ElementType.Wall, DraftElement.NoColor, Math.Min(x0, x1), Math.Min(y0, y1), Math.Abs(x1 - x0) + 1, Math.Abs(y1 - y0) + 1, 0);
            RequirePlaceable(draft, element, -1);
            draft.ElementList.Add(element);
            ClearCubesUnder(draft, element);
            return draft.Elements.Count - 1;
        }

        /// <summary>
        /// Adds an Ice Block covering the rectangle with corners (x0, y0) and
        /// (x1, y1), inclusive, in either order (a click is 1x1), with
        /// <paramref name="count"/>, and returns its index (D42, D46). It has no
        /// Color, and the Cubes under it stay. Throws when the rectangle leaves
        /// the board or touches any element, other Ice included.
        /// </summary>
        public static int CreateIce(LevelDraft draft, int x0, int y0, int x1, int y1, int count)
        {
            if (draft == null)
            {
                throw new ArgumentNullException(nameof(draft));
            }

            var element = new DraftElement(
                ElementType.Ice, DraftElement.NoColor, Math.Min(x0, x1), Math.Min(y0, y1), Math.Abs(x1 - x0) + 1, Math.Abs(y1 - y0) + 1, count);
            RequirePlaceable(draft, element, -1);
            draft.ElementList.Add(element);
            return draft.Elements.Count - 1;
        }

        /// <summary>
        /// Adds a Plank covering the rectangle with corners (x0, y0) and
        /// (x1, y1), inclusive, in either order (a click is 1x1), with
        /// <paramref name="count"/>, and returns its index (D56). It has no
        /// Color, and the Cubes under it stay. Throws when the rectangle leaves
        /// the board or touches any element, Ice included, or when the draft
        /// already has a Plank (at most one per level).
        /// </summary>
        public static int CreatePlank(LevelDraft draft, int x0, int y0, int x1, int y1, int count)
        {
            if (draft == null)
            {
                throw new ArgumentNullException(nameof(draft));
            }

            for (var i = 0; i < draft.Elements.Count; i++)
            {
                if (draft.Elements[i].Type == ElementType.Plank)
                {
                    throw new InvalidOperationException(
                        $"A level has at most one Plank (D56): element {i} at ({draft.Elements[i].X}, {draft.Elements[i].Y}) is already one.");
                }
            }

            var element = new DraftElement(
                ElementType.Plank, DraftElement.NoColor, Math.Min(x0, x1), Math.Min(y0, y1), Math.Abs(x1 - x0) + 1, Math.Abs(y1 - y0) + 1, count);
            RequirePlaceable(draft, element, -1);
            draft.ElementList.Add(element);
            return draft.Elements.Count - 1;
        }

        /// <summary>
        /// Adds a Snake along <paramref name="pathHeadFirst"/> (D44) and returns
        /// its index. Cubes under the path are cleared in the same step. Throws
        /// when the path has fewer than 2 Cells, steps diagonally or by more than
        /// one Cell, passes a Cell twice, leaves the board or crosses another
        /// element, or the color is not a palette index.
        /// </summary>
        public static int CreateSnake(LevelDraft draft, int color, IReadOnlyList<(int X, int Y)> pathHeadFirst)
        {
            RequireColor(draft, color);
            if (pathHeadFirst == null)
            {
                throw new ArgumentNullException(nameof(pathHeadFirst));
            }

            if (pathHeadFirst.Count < 2)
            {
                throw new ArgumentException($"A Snake needs a head and a nest, at least 2 cells; got {pathHeadFirst.Count}.", nameof(pathHeadFirst));
            }

            var seen = new HashSet<(int X, int Y)>();
            for (var i = 0; i < pathHeadFirst.Count; i++)
            {
                var cell = pathHeadFirst[i];
                if (!seen.Add(cell))
                {
                    throw new ArgumentException($"The Snake passes ({cell.X}, {cell.Y}) twice.", nameof(pathHeadFirst));
                }

                if (i > 0 && Math.Abs(cell.X - pathHeadFirst[i - 1].X) + Math.Abs(cell.Y - pathHeadFirst[i - 1].Y) != 1)
                {
                    throw new ArgumentException(
                        $"The Snake steps from ({pathHeadFirst[i - 1].X}, {pathHeadFirst[i - 1].Y}) to ({cell.X}, {cell.Y}); each cell must be next to the one before.",
                        nameof(pathHeadFirst));
                }
            }

            var element = DraftElement.Snake(color, pathHeadFirst);
            RequirePlaceable(draft, element, -1);
            draft.ElementList.Add(element);
            ClearCubesUnder(draft, element);
            return draft.Elements.Count - 1;
        }

        /// <summary>Swaps Snake <paramref name="index"/>'s head and nest (D44). Throws for an element that is not a Snake.</summary>
        public static void Reverse(LevelDraft draft, int index)
        {
            RequireIndex(draft, index);
            var element = draft.Elements[index];
            if (!element.IsSnake)
            {
                throw new InvalidOperationException($"Element {index} ({element.Type}) is not a Snake.");
            }

            draft.ElementList[index] = element.Reversed();
        }

        /// <summary>
        /// Moves element <paramref name="index"/> by (dx, dy). Throws when it
        /// would leave the board or overlap another element.
        /// </summary>
        public static void Move(LevelDraft draft, int index, int dx, int dy)
        {
            RequireIndex(draft, index);
            var element = draft.Elements[index];
            var moved = element.WithPosition(element.X + dx, element.Y + dy);
            RequirePlaceable(draft, moved, index);
            draft.ElementList[index] = moved;
            ClearCubesUnder(draft, moved);
        }

        /// <summary>Removes element <paramref name="index"/>; its Cells become empty.</summary>
        public static void Delete(LevelDraft draft, int index)
        {
            RequireIndex(draft, index);
            draft.ElementList.RemoveAt(index);
        }

        /// <summary>Gives element <paramref name="index"/> another palette color.</summary>
        public static void SetColor(LevelDraft draft, int index, int color)
        {
            RequireIndex(draft, index);
            RequireHasColor(draft, index);
            RequireColor(draft, color);
            draft.ElementList[index] = draft.Elements[index].WithColor(color);
        }

        /// <summary>
        /// Sets the hit count of element <paramref name="index"/> (a Pipe's
        /// capacity). Any value is stored; one below 1 shows as
        /// ElementHitCountInvalid in the live panel.
        /// </summary>
        public static void SetHitCount(LevelDraft draft, int index, int hitCount)
        {
            RequireIndex(draft, index);
            if (!draft.Elements[index].HasHitCount)
            {
                throw new InvalidOperationException($"Element {index} ({draft.Elements[index].Type}) has no hit count.");
            }

            draft.ElementList[index] = draft.Elements[index].WithHitCount(hitCount);
        }

        /// <summary>Appends a copy of Pipe <paramref name="index"/>'s last stage to its chain (D47).</summary>
        public static void AddPipeStage(LevelDraft draft, int index)
        {
            var stages = StagesOf(draft, index);
            stages.Add(stages[stages.Count - 1]);
            draft.ElementList[index] = draft.Elements[index].WithStages(stages);
        }

        /// <summary>Removes stage <paramref name="stage"/> of Pipe <paramref name="index"/>. Throws when it is the only stage: a Pipe keeps at least one.</summary>
        public static void RemovePipeStage(LevelDraft draft, int index, int stage)
        {
            var stages = StagesOf(draft, index);
            RequireStage(stages, stage);
            if (stages.Count == 1)
            {
                throw new InvalidOperationException($"Pipe {index} has only one stage; a Pipe needs at least one.");
            }

            stages.RemoveAt(stage);
            draft.ElementList[index] = draft.Elements[index].WithStages(stages);
        }

        /// <summary>
        /// Swaps stage <paramref name="stage"/> of Pipe <paramref name="index"/>
        /// with the one before it (<paramref name="offset"/> -1) or after it (+1).
        /// Throws for another offset or a move past either end.
        /// </summary>
        public static void MovePipeStage(LevelDraft draft, int index, int stage, int offset)
        {
            var stages = StagesOf(draft, index);
            RequireStage(stages, stage);
            if (offset != -1 && offset != 1)
            {
                throw new ArgumentOutOfRangeException(nameof(offset), offset, "A stage moves by -1 or +1.");
            }

            var other = stage + offset;
            if (other < 0 || other >= stages.Count)
            {
                throw new InvalidOperationException($"Stage {stage} of Pipe {index} cannot move past the end of its {stages.Count} stages.");
            }

            (stages[stage], stages[other]) = (stages[other], stages[stage]);
            draft.ElementList[index] = draft.Elements[index].WithStages(stages);
        }

        /// <summary>Gives stage <paramref name="stage"/> of Pipe <paramref name="index"/> another palette color.</summary>
        public static void SetPipeStageColor(LevelDraft draft, int index, int stage, int color)
        {
            var stages = StagesOf(draft, index);
            RequireStage(stages, stage);
            RequireColor(draft, color);
            stages[stage] = stages[stage].WithColor(color);
            draft.ElementList[index] = draft.Elements[index].WithStages(stages);
        }

        /// <summary>
        /// Sets the capacity of stage <paramref name="stage"/> of Pipe
        /// <paramref name="index"/>. Any value is stored; one below 1 shows in the
        /// live panel (PipeStageInvalid, or ElementHitCountInvalid for a one-stage Pipe).
        /// </summary>
        public static void SetPipeStageCapacity(LevelDraft draft, int index, int stage, int capacity)
        {
            var stages = StagesOf(draft, index);
            RequireStage(stages, stage);
            stages[stage] = stages[stage].WithCapacity(capacity);
            draft.ElementList[index] = draft.Elements[index].WithStages(stages);
        }

        /// <summary>True when (x, y) is covered by an element: Cube painting skips it.</summary>
        public static bool IsElementCell(LevelDraft draft, int x, int y) => draft.ElementAt(x, y) >= 0;

        // Empties the Cube grid under every Cell of element; for a Snake only its path, not its bounding rectangle.
        // Ice lies over the Cubes, so they stay under it (D46): create, move, paste and imports keep them.
        internal static void ClearCubesUnder(LevelDraft draft, DraftElement element)
        {
            if (ElementRules.SharesCellsWithCubes(element.Type))
            {
                return;
            }

            foreach (var cell in element.Cells)
            {
                if (draft.IsInside(cell.X, cell.Y))
                {
                    draft.SetCell(cell.X, cell.Y, LevelDraft.EmptyCell);
                }
            }
        }

        // True when the two elements share a Cell: rectangles by their rectangles, Snakes by their path Cells.
        internal static bool Overlaps(DraftElement a, DraftElement b)
        {
            var isRectOverlap = a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;
            if (!isRectOverlap || (!a.IsSnake && !b.IsSnake))
            {
                return isRectOverlap;
            }

            var snake = a.IsSnake ? a : b;
            var other = a.IsSnake ? b : a;
            foreach (var cell in snake.Path)
            {
                if (other.Contains(cell.X, cell.Y))
                {
                    return true;
                }
            }

            return false;
        }

        // True when element lies wholly on a board of the given size.
        internal static bool Fits(DraftElement element, int width, int height) =>
            element.X >= 0 && element.Y >= 0 && element.X + element.Width <= width && element.Y + element.Height <= height;

        private static void RequirePlaceable(LevelDraft draft, DraftElement element, int ignoredIndex)
        {
            if (!Fits(element, draft.Width, draft.Height))
            {
                throw new ArgumentException(
                    $"Element {element.Width}x{element.Height} at ({element.X}, {element.Y}) does not fit on the {draft.Width}x{draft.Height} board.");
            }

            for (var i = 0; i < draft.Elements.Count; i++)
            {
                var other = draft.Elements[i];
                if (i != ignoredIndex && Overlaps(element, other))
                {
                    if (element.Type == ElementType.Plank || other.Type == ElementType.Plank)
                    {
                        throw new InvalidOperationException(
                            $"A Plank cannot cover or cross an element or Ice (D56): element {i} ({other.Type}) at ({other.X}, {other.Y}) is in the way.");
                    }

                    if (element.Type == ElementType.Ice || other.Type == ElementType.Ice)
                    {
                        throw new InvalidOperationException(
                            $"Ice cannot cover or cross an element (D46): element {i} ({other.Type}) at ({other.X}, {other.Y}) is in the way.");
                    }

                    throw new InvalidOperationException(
                        $"Element at ({element.X}, {element.Y}) would overlap element {i} at ({other.X}, {other.Y}).");
                }
            }
        }

        // A mutable copy of the stages of Pipe index; throws for another type.
        private static List<DraftPipeStage> StagesOf(LevelDraft draft, int index)
        {
            RequireIndex(draft, index);
            var element = draft.Elements[index];
            if (!element.IsPipe)
            {
                throw new InvalidOperationException($"Element {index} ({element.Type}) is not a Pipe.");
            }

            return new List<DraftPipeStage>(element.Stages);
        }

        private static void RequireStage(List<DraftPipeStage> stages, int stage)
        {
            if (stage < 0 || stage >= stages.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(stage), stage, $"The Pipe has stages 0..{stages.Count - 1}.");
            }
        }

        // Keys and Walls have no Color to edit.
        private static void RequireHasColor(LevelDraft draft, int index)
        {
            if (!draft.Elements[index].HasColor)
            {
                throw new InvalidOperationException($"Element {index} ({draft.Elements[index].Type}) has no color.");
            }
        }

        private static void RequireIndex(LevelDraft draft, int index)
        {
            if (draft == null)
            {
                throw new ArgumentNullException(nameof(draft));
            }

            if (index < 0 || index >= draft.Elements.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, $"Draft has elements 0..{draft.Elements.Count - 1}.");
            }
        }

        private static void RequireColor(LevelDraft draft, int color)
        {
            if (draft == null)
            {
                throw new ArgumentNullException(nameof(draft));
            }

            if (color < 0 || color >= draft.Palette.Count)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(color), color, $"Color index {color} is not in the {draft.Palette.Count}-entry palette.");
            }
        }
    }
}
