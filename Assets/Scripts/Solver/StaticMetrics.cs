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
        private static readonly Edge[] AllEdges = { Edge.Bottom, Edge.Right, Edge.Top, Edge.Left };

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
                if (cell.Shooter.Hidden)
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
            var depth = CubeDepths(board, colorCount, out var isExposed);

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
                        if (board[x, y] != color)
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
                    Math.Max(0, frontAmmo - freeCubes),
                    trappedDepth == int.MaxValue ? 0 : trappedDepth);
            }

            return new StaticMetrics(level, Array.AsReadOnly(colors));
        }

        /// <summary>
        /// Per Color 0..colorCount-1, the same number as <see cref="ColorMetrics.LayerDepth"/>:
        /// the fewest other-Color Cubes in front of any Cube of the Color; 0 for a
        /// Color with no Cubes. Needs only the Board, so the level editor can order
        /// a generated queue before the level has one. Throws ArgumentException
        /// naming the cell when a Cube's Color is not below <paramref name="colorCount"/>.
        /// </summary>
        public static int[] LayerDepthPerColor(Board board, int colorCount)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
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

            var depth = CubeDepths(board, colorCount, out _);
            var layerDepth = new int[colorCount];
            var hasCube = new bool[colorCount];
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    var color = board[x, y];
                    if (!color.HasValue)
                    {
                        continue;
                    }

                    var c = color.Value.Value;
                    layerDepth[c] = hasCube[c] ? Math.Min(layerDepth[c], depth[x, y]) : depth[x, y];
                    hasCube[c] = true;
                }
            }

            return layerDepth;
        }

        // Per-cube depth d: over the four rays through a Cube, the fewest Cubes
        // of other Colors between the edge and it. Also marks the Cubes that are
        // first on some ray.
        private static int[,] CubeDepths(Board board, int colorCount, out bool[,] isExposed)
        {
            var depth = new int[board.Width, board.Height];
            isExposed = new bool[board.Width, board.Height];
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    depth[x, y] = int.MaxValue;
                }
            }

            var sameColorInFront = new int[colorCount];
            foreach (var edge in AllEdges)
            {
                var rayCount = RayGeometry.RayCount(edge, board.Width, board.Height);
                for (var index = 0; index < rayCount; index++)
                {
                    Array.Clear(sameColorInFront, 0, colorCount);
                    var cubesInFront = 0;
                    foreach (var cell in RayGeometry.Cells(edge, index, board.Width, board.Height))
                    {
                        var color = board[cell.X, cell.Y];
                        if (!color.HasValue)
                        {
                            continue;
                        }

                        var c = color.Value.Value;
                        if (cubesInFront == 0)
                        {
                            isExposed[cell.X, cell.Y] = true;
                        }

                        depth[cell.X, cell.Y] = Math.Min(depth[cell.X, cell.Y], cubesInFront - sameColorInFront[c]);
                        sameColorInFront[c]++;
                        cubesInFront++;
                    }
                }
            }

            return depth;
        }
    }
}
