using System;
using System.Collections.Generic;

namespace LoopBlast.EditorTools.Art
{
    /// <summary>
    /// An RGBA picture being processed: row 0 at the top, four bytes per pixel.
    /// Mutable on purpose; every operation in <see cref="SpriteProcessing"/>
    /// either returns a new image or says that it changes the one it is given.
    /// </summary>
    public sealed class RgbaImage
    {
        /// <summary>Bytes per pixel: red, green, blue, alpha.</summary>
        public const int BytesPerPixel = 4;

        /// <summary>Pixels across.</summary>
        public int Width { get; }

        /// <summary>Pixels down.</summary>
        public int Height { get; }

        /// <summary>RGBA bytes, row-major, row 0 at the top.</summary>
        public byte[] Pixels { get; }

        /// <summary>Wraps <paramref name="pixels"/> (not copied); its length must be width x height x 4.</summary>
        public RgbaImage(int width, int height, byte[] pixels)
        {
            if (width <= 0 || height <= 0)
            {
                throw new ArgumentException($"Image size {width} x {height} must be positive.");
            }

            if (pixels == null || pixels.Length != width * height * BytesPerPixel)
            {
                throw new ArgumentException($"Expected {width * height * BytesPerPixel} bytes for {width} x {height}.", nameof(pixels));
            }

            Width = width;
            Height = height;
            Pixels = pixels;
        }

        /// <summary>A fully transparent image.</summary>
        public static RgbaImage Blank(int width, int height) => new RgbaImage(width, height, new byte[width * height * BytesPerPixel]);

        /// <summary>Alpha of (x, y).</summary>
        public byte Alpha(int x, int y) => Pixels[(y * Width + x) * BytesPerPixel + 3];

        /// <summary>Luminance of (x, y), 0..255, ignoring alpha.</summary>
        public int Luminance(int x, int y)
        {
            var p = (y * Width + x) * BytesPerPixel;
            return (Pixels[p] * 299 + Pixels[p + 1] * 587 + Pixels[p + 2] * 114) / 1000;
        }

        /// <summary>Sets (x, y) to the given bytes.</summary>
        public void Set(int x, int y, byte r, byte g, byte b, byte a)
        {
            var p = (y * Width + x) * BytesPerPixel;
            Pixels[p] = r;
            Pixels[p + 1] = g;
            Pixels[p + 2] = b;
            Pixels[p + 3] = a;
        }
    }

    /// <summary>A pixel rectangle, top-left origin; empty when its width or height is 0.</summary>
    public readonly struct PixelRect : IEquatable<PixelRect>
    {
        /// <summary>Left column.</summary>
        public readonly int X;

        /// <summary>Top row.</summary>
        public readonly int Y;

        /// <summary>Columns covered.</summary>
        public readonly int Width;

        /// <summary>Rows covered.</summary>
        public readonly int Height;

        /// <summary>Creates the rectangle.</summary>
        public PixelRect(int x, int y, int width, int height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        /// <summary>One past the right column.</summary>
        public int XMax => X + Width;

        /// <summary>One past the bottom row.</summary>
        public int YMax => Y + Height;

        /// <summary>True when nothing is covered.</summary>
        public bool IsEmpty => Width <= 0 || Height <= 0;

        /// <inheritdoc />
        public bool Equals(PixelRect other) => X == other.X && Y == other.Y && Width == other.Width && Height == other.Height;

        /// <inheritdoc />
        public override bool Equals(object obj) => obj is PixelRect other && Equals(other);

        /// <inheritdoc />
        public override int GetHashCode() => ((X * 397 ^ Y) * 397 ^ Width) * 397 ^ Height;

        /// <inheritdoc />
        public override string ToString() => $"({X}, {Y}, {Width} x {Height})";
    }

    /// <summary>
    /// A horizontal band (a body strip lying along x): where its
    /// opaque run starts and how thick it is in the middle column, and the
    /// columns where it has that full thickness (the rounded ends excluded).
    /// </summary>
    public readonly struct BandMeasure
    {
        /// <summary>Top row of the band in the middle column.</summary>
        public readonly int Top;

        /// <summary>Opaque rows in the middle column.</summary>
        public readonly int Thickness;

        /// <summary>First column with the full thickness.</summary>
        public readonly int FirstFullColumn;

        /// <summary>Last column with the full thickness.</summary>
        public readonly int LastFullColumn;

        /// <summary>Creates the measure.</summary>
        public BandMeasure(int top, int thickness, int firstFullColumn, int lastFullColumn)
        {
            Top = top;
            Thickness = thickness;
            FirstFullColumn = firstFullColumn;
            LastFullColumn = lastFullColumn;
        }
    }

    /// <summary>
    /// The image processing behind Loop Blast > Art > Build Gameplay Sprites,
    /// on plain pixel arrays so it runs in Edit Mode tests without textures:
    /// speck and fringe cleanup, trimming, band, period and width
    /// measurement, cropping, resampling, and the small derived images
    /// (silhouette, faded edge). Nothing here knows file names or Unity.
    /// </summary>
    public static class SpriteProcessing
    {
        /// <summary>
        /// A copy of <paramref name="source"/> without generator leftovers:
        /// pixels with alpha below <paramref name="alphaFloor"/> become fully
        /// transparent, and every 8-connected island of remaining pixels smaller
        /// than <paramref name="minIslandFraction"/> of the largest island is
        /// removed. Separate parts of real size (a sparkle beside an icon) stay.
        /// </summary>
        public static RgbaImage Clean(RgbaImage source, int alphaFloor, double minIslandFraction)
        {
            var w = source.Width;
            var h = source.Height;
            var result = new RgbaImage(w, h, (byte[])source.Pixels.Clone());
            var pixels = result.Pixels;
            for (var i = 0; i < w * h; i++)
            {
                if (pixels[i * RgbaImage.BytesPerPixel + 3] < alphaFloor)
                {
                    Array.Clear(pixels, i * RgbaImage.BytesPerPixel, RgbaImage.BytesPerPixel);
                }
            }

            var labels = new int[w * h];
            var sizes = new List<int> { 0 };
            var stack = new Stack<int>();
            for (var start = 0; start < w * h; start++)
            {
                if (labels[start] != 0 || pixels[start * RgbaImage.BytesPerPixel + 3] == 0)
                {
                    continue;
                }

                var label = sizes.Count;
                var size = 0;
                labels[start] = label;
                stack.Push(start);
                while (stack.Count > 0)
                {
                    var index = stack.Pop();
                    size++;
                    var x = index % w;
                    var y = index / w;
                    for (var dy = -1; dy <= 1; dy++)
                    {
                        for (var dx = -1; dx <= 1; dx++)
                        {
                            var nx = x + dx;
                            var ny = y + dy;
                            if (nx < 0 || ny < 0 || nx >= w || ny >= h)
                            {
                                continue;
                            }

                            var n = ny * w + nx;
                            if (labels[n] == 0 && pixels[n * RgbaImage.BytesPerPixel + 3] != 0)
                            {
                                labels[n] = label;
                                stack.Push(n);
                            }
                        }
                    }
                }

                sizes.Add(size);
            }

            var largest = 0;
            for (var i = 1; i < sizes.Count; i++)
            {
                largest = Math.Max(largest, sizes[i]);
            }

            var minSize = largest * minIslandFraction;
            for (var i = 0; i < w * h; i++)
            {
                if (labels[i] != 0 && sizes[labels[i]] < minSize)
                {
                    Array.Clear(pixels, i * RgbaImage.BytesPerPixel, RgbaImage.BytesPerPixel);
                }
            }

            return result;
        }

        /// <summary>The smallest rectangle holding every pixel with alpha of at least <paramref name="minAlpha"/>; empty when there is none.</summary>
        public static PixelRect AlphaBounds(RgbaImage image, int minAlpha)
        {
            int minX = image.Width, minY = image.Height, maxX = -1, maxY = -1;
            for (var y = 0; y < image.Height; y++)
            {
                for (var x = 0; x < image.Width; x++)
                {
                    if (image.Alpha(x, y) < minAlpha)
                    {
                        continue;
                    }

                    minX = Math.Min(minX, x);
                    maxX = Math.Max(maxX, x);
                    minY = Math.Min(minY, y);
                    maxY = Math.Max(maxY, y);
                }
            }

            return maxX < 0 ? new PixelRect(0, 0, 0, 0) : new PixelRect(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }

        /// <summary>A copy of <paramref name="rect"/> of <paramref name="image"/>; the rect must lie inside it and not be empty.</summary>
        public static RgbaImage Crop(RgbaImage image, PixelRect rect)
        {
            if (rect.IsEmpty || rect.X < 0 || rect.Y < 0 || rect.XMax > image.Width || rect.YMax > image.Height)
            {
                throw new ArgumentException($"Crop {rect} does not fit a {image.Width} x {image.Height} image.", nameof(rect));
            }

            var result = RgbaImage.Blank(rect.Width, rect.Height);
            var rowBytes = rect.Width * RgbaImage.BytesPerPixel;
            for (var y = 0; y < rect.Height; y++)
            {
                Buffer.BlockCopy(
                    image.Pixels, ((rect.Y + y) * image.Width + rect.X) * RgbaImage.BytesPerPixel,
                    result.Pixels, y * rowBytes, rowBytes);
            }

            return result;
        }

        /// <summary><paramref name="image"/> cut to its alpha bounds; throws when it is fully transparent.</summary>
        public static RgbaImage Trim(RgbaImage image, int minAlpha)
        {
            var bounds = AlphaBounds(image, minAlpha);
            if (bounds.IsEmpty)
            {
                throw new ArgumentException("The image has no opaque pixel to trim to.", nameof(image));
            }

            return Crop(image, bounds);
        }

        /// <summary>
        /// The longest run of pixels with alpha of at least <paramref name="minAlpha"/>
        /// in column <paramref name="index"/> (or row, when <paramref name="isColumn"/>
        /// is false), and where it starts; 0 and -1 when there is none.
        /// </summary>
        public static int LongestRun(RgbaImage image, int index, bool isColumn, int minAlpha, out int start)
        {
            var length = isColumn ? image.Height : image.Width;
            int best = 0, bestStart = -1, current = 0, currentStart = 0;
            for (var i = 0; i < length; i++)
            {
                var alpha = isColumn ? image.Alpha(index, i) : image.Alpha(i, index);
                if (alpha >= minAlpha)
                {
                    if (current == 0)
                    {
                        currentStart = i;
                    }

                    current++;
                    if (current > best)
                    {
                        best = current;
                        bestStart = currentStart;
                    }
                }
                else
                {
                    current = 0;
                }
            }

            start = bestStart;
            return best;
        }

        /// <summary>
        /// Measures a band lying along x: its thickness in the middle column,
        /// and the columns whose run is within <paramref name="tolerance"/> rows
        /// of it (the straight part, without rounded ends).
        /// </summary>
        public static BandMeasure MeasureBand(RgbaImage image, int minAlpha, int tolerance)
        {
            var thickness = LongestRun(image, image.Width / 2, true, minAlpha, out var top);
            if (thickness == 0)
            {
                throw new ArgumentException("The band has no opaque pixel in its middle column.", nameof(image));
            }

            int first = -1, last = -1;
            for (var x = 0; x < image.Width; x++)
            {
                var run = LongestRun(image, x, true, minAlpha, out _);
                if (run >= thickness - tolerance)
                {
                    if (first < 0)
                    {
                        first = x;
                    }

                    last = x;
                }
            }

            return new BandMeasure(top, thickness, first, last);
        }

        /// <summary>
        /// The repeat period along x of the luminance between columns
        /// [<paramref name="x0"/>, <paramref name="x1"/>) and rows
        /// [<paramref name="y0"/>, <paramref name="y1"/>), by autocorrelation:
        /// the shortest lag of at least <paramref name="minPeriod"/> that is a
        /// local maximum reaching <paramref name="peakFraction"/> of the best
        /// correlation, so a multiple of the period is never taken for it.
        /// Lags go up to half the width. 0 when nothing repeats.
        /// </summary>
        public static int MeasurePeriod(RgbaImage image, int x0, int x1, int y0, int y1, int minPeriod, double peakFraction)
        {
            var n = x1 - x0;
            var maxLag = n / 2;
            if (n <= 0 || y1 <= y0 || minPeriod < 1 || maxLag < minPeriod + 1)
            {
                return 0;
            }

            var profile = new double[n];
            var mean = 0.0;
            for (var x = 0; x < n; x++)
            {
                var sum = 0.0;
                for (var y = y0; y < y1; y++)
                {
                    sum += image.Luminance(x0 + x, y);
                }

                profile[x] = sum / (y1 - y0);
                mean += profile[x];
            }

            mean /= n;
            for (var x = 0; x < n; x++)
            {
                profile[x] -= mean;
            }

            // One extra lag on each side so every candidate can be tested as a local maximum.
            var correlation = new double[maxLag + 2];
            var best = double.MinValue;
            for (var lag = Math.Max(1, minPeriod - 1); lag <= maxLag + 1 && lag < n; lag++)
            {
                var sum = 0.0;
                for (var i = 0; i + lag < n; i++)
                {
                    sum += profile[i] * profile[i + lag];
                }

                correlation[lag] = sum / (n - lag);
                if (lag >= minPeriod && lag <= maxLag)
                {
                    best = Math.Max(best, correlation[lag]);
                }
            }

            if (best <= 0)
            {
                return 0;
            }

            for (var lag = minPeriod; lag <= maxLag; lag++)
            {
                var isPeak = correlation[lag] >= correlation[lag - 1] && correlation[lag] >= correlation[lag + 1];
                if (isPeak && correlation[lag] >= peakFraction * best)
                {
                    return lag;
                }
            }

            return 0;
        }

        /// <summary>
        /// The widest run of whole periods inside columns
        /// [<paramref name="firstColumn"/>, <paramref name="lastColumn"/>],
        /// centred, over rows [<paramref name="top"/>, top + <paramref name="thickness"/>).
        /// Throws when not even one period fits.
        /// </summary>
        public static PixelRect WholePeriods(int firstColumn, int lastColumn, int top, int thickness, int period)
        {
            var available = lastColumn - firstColumn + 1;
            if (period <= 0 || available < period)
            {
                throw new ArgumentException($"Period {period} does not fit {available} straight columns.");
            }

            var width = available / period * period;
            var left = firstColumn + (available - width) / 2;
            return new PixelRect(left, top, width, thickness);
        }

        /// <summary>
        /// The width of the pixels with alpha of at least <paramref name="minAlpha"/>
        /// as a fraction of the image width (how much of a canvas a body fills); 0
        /// when there is none.
        /// </summary>
        public static double OpaqueWidthFraction(RgbaImage image, int minAlpha) =>
            (double)AlphaBounds(image, minAlpha).Width / image.Width;

        /// <summary>
        /// The luminance (0..255) below which <paramref name="fraction"/> of the
        /// pixels with alpha of at least <paramref name="minAlpha"/> lie (0.5 is the
        /// median); 0 when there is none.
        /// </summary>
        public static int LuminancePercentile(RgbaImage image, int minAlpha, double fraction)
        {
            var histogram = new long[256];
            long count = 0;
            for (var y = 0; y < image.Height; y++)
            {
                for (var x = 0; x < image.Width; x++)
                {
                    if (image.Alpha(x, y) < minAlpha)
                    {
                        continue;
                    }

                    histogram[image.Luminance(x, y)]++;
                    count++;
                }
            }

            if (count == 0)
            {
                return 0;
            }

            var target = (long)Math.Ceiling(count * Math.Max(0.0, Math.Min(1.0, fraction)));
            long seen = 0;
            for (var v = 0; v < 256; v++)
            {
                seen += histogram[v];
                if (seen >= Math.Max(1, target))
                {
                    return v;
                }
            }

            return 255;
        }

        /// <summary>
        /// The packed form of a tinted sprite for the LoopBlast/Tinted Sprite
        /// shader: R and B the shade map (luminance over the face median, at most 1,
        /// raised to <paramref name="shadeGamma"/>, so faces show the full Colour and
        /// edges go darker), G the specular mask (0 at the face median, 1 at the
        /// <paramref name="specularPercentile"/> brightest luminance, times
        /// <paramref name="glossStrength"/>, sRGB-encoded so the atlas's decode gives
        /// the shader the intended blend weight), A the alpha unchanged.
        /// </summary>
        public static RgbaImage PackTinted(RgbaImage image, int minAlpha, double shadeGamma, double specularPercentile, double glossStrength)
        {
            var median = Math.Max(1, LuminancePercentile(image, minAlpha, 0.5));
            var bright = Math.Max(median + 1, LuminancePercentile(image, minAlpha, specularPercentile));
            var result = RgbaImage.Blank(image.Width, image.Height);
            for (var y = 0; y < image.Height; y++)
            {
                for (var x = 0; x < image.Width; x++)
                {
                    var alpha = image.Alpha(x, y);
                    if (alpha == 0)
                    {
                        continue;
                    }

                    var luminance = image.Luminance(x, y);
                    var shade = Math.Pow(Math.Min(1.0, (double)luminance / median), shadeGamma);
                    var mask = Math.Max(0.0, Math.Min(1.0, (double)(luminance - median) / (bright - median))) * glossStrength;
                    var shadeByte = ToByte(shade * 255.0);
                    result.Set(x, y, shadeByte, ToByte(EncodeSrgb(mask) * 255.0), shadeByte, alpha);
                }
            }

            return result;
        }

        // The sRGB transfer function: the stored value whose sRGB decode is linear.
        private static double EncodeSrgb(double linear) =>
            linear <= 0.0031308 ? 12.92 * linear : 1.055 * Math.Pow(linear, 1.0 / 2.4) - 0.055;

        /// <summary>
        /// <paramref name="image"/> resampled to <paramref name="width"/> x
        /// <paramref name="height"/> by area averaging over premultiplied
        /// colour, so edges keep no dark or light fringe.
        /// </summary>
        public static RgbaImage Resample(RgbaImage image, int width, int height)
        {
            if (width <= 0 || height <= 0)
            {
                throw new ArgumentException($"Resample size {width} x {height} must be positive.");
            }

            var result = RgbaImage.Blank(width, height);
            var sx = (double)image.Width / width;
            var sy = (double)image.Height / height;
            for (var y = 0; y < height; y++)
            {
                var top = y * sy;
                var bottom = top + sy;
                for (var x = 0; x < width; x++)
                {
                    var left = x * sx;
                    var right = left + sx;
                    double r = 0, g = 0, b = 0, a = 0, area = 0;
                    for (var iy = (int)top; iy < Math.Min(image.Height, (int)Math.Ceiling(bottom)); iy++)
                    {
                        var coverY = Math.Min(bottom, iy + 1) - Math.Max(top, iy);
                        for (var ix = (int)left; ix < Math.Min(image.Width, (int)Math.Ceiling(right)); ix++)
                        {
                            var cover = coverY * (Math.Min(right, ix + 1) - Math.Max(left, ix));
                            var p = (iy * image.Width + ix) * RgbaImage.BytesPerPixel;
                            var alpha = image.Pixels[p + 3] / 255.0;
                            r += image.Pixels[p] * alpha * cover;
                            g += image.Pixels[p + 1] * alpha * cover;
                            b += image.Pixels[p + 2] * alpha * cover;
                            a += alpha * cover;
                            area += cover;
                        }
                    }

                    if (a <= 0 || area <= 0)
                    {
                        continue;
                    }

                    result.Set(x, y, ToByte(r / a), ToByte(g / a), ToByte(b / a), ToByte(a / area * 255.0));
                }
            }

            return result;
        }

        /// <summary><paramref name="image"/> scaled so its longer side is <paramref name="longest"/> pixels, keeping its aspect.</summary>
        public static RgbaImage FitLongest(RgbaImage image, int longest)
        {
            var scale = (double)longest / Math.Max(image.Width, image.Height);
            return Resample(image, Math.Max(1, (int)Math.Round(image.Width * scale)), Math.Max(1, (int)Math.Round(image.Height * scale)));
        }

        /// <summary><paramref name="image"/> scaled so it is <paramref name="height"/> pixels tall, keeping its aspect.</summary>
        public static RgbaImage FitHeight(RgbaImage image, int height)
        {
            var scale = (double)height / image.Height;
            return Resample(image, Math.Max(1, (int)Math.Round(image.Width * scale)), height);
        }

        /// <summary>The shape of <paramref name="image"/> in flat white: its alpha with white colour (a tintable outline).</summary>
        public static RgbaImage Silhouette(RgbaImage image)
        {
            var result = RgbaImage.Blank(image.Width, image.Height);
            for (var i = 0; i < image.Width * image.Height; i++)
            {
                var p = i * RgbaImage.BytesPerPixel;
                result.Pixels[p] = 255;
                result.Pixels[p + 1] = 255;
                result.Pixels[p + 2] = 255;
                result.Pixels[p + 3] = image.Pixels[p + 3];
            }

            return result;
        }

        /// <summary>Fades the alpha of the leftmost <paramref name="columns"/> columns of <paramref name="image"/> linearly from 0 at the left edge; changes the image.</summary>
        public static void FadeLeftEdge(RgbaImage image, int columns)
        {
            for (var x = 0; x < Math.Min(columns, image.Width); x++)
            {
                var factor = (x + 0.5) / columns;
                for (var y = 0; y < image.Height; y++)
                {
                    var p = (y * image.Width + x) * RgbaImage.BytesPerPixel + 3;
                    image.Pixels[p] = ToByte(image.Pixels[p] * factor);
                }
            }
        }

        /// <summary>
        /// The first column, from the left, whose opaque run is thicker than
        /// <paramref name="referenceThickness"/> by more than
        /// <paramref name="fraction"/> of it (where a head widens out of its neck);
        /// the image width when none is.
        /// </summary>
        public static int FirstWiderColumn(RgbaImage image, int referenceThickness, double fraction, int minAlpha)
        {
            var limit = referenceThickness * (1.0 + fraction);
            for (var x = 0; x < image.Width; x++)
            {
                if (LongestRun(image, x, true, minAlpha, out _) > limit)
                {
                    return x;
                }
            }

            return image.Width;
        }

        /// <summary>
        /// The bounds of the 4-connected region of opaque pixels no lighter than
        /// <paramref name="maxLuminance"/> that holds the darkest opaque pixel (a
        /// Pipe's hole with its shaded wall, kept apart from the outer shading by
        /// the light rim); empty when there is no opaque pixel that dark.
        /// </summary>
        public static PixelRect DarkComponentBounds(RgbaImage image, int maxLuminance, int minAlpha)
        {
            var seed = -1;
            var darkest = int.MaxValue;
            for (var i = 0; i < image.Width * image.Height; i++)
            {
                var x = i % image.Width;
                var y = i / image.Width;
                if (image.Alpha(x, y) >= minAlpha && image.Luminance(x, y) < darkest)
                {
                    darkest = image.Luminance(x, y);
                    seed = i;
                }
            }

            if (seed < 0 || darkest > maxLuminance)
            {
                return new PixelRect(0, 0, 0, 0);
            }

            var visited = new bool[image.Width * image.Height];
            var stack = new Stack<int>();
            visited[seed] = true;
            stack.Push(seed);
            int minX = image.Width, minY = image.Height, maxX = -1, maxY = -1;
            while (stack.Count > 0)
            {
                var index = stack.Pop();
                var x = index % image.Width;
                var y = index / image.Width;
                minX = Math.Min(minX, x);
                maxX = Math.Max(maxX, x);
                minY = Math.Min(minY, y);
                maxY = Math.Max(maxY, y);
                for (var k = 0; k < 4; k++)
                {
                    var nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0);
                    var ny = y + (k == 2 ? 1 : k == 3 ? -1 : 0);
                    if (nx < 0 || ny < 0 || nx >= image.Width || ny >= image.Height)
                    {
                        continue;
                    }

                    var n = ny * image.Width + nx;
                    if (!visited[n] && image.Alpha(nx, ny) >= minAlpha && image.Luminance(nx, ny) <= maxLuminance)
                    {
                        visited[n] = true;
                        stack.Push(n);
                    }
                }
            }

            return new PixelRect(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }

        private static byte ToByte(double value) => (byte)Math.Max(0, Math.Min(255, (int)Math.Round(value)));
    }
}
