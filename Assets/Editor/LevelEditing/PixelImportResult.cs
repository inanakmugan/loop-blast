using System;
using System.Collections.Generic;
using LoopBlast.Core;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// A picture matched against a palette: the board grid and every pixel that
    /// matched no entry within tolerance. Outliers are left empty in the grid
    /// and grouped by pixel color, so the designer sees each stray shade once (D10).
    /// </summary>
    public sealed class PixelImportResult
    {
        private readonly int[,] cells;

        /// <summary>Board columns.</summary>
        public int Width => cells.GetLength(0);

        /// <summary>Board rows.</summary>
        public int Height => cells.GetLength(1);

        /// <summary>Every unmatched pixel in row-major order from the top-left.</summary>
        public IReadOnlyList<PixelOutlier> Outliers { get; }

        /// <summary>Outliers grouped by pixel color, in order of first appearance.</summary>
        public IReadOnlyList<OutlierGroup> Groups { get; }

        /// <summary>Palette index or <see cref="LevelDraft.EmptyCell"/> at (x, y), row 0 at the top.</summary>
        public int this[int x, int y] => cells[x, y];

        internal PixelImportResult(int[,] cells, List<PixelOutlier> outliers)
        {
            this.cells = cells;
            Outliers = outliers.AsReadOnly();

            var groups = new List<OutlierGroup>();
            var byColor = new Dictionary<string, List<Coord>>();
            foreach (var outlier in outliers)
            {
                if (!byColor.TryGetValue(outlier.Hex, out var positions))
                {
                    positions = new List<Coord>();
                    byColor.Add(outlier.Hex, positions);
                    groups.Add(new OutlierGroup(
                        outlier.Hex, outlier.NearestIndex, outlier.NearestDistance, outlier.SecondIndex, outlier.SecondDistance, positions.AsReadOnly()));
                }

                positions.Add(new Coord(outlier.X, outlier.Y));
            }

            Groups = groups.AsReadOnly();
        }

        /// <summary>A copy of the grid, indexed [x, y], for <see cref="BoardTools.SetCells"/>.</summary>
        public int[,] ToGrid() => (int[,])cells.Clone();
    }

    /// <summary>
    /// One pixel that matched no palette entry within tolerance, or that is
    /// within tolerance of two or more entries (<see cref="IsAmbiguous"/>,
    /// Module 30): both are left empty and reported, never merged silently.
    /// </summary>
    public readonly struct PixelOutlier
    {
        /// <summary>Column, from the left.</summary>
        public int X { get; }

        /// <summary>Row, from the top.</summary>
        public int Y { get; }

        /// <summary>The pixel's color as "#RRGGBB".</summary>
        public string Hex { get; }

        /// <summary>The closest palette entry, or -1 for an empty palette.</summary>
        public int NearestIndex { get; }

        /// <summary>RGB Euclidean distance to <see cref="NearestIndex"/>.</summary>
        public double NearestDistance { get; }

        /// <summary>For an ambiguous pixel the next nearest entry, also within tolerance; -1 otherwise.</summary>
        public int SecondIndex { get; }

        /// <summary>RGB Euclidean distance to <see cref="SecondIndex"/>; infinity when there is none.</summary>
        public double SecondDistance { get; }

        /// <summary>True when the pixel is within tolerance of two or more entries (the nearest two are named).</summary>
        public bool IsAmbiguous => SecondIndex >= 0;

        internal PixelOutlier(int x, int y, string hex, int nearestIndex, double nearestDistance)
            : this(x, y, hex, nearestIndex, nearestDistance, -1, double.PositiveInfinity)
        {
        }

        internal PixelOutlier(int x, int y, string hex, int nearestIndex, double nearestDistance, int secondIndex, double secondDistance)
        {
            X = x;
            Y = y;
            Hex = hex;
            NearestIndex = nearestIndex;
            NearestDistance = nearestDistance;
            SecondIndex = secondIndex;
            SecondDistance = secondDistance;
        }
    }

    /// <summary>All outliers of one pixel color.</summary>
    public sealed class OutlierGroup
    {
        /// <summary>The pixel color as "#RRGGBB".</summary>
        public string Hex { get; }

        /// <summary>The closest palette entry, or -1 for an empty palette.</summary>
        public int NearestIndex { get; }

        /// <summary>RGB Euclidean distance to <see cref="NearestIndex"/>.</summary>
        public double NearestDistance { get; }

        /// <summary>Where the color occurs, row-major from the top-left.</summary>
        public IReadOnlyList<Coord> Positions { get; }

        /// <summary>For an ambiguous colour the next nearest entry, also within tolerance; -1 otherwise.</summary>
        public int SecondIndex { get; }

        /// <summary>RGB Euclidean distance to <see cref="SecondIndex"/>; infinity when there is none.</summary>
        public double SecondDistance { get; }

        /// <summary>True when the colour is within tolerance of two or more entries.</summary>
        public bool IsAmbiguous => SecondIndex >= 0;

        internal OutlierGroup(
            string hex, int nearestIndex, double nearestDistance, int secondIndex, double secondDistance, IReadOnlyList<Coord> positions)
        {
            Hex = hex ?? throw new ArgumentNullException(nameof(hex));
            NearestIndex = nearestIndex;
            NearestDistance = nearestDistance;
            SecondIndex = secondIndex;
            SecondDistance = secondDistance;
            Positions = positions;
        }
    }
}
