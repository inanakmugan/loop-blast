using System;
using System.Collections.Generic;

namespace LoopBlast.ImageToLevel
{
    /// <summary>
    /// The Board's size for an image: the long side as chosen, the short side
    /// from the image aspect (rounded half up, clamped to the side limits), or
    /// both sides as given when the owner overrides them.
    /// </summary>
    public readonly struct BoardSize
    {
        private const int PerMille = 1000;

        /// <summary>Cells across.</summary>
        public int Width { get; }

        /// <summary>Cells down.</summary>
        public int Height { get; }

        /// <summary>How far the Board's aspect is from the image's, per mille of the image aspect (0 = exact).</summary>
        public int AspectErrorPerMille { get; }

        private BoardSize(int width, int height, int aspectError)
        {
            Width = width;
            Height = height;
            AspectErrorPerMille = aspectError;
        }

        /// <summary>The size for an image of <paramref name="imageWidth"/> x <paramref name="imageHeight"/> pixels.</summary>
        public static BoardSize For(int imageWidth, int imageHeight, ConversionOptions options, ImageToLevelSettings settings)
        {
            if (options == null || settings == null)
            {
                throw new ArgumentNullException(options == null ? nameof(options) : nameof(settings));
            }

            if (imageWidth < 1 || imageHeight < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(imageWidth), $"Image must be at least 1x1, got {imageWidth}x{imageHeight}.");
            }

            int width;
            int height;
            if (options.OverrideSize)
            {
                width = options.Width;
                height = options.Height;
            }
            else if (imageWidth >= imageHeight)
            {
                width = options.LongSide;
                height = Clamp(Short(options.LongSide, imageHeight, imageWidth), settings);
            }
            else
            {
                height = options.LongSide;
                width = Clamp(Short(options.LongSide, imageWidth, imageHeight), settings);
            }

            // |board aspect - image aspect| / image aspect = |w*ih - h*iw| / (h*iw).
            var difference = Math.Abs((long)width * imageHeight - (long)height * imageWidth);
            var error = (int)(difference * PerMille / ((long)height * imageWidth));
            return new BoardSize(width, height, error);
        }

        private static int Short(int longSide, int imageShort, int imageLong) =>
            (int)((2L * longSide * imageShort + imageLong) / (2L * imageLong));

        private static int Clamp(int side, ImageToLevelSettings settings) =>
            Math.Max(settings.BoardMinSide, Math.Min(settings.BoardMaxSide, side));
    }

    /// <summary>
    /// The image averaged onto Board cells (step 2): per cell the linear-light
    /// colour of its opaque pixels, that colour in OKLab and as sRGB for
    /// display, and the opaque share of the cell. Immutable.
    /// </summary>
    public sealed class CellImage
    {
        private readonly int[] linearR;
        private readonly int[] linearG;
        private readonly int[] linearB;
        private readonly OkLabColor[] lab;
        private readonly int[] coverage;

        /// <summary>Cells across.</summary>
        public int Width { get; }

        /// <summary>Cells down.</summary>
        public int Height { get; }

        internal CellImage(int width, int height, int[] r, int[] g, int[] b, int[] coverage)
        {
            Width = width;
            Height = height;
            linearR = r;
            linearG = g;
            linearB = b;
            this.coverage = coverage;
            lab = new OkLabColor[width * height];
            for (var i = 0; i < lab.Length; i++)
            {
                lab[i] = ColorSpace.ToOkLab(r[i], g[i], b[i]);
            }
        }

        /// <summary>OKLab of the cell's opaque pixels (black when it has none).</summary>
        public OkLabColor Lab(int x, int y) => lab[y * Width + x];

        /// <summary>Opaque share of the cell, 0..1000.</summary>
        public int CoveragePerMille(int x, int y) => coverage[y * Width + x];

        /// <summary>Linear-light red, 0..<see cref="ColorSpace.LinearMax"/>.</summary>
        public int LinearR(int x, int y) => linearR[y * Width + x];

        /// <summary>Linear-light green.</summary>
        public int LinearG(int x, int y) => linearG[y * Width + x];

        /// <summary>Linear-light blue.</summary>
        public int LinearB(int x, int y) => linearB[y * Width + x];

        /// <summary>The cell's colour as sRGB bytes, for previews.</summary>
        public (byte R, byte G, byte B) Srgb(int x, int y)
        {
            var i = y * Width + x;
            return (ColorSpace.ToSrgb(linearR[i]), ColorSpace.ToSrgb(linearG[i]), ColorSpace.ToSrgb(linearB[i]));
        }
    }

    /// <summary>
    /// Step 2: area averaging in linear light. Cell x covers the source span
    /// [x*W, (x+1)*W) and pixel i the span [i*w, (i+1)*w), in units of
    /// 1/(w*W) of the image; the overlap of the two is an exact integer, so a
    /// pixel's weight in a cell is the product of its x and y overlaps and the
    /// average is exact integer arithmetic, for shrinking and enlarging alike.
    /// Only opaque pixels give colour; the opaque weight over the cell weight
    /// is the cell's coverage.
    /// </summary>
    public static class Resampler
    {
        private const int PerMille = 1000;

        /// <summary>Averages <paramref name="image"/> onto a <paramref name="width"/> x <paramref name="height"/> grid.</summary>
        public static CellImage Resample(RgbaImage image, AlphaMask mask, int width, int height)
        {
            if (image == null || mask == null)
            {
                throw new ArgumentNullException(image == null ? nameof(image) : nameof(mask));
            }

            if (mask.Width != image.Width || mask.Height != image.Height)
            {
                throw new ArgumentException("The mask must be the image's size.", nameof(mask));
            }

            if (width < 1 || height < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(width), $"Grid must be at least 1x1, got {width}x{height}.");
            }

            var columns = Spans(image.Width, width);
            var rows = Spans(image.Height, height);
            var cellArea = (long)image.Width * image.Height;
            var r = new int[width * height];
            var g = new int[width * height];
            var b = new int[width * height];
            var coverage = new int[width * height];
            for (var cy = 0; cy < height; cy++)
            {
                for (var cx = 0; cx < width; cx++)
                {
                    long opaqueWeight = 0;
                    long sumR = 0;
                    long sumG = 0;
                    long sumB = 0;
                    foreach (var (py, wy) in rows[cy])
                    {
                        foreach (var (px, wx) in columns[cx])
                        {
                            if (!mask.IsOpaque(px, py))
                            {
                                continue;
                            }

                            var weight = wx * wy;
                            opaqueWeight += weight;
                            sumR += weight * ColorSpace.ToLinear(image.R(px, py));
                            sumG += weight * ColorSpace.ToLinear(image.G(px, py));
                            sumB += weight * ColorSpace.ToLinear(image.B(px, py));
                        }
                    }

                    var i = cy * width + cx;
                    coverage[i] = (int)(opaqueWeight * PerMille / cellArea);
                    if (opaqueWeight > 0)
                    {
                        r[i] = (int)DeterministicMath.DivideRounded(sumR, opaqueWeight);
                        g[i] = (int)DeterministicMath.DivideRounded(sumG, opaqueWeight);
                        b[i] = (int)DeterministicMath.DivideRounded(sumB, opaqueWeight);
                    }
                }
            }

            return new CellImage(width, height, r, g, b, coverage);
        }

        /// <summary>
        /// A small preview of <paramref name="image"/> whose longer side is at most
        /// <paramref name="maxPixels"/> (never enlarged), averaged the same way;
        /// alpha is the coverage.
        /// </summary>
        public static RgbaImage Thumbnail(RgbaImage image, int maxPixels, int alphaThreshold)
        {
            if (image == null)
            {
                throw new ArgumentNullException(nameof(image));
            }

            if (maxPixels < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxPixels), maxPixels, "Must be positive.");
            }

            var longer = Math.Max(image.Width, image.Height);
            var width = image.Width;
            var height = image.Height;
            if (longer > maxPixels)
            {
                width = Math.Max(1, (int)((2L * image.Width * maxPixels + longer) / (2L * longer)));
                height = Math.Max(1, (int)((2L * image.Height * maxPixels + longer) / (2L * longer)));
            }

            var cells = Resample(image, AlphaMask.Compute(image, alphaThreshold), width, height);
            var bytes = new byte[width * height * RgbaImage.BytesPerPixel];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var (r, g, b) = cells.Srgb(x, y);
                    var p = (y * width + x) * RgbaImage.BytesPerPixel;
                    bytes[p] = r;
                    bytes[p + 1] = g;
                    bytes[p + 2] = b;
                    bytes[p + 3] = (byte)(cells.CoveragePerMille(x, y) * byte.MaxValue / PerMille);
                }
            }

            return new RgbaImage(width, height, bytes);
        }

        /// <summary>For each of the <paramref name="cellCount"/> cells along an axis of <paramref name="sourceSize"/> pixels: the pixels it overlaps and the overlap lengths.</summary>
        public static List<(int Pixel, long Weight)>[] Spans(int sourceSize, int cellCount)
        {
            var spans = new List<(int, long)>[cellCount];
            for (var c = 0; c < cellCount; c++)
            {
                var start = (long)c * sourceSize;
                var end = (long)(c + 1) * sourceSize;
                var first = (int)(start / cellCount);
                var last = (int)((end - 1) / cellCount);
                var list = new List<(int, long)>();
                for (var p = first; p <= last; p++)
                {
                    var overlap = Math.Min(end, (long)(p + 1) * cellCount) - Math.Max(start, (long)p * cellCount);
                    if (overlap > 0)
                    {
                        list.Add((p, overlap));
                    }
                }

                spans[c] = list;
            }

            return spans;
        }
    }
}
