using System;
using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.ImageToLevel;

namespace LoopBlast.Tests.ImageToLevel
{
    /// <summary>Synthetic RGBA images built in code for the image-to-level tests; row 0 at the top.</summary>
    public sealed class SyntheticImage
    {
        private readonly byte[] rgba;

        public int Width { get; }

        public int Height { get; }

        public SyntheticImage(int width, int height)
        {
            Width = width;
            Height = height;
            rgba = new byte[width * height * RgbaImage.BytesPerPixel];
        }

        /// <summary>An opaque image of one colour.</summary>
        public static SyntheticImage Solid(int width, int height, string hex) => new SyntheticImage(width, height).Fill(hex);

        /// <summary>A transparent image.</summary>
        public static SyntheticImage Transparent(int width, int height) => new SyntheticImage(width, height);

        public SyntheticImage Fill(string hex, byte alpha = byte.MaxValue) => Rect(0, 0, Width, Height, hex, alpha);

        public SyntheticImage Pixel(int x, int y, string hex, byte alpha = byte.MaxValue)
        {
            ColorSpace.ParseHex(hex, out var r, out var g, out var b);
            var p = (y * Width + x) * RgbaImage.BytesPerPixel;
            rgba[p] = r;
            rgba[p + 1] = g;
            rgba[p + 2] = b;
            rgba[p + 3] = alpha;
            return this;
        }

        public SyntheticImage Rect(int x0, int y0, int width, int height, string hex, byte alpha = byte.MaxValue)
        {
            for (var y = y0; y < y0 + height; y++)
            {
                for (var x = x0; x < x0 + width; x++)
                {
                    Pixel(x, y, hex, alpha);
                }
            }

            return this;
        }

        /// <summary>Pixels whose centre lies within <paramref name="radius"/> of (cx, cy).</summary>
        public SyntheticImage Disc(double cx, double cy, double radius, string hex)
        {
            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    var dx = x + 0.5 - cx;
                    var dy = y + 0.5 - cy;
                    if (dx * dx + dy * dy <= radius * radius)
                    {
                        Pixel(x, y, hex);
                    }
                }
            }

            return this;
        }

        /// <summary>Squares of <paramref name="cell"/> pixels alternating between two colours.</summary>
        public SyntheticImage Checker(int cell, string first, string second)
        {
            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    Pixel(x, y, (x / cell + y / cell) % 2 == 0 ? first : second);
                }
            }

            return this;
        }

        /// <summary>Every pixel an independent seeded random opaque colour.</summary>
        public SyntheticImage Noise(int seed)
        {
            var random = new Random(seed);
            for (var p = 0; p < rgba.Length; p += RgbaImage.BytesPerPixel)
            {
                rgba[p] = (byte)random.Next(256);
                rgba[p + 1] = (byte)random.Next(256);
                rgba[p + 2] = (byte)random.Next(256);
                rgba[p + 3] = byte.MaxValue;
            }

            return this;
        }

        public RgbaImage Build() => new RgbaImage(Width, Height, rgba);
    }

    /// <summary>Shared fixtures: settings with overrides, the master palette, the test queue builder and standard pictures.</summary>
    public static class ImageToLevelTestSupport
    {
        public const string White = "#FFFFFF";
        public const string Red = "#E53935";
        public const string Yellow = "#FDD835";
        public const string Blue = "#1E88E5";
        public const string Green = "#43A047";

        /// <summary>The master palette of Assets/Editor/LevelEditing/MasterPalette.json (copied, so the tests need no file).</summary>
        public static IReadOnlyList<NamedColor> Master { get; } = Array.AsReadOnly(new[]
        {
            new NamedColor("red", 'R', "#E53935"),
            new NamedColor("orange", 'O', "#FB8C00"),
            new NamedColor("yellow", 'Y', "#FDD835"),
            new NamedColor("lime", 'L', "#9CCC65"),
            new NamedColor("green", 'G', "#43A047"),
            new NamedColor("teal", 'T', "#26A69A"),
            new NamedColor("cyan", 'C', "#4FD8F0"),
            new NamedColor("blue", 'B', "#1E88E5"),
            new NamedColor("navy", 'N', "#283593"),
            new NamedColor("purple", 'V', "#8E24AA"),
            new NamedColor("pink", 'P', "#F063B0"),
            new NamedColor("brown", 'D', "#8D6E63"),
            new NamedColor("beige", 'E', "#F3D9A4"),
            new NamedColor("white", 'W', "#F5F5F5"),
            new NamedColor("grey", 'S', "#9E9E9E"),
            new NamedColor("black", 'K', "#333333")
        });

        /// <summary>The defaults with <paramref name="change"/> applied.</summary>
        public static ImageToLevelSettings Settings(Action<ImageToLevelSettingsValues> change = null)
        {
            var values = new ImageToLevelSettingsValues();
            change?.Invoke(values);
            return new ImageToLevelSettings(values);
        }

        /// <summary>Settings for fast loop tests: few seeds and tries.</summary>
        public static ImageToLevelSettings FastLoopSettings(Action<ImageToLevelSettingsValues> change = null) => Settings(v =>
        {
            v.measureSeeds = 2;
            v.confirmSeeds = 3;
            v.tryLimit = 3;
            v.seedsPerProfile = 1;
            v.minForegroundCells = 20;

            // One rung only (the tier's Slots, no links) unless a test asks for the ladder.
            v.minSlotCount = 5;
            v.linkCountSteps = new[] { 0 };
            change?.Invoke(v);
        });

        /// <summary>
        /// A 48x48 transparent picture: a red disc with a yellow square in it
        /// and a blue bar below; on a 12-cell Board every colour is a solid area.
        /// </summary>
        public static RgbaImage Badge() => SyntheticImage.Transparent(48, 48)
            .Disc(24, 20, 18, Red)
            .Rect(16, 12, 16, 16, Yellow)
            .Rect(8, 40, 32, 8, Blue)
            .Build();

        /// <summary>The badge on an opaque white background (flood mode).</summary>
        public static RgbaImage BadgeOnWhite() => SyntheticImage.Solid(48, 48, White)
            .Disc(24, 20, 18, Red)
            .Rect(16, 12, 16, 16, Yellow)
            .Rect(8, 40, 32, 8, Blue)
            .Build();

        /// <summary>Steps 1 and 2 on <paramref name="image"/>: its colours and foreground pixels.</summary>
        public static (PixelColors Colors, PixelForeground Pixels) PixelsOf(RgbaImage image, ImageToLevelSettings settings = null, bool removeBackground = true)
        {
            settings = settings ?? ImageToLevelSettings.Default;
            var mask = AlphaMask.Compute(image, settings.AlphaThreshold);
            var colors = PixelColors.Build(image, mask);
            return (colors, BackgroundRemoval.Remove(colors, mask, removeBackground, settings));
        }

        /// <summary>The clusters of every foreground pixel of <paramref name="image"/>.</summary>
        public static ClusterResult ClustersOf(RgbaImage image, int k, ImageToLevelSettings settings = null, bool removeBackground = false)
        {
            settings = settings ?? ImageToLevelSettings.Default;
            var (colors, pixels) = PixelsOf(image, settings, removeBackground);
            return PaletteClustering.Cluster(PaletteClustering.Sample(colors, pixels, settings.ClusterSampleLimit), k, settings);
        }

        /// <summary>Steps 1 to 4 on <paramref name="image"/> for a Board of the given size (the image's own size by default).</summary>
        public static LabelResult LabelsOf(RgbaImage image, int k, ImageToLevelSettings settings = null, bool removeBackground = false,
            bool mergeOutlines = false, int boardWidth = 0, int boardHeight = 0)
        {
            settings = settings ?? ImageToLevelSettings.Default;
            var (colors, pixels) = PixelsOf(image, settings, removeBackground);
            var cells = BackgroundRemoval.ToCells(
                pixels, boardWidth > 0 ? boardWidth : image.Width, boardHeight > 0 ? boardHeight : image.Height, settings.CoverageThresholdPerMille);
            var clusters = PaletteClustering.Cluster(PaletteClustering.Sample(colors, pixels, settings.ClusterSampleLimit), k, settings);
            return CellLabelling.Label(colors, pixels, cells, clusters, mergeOutlines, settings);
        }

        /// <summary>A label grid from rows of characters: '.' background, '0'-'9' colours.</summary>
        public static int[,] Grid(params string[] rows)
        {
            var grid = new int[rows[0].Length, rows.Length];
            for (var y = 0; y < rows.Length; y++)
            {
                for (var x = 0; x < rows[y].Length; x++)
                {
                    grid[x, y] = rows[y][x] == '.' ? LabelGrid.Background : rows[y][x] - '0';
                }
            }

            return grid;
        }

        /// <summary>The grid back as rows of characters.</summary>
        public static string[] Rows(int[,] grid)
        {
            var rows = new string[grid.GetLength(1)];
            for (var y = 0; y < rows.Length; y++)
            {
                var chars = new char[grid.GetLength(0)];
                for (var x = 0; x < chars.Length; x++)
                {
                    chars[x] = grid[x, y] < 0 ? '.' : (char)('0' + grid[x, y]);
                }

                rows[y] = new string(chars);
            }

            return rows;
        }

        /// <summary>Options with the given colour range, long side 12, Normal tier.</summary>
        public static ConversionOptions Options(int colorMin = 3, int colorMax = 3, int longSide = 12, TargetTier tier = TargetTier.Normal,
            bool master = true, bool background = true) =>
            new ConversionOptions(longSide, colorMin, colorMax, tier, master, background);
    }

    /// <summary>
    /// A queue builder for tests that run without the Editor's QueueGenerator:
    /// each colour's Cubes split into Shooters of 10, colours interleaved,
    /// dealt round-robin to the columns. Deterministic; the seed and profile
    /// rotate the colour order so different tries give different Queues.
    /// </summary>
    public sealed class RoundRobinQueueBuilder : IQueueBuilder
    {
        public int Calls { get; private set; }

        public QueueBuildResult Build(CubeBoard board, QueueRequest request)
        {
            Calls++;
            var chunks = new List<(int Color, int Ammo)>();
            var remaining = new int[board.Palette.Count];
            for (var c = 0; c < remaining.Length; c++)
            {
                remaining[c] = board.CountOf(c);
            }

            var shift = request.Seed + (int)request.Profile;
            var added = true;
            while (added)
            {
                added = false;
                for (var i = 0; i < remaining.Length; i++)
                {
                    var c = (i + shift) % remaining.Length;
                    if (remaining[c] >= LevelValidator.AmmoUnit)
                    {
                        chunks.Add((c, LevelValidator.AmmoUnit));
                        remaining[c] -= LevelValidator.AmmoUnit;
                        added = true;
                    }
                }
            }

            var columns = new List<List<(int, int)>>();
            for (var c = 0; c < request.ColumnCount; c++)
            {
                columns.Add(new List<(int, int)>());
            }

            for (var i = 0; i < chunks.Count; i++)
            {
                columns[i % request.ColumnCount].Add(chunks[i]);
            }

            var readOnly = new List<IReadOnlyList<(int Color, int Ammo)>>();
            foreach (var column in columns)
            {
                readOnly.Add(column.AsReadOnly());
            }

            return QueueBuildResult.Success(LevelAssembly.ToLevelData(board, request, readOnly));
        }
    }

    /// <summary>A builder that always fails, or always returns a level with too little Ammo.</summary>
    public sealed class BrokenQueueBuilder : IQueueBuilder
    {
        private readonly bool returnInvalid;

        public BrokenQueueBuilder(bool returnInvalid)
        {
            this.returnInvalid = returnInvalid;
        }

        public QueueBuildResult Build(CubeBoard board, QueueRequest request)
        {
            if (!returnInvalid)
            {
                return QueueBuildResult.Failure("broken on purpose");
            }

            var one = new List<IReadOnlyList<(int Color, int Ammo)>> { new List<(int, int)> { (0, LevelValidator.AmmoUnit) }.AsReadOnly() };
            return QueueBuildResult.Success(LevelAssembly.ToLevelData(board, request, one));
        }
    }
}
