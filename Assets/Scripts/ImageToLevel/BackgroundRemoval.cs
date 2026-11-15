using System;
using System.Collections.Generic;

namespace LoopBlast.ImageToLevel
{
    /// <summary>How step 2 decided what is background.</summary>
    public enum BackgroundMode
    {
        /// <summary>Background removal was off; only pixels that are not opaque are background.</summary>
        Off,

        /// <summary>The image has transparency: pixels that are not opaque are background.</summary>
        Transparency,

        /// <summary>No transparency: a flood fill from the image edges over pixels near the dominant edge colour.</summary>
        Flood
    }

    /// <summary>Which pixels belong to the subject (step 2, on pixels). Immutable.</summary>
    public sealed class PixelForeground
    {
        private readonly bool[] foreground;

        /// <summary>Pixels across.</summary>
        public int Width { get; }

        /// <summary>Pixels down.</summary>
        public int Height { get; }

        /// <summary>How background was decided.</summary>
        public BackgroundMode Mode { get; }

        /// <summary>Foreground pixels.</summary>
        public int ForegroundCount { get; }

        /// <summary>Flood mode: share of the image's border pixels near the dominant edge colour, per mille; 1000 in other modes.</summary>
        public int EdgeDominancePerMille { get; }

        /// <summary>Flood mode: the dominant edge colour.</summary>
        public OkLabColor DominantEdgeColor { get; }

        /// <summary>
        /// Flood mode: removed pixels whose colour is farther from the dominant edge colour than the exact-background
        /// tolerance. True background has the background's colour; these are parts of the subject close enough to it
        /// to be removed with it. 0 in other modes.
        /// </summary>
        public int OffColourRemovedCount { get; }

        internal PixelForeground(int width, int height, BackgroundMode mode, bool[] foreground, int edgeDominance, OkLabColor dominant, int offColourRemoved = 0)
        {
            OffColourRemovedCount = offColourRemoved;
            Width = width;
            Height = height;
            Mode = mode;
            this.foreground = foreground;
            EdgeDominancePerMille = edgeDominance;
            DominantEdgeColor = dominant;
            var count = 0;
            foreach (var pixel in foreground)
            {
                if (pixel)
                {
                    count++;
                }
            }

            ForegroundCount = count;
        }

        /// <summary>True when the pixel at (x, y) belongs to the subject.</summary>
        public bool IsForeground(int x, int y) => foreground[y * Width + x];

        /// <summary>True when pixel number <paramref name="pixel"/> (y * Width + x) belongs to the subject.</summary>
        public bool IsForeground(int pixel) => foreground[pixel];
    }

    /// <summary>Which Board cells belong to the subject: cells whose foreground pixels cover enough of them. Immutable.</summary>
    public sealed class BackgroundResult
    {
        private readonly bool[] foreground;

        /// <summary>Cells across.</summary>
        public int Width { get; }

        /// <summary>Cells down.</summary>
        public int Height { get; }

        /// <summary>How background was decided.</summary>
        public BackgroundMode Mode { get; }

        /// <summary>Foreground cells.</summary>
        public int ForegroundCount { get; }

        /// <summary>Cells that are background.</summary>
        public int RemovedCount => Width * Height - ForegroundCount;

        /// <summary>Flood mode: share of the image's border pixels near the dominant edge colour, per mille; 1000 in other modes.</summary>
        public int EdgeDominancePerMille { get; }

        internal BackgroundResult(int width, int height, BackgroundMode mode, bool[] foreground, int edgeDominance)
        {
            Width = width;
            Height = height;
            Mode = mode;
            this.foreground = foreground;
            EdgeDominancePerMille = edgeDominance;
            var count = 0;
            foreach (var cell in foreground)
            {
                if (cell)
                {
                    count++;
                }
            }

            ForegroundCount = count;
        }

        /// <summary>True when the cell at (x, y) belongs to the subject.</summary>
        public bool IsForeground(int x, int y) => foreground[y * Width + x];

        /// <summary>True when the flood fill removed the cell (flood mode only).</summary>
        public bool IsFlooded(int x, int y) => Mode == BackgroundMode.Flood && !foreground[y * Width + x];
    }

    /// <summary>
    /// Step 2 (D68), on pixels, before the Board grid exists: pixels that are
    /// not opaque are background; without transparency a flood fill from the
    /// image edges removes the pixels close to the dominant edge colour. The
    /// fill compares every pixel with that colour, not with its neighbour, so a
    /// gradient cannot creep into the subject. Working on pixels keeps the
    /// blended cells of an outline out of the palette (no halo).
    /// </summary>
    public static class BackgroundRemoval
    {
        private const int PerMille = 1000;

        /// <summary>
        /// Decides the foreground pixels. <paramref name="enabled"/> false keeps
        /// every opaque pixel; otherwise transparency mode when the mask has
        /// transparency, else flood mode.
        /// </summary>
        public static PixelForeground Remove(PixelColors colors, AlphaMask mask, bool enabled, ImageToLevelSettings settings)
        {
            if (colors == null || mask == null || settings == null)
            {
                throw new ArgumentNullException(colors == null ? nameof(colors) : mask == null ? nameof(mask) : nameof(settings));
            }

            var width = colors.Width;
            var height = colors.Height;
            var foreground = new bool[width * height];
            for (var p = 0; p < foreground.Length; p++)
            {
                foreground[p] = colors.IndexAt(p) != PixelColors.None;
            }

            if (!enabled || mask.HasTransparency)
            {
                return new PixelForeground(width, height, enabled ? BackgroundMode.Transparency : BackgroundMode.Off, foreground, PerMille, default);
            }

            var tolerance = OkLabColor.ThresholdSquared(settings.EdgeColorTolerance);
            var dominant = DominantEdgeColor(colors, tolerance, out var borderCount);

            // Per distinct colour: is it within tolerance of the dominant edge colour.
            var near = new bool[colors.Count];
            for (var c = 0; c < near.Length; c++)
            {
                near[c] = colors.Lab(c).DistanceSquared(dominant) <= tolerance;
            }

            var flooded = new bool[width * height];
            var stack = new Stack<int>();
            var nearBorder = 0;
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    if (y != 0 && y != height - 1 && x != 0 && x != width - 1)
                    {
                        continue;
                    }

                    var p = y * width + x;
                    if (near[colors.IndexAt(p)])
                    {
                        nearBorder++;
                        if (!flooded[p])
                        {
                            flooded[p] = true;
                            stack.Push(p);
                        }
                    }
                }
            }

            while (stack.Count > 0)
            {
                var p = stack.Pop();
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

                if (p < flooded.Length - width)
                {
                    Visit(p + width);
                }
            }

            var exact = OkLabColor.ThresholdSquared(settings.BackgroundExactTolerance);
            var offColour = 0;
            for (var p = 0; p < foreground.Length; p++)
            {
                if (flooded[p])
                {
                    foreground[p] = false;
                    if (colors.Lab(colors.IndexAt(p)).DistanceSquared(dominant) > exact)
                    {
                        offColour++;
                    }
                }
            }

            return new PixelForeground(width, height, BackgroundMode.Flood, foreground, nearBorder * PerMille / borderCount, dominant, offColour);

            void Visit(int p)
            {
                if (!flooded[p] && near[colors.IndexAt(p)])
                {
                    flooded[p] = true;
                    stack.Push(p);
                }
            }
        }

        /// <summary>
        /// The foreground cells of a <paramref name="width"/> x <paramref name="height"/>
        /// Board: a cell is foreground when foreground pixels cover at least
        /// <paramref name="coverageThresholdPerMille"/> of its area (exact area weights).
        /// </summary>
        public static BackgroundResult ToCells(PixelForeground pixels, int width, int height, int coverageThresholdPerMille)
        {
            if (pixels == null)
            {
                throw new ArgumentNullException(nameof(pixels));
            }

            var columns = Resampler.Spans(pixels.Width, width);
            var rows = Resampler.Spans(pixels.Height, height);
            var cellArea = (long)pixels.Width * pixels.Height;
            var cells = new bool[width * height];
            for (var cy = 0; cy < height; cy++)
            {
                for (var cx = 0; cx < width; cx++)
                {
                    long covered = 0;
                    foreach (var (py, wy) in rows[cy])
                    {
                        foreach (var (px, wx) in columns[cx])
                        {
                            if (pixels.IsForeground(px, py))
                            {
                                covered += wx * wy;
                            }
                        }
                    }

                    cells[cy * width + cx] = covered * PerMille >= (long)coverageThresholdPerMille * cellArea;
                }
            }

            return new BackgroundResult(width, height, pixels.Mode, cells, pixels.EdgeDominancePerMille);
        }

        // Among the distinct colours on the image border (weighted by how many border pixels have them), the colour
        // with the most border pixels within tolerance (first appearance on a tie), and the integer mean of that group.
        private static OkLabColor DominantEdgeColor(PixelColors colors, long tolerance, out int borderCount)
        {
            var order = new List<int>();
            var counts = new Dictionary<int, int>();
            borderCount = 0;
            for (var y = 0; y < colors.Height; y++)
            {
                for (var x = 0; x < colors.Width; x++)
                {
                    if (y != 0 && y != colors.Height - 1 && x != 0 && x != colors.Width - 1)
                    {
                        continue;
                    }

                    borderCount++;
                    var index = colors.IndexAt(x, y);
                    if (counts.TryGetValue(index, out var count))
                    {
                        counts[index] = count + 1;
                    }
                    else
                    {
                        counts.Add(index, 1);
                        order.Add(index);
                    }
                }
            }

            var best = 0;
            long bestCount = -1;
            for (var i = 0; i < order.Count; i++)
            {
                var color = colors.Lab(order[i]);
                long count = 0;
                foreach (var other in order)
                {
                    if (colors.Lab(other).DistanceSquared(color) <= tolerance)
                    {
                        count += counts[other];
                    }
                }

                if (count > bestCount)
                {
                    best = i;
                    bestCount = count;
                }
            }

            var seed = colors.Lab(order[best]);
            long l = 0, a = 0, b = 0, n = 0;
            foreach (var index in order)
            {
                var color = colors.Lab(index);
                if (color.DistanceSquared(seed) <= tolerance)
                {
                    long weight = counts[index];
                    l += weight * color.L;
                    a += weight * color.A;
                    b += weight * color.B;
                    n += weight;
                }
            }

            return new OkLabColor((int)DeterministicMath.DivideRounded(l, n), (int)DeterministicMath.DivideRounded(a, n), (int)DeterministicMath.DivideRounded(b, n));
        }
    }
}
