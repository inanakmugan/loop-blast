using System;
using UnityEngine;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// Where the board sits inside the canvas panel: square cells as large as
    /// fit up to <see cref="MaxCellPixels"/>, the board centred, and the mapping
    /// between panel points and cells.
    /// Pure math so drawing and hit testing always agree and can be tested.
    /// Row 0 is the top row, matching GUI coordinates (y grows downward).
    /// </summary>
    public readonly struct BoardCanvasLayout
    {
        /// <summary>Space kept free on every side of the board inside the panel.</summary>
        public const float Padding = 8f;

        /// <summary>Cell sizes at or above this are floored to whole pixels so grid lines stay crisp.</summary>
        public const float MinCrispCellPixels = 1f;

        /// <summary>Largest drawn cell, so a small board (3x1) is not blown up to fill the canvas; it is centred instead.</summary>
        public const float MaxCellPixels = 40f;

        /// <summary>Board columns.</summary>
        public int Width { get; }

        /// <summary>Board rows.</summary>
        public int Height { get; }

        /// <summary>Side of one square cell in GUI pixels; 0 when the panel has no room.</summary>
        public float CellSize { get; }

        /// <summary>The rect the board covers, centred in the panel.</summary>
        public Rect BoardRect { get; }

        /// <summary>Lays out a <paramref name="width"/> x <paramref name="height"/> board in <paramref name="panel"/>.</summary>
        public BoardCanvasLayout(Rect panel, int width, int height)
        {
            if (width < 1 || height < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(width), $"Board must be at least 1x1, got {width}x{height}.");
            }

            Width = width;
            Height = height;
            var availableWidth = Math.Max(0f, panel.width - 2f * Padding);
            var availableHeight = Math.Max(0f, panel.height - 2f * Padding);
            var cell = Math.Min(MaxCellPixels, Math.Min(availableWidth / width, availableHeight / height));
            if (cell >= MinCrispCellPixels)
            {
                cell = (float)Math.Floor(cell);
            }

            CellSize = cell;
            var boardWidth = cell * width;
            var boardHeight = cell * height;
            BoardRect = new Rect(
                panel.x + (panel.width - boardWidth) / 2f,
                panel.y + (panel.height - boardHeight) / 2f,
                boardWidth,
                boardHeight);
        }

        /// <summary>
        /// The cell under <paramref name="point"/>; false outside the board. The
        /// left and top edges belong to the board, the right and bottom edges do not.
        /// </summary>
        public bool TryCellAt(Vector2 point, out int x, out int y)
        {
            x = -1;
            y = -1;
            if (CellSize <= 0f)
            {
                return false;
            }

            var localX = point.x - BoardRect.x;
            var localY = point.y - BoardRect.y;
            if (localX < 0f || localY < 0f || localX >= BoardRect.width || localY >= BoardRect.height)
            {
                return false;
            }

            x = Math.Min(Width - 1, (int)(localX / CellSize));
            y = Math.Min(Height - 1, (int)(localY / CellSize));
            return true;
        }

        /// <summary>
        /// The cell coordinates under <paramref name="point"/> even outside the
        /// board, so a drag that leaves and re-enters the board keeps a continuous
        /// line; (0, 0) when the panel has no room.
        /// </summary>
        public (int X, int Y) CellCoordinates(Vector2 point)
        {
            if (CellSize <= 0f)
            {
                return (0, 0);
            }

            return ((int)Math.Floor((point.x - BoardRect.x) / CellSize), (int)Math.Floor((point.y - BoardRect.y) / CellSize));
        }

        /// <summary>The rect of cell (x, y); cells outside the board give a rect outside the board.</summary>
        public Rect RectOf(int x, int y) =>
            new Rect(BoardRect.x + x * CellSize, BoardRect.y + y * CellSize, CellSize, CellSize);
    }
}
