using System;
using System.Collections.Generic;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// A copied board selection, made by <see cref="SelectionTools.Copy"/> and
    /// placed by <see cref="SelectionTools.Paste"/>. Positions are relative to
    /// the top-left of the copied bounds; empty Cells of the copied rectangle are
    /// kept as <see cref="LevelDraft.EmptyCell"/> holes, so a paste empties the
    /// Cubes they land on. Immutable; the window keeps one for the session.
    /// </summary>
    public sealed class SelectionClipboard
    {
        private readonly int[,] cubes;
        private readonly bool[,] surprise;

        /// <summary>Board column of the copied bounds' left edge, where the copy came from.</summary>
        public int OriginX { get; }

        /// <summary>Board row of the copied bounds' top edge.</summary>
        public int OriginY { get; }

        /// <summary>Columns of the copied bounds.</summary>
        public int Width { get; }

        /// <summary>Rows of the copied bounds.</summary>
        public int Height { get; }

        /// <summary>The copied Cell rectangle relative to the bounds, or null when only elements were copied.</summary>
        public (int X, int Y, int Width, int Height)? Cells { get; }

        /// <summary>Copied elements with positions relative to the bounds.</summary>
        public IReadOnlyList<DraftElement> Elements { get; }

        internal SelectionClipboard(
            int originX,
            int originY,
            int width,
            int height,
            (int X, int Y, int Width, int Height)? cells,
            int[,] cubes,
            bool[,] surprise,
            IReadOnlyList<DraftElement> elements)
        {
            OriginX = originX;
            OriginY = originY;
            Width = width;
            Height = height;
            Cells = cells;
            this.cubes = cubes;
            this.surprise = surprise;
            Elements = elements;
        }

        /// <summary>
        /// The copied value at (dx, dy) inside <see cref="Cells"/>: a palette index
        /// or <see cref="LevelDraft.EmptyCell"/>. Throws outside the copied Cells.
        /// </summary>
        public int CubeAt(int dx, int dy)
        {
            if (!Cells.HasValue || dx < 0 || dy < 0 || dx >= Cells.Value.Width || dy >= Cells.Value.Height)
            {
                throw new ArgumentOutOfRangeException(nameof(dx), $"({dx}, {dy}) is outside the copied Cells.");
            }

            return cubes[dx, dy];
        }

        /// <summary>
        /// True when the copied Cube at (dx, dy) inside <see cref="Cells"/> is a
        /// Surprise Pixel (Module 15). Throws outside the copied Cells.
        /// </summary>
        public bool IsSurpriseAt(int dx, int dy)
        {
            if (!Cells.HasValue || dx < 0 || dy < 0 || dx >= Cells.Value.Width || dy >= Cells.Value.Height)
            {
                throw new ArgumentOutOfRangeException(nameof(dx), $"({dx}, {dy}) is outside the copied Cells.");
            }

            return surprise != null && surprise[dx, dy];
        }
    }
}
