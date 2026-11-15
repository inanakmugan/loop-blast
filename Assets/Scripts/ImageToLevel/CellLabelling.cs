using System;
using System.Collections.Generic;

namespace LoopBlast.ImageToLevel
{
    /// <summary>
    /// Outcome of step 4: every Board cell's colour by pixel vote, the colours
    /// that kept at least one cell (in cluster order), and what happened to
    /// dark outlines and dark details. Immutable.
    /// </summary>
    public sealed class LabelResult
    {
        private readonly int[,] grid;

        /// <summary>Centre of each colour in OKLab.</summary>
        public IReadOnlyList<OkLabColor> Centroids { get; }

        /// <summary>True for a dark colour (lightness below the configured maximum).</summary>
        public IReadOnlyList<bool> IsDark { get; }

        /// <summary>Each colour's own "#RRGGBB": the linear-light mean of its pixels (used when the master palette is off).</summary>
        public IReadOnlyList<string> OwnHex { get; }

        /// <summary>Cells per colour.</summary>
        public IReadOnlyList<int> CellCounts { get; }

        /// <summary>Clusters before colours without a cell were dropped.</summary>
        public int ClusterCount { get; }

        /// <summary>True when thin dark pixels were kept out of the vote (outlines merged into their neighbours).</summary>
        public bool OutlinesMerged { get; }

        /// <summary>Foreground pixels of dark clusters.</summary>
        public long DarkPixels { get; }

        /// <summary>Dark pixels whose run of dark pixels, across or down, is at most <see cref="ThinRunPixels"/>.</summary>
        public long ThinDarkPixels { get; }

        /// <summary>The run length, in pixels across, at or below which a dark pixel counts as outline.</summary>
        public int ThinRunPixels { get; }

        /// <summary>Cells where outline pixels had the largest area and another colour took the cell.</summary>
        public int OutlineCells { get; }

        /// <summary>Compact dark parts (connected, not thin) of at least the configured share of a cell.</summary>
        public int DarkDetails { get; }

        /// <summary>Dark details that had won no cell and were given the cell at their centre.</summary>
        public int DarkDetailsForced { get; }

        /// <summary>Colours on the Board.</summary>
        public int Count => Centroids.Count;

        /// <summary>Share of dark pixels that are thin, per mille; 0 without dark pixels.</summary>
        public int ThinSharePerMille => DarkPixels == 0 ? 0 : (int)(ThinDarkPixels * 1000 / DarkPixels);

        internal LabelResult(int[,] grid, List<OkLabColor> centroids, List<bool> isDark, List<string> ownHex, List<int> cellCounts, int clusterCount,
            bool outlinesMerged, long darkPixels, long thinDarkPixels, int thinRunPixels, int outlineCells, int darkDetails, int darkDetailsForced)
        {
            this.grid = grid;
            Centroids = centroids.AsReadOnly();
            IsDark = isDark.AsReadOnly();
            OwnHex = ownHex.AsReadOnly();
            CellCounts = cellCounts.AsReadOnly();
            ClusterCount = clusterCount;
            OutlinesMerged = outlinesMerged;
            DarkPixels = darkPixels;
            ThinDarkPixels = thinDarkPixels;
            ThinRunPixels = thinRunPixels;
            OutlineCells = outlineCells;
            DarkDetails = darkDetails;
            DarkDetailsForced = darkDetailsForced;
        }

        /// <summary>A copy of the grid, [x, y], -1 for background, colour indices otherwise.</summary>
        public int[,] ToGrid() => (int[,])grid.Clone();

        /// <summary>Colour at (x, y), or -1 for background.</summary>
        public int Label(int x, int y) => grid[x, y];
    }

    /// <summary>
    /// Step 4: every foreground pixel takes its nearest cluster, and every
    /// foreground cell takes the cluster with the largest pixel area inside it
    /// (the lower index on a tie) - a vote, not an average, so the blended
    /// pixels of an edge never colour a cell and neighbouring stripes stay
    /// apart. Dark clusters get two rules. Outline: a dark pixel whose run of
    /// dark pixels, across or down, is at most a configured share of a cell is
    /// outline; when outlines are merged these pixels do not vote, so the cell
    /// goes to the fill beside them. Dark detail: a connected dark part that
    /// is not outline and covers at least a configured share of a cell but won
    /// no cell is given the cell at its centre, so eyes do not vanish.
    /// Integer arithmetic throughout.
    /// </summary>
    public static class CellLabelling
    {
        private const int PerMille = 1000;
        private const byte NoLabel = byte.MaxValue;
        private const int Pending = -2;

        /// <summary>Labels the Board cells of <paramref name="cells"/> from the pixels.</summary>
        public static LabelResult Label(
            PixelColors colors,
            PixelForeground foreground,
            BackgroundResult cells,
            ClusterResult clusters,
            bool mergeOutlines,
            ImageToLevelSettings settings)
        {
            if (colors == null || foreground == null || cells == null || clusters == null || settings == null)
            {
                throw new ArgumentNullException(
                    colors == null ? nameof(colors) : foreground == null ? nameof(foreground) : cells == null ? nameof(cells) : clusters == null ? nameof(clusters) : nameof(settings));
            }

            var width = colors.Width;
            var height = colors.Height;
            var boardWidth = cells.Width;
            var boardHeight = cells.Height;
            var k = clusters.Count;
            var darkLimit = (int)DeterministicMath.RoundToLong(settings.DarkLightnessMax * OkLabColor.Scale);
            var isDark = new bool[k];
            for (var c = 0; c < k; c++)
            {
                isDark[c] = clusters.Centroids[c].L < darkLimit;
            }

            // Nearest cluster per distinct colour, then per foreground pixel.
            var labelOfColor = new byte[colors.Count];
            for (var c = 0; c < labelOfColor.Length; c++)
            {
                labelOfColor[c] = (byte)clusters.Nearest(colors.Lab(c));
            }

            var total = width * height;
            var label = new byte[total];
            var pixelsOfColor = new long[colors.Count];
            for (var p = 0; p < total; p++)
            {
                if (foreground.IsForeground(p))
                {
                    var color = colors.IndexAt(p);
                    label[p] = labelOfColor[color];
                    pixelsOfColor[color]++;
                }
                else
                {
                    label[p] = NoLabel;
                }
            }

            var thinAcross = settings.OutlineMaxThicknessPerMille * width / (PerMille * boardWidth);
            var thinDown = settings.OutlineMaxThicknessPerMille * height / (PerMille * boardHeight);
            var thin = ThinDarkPixels(label, isDark, width, height, thinAcross, thinDown, out var darkPixels);
            var thinPixels = KeepOutlineParts(thin, width, height, (long)settings.OutlineMinAreaPerMille * width * height, (long)PerMille * boardWidth * boardHeight);

            // The vote.
            var columns = Resampler.Spans(width, boardWidth);
            var rows = Resampler.Spans(height, boardHeight);
            var grid = new int[boardWidth, boardHeight];
            var outlineCells = 0;
            var area = new long[k];
            for (var cy = 0; cy < boardHeight; cy++)
            {
                for (var cx = 0; cx < boardWidth; cx++)
                {
                    if (!cells.IsForeground(cx, cy))
                    {
                        grid[cx, cy] = LabelGrid.Background;
                        continue;
                    }

                    Array.Clear(area, 0, k);
                    long outlineArea = 0;
                    foreach (var (py, wy) in rows[cy])
                    {
                        foreach (var (px, wx) in columns[cx])
                        {
                            var p = py * width + px;
                            if (label[p] == NoLabel)
                            {
                                continue;
                            }

                            if (mergeOutlines && thin[p])
                            {
                                outlineArea += wx * wy;
                            }
                            else
                            {
                                area[label[p]] += wx * wy;
                            }
                        }
                    }

                    var best = Pending;
                    long bestArea = 0;
                    for (var c = 0; c < k; c++)
                    {
                        if (area[c] > bestArea)
                        {
                            best = c;
                            bestArea = area[c];
                        }
                    }

                    grid[cx, cy] = best;
                    if (outlineArea > bestArea)
                    {
                        outlineCells++;
                    }
                }
            }

            ResolvePending(grid);
            var details = ForceDarkDetails(label, thin, isDark, grid, width, height, settings.DarkDetailMinAreaPerMille, out var forced);
            return Compact(grid, clusters, isDark, colors, labelOfColor, pixelsOfColor, mergeOutlines, darkPixels, thinPixels, thinAcross, outlineCells, details, forced);
        }

        // A dark pixel is thin when the run of dark pixels through it, across or down, is at most the limit.
        private static bool[] ThinDarkPixels(byte[] label, bool[] isDark, int width, int height, int thinAcross, int thinDown, out long darkPixels)
        {
            var thin = new bool[label.Length];
            darkPixels = 0;
            for (var y = 0; y < height; y++)
            {
                var runStart = -1;
                for (var x = 0; x <= width; x++)
                {
                    var dark = x < width && IsDarkPixel(label, isDark, y * width + x);
                    if (dark)
                    {
                        darkPixels++;
                        if (runStart < 0)
                        {
                            runStart = x;
                        }
                    }
                    else if (runStart >= 0)
                    {
                        if (x - runStart <= thinAcross)
                        {
                            for (var i = runStart; i < x; i++)
                            {
                                thin[y * width + i] = true;
                            }
                        }

                        runStart = -1;
                    }
                }
            }

            for (var x = 0; x < width; x++)
            {
                var runStart = -1;
                for (var y = 0; y <= height; y++)
                {
                    var dark = y < height && IsDarkPixel(label, isDark, y * width + x);
                    if (dark)
                    {
                        if (runStart < 0)
                        {
                            runStart = y;
                        }
                    }
                    else if (runStart >= 0)
                    {
                        if (y - runStart <= thinDown)
                        {
                            for (var i = runStart; i < y; i++)
                            {
                                thin[i * width + x] = true;
                            }
                        }

                        runStart = -1;
                    }
                }
            }

            return thin;
        }

        // Thin pixels are outline only where they form a connected (4-neighbour) part of at least the minimum area
        // (area * areaScale >= minAreaScaled, i.e. the configured share of a cell); smaller thin parts (a small eye, the
        // rim of a round blob) are cleared and stay ordinary dark pixels. Returns the outline pixel count.
        private static long KeepOutlineParts(bool[] thin, int width, int height, long minAreaScaled, long areaScale)
        {
            var visited = new bool[thin.Length];
            var stack = new Stack<int>();
            var part = new List<int>();
            long outline = 0;
            for (var start = 0; start < thin.Length; start++)
            {
                if (!thin[start] || visited[start])
                {
                    continue;
                }

                part.Clear();
                visited[start] = true;
                stack.Push(start);
                while (stack.Count > 0)
                {
                    var p = stack.Pop();
                    part.Add(p);
                    var x = p % width;
                    if (x > 0)
                    {
                        Visit(p - 1);
                    }

                    if (x < width - 1)
                    {
                        Visit(p + 1);
                    }

                    if (p >= width)
                    {
                        Visit(p - width);
                    }

                    if (p < thin.Length - width)
                    {
                        Visit(p + width);
                    }
                }

                if (part.Count * areaScale >= minAreaScaled)
                {
                    outline += part.Count;
                }
                else
                {
                    foreach (var p in part)
                    {
                        thin[p] = false;
                    }
                }
            }

            return outline;

            void Visit(int p)
            {
                if (thin[p] && !visited[p])
                {
                    visited[p] = true;
                    stack.Push(p);
                }
            }
        }

        private static bool IsDarkPixel(byte[] label, bool[] isDark, int p) => label[p] != NoLabel && isDark[label[p]];

        // Cells that held only outline pixels take the colour most common among their 4-neighbours, pass by pass from a
        // snapshot so the order inside a pass does not matter; what is left when a pass changes nothing becomes background.
        private static void ResolvePending(int[,] grid)
        {
            var width = grid.GetLength(0);
            var height = grid.GetLength(1);
            var changed = true;
            while (changed)
            {
                changed = false;
                var decisions = new List<(int X, int Y, int Label)>();
                for (var y = 0; y < height; y++)
                {
                    for (var x = 0; x < width; x++)
                    {
                        if (grid[x, y] != Pending)
                        {
                            continue;
                        }

                        var target = LabelGrid.NeighbourMajority(grid, new List<(int X, int Y)> { (x, y) }, Pending);
                        if (target != LabelGrid.Background)
                        {
                            decisions.Add((x, y, target));
                        }
                    }
                }

                foreach (var (x, y, target) in decisions)
                {
                    grid[x, y] = target;
                    changed = true;
                }
            }

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    if (grid[x, y] == Pending)
                    {
                        grid[x, y] = LabelGrid.Background;
                    }
                }
            }
        }

        // Connected (4-neighbour) parts of one dark cluster made of pixels that are not thin. A part of at least the
        // minimum area with no cell of its colour among the cells it touches takes the cell at its centre.
        private static int ForceDarkDetails(byte[] label, bool[] thin, bool[] isDark, int[,] grid, int width, int height, int minAreaPerMille, out int forced)
        {
            var boardWidth = grid.GetLength(0);
            var boardHeight = grid.GetLength(1);
            var visited = new bool[label.Length];
            var stack = new Stack<int>();
            var details = 0;
            forced = 0;
            for (var start = 0; start < label.Length; start++)
            {
                if (visited[start] || thin[start] || !IsDarkPixel(label, isDark, start))
                {
                    continue;
                }

                var own = label[start];
                long area = 0, sumX = 0, sumY = 0;
                int minX = width, maxX = -1, minY = height, maxY = -1;
                visited[start] = true;
                stack.Push(start);
                while (stack.Count > 0)
                {
                    var p = stack.Pop();
                    var x = p % width;
                    var y = p / width;
                    area++;
                    sumX += x;
                    sumY += y;
                    minX = Math.Min(minX, x);
                    maxX = Math.Max(maxX, x);
                    minY = Math.Min(minY, y);
                    maxY = Math.Max(maxY, y);
                    if (x > 0)
                    {
                        Visit(p - 1);
                    }

                    if (x < width - 1)
                    {
                        Visit(p + 1);
                    }

                    if (y > 0)
                    {
                        Visit(p - width);
                    }

                    if (y < height - 1)
                    {
                        Visit(p + width);
                    }
                }

                // area / cell area >= min share, with cell area = width * height / (boardWidth * boardHeight).
                if (area * PerMille * boardWidth * boardHeight < (long)minAreaPerMille * width * height)
                {
                    continue;
                }

                details++;
                var hasCell = false;
                for (var cy = minY * boardHeight / height; cy <= maxY * boardHeight / height && !hasCell; cy++)
                {
                    for (var cx = minX * boardWidth / width; cx <= maxX * boardWidth / width; cx++)
                    {
                        if (grid[cx, cy] == own)
                        {
                            hasCell = true;
                            break;
                        }
                    }
                }

                if (hasCell)
                {
                    continue;
                }

                var centreX = (int)(sumX / area * boardWidth / width);
                var centreY = (int)(sumY / area * boardHeight / height);
                if (grid[centreX, centreY] != LabelGrid.Background)
                {
                    grid[centreX, centreY] = own;
                    forced++;
                }

                void Visit(int p)
                {
                    if (!visited[p] && !thin[p] && label[p] == own)
                    {
                        visited[p] = true;
                        stack.Push(p);
                    }
                }
            }

            return details;
        }

        // Drops clusters that kept no cell and renumbers the rest in cluster order.
        private static LabelResult Compact(int[,] grid, ClusterResult clusters, bool[] isDark, PixelColors colors, byte[] labelOfColor, long[] pixelsOfColor,
            bool mergeOutlines, long darkPixels, long thinPixels, int thinRun, int outlineCells, int details, int forced)
        {
            var k = clusters.Count;
            var counts = new int[k];
            foreach (var value in grid)
            {
                if (value >= 0)
                {
                    counts[value]++;
                }
            }

            // Linear-light mean of each cluster's foreground pixels.
            var pixelCount = new long[k];
            var sumR = new long[k];
            var sumG = new long[k];
            var sumB = new long[k];
            for (var c = 0; c < pixelsOfColor.Length; c++)
            {
                if (pixelsOfColor[c] == 0)
                {
                    continue;
                }

                var cluster = labelOfColor[c];
                var (r, g, b) = colors.Srgb(c);
                pixelCount[cluster] += pixelsOfColor[c];
                sumR[cluster] += pixelsOfColor[c] * ColorSpace.ToLinear(r);
                sumG[cluster] += pixelsOfColor[c] * ColorSpace.ToLinear(g);
                sumB[cluster] += pixelsOfColor[c] * ColorSpace.ToLinear(b);
            }

            var remap = new int[k];
            var centroids = new List<OkLabColor>();
            var dark = new List<bool>();
            var hex = new List<string>();
            var cellCounts = new List<int>();
            for (var c = 0; c < k; c++)
            {
                if (counts[c] == 0)
                {
                    remap[c] = LabelGrid.Background;
                    continue;
                }

                remap[c] = centroids.Count;
                centroids.Add(clusters.Centroids[c]);
                dark.Add(isDark[c]);
                cellCounts.Add(counts[c]);
                hex.Add(pixelCount[c] == 0
                    ? ColorSpace.FormatHex(0, 0, 0)
                    : ColorSpace.FormatHex(
                        ColorSpace.ToSrgb((int)DeterministicMath.DivideRounded(sumR[c], pixelCount[c])),
                        ColorSpace.ToSrgb((int)DeterministicMath.DivideRounded(sumG[c], pixelCount[c])),
                        ColorSpace.ToSrgb((int)DeterministicMath.DivideRounded(sumB[c], pixelCount[c]))));
            }

            var compact = new int[grid.GetLength(0), grid.GetLength(1)];
            for (var y = 0; y < grid.GetLength(1); y++)
            {
                for (var x = 0; x < grid.GetLength(0); x++)
                {
                    compact[x, y] = grid[x, y] >= 0 ? remap[grid[x, y]] : LabelGrid.Background;
                }
            }

            return new LabelResult(compact, centroids, dark, hex, cellCounts, k, mergeOutlines, darkPixels, thinPixels, thinRun, outlineCells, details, forced);
        }
    }
}
