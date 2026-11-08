using System;
using System.Collections.Generic;
using System.Globalization;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// Turns RGBA pixels into a board against the designer's palette. Colors are
    /// exact (D10): a pixel takes the nearest entry only within tolerance; any
    /// other pixel is left empty and reported, and accepting the nearest entry
    /// for those is a separate, explicit step (<see cref="AcceptNearest"/>).
    /// Pixels are row-major with row 0 at the top, 4 bytes each.
    /// </summary>
    public static class PixelImport
    {
        /// <summary>Default largest RGB Euclidean distance that still counts as a match.</summary>
        public const int DefaultTolerance = 24;

        /// <summary>Default alpha below which a pixel is an empty cell.</summary>
        public const int DefaultAlphaCutoff = 128;

        /// <summary>Most Colors <see cref="PaletteFromPixels"/> will propose.</summary>
        public const int MaxPaletteColors = 12;

        /// <summary>Name prefix of proposed Colors: "color1", "color2"...</summary>
        public const string DefaultColorNamePrefix = "color";

        /// <summary>Symbol of the first proposed Color; the rest follow alphabetically.</summary>
        public const char FirstSymbol = 'A';

        private const int BytesPerPixel = 4;

        /// <summary>
        /// Matches every pixel to the palette. Throws for a size below 1x1, a
        /// byte array of the wrong length, a negative tolerance or a palette hex
        /// that is not "#RRGGBB".
        /// </summary>
        public static PixelImportResult Import(
            int width,
            int height,
            byte[] rgba,
            IReadOnlyList<DraftColor> palette,
            int tolerance = DefaultTolerance,
            int alphaCutoff = DefaultAlphaCutoff)
        {
            RequirePixels(width, height, rgba);
            if (palette == null)
            {
                throw new ArgumentNullException(nameof(palette));
            }

            if (tolerance < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(tolerance), tolerance, "Tolerance must not be negative.");
            }

            var entries = new (int R, int G, int B)[palette.Count];
            for (var i = 0; i < palette.Count; i++)
            {
                if (!PaletteTools.TryParseHex(palette[i].Hex, out var r, out var g, out var b))
                {
                    throw new ArgumentException($"Palette entry {i} ('{palette[i].Name}') has hex '{palette[i].Hex}', expected #RRGGBB.", nameof(palette));
                }

                entries[i] = (r, g, b);
            }

            var toleranceSquared = tolerance * tolerance;
            var cells = new int[width, height];
            var outliers = new List<PixelOutlier>();
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var p = (y * width + x) * BytesPerPixel;
                    if (rgba[p + 3] < alphaCutoff)
                    {
                        cells[x, y] = LevelDraft.EmptyCell;
                        continue;
                    }

                    // The nearest entry (the lower index on an exact tie) and the next nearest.
                    var nearest = -1;
                    var nearestSquared = int.MaxValue;
                    var second = -1;
                    var secondSquared = int.MaxValue;
                    for (var i = 0; i < entries.Length; i++)
                    {
                        var dr = rgba[p] - entries[i].R;
                        var dg = rgba[p + 1] - entries[i].G;
                        var db = rgba[p + 2] - entries[i].B;
                        var squared = dr * dr + dg * dg + db * db;
                        if (squared < nearestSquared)
                        {
                            second = nearest;
                            secondSquared = nearestSquared;
                            nearest = i;
                            nearestSquared = squared;
                        }
                        else if (squared < secondSquared)
                        {
                            second = i;
                            secondSquared = squared;
                        }
                    }

                    // L6 (Module 30): a pixel within tolerance of two or more entries is ambiguous, whatever their
                    // distances; it is flagged with the nearest two instead of taking the nearest silently (D10).
                    var isAmbiguous = second >= 0 && secondSquared <= toleranceSquared;
                    if (nearest >= 0 && nearestSquared <= toleranceSquared && !isAmbiguous)
                    {
                        cells[x, y] = nearest;
                        continue;
                    }

                    cells[x, y] = LevelDraft.EmptyCell;
                    var distance = nearest >= 0 ? Math.Sqrt(nearestSquared) : double.PositiveInfinity;
                    var hex = PaletteTools.FormatHex(rgba[p], rgba[p + 1], rgba[p + 2]);
                    outliers.Add(isAmbiguous
                        ? new PixelOutlier(x, y, hex, nearest, distance, second, Math.Sqrt(secondSquared))
                        : new PixelOutlier(x, y, hex, nearest, distance));
                }
            }

            return new PixelImportResult(cells, outliers);
        }

        /// <summary>
        /// The same import with every outlier set to its nearest entry. Outliers
        /// with no nearest entry (empty palette) stay empty and reported.
        /// </summary>
        public static PixelImportResult AcceptNearest(PixelImportResult report)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            var cells = report.ToGrid();
            var remaining = new List<PixelOutlier>();
            foreach (var outlier in report.Outliers)
            {
                if (outlier.NearestIndex >= 0)
                {
                    cells[outlier.X, outlier.Y] = outlier.NearestIndex;
                }
                else
                {
                    remaining.Add(outlier);
                }
            }

            return new PixelImportResult(cells, remaining);
        }

        /// <summary>
        /// Proposes a palette from the distinct opaque pixel colors, most frequent
        /// first (ties by first appearance), named "color1".. with symbols A, B,
        /// C... Fails with a message above <see cref="MaxPaletteColors"/> colors.
        /// </summary>
        public static PaletteProposal PaletteFromPixels(int width, int height, byte[] rgba, int alphaCutoff = DefaultAlphaCutoff)
        {
            RequirePixels(width, height, rgba);
            var counts = new Dictionary<int, int>();
            var order = new List<int>();
            for (var p = 0; p < width * height * BytesPerPixel; p += BytesPerPixel)
            {
                if (rgba[p + 3] < alphaCutoff)
                {
                    continue;
                }

                var key = (rgba[p] << 16) | (rgba[p + 1] << 8) | rgba[p + 2];
                if (counts.TryGetValue(key, out var count))
                {
                    counts[key] = count + 1;
                }
                else
                {
                    counts.Add(key, 1);
                    order.Add(key);
                }
            }

            if (order.Count > MaxPaletteColors)
            {
                return PaletteProposal.Failure(
                    $"The picture has {order.Count} distinct opaque colors; at most {MaxPaletteColors} can become a palette.");
            }

            var firstSeen = new Dictionary<int, int>();
            for (var i = 0; i < order.Count; i++)
            {
                firstSeen.Add(order[i], i);
            }

            order.Sort((a, b) =>
            {
                var byCount = counts[b].CompareTo(counts[a]);
                return byCount != 0 ? byCount : firstSeen[a].CompareTo(firstSeen[b]);
            });

            var colors = new List<DraftColor>();
            for (var i = 0; i < order.Count; i++)
            {
                var key = order[i];
                var hex = PaletteTools.FormatHex((byte)(key >> 16), (byte)(key >> 8), (byte)key);
                colors.Add(new DraftColor(
                    DefaultColorNamePrefix + (i + 1).ToString(CultureInfo.InvariantCulture),
                    (char)(FirstSymbol + i),
                    hex));
            }

            return PaletteProposal.Success(colors);
        }

        private static void RequirePixels(int width, int height, byte[] rgba)
        {
            if (width < 1 || height < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(width), $"Picture must be at least 1x1, got {width}x{height}.");
            }

            if (rgba == null)
            {
                throw new ArgumentNullException(nameof(rgba));
            }

            if (rgba.Length != width * height * BytesPerPixel)
            {
                throw new ArgumentException(
                    $"A {width}x{height} picture needs {width * height * BytesPerPixel} RGBA bytes, got {rgba.Length}.", nameof(rgba));
            }
        }
    }

    /// <summary>Outcome of <see cref="PixelImport.PaletteFromPixels"/>: proposed Colors, or why there are none.</summary>
    public sealed class PaletteProposal
    {
        /// <summary>Proposed palette, most frequent first; empty on failure.</summary>
        public IReadOnlyList<DraftColor> Colors { get; }

        /// <summary>Why no palette was proposed; null on success.</summary>
        public string Error { get; }

        /// <summary>True when <see cref="Colors"/> holds the proposal.</summary>
        public bool Succeeded => Error == null;

        private PaletteProposal(IReadOnlyList<DraftColor> colors, string error)
        {
            Colors = colors;
            Error = error;
        }

        internal static PaletteProposal Success(List<DraftColor> colors) => new PaletteProposal(colors.AsReadOnly(), null);

        internal static PaletteProposal Failure(string error) => new PaletteProposal(Array.Empty<DraftColor>(), error);
    }
}
