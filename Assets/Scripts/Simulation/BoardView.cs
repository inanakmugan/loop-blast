using System;
using System.Collections.Generic;
using LoopBlast.Core;

namespace LoopBlast.Simulation
{
    /// <summary>
    /// The Board as the simulation sees it during play: a copy of the level's
    /// Cubes and Board Elements, from which Cubes are destroyed and elements
    /// take hits and are removed. Each element's remaining hits live here.
    /// Ice (D42, D46) and the Plank (D56) are overlays
    /// (<see cref="ElementRules.SharesCellsWithCubes"/>): their Cells stay in the
    /// Cube grid and are not taken in the element occupancy; a separate grid
    /// names the unbroken overlay over each Cell, and <see cref="Occupant"/>
    /// reports it first, so every ray, Key release and Surprise reveal sees a
    /// covered Cell as a blocking element that accepts no Color. Public members only read; only
    /// the simulation changes it. Coordinates match <see cref="Board"/>: x from
    /// the left, y from the top.
    /// </summary>
    public sealed class BoardView
    {
        private const int NoElement = -1;

        private readonly ColorId?[,] cells;
        private readonly bool[,] isHidden;
        private readonly int[,] elementAt;
        // The unbroken overlay (Ice or Plank) over each Cell, or NoElement.
        private readonly int[,] overlayAt;
        private readonly int[] hitsLeft;
        private readonly bool[] isRemoved;
        private readonly int[] doorLength;
        private readonly Dictionary<ColorId, int> cubeCounts;

        // D47: per Pipe, the capacity left in each stage and the index of the
        // current one (Stages.Count once none is left); null and 0 for other types.
        private readonly int[][] stageLeft;
        private readonly int[] currentStage;

        // Colour -> live Pipes whose current stage has it, ascending ids. A Pipe
        // that is catching up on earlier destroyed Cells (D59) is not in it.
        private readonly Dictionary<ColorId, List<int>> livePipes = new Dictionary<ColorId, List<int>>();

        // D59: the destroyed Cells per later-stage Colour (null without chains),
        // and per Pipe the first tick of its catch-up, or NotCatchingUp.
        private readonly RefillBacklog backlog;
        private readonly int[] catchUpFromTick;
        private const int NotCatchingUp = -1;

        /// <summary>Number of columns.</summary>
        public int Width { get; }

        /// <summary>Number of rows.</summary>
        public int Height { get; }

        /// <summary>Cubes still on the Board.</summary>
        public int TotalCubeCount { get; private set; }

        /// <summary>The level's Board Elements, indexed by Id, removed ones included.</summary>
        public IReadOnlyList<BoardElement> Elements { get; }

        /// <summary>Elements not yet removed whose Hit Demand was above 0 at the start.</summary>
        public int LiveDemandElementCount { get; private set; }

        /// <summary>
        /// True when the Board is empty for the win check: no Cubes and no live
        /// element with Hit Demand above 0.
        /// </summary>
        public bool IsClear => TotalCubeCount == 0 && LiveDemandElementCount == 0;

        /// <summary>Surprise Cells (D39) not yet revealed, whether or not their Cube is still there.</summary>
        public int HiddenCount { get; private set; }

        // Bumped by every change of occupancy, so the Surprise reveal pass can
        // skip ticks in which nothing left or arrived on the Board.
        internal int ChangeCount { get; private set; }

        /// <summary>
        /// The Cube at (x, y), or null if empty or destroyed; throws outside the
        /// board. A Cube under unbroken Ice is returned too (see <see cref="IsCovered"/>):
        /// it is on the Board, only not reachable.
        /// </summary>
        public ColorId? this[int x, int y]
        {
            get
            {
                RequireInside(x, y);
                return cells[x, y];
            }
        }

        /// <summary>Copies a Cubes-only <paramref name="source"/>.</summary>
        public BoardView(Board source)
            : this(source, Array.Empty<BoardElement>())
        {
        }

        /// <summary>
        /// Copies <paramref name="source"/> and <paramref name="elements"/>; neither
        /// is ever changed. Throws ArgumentException naming the element when one
        /// leaves the board or shares a Cell with a Cube or another element (Ice
        /// may share Cells with Cubes, never with an element or other Ice): the
        /// simulation only runs validated levels.
        /// </summary>
        public BoardView(Board source, IReadOnlyList<BoardElement> elements)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            if (elements == null)
            {
                throw new ArgumentNullException(nameof(elements));
            }

            Width = source.Width;
            Height = source.Height;
            cells = new ColorId?[Width, Height];
            isHidden = new bool[Width, Height];
            elementAt = new int[Width, Height];
            overlayAt = new int[Width, Height];
            cubeCounts = new Dictionary<ColorId, int>();
            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    elementAt[x, y] = NoElement;
                    overlayAt[x, y] = NoElement;
                    if (source.IsSurprise(x, y))
                    {
                        isHidden[x, y] = true;
                        HiddenCount++;
                    }

                    var color = source[x, y];
                    cells[x, y] = color;
                    if (color.HasValue)
                    {
                        cubeCounts.TryGetValue(color.Value, out var count);
                        cubeCounts[color.Value] = count + 1;
                        TotalCubeCount++;
                    }
                }
            }

            var copy = new BoardElement[elements.Count];
            hitsLeft = new int[elements.Count];
            isRemoved = new bool[elements.Count];
            doorLength = new int[elements.Count];
            stageLeft = new int[elements.Count][];
            currentStage = new int[elements.Count];
            catchUpFromTick = new int[elements.Count];
            for (var i = 0; i < elements.Count; i++)
            {
                var element = elements[i] ?? throw new ArgumentException($"Element at index {i} is null.", nameof(elements));
                var isOverlay = ElementRules.SharesCellsWithCubes(element.Type);
                foreach (var cell in element.Cells)
                {
                    if (!source.IsInside(cell) || (!isOverlay && cells[cell.X, cell.Y].HasValue) ||
                        elementAt[cell.X, cell.Y] != NoElement || overlayAt[cell.X, cell.Y] != NoElement)
                    {
                        throw new ArgumentException(
                            $"Element {element.Id} ({element.Type}) cannot occupy {cell}: outside the board or already occupied.", nameof(elements));
                    }

                    if (isOverlay)
                    {
                        overlayAt[cell.X, cell.Y] = i;
                    }
                    else
                    {
                        elementAt[cell.X, cell.Y] = i;
                    }
                }

                copy[i] = element;
                catchUpFromTick[i] = NotCatchingUp;
                hitsLeft[i] = element.HitCount;
                doorLength[i] = element.Type == ElementType.Door ? element.Cells.Count : 0;
                if (element.Type == ElementType.Pipe)
                {
                    // D47: a Pipe starts in its first stage with capacity left; several may share a Colour.
                    var stages = element.Stages;
                    stageLeft[i] = new int[stages.Count];
                    for (var s = 0; s < stages.Count; s++)
                    {
                        stageLeft[i][s] = Math.Max(0, stages[s].Capacity);
                    }

                    currentStage[i] = NextStageWithCapacity(i, 0);
                    if (currentStage[i] < stages.Count)
                    {
                        AddLivePipe(stages[currentStage[i]].Color, i);
                    }
                }

                if (ElementRules.HitDemand(element) > 0)
                {
                    LiveDemandElementCount++;
                }
            }

            Elements = Array.AsReadOnly(copy);
            backlog = RefillBacklog.Create(Width, Height, cubeCounts, Elements);
        }

        /// <summary>
        /// True while some Pipe whose chain moved to a new stage is still
        /// catching up on earlier destroyed Cells of that stage's Colour that are
        /// empty (D59): a Cube will come back, so the level is not dead.
        /// </summary>
        public bool HasPendingRefill
        {
            get
            {
                if (backlog == null)
                {
                    return false;
                }

                for (var i = 0; i < catchUpFromTick.Length; i++)
                {
                    if (catchUpFromTick[i] != NotCatchingUp && backlog.HasValid(Elements[i].Stages[currentStage[i]].Color, cells))
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>True while Pipe <paramref name="elementId"/> is catching up on earlier destroyed Cells (D59).</summary>
        public bool IsCatchingUp(int elementId) => catchUpFromTick[elementId] != NotCatchingUp;

        // D59: true when Pipe pipeId catches up this tick (its stage changed before it).
        internal bool IsCatchUpDue(int pipeId, int tick) => catchUpFromTick[pipeId] != NotCatchingUp && catchUpFromTick[pipeId] <= tick;

        /// <summary>Cubes of <paramref name="color"/> still on the Board.</summary>
        public int CubeCount(ColorId color) => cubeCounts.TryGetValue(color, out var count) ? count : 0;

        /// <summary>What occupies (x, y) now, unbroken Ice or Plank before the Cube under it; throws outside the board.</summary>
        public CellOccupant Occupant(int x, int y) => Occupant(x, y, NoElement);

        // As Occupant, with overlay openedOverlay treated as already broken: the
        // stall check asks what the Board looks like once the Plank breaks (D56).
        internal CellOccupant Occupant(int x, int y, int openedOverlay)
        {
            RequireInside(x, y);
            var overlay = overlayAt[x, y];
            if (overlay != NoElement && overlay != openedOverlay)
            {
                return CellOccupant.Element(overlay);
            }

            var color = cells[x, y];
            if (color.HasValue)
            {
                return CellOccupant.Cube(color.Value);
            }

            var element = elementAt[x, y];
            return element == NoElement ? CellOccupant.Empty : CellOccupant.Element(element);
        }

        /// <summary>
        /// True while (x, y) is a Surprise Cell (D39) that has not been revealed:
        /// the view shows its Cube without its Color, and Super Shooter's colour
        /// pick refuses it. Revealing is for good. Throws outside the board.
        /// </summary>
        public bool IsHidden(int x, int y)
        {
            RequireInside(x, y);
            return isHidden[x, y];
        }

        /// <summary>
        /// True while unbroken Ice or the unbroken Plank lies over (x, y) (D42,
        /// D56): a Cube there cannot be hit, swept or revealed. Throws outside the board.
        /// </summary>
        public bool IsCovered(int x, int y)
        {
            RequireInside(x, y);
            return overlayAt[x, y] != NoElement;
        }

        /// <summary>
        /// True when one of the four straight lines from <paramref name="cell"/>
        /// to a Board edge holds no Cube and no element (D35): the Key release
        /// and Surprise reveal test. With <paramref name="openedOverlay"/> that
        /// overlay counts as broken (the stall check's view of a broken Plank).
        /// </summary>
        internal bool HasClearLine(Coord cell, int openedOverlay = NoElement)
        {
            return IsLineClear(cell, -1, 0, openedOverlay) || IsLineClear(cell, 1, 0, openedOverlay) ||
                   IsLineClear(cell, 0, -1, openedOverlay) || IsLineClear(cell, 0, 1, openedOverlay);
        }

        private bool IsLineClear(Coord cell, int dx, int dy, int openedOverlay)
        {
            var x = cell.X + dx;
            var y = cell.Y + dy;
            while (x >= 0 && x < Width && y >= 0 && y < Height)
            {
                if (Occupant(x, y, openedOverlay).Kind != OccupantKind.Empty)
                {
                    return false;
                }

                x += dx;
                y += dy;
            }

            return true;
        }

        /// <summary>
        /// The live Pipes whose current stage has <paramref name="color"/> (D47),
        /// in ascending id order; empty when there is none. A live view: it
        /// changes as Pipes move between stages.
        /// </summary>
        public IReadOnlyList<int> LivePipesOf(ColorId color) =>
            livePipes.TryGetValue(color, out var ids) ? (IReadOnlyList<int>)ids : Array.Empty<int>();

        /// <summary>
        /// The live Pipe that refills a destroyed Cube of <paramref name="color"/>
        /// at <paramref name="cell"/> (D47): of the Pipes whose current stage has
        /// the Colour, the one with the least squared distance from the Cell to
        /// its true centre, ties to the lower id. -1 when there is none. The
        /// distance is taken in doubled integer coordinates (Cell x at 2x, a
        /// Pipe's centre at 2X + Width - 1), so an even-sided Pipe (D62) is
        /// measured from the middle of its four centre Cells; for odd sides the
        /// order is the same as the centre Cell's.
        /// </summary>
        public int NearestLivePipe(ColorId color, Coord cell)
        {
            if (!livePipes.TryGetValue(color, out var ids))
            {
                return NoElement;
            }

            var nearest = NoElement;
            var nearestDistance = long.MaxValue;
            for (var k = 0; k < ids.Count; k++)
            {
                var pipe = Elements[ids[k]];
                long dx = 2L * cell.X - (2L * pipe.X + pipe.Width - 1);
                long dy = 2L * cell.Y - (2L * pipe.Y + pipe.Height - 1);
                var distance = dx * dx + dy * dy;
                // Ids ascend, so a strict comparison keeps the lower id on a tie.
                if (distance < nearestDistance)
                {
                    nearest = ids[k];
                    nearestDistance = distance;
                }
            }

            return nearest;
        }

        /// <summary>
        /// Index into <see cref="BoardElement.Stages"/> of Pipe
        /// <paramref name="elementId"/>'s current stage (D47); Stages.Count once
        /// no stage is left. Throws for an element that is not a Pipe.
        /// </summary>
        public int PipeStageIndex(int elementId)
        {
            RequirePipe(elementId);
            return currentStage[elementId];
        }

        /// <summary>
        /// Refills left in Pipe <paramref name="elementId"/>'s current stage
        /// (D47); 0 once no stage is left. Its total left is
        /// <see cref="ElementHitsLeft"/>. Throws for an element that is not a Pipe.
        /// </summary>
        public int PipeStageLeft(int elementId)
        {
            RequirePipe(elementId);
            var stage = currentStage[elementId];
            return stage < stageLeft[elementId].Length ? stageLeft[elementId][stage] : 0;
        }

        /// <summary>
        /// Refills left in stage <paramref name="stage"/> of Pipe
        /// <paramref name="elementId"/> (D47): its capacity before it is current,
        /// 0 once used up or drained by Super Shooter. Hit Demand left of that
        /// stage's Colour. Throws for an element that is not a Pipe or a stage
        /// outside its chain.
        /// </summary>
        public int PipeStageLeft(int elementId, int stage)
        {
            RequirePipe(elementId);
            if (stage < 0 || stage >= stageLeft[elementId].Length)
            {
                throw new ArgumentOutOfRangeException(nameof(stage), stage, $"Pipe {elementId} has stages 0..{stageLeft[elementId].Length - 1}.");
            }

            return stageLeft[elementId][stage];
        }

        /// <summary>
        /// The Colour Pipe <paramref name="elementId"/> shows (D47): its current
        /// stage's, or its last stage's once none is left. Throws for an element
        /// that is not a Pipe or a Pipe without stages.
        /// </summary>
        public ColorId PipeCurrentColor(int elementId)
        {
            RequirePipe(elementId);
            var stages = Elements[elementId].Stages;
            if (stages.Count == 0)
            {
                throw new ArgumentException($"Pipe {elementId} has no stages.", nameof(elementId));
            }

            return stages[Math.Min(currentStage[elementId], stages.Count - 1)].Color;
        }

        /// <summary>Hits element <paramref name="elementId"/> still takes, a Pipe's capacity left over all its stages, an Ice Block's or the Plank's count left; 0 once removed.</summary>
        public int ElementHitsLeft(int elementId) => hitsLeft[elementId];

        /// <summary>True once element <paramref name="elementId"/> has left the Board; for Ice, once it has broken.</summary>
        public bool IsElementRemoved(int elementId) => isRemoved[elementId];

        /// <summary>
        /// Cells Door <paramref name="elementId"/> still occupies, nearest its
        /// housing (D37): its full length at the start, 0 once removed. Throws
        /// for an element that is not a Door.
        /// </summary>
        public int DoorLength(int elementId)
        {
            if (Elements[elementId].Type != ElementType.Door)
            {
                throw new ArgumentException($"Element {elementId} ({Elements[elementId].Type}) is not a Door.", nameof(elementId));
            }

            return doorLength[elementId];
        }

        /// <summary>
        /// Cells Snake <paramref name="elementId"/> still occupies (D44): its path
        /// length at the start, 0 once removed. Its current head is
        /// <see cref="ElementRules.SnakeHeadIndex"/> of this length. Throws for an
        /// element that is not a Snake.
        /// </summary>
        public int SnakeLength(int elementId)
        {
            if (Elements[elementId].Type != ElementType.Snake)
            {
                throw new ArgumentException($"Element {elementId} ({Elements[elementId].Type}) is not a Snake.", nameof(elementId));
            }

            return hitsLeft[elementId];
        }

        /// <summary>
        /// The first occupied Cell a ray from <paramref name="edge"/> meets in
        /// column or row <paramref name="index"/> (column for Bottom and Top, row
        /// for Right and Left): unbroken Ice, a Cube, or an element whose type blocks rays.
        /// Null when the line is clear. This is the only Cell a shot along that
        /// line can hit (MECHANICS section 4).
        /// </summary>
        public Coord? FirstOccupied(Edge edge, int index) => FirstOccupied(edge, index, NoElement);

        // As FirstOccupied, with overlay openedOverlay treated as already broken (stall check, D56).
        internal Coord? FirstOccupied(Edge edge, int index, int openedOverlay)
        {
            foreach (var cell in RayGeometry.Cells(edge, index, Width, Height))
            {
                var overlay = overlayAt[cell.X, cell.Y];
                if ((overlay != NoElement && overlay != openedOverlay) || cells[cell.X, cell.Y].HasValue)
                {
                    return cell;
                }

                var element = elementAt[cell.X, cell.Y];
                if (element != NoElement && ElementRules.BlocksRay(Elements[element].Type))
                {
                    return cell;
                }
            }

            return null;
        }

        // Removes the Cube at cell; the caller has checked that it exists.
        internal void Destroy(Coord cell)
        {
            var color = cells[cell.X, cell.Y].Value;
            cells[cell.X, cell.Y] = null;
            cubeCounts[color]--;
            TotalCubeCount--;
            ChangeCount++;
            backlog?.Record(cell, color);
        }

        // Reveals the hidden Surprise Cell at cell for good (D39); the caller has checked IsHidden.
        internal void Reveal(Coord cell)
        {
            isHidden[cell.X, cell.Y] = false;
            HiddenCount--;
        }

        // Puts a Cube of color back into the empty cell from the current stage of
        // live Pipe pipeId and returns that stage's capacity left (D38, D47). At 0
        // the caller moves the Pipe on with AdvancePipeStage.
        internal int RefillCube(Coord cell, ColorId color, int pipeId)
        {
            cells[cell.X, cell.Y] = color;
            cubeCounts.TryGetValue(color, out var count);
            cubeCounts[color] = count + 1;
            TotalCubeCount++;
            ChangeCount++;
            hitsLeft[pipeId]--;
            return --stageLeft[pipeId][currentStage[pipeId]];
        }

        // Moves live Pipe pipeId from its emptied current stage to the next stage
        // with capacity left (D47), during tick. False when none is left; the
        // caller then removes the Pipe. D59: when an earlier destroyed Cell of the
        // new stage's Colour is still empty, the Pipe catches up from the next
        // tick on (CatchUpRefill) and joins the live Pipes only once no such Cell
        // is left; otherwise it refills as before from now on.
        internal bool AdvancePipeStage(int pipeId, int tick)
        {
            var stages = Elements[pipeId].Stages;
            RemoveLivePipe(stages[currentStage[pipeId]].Color, pipeId);
            catchUpFromTick[pipeId] = NotCatchingUp;
            currentStage[pipeId] = NextStageWithCapacity(pipeId, currentStage[pipeId] + 1);
            if (currentStage[pipeId] == stages.Count)
            {
                return false;
            }

            var color = stages[currentStage[pipeId]].Color;
            if (backlog != null && backlog.HasValid(color, cells))
            {
                catchUpFromTick[pipeId] = tick + 1;
            }
            else
            {
                AddLivePipe(color, pipeId);
            }

            return true;
        }

        // D59: Pipe pipeId, catching up, puts a Cube of its stage's Colour back
        // into the earliest destroyed Cell of that Colour that is still empty and
        // returns it, or null when none is left. Once none is left, before or
        // after this refill, the Pipe joins the live Pipes and refills as before.
        // The caller moves the Pipe on when the stage's capacity is used.
        internal Coord? CatchUpRefill(int pipeId)
        {
            var color = Elements[pipeId].Stages[currentStage[pipeId]].Color;
            Coord? refilled = null;
            if (backlog.TryTake(color, cells, out var cell))
            {
                RefillCube(cell, color, pipeId);
                refilled = cell;
            }

            if (stageLeft[pipeId][currentStage[pipeId]] > 0 && !backlog.HasValid(color, cells))
            {
                catchUpFromTick[pipeId] = NotCatchingUp;
                AddLivePipe(color, pipeId);
            }

            return refilled;
        }

        // Super Shooter (D47, Module 20): empties every stage of color in live Pipe
        // pipeId, the current one and those after it, and returns the capacity
        // taken. The caller moves the Pipe on when its current stage is now empty.
        internal int DrainPipeColor(int pipeId, ColorId color)
        {
            var stages = Elements[pipeId].Stages;
            var drained = 0;
            for (var s = currentStage[pipeId]; s < stages.Count; s++)
            {
                if (stages[s].Color == color)
                {
                    drained += stageLeft[pipeId][s];
                    stageLeft[pipeId][s] = 0;
                }
            }

            hitsLeft[pipeId] -= drained;
            return drained;
        }

        // One hit on a live element; returns the hits left. The caller removes it at 0.
        internal int HitElement(int elementId)
        {
            hitsLeft[elementId]--;
            return hitsLeft[elementId];
        }

        // Shortens a live Door to newLength (1..current) and frees the Cells
        // beyond it, at the end opposite the housing (D37).
        internal void RetractDoor(int elementId, int newLength)
        {
            var door = Elements[elementId];
            var range = ElementRules.DoorCellRange(door, newLength);
            for (var i = 0; i < door.Cells.Count; i++)
            {
                if (i < range.Start || i >= range.Start + range.Count)
                {
                    var cell = door.Cells[i];
                    elementAt[cell.X, cell.Y] = NoElement;
                }
            }

            doorLength[elementId] = newLength;
            ChangeCount++;
        }

        // Frees the Cell before the current head of a live Snake that has just
        // been hit, so its length equals its hits left again (D44), and returns it.
        internal Coord RetractSnake(int elementId)
        {
            var snake = Elements[elementId];
            var cell = snake.Cells[ElementRules.SnakeHeadIndex(snake, hitsLeft[elementId]) - 1];
            elementAt[cell.X, cell.Y] = NoElement;
            ChangeCount++;
            return cell;
        }

        // Lowers the count of unbroken Ice or Plank elementId by count, not below 0, and
        // returns the count left (D42, D56). The caller breaks it at 0 with RemoveElement.
        internal int LowerCount(int elementId, int count)
        {
            hitsLeft[elementId] = Math.Max(0, hitsLeft[elementId] - count);
            return hitsLeft[elementId];
        }

        // Takes a live element off every Cell it covers; broken Ice opens its Cells and leaves the Cubes under it.
        internal void RemoveElement(int elementId)
        {
            var element = Elements[elementId];
            var grid = ElementRules.SharesCellsWithCubes(element.Type) ? overlayAt : elementAt;
            foreach (var cell in element.Cells)
            {
                grid[cell.X, cell.Y] = NoElement;
            }

            isRemoved[elementId] = true;
            ChangeCount++;
            hitsLeft[elementId] = 0;
            doorLength[elementId] = 0;
            if (element.Type == ElementType.Pipe)
            {
                if (currentStage[elementId] < element.Stages.Count)
                {
                    RemoveLivePipe(element.Stages[currentStage[elementId]].Color, elementId);
                }

                currentStage[elementId] = element.Stages.Count;
                catchUpFromTick[elementId] = NotCatchingUp;
                Array.Clear(stageLeft[elementId], 0, stageLeft[elementId].Length);
            }

            if (ElementRules.HitDemand(element) > 0)
            {
                LiveDemandElementCount--;
            }
        }

        // The first stage of Pipe pipeId at or after start with capacity left, or Stages.Count.
        private int NextStageWithCapacity(int pipeId, int start)
        {
            var left = stageLeft[pipeId];
            var stage = start;
            while (stage < left.Length && left[stage] == 0)
            {
                stage++;
            }

            return stage;
        }

        private void AddLivePipe(ColorId color, int pipeId)
        {
            if (!livePipes.TryGetValue(color, out var ids))
            {
                ids = new List<int>();
                livePipes[color] = ids;
            }

            var at = 0;
            while (at < ids.Count && ids[at] < pipeId)
            {
                at++;
            }

            ids.Insert(at, pipeId);
        }

        private void RemoveLivePipe(ColorId color, int pipeId)
        {
            if (livePipes.TryGetValue(color, out var ids))
            {
                ids.Remove(pipeId);
            }
        }

        private void RequirePipe(int elementId)
        {
            if (Elements[elementId].Type != ElementType.Pipe)
            {
                throw new ArgumentException($"Element {elementId} ({Elements[elementId].Type}) is not a Pipe.", nameof(elementId));
            }
        }

        private void RequireInside(int x, int y)
        {
            if (x < 0 || x >= Width || y < 0 || y >= Height)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(x), $"Cell {new Coord(x, y)} is outside the {Width}x{Height} board.");
            }
        }
    }
}
