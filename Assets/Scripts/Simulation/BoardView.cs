using System;
using System.Collections.Generic;
using LoopBlast.Core;

namespace LoopBlast.Simulation
{
    /// <summary>
    /// The Board as the simulation sees it during play: a copy of the level's
    /// Cubes and Board Elements, from which Cubes are destroyed and elements
    /// take hits and are removed. Each element's remaining hits live here.
    /// Ice (D42, D46) is an overlay: its Cells stay in the Cube grid and are not
    /// taken in the element occupancy; a separate grid names the unbroken Ice
    /// over each Cell, and <see cref="Occupant"/> reports that Ice first, so
    /// every ray, Key release and Surprise reveal sees a covered Cell as a
    /// blocking element that accepts no Color. Public members only read; only
    /// the simulation changes it. Coordinates match <see cref="Board"/>: x from
    /// the left, y from the top.
    /// </summary>
    public sealed class BoardView
    {
        private const int NoElement = -1;

        private readonly ColorId?[,] cells;
        private readonly bool[,] isHidden;
        private readonly int[,] elementAt;
        private readonly int[,] iceAt;
        private readonly int[] hitsLeft;
        private readonly bool[] isRemoved;
        private readonly int[] doorLength;
        private readonly Dictionary<ColorId, int> cubeCounts;
        private readonly Dictionary<ColorId, int> livePipes = new Dictionary<ColorId, int>();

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
            iceAt = new int[Width, Height];
            cubeCounts = new Dictionary<ColorId, int>();
            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    elementAt[x, y] = NoElement;
                    iceAt[x, y] = NoElement;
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
            for (var i = 0; i < elements.Count; i++)
            {
                var element = elements[i] ?? throw new ArgumentException($"Element at index {i} is null.", nameof(elements));
                var isIce = ElementRules.SharesCellsWithCubes(element.Type);
                foreach (var cell in element.Cells)
                {
                    if (!source.IsInside(cell) || (!isIce && cells[cell.X, cell.Y].HasValue) ||
                        elementAt[cell.X, cell.Y] != NoElement || iceAt[cell.X, cell.Y] != NoElement)
                    {
                        throw new ArgumentException(
                            $"Element {element.Id} ({element.Type}) cannot occupy {cell}: outside the board or already occupied.", nameof(elements));
                    }

                    if (isIce)
                    {
                        iceAt[cell.X, cell.Y] = i;
                    }
                    else
                    {
                        elementAt[cell.X, cell.Y] = i;
                    }
                }

                copy[i] = element;
                hitsLeft[i] = element.HitCount;
                doorLength[i] = element.Type == ElementType.Door ? element.Cells.Count : 0;
                // The validator allows one Pipe per Color (D38); the first one wins should a second slip through.
                if (element.Type == ElementType.Pipe && element.Color.HasValue && element.HitCount > 0 && !livePipes.ContainsKey(element.Color.Value))
                {
                    livePipes[element.Color.Value] = i;
                }

                if (ElementRules.HitDemand(element) > 0)
                {
                    LiveDemandElementCount++;
                }
            }

            Elements = Array.AsReadOnly(copy);
        }

        /// <summary>Cubes of <paramref name="color"/> still on the Board.</summary>
        public int CubeCount(ColorId color) => cubeCounts.TryGetValue(color, out var count) ? count : 0;

        /// <summary>What occupies (x, y) now, unbroken Ice before the Cube under it; throws outside the board.</summary>
        public CellOccupant Occupant(int x, int y)
        {
            RequireInside(x, y);
            if (iceAt[x, y] != NoElement)
            {
                return CellOccupant.Element(iceAt[x, y]);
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
        /// True while unbroken Ice lies over (x, y) (D42): a Cube there cannot be
        /// hit, swept or revealed. Throws outside the board.
        /// </summary>
        public bool IsCovered(int x, int y)
        {
            RequireInside(x, y);
            return iceAt[x, y] != NoElement;
        }

        /// <summary>
        /// The live Pipe of <paramref name="color"/> that refills its destroyed
        /// Cubes (D38), or -1 when there is none.
        /// </summary>
        public int LivePipeOf(ColorId color) => livePipes.TryGetValue(color, out var id) ? id : NoElement;

        /// <summary>Hits element <paramref name="elementId"/> still takes, a Pipe's capacity left, an Ice Block's count left; 0 once removed.</summary>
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
        public Coord? FirstOccupied(Edge edge, int index)
        {
            foreach (var cell in RayGeometry.Cells(edge, index, Width, Height))
            {
                if (iceAt[cell.X, cell.Y] != NoElement || cells[cell.X, cell.Y].HasValue)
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
        }

        // Reveals the hidden Surprise Cell at cell for good (D39); the caller has checked IsHidden.
        internal void Reveal(Coord cell)
        {
            isHidden[cell.X, cell.Y] = false;
            HiddenCount--;
        }

        // Puts a Cube of color back into the empty cell from live Pipe pipeId and
        // returns the capacity left (D38). The caller removes the Pipe at 0.
        internal int RefillCube(Coord cell, ColorId color, int pipeId)
        {
            cells[cell.X, cell.Y] = color;
            cubeCounts.TryGetValue(color, out var count);
            cubeCounts[color] = count + 1;
            TotalCubeCount++;
            ChangeCount++;
            hitsLeft[pipeId]--;
            return hitsLeft[pipeId];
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

        // Lowers unbroken Ice elementId by count, not below 0, and returns the count left (D42).
        // The caller breaks it at 0 with RemoveElement.
        internal int LowerIce(int elementId, int count)
        {
            hitsLeft[elementId] = Math.Max(0, hitsLeft[elementId] - count);
            return hitsLeft[elementId];
        }

        // Takes a live element off every Cell it covers; broken Ice opens its Cells and leaves the Cubes under it.
        internal void RemoveElement(int elementId)
        {
            var element = Elements[elementId];
            var grid = ElementRules.SharesCellsWithCubes(element.Type) ? iceAt : elementAt;
            foreach (var cell in element.Cells)
            {
                grid[cell.X, cell.Y] = NoElement;
            }

            isRemoved[elementId] = true;
            ChangeCount++;
            hitsLeft[elementId] = 0;
            doorLength[elementId] = 0;
            if (element.Type == ElementType.Pipe && element.Color.HasValue && LivePipeOf(element.Color.Value) == elementId)
            {
                livePipes.Remove(element.Color.Value);
            }

            if (ElementRules.HitDemand(element) > 0)
            {
                LiveDemandElementCount--;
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
