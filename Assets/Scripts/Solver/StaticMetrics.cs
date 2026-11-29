using System;
using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Simulation;

namespace LoopBlast.Solver
{
    /// <summary>
    /// Difficulty numbers that need no play: per-Color exposure and layer depth
    /// along the same rays the simulation fires on (<see cref="RayGeometry"/>),
    /// plus board-level counts. Feeds the level editor's readout.
    /// </summary>
    public sealed class StaticMetrics
    {
        // Occupancy grid values below 0; every other value is a Color index.
        private const int EmptyCell = -1;
        private const int BlockingCell = -2;

        // A Wall Cell: never removed (D39), so a ray stops there and gives no depth beyond it.
        private const int WallCell = -3;

        /// <summary>One entry per palette Color, in palette order.</summary>
        public IReadOnlyList<ColorMetrics> Colors { get; }

        /// <summary>Board columns.</summary>
        public int Width { get; }

        /// <summary>Board rows.</summary>
        public int Height { get; }

        /// <summary>Cubes on the Board.</summary>
        public int TotalCubes { get; }

        /// <summary>Palette entries.</summary>
        public int ColorCount { get; }

        /// <summary>Queue columns.</summary>
        public int QueueColumns { get; }

        /// <summary>Hidden (Surprise) Shooters in the Queue.</summary>
        public int HiddenCount { get; }

        /// <summary>Linked groups in the Queue.</summary>
        public int LinkCount { get; }

        /// <summary>Tray total.</summary>
        public int TrayCount { get; }

        /// <summary>Slot count.</summary>
        public int SlotCount { get; }

        private StaticMetrics(LevelData level, IReadOnlyList<ColorMetrics> colors)
        {
            Colors = colors;
            Width = level.Board.Width;
            Height = level.Board.Height;
            TotalCubes = level.Board.TotalCubeCount;
            ColorCount = level.Palette.Count;
            QueueColumns = level.Queue.ColumnCount;
            LinkCount = level.Queue.Links.Count;
            TrayCount = level.TrayCount;
            SlotCount = level.SlotCount;
            foreach (var cell in level.Queue.Cells)
            {
                if (cell.Shooter.Hidden && !cell.IsHammer)
                {
                    HiddenCount++;
                }
            }
        }

        /// <summary>Computes the metrics of <paramref name="level"/> at its start. Does not validate the level.</summary>
        public static StaticMetrics Compute(LevelData level)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }

            var board = level.Board;
            var colorCount = level.Palette.Count;
            var grid = Occupancy(board, level.Elements, colorCount, out var isCovered);
            var depth = CubeDepths(grid, isCovered, colorCount, out var isExposed);

            var colors = new ColorMetrics[colorCount];
            for (var c = 0; c < colorCount; c++)
            {
                var color = new ColorId(c);
                var exposedAtStart = 0;
                var freeCubes = 0;
                var layerDepth = int.MaxValue;
                var maxLayerDepth = 0;
                var trappedDepth = int.MaxValue;
                for (var y = 0; y < board.Height; y++)
                {
                    for (var x = 0; x < board.Width; x++)
                    {
                        if (grid[x, y] != c)
                        {
                            continue;
                        }

                        var d = depth[x, y];
                        if (isExposed[x, y])
                        {
                            exposedAtStart++;
                        }

                        if (d == 0)
                        {
                            freeCubes++;
                        }
                        else
                        {
                            trappedDepth = Math.Min(trappedDepth, d);
                        }

                        layerDepth = Math.Min(layerDepth, d);
                        maxLayerDepth = Math.Max(maxLayerDepth, d);
                    }
                }

                var ammoTotal = 0;
                var shooterCount = 0;
                var frontAmmo = 0;
                var frontRow = int.MaxValue;
                var frontColumn = int.MaxValue;
                foreach (var cell in level.Queue.Cells)
                {
                    // A Hammer is not a Shooter and its Color 0 is a placeholder (D56).
                    if (cell.IsHammer)
                    {
                        continue;
                    }

                    // Shooters inside a Tube count, but only the shown one can be front-most (Module 18).
                    var tube = cell.TubeContents;
                    for (var k = 1; k < tube.Count; k++)
                    {
                        if (!tube[k].IsHammer && tube[k].Color == color)
                        {
                            ammoTotal += tube[k].Ammo;
                            shooterCount++;
                        }
                    }

                    if (cell.Shooter.Color != color)
                    {
                        continue;
                    }

                    ammoTotal += cell.Shooter.Ammo;
                    shooterCount++;
                    if (cell.Row < frontRow || (cell.Row == frontRow && cell.Column < frontColumn))
                    {
                        frontRow = cell.Row;
                        frontColumn = cell.Column;
                        frontAmmo = cell.Shooter.Ammo;
                    }
                }

                colors[c] = new ColorMetrics(
                    color,
                    level.Palette[color].Name,
                    board.CubeCount(color),
                    ammoTotal,
                    shooterCount,
                    exposedAtStart,
                    freeCubes,
                    layerDepth == int.MaxValue ? 0 : layerDepth,
                    maxLayerDepth,
                    frontAmmo,
                    Math.Max(0, frontAmmo - FreeHits(level, color, grid, depth, freeCubes)),
                    trappedDepth == int.MaxValue ? 0 : trappedDepth);
            }

            return new StaticMetrics(level, Array.AsReadOnly(colors));
        }

        /// <summary>
        /// Per Color 0..colorCount-1, the same number as <see cref="ColorMetrics.LayerDepth"/>:
        /// the fewest other-Color Cells in front of any Cell of the Color, element
        /// Cells counting as Cells of the element's Color; 0 for a Color with
        /// neither. Needs only the Board and its elements, so the level editor can
        /// order a generated queue before the level has one. Throws
        /// ArgumentException naming the cell when a Cube's Color is not below
        /// <paramref name="colorCount"/>; an element of such a Color only blocks.
        /// </summary>
        public static int[] LayerDepthPerColor(Board board, IReadOnlyList<BoardElement> elements, int colorCount)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            if (elements == null)
            {
                throw new ArgumentNullException(nameof(elements));
            }

            if (colorCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(colorCount), colorCount, "Color count must not be negative.");
            }

            foreach (var cell in board.Cells)
            {
                var color = board[cell];
                if (color.HasValue && color.Value.Value >= colorCount)
                {
                    throw new ArgumentException($"Cell {cell} uses {color.Value}, outside the {colorCount} colors.", nameof(board));
                }
            }

            var grid = Occupancy(board, elements, colorCount, out var isCovered);
            var depth = CubeDepths(grid, isCovered, colorCount, out _);
            var layerDepth = new int[colorCount];
            var hasCell = new bool[colorCount];
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    var c = grid[x, y];
                    if (c < 0)
                    {
                        continue;
                    }

                    layerDepth[c] = hasCell[c] ? Math.Min(layerDepth[c], depth[x, y]) : depth[x, y];
                    hasCell[c] = true;
                }
            }

            return layerDepth;
        }

        // Hits a Shooter of color can spend on what it reaches through its own
        // Color alone: one per free Cell, except that a Hard Pixel, Door or
        // Snake with a free Cell counts its whole hit count instead of its free
        // Cells (Modules 29 and 38, D72): one exposed Cell lets a Shooter take
        // all its hits on later passes. Exact replacement, so an element with
        // fewer hits than free Cells (a long Door with a small count) counts
        // its hits, not its Cells.
        private static int FreeHits(LevelData level, ColorId color, int[,] grid, int[,] depth, int freeCells)
        {
            var hits = freeCells;
            var board = level.Board;
            foreach (var element in level.Elements)
            {
                if (!CountsByHitCount(element.Type) || element.Color != color)
                {
                    continue;
                }

                var freeOfElement = 0;
                foreach (var cell in element.Cells)
                {
                    if (board.IsInside(cell) && grid[cell.X, cell.Y] == color.Value && depth[cell.X, cell.Y] == 0)
                    {
                        freeOfElement++;
                    }
                }

                if (freeOfElement > 0)
                {
                    hits += ElementRules.HitDemand(element) - freeOfElement;
                }
            }

            return hits;
        }

        // The shot-at element types whose Hit Demand is a count of hits on its own Color (D21); a Pipe is never shot
        // at, and Keys, Walls, Ice and Planks have no hits of their own.
        private static bool CountsByHitCount(ElementType type) =>
            type == ElementType.HardPixel || type == ElementType.Door || type == ElementType.Snake;

        // The Board as one grid of Color indices: Cubes, then every on-board
        // element Cell as the element's Color, or BlockingCell when that Color
        // is outside colorCount or the element accepts no Color of its own;
        // WallCell for a Wall. Ice (D42) keeps the Cube Colors in the grid and
        // marks its Cells in isCovered instead.
        private static int[,] Occupancy(Board board, IReadOnlyList<BoardElement> elements, int colorCount, out bool[,] isCovered)
        {
            var grid = new int[board.Width, board.Height];
            isCovered = new bool[board.Width, board.Height];
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    var color = board[x, y];
                    grid[x, y] = color.HasValue ? color.Value.Value : EmptyCell;
                }
            }

            foreach (var element in elements)
            {
                if (ElementRules.SharesCellsWithCubes(element.Type))
                {
                    foreach (var cell in element.Cells)
                    {
                        if (board.IsInside(cell))
                        {
                            isCovered[cell.X, cell.Y] = true;
                        }
                    }

                    continue;
                }

                var elementColor = element.Color;
                var c = element.Type == ElementType.Wall ? WallCell
                    : elementColor.HasValue && elementColor.Value.Value < colorCount && ElementRules.Accepts(element, elementColor.Value)
                        ? elementColor.Value.Value
                        : BlockingCell;
                var isBlocking = ElementRules.BlocksRay(element.Type);
                foreach (var cell in element.Cells)
                {
                    if (board.IsInside(cell) && isBlocking)
                    {
                        grid[cell.X, cell.Y] = c;
                    }
                }
            }

            return grid;
        }

        // Per-cell depth d: over the four rays through an occupied Cell of a
        // Color, the fewest occupied Cells of other Colors (blocking Cells
        // included) between the edge and it. A ray ends at a Wall Cell. A Cell
        // walled in from all four edges (UnreachableBehindWalls) gets depth 0, so
        // an invalid draft still reads sensibly. Also marks the Cells that are
        // first on some ray. A Cell under Ice blocks like an element Cell for the
        // Cells behind it; a Cube under Ice is never exposed and reads its own
        // Ice as one more Cell in front of it (Module 19).
        private static int[,] CubeDepths(int[,] grid, bool[,] isCovered, int colorCount, out bool[,] isExposed)
        {
            var width = grid.GetLength(0);
            var height = grid.GetLength(1);
            var depth = new int[width, height];
            isExposed = new bool[width, height];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    depth[x, y] = int.MaxValue;
                }
            }

            var sameColorInFront = new int[colorCount];
            var edges = Edges.All;
            for (var e = 0; e < edges.Count; e++)
            {
                var edge = edges[e];
                var rayCount = RayGeometry.RayCount(edge, width, height);
                for (var index = 0; index < rayCount; index++)
                {
                    Array.Clear(sameColorInFront, 0, colorCount);
                    var cellsInFront = 0;
                    foreach (var cell in RayGeometry.Cells(edge, index, width, height))
                    {
                        var c = grid[cell.X, cell.Y];
                        if (isCovered[cell.X, cell.Y])
                        {
                            if (c >= 0)
                            {
                                depth[cell.X, cell.Y] = Math.Min(depth[cell.X, cell.Y], cellsInFront + 1 - sameColorInFront[c]);
                            }

                            cellsInFront++;
                            continue;
                        }

                        if (c == EmptyCell)
                        {
                            continue;
                        }

                        if (c == WallCell)
                        {
                            break;
                        }

                        if (c == BlockingCell)
                        {
                            cellsInFront++;
                            continue;
                        }

                        if (cellsInFront == 0)
                        {
                            isExposed[cell.X, cell.Y] = true;
                        }

                        depth[cell.X, cell.Y] = Math.Min(depth[cell.X, cell.Y], cellsInFront - sameColorInFront[c]);
                        sameColorInFront[c]++;
                        cellsInFront++;
                    }
                }
            }

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    if (grid[x, y] >= 0 && depth[x, y] == int.MaxValue)
                    {
                        depth[x, y] = 0;
                    }
                }
            }

            return depth;
        }
    }
}
