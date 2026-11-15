using System;
using System.Collections.Generic;
using System.Globalization;

namespace LoopBlast.ImageToLevel
{
    /// <summary>Steps 1 and 2 (on pixels), the Board size and the colour-independent checks for one image and options. Immutable.</summary>
    public sealed class PreparedImage
    {
        /// <summary>The image as given.</summary>
        public RgbaImage Source { get; }

        /// <summary>The image the Board was sampled from (cropped to the subject in transparency mode).</summary>
        public RgbaImage Sampled { get; }

        /// <summary>Step 1 on the source image.</summary>
        public AlphaMask SourceMask { get; }

        /// <summary>True when the image was cropped to its opaque bounding box.</summary>
        public bool WasCropped { get; }

        /// <summary>Board size.</summary>
        public BoardSize Size { get; }

        /// <summary>The distinct colours of the sampled image and each pixel's colour.</summary>
        public PixelColors Colors { get; }

        /// <summary>Step 2: the foreground pixels.</summary>
        public PixelForeground Pixels { get; }

        /// <summary>The foreground cells of the Board.</summary>
        public BackgroundResult Background { get; }

        /// <summary>The foreground pixel colours the palette is clustered from (subsampled above the limit).</summary>
        public IReadOnlyList<OkLabColor> Samples { get; }

        /// <summary>Colour-independent checks: foreground count, separation, subject-eaten warning.</summary>
        public IReadOnlyList<CheckResult> Checks { get; }

        /// <summary>True when a check here refuses the image whatever the colour count.</summary>
        public bool IsRefused { get; }

        internal PreparedImage(RgbaImage source, RgbaImage sampled, AlphaMask mask, bool cropped, BoardSize size, PixelColors colors,
            PixelForeground pixels, BackgroundResult background, List<OkLabColor> samples, List<CheckResult> checks)
        {
            Source = source;
            Sampled = sampled;
            SourceMask = mask;
            WasCropped = cropped;
            Size = size;
            Colors = colors;
            Pixels = pixels;
            Background = background;
            Samples = samples.AsReadOnly();
            Checks = checks.AsReadOnly();
            IsRefused = SuitabilityCheck.IsRefused(checks);
        }
    }

    /// <summary>Steps 3 to 7 and the Board for one colour count. Immutable.</summary>
    public sealed class ColorCountResult
    {
        /// <summary>Colour count asked for.</summary>
        public int RequestedColors { get; }

        /// <summary>Step 3: the palette clusters.</summary>
        public ClusterResult Clusters { get; }

        /// <summary>Step 4: the cells by pixel vote, with the outline and dark-detail numbers.</summary>
        public LabelResult Labels { get; }

        /// <summary>Step 5.</summary>
        public MappingResult Mapping { get; }

        /// <summary>Step 6; null when mapping failed.</summary>
        public CleanupResult Cleanup { get; }

        /// <summary>Small dark colours kept as another colour or lost; null when mapping failed.</summary>
        public DarkDetailResult Details { get; }

        /// <summary>Step 6b; null when mapping failed.</summary>
        public RoundingResult Rounding { get; }

        /// <summary>The Board; null when refused.</summary>
        public CubeBoard Board { get; }

        /// <summary>Colour-dependent checks.</summary>
        public IReadOnlyList<CheckResult> Checks { get; }

        /// <summary>True when a check refuses this colour count.</summary>
        public bool IsRefused { get; }

        /// <summary>Clusters merged before the cell vote (same nearest master entry, or too far from one), in the order made.</summary>
        public IReadOnlyList<MergeDecision> Merges { get; }

        internal ColorCountResult(int requested, ClusterResult clusters, LabelResult labels, MappingResult mapping, CleanupResult cleanup,
            DarkDetailResult details, RoundingResult rounding, CubeBoard board, List<CheckResult> checks, IReadOnlyList<MergeDecision> merges)
        {
            Merges = merges;
            RequestedColors = requested;
            Clusters = clusters;
            Labels = labels;
            Mapping = mapping;
            Cleanup = cleanup;
            Details = details;
            Rounding = rounding;
            Checks = checks.AsReadOnly();
            IsRefused = SuitabilityCheck.IsRefused(checks);
            Board = IsRefused ? null : board;
        }

        /// <summary>Lines of the refusing checks, joined; empty when not refused.</summary>
        public string RefusalText()
        {
            var lines = new List<string>();
            foreach (var check in Checks)
            {
                if (!check.Passed && !check.IsWarning)
                {
                    lines.Add(check.Kind + ": " + check.Text);
                }
            }

            return string.Join(" ", lines);
        }
    }

    /// <summary>
    /// The pure pipeline. On pixels: alpha (1), background removal (2), palette
    /// clustering (3). Then the Board grid by pixel vote with the outline and
    /// dark-detail rules (4), master palette mapping (5), island cleanup (6),
    /// small dark colours and count rounding (6b), the checks (7) and the Board
    /// of step 8. <see cref="Prepare"/> runs once per image;
    /// <see cref="ForColorCount"/> once per colour count the loop tries. Same
    /// pixels and settings give the same results.
    /// </summary>
    public static class ImagePipeline
    {
        /// <summary>Steps 1 and 2, the Board size and the colour-independent checks.</summary>
        public static PreparedImage Prepare(RgbaImage image, ConversionOptions options, ImageToLevelSettings settings)
        {
            if (image == null || options == null || settings == null)
            {
                throw new ArgumentNullException(image == null ? nameof(image) : options == null ? nameof(options) : nameof(settings));
            }

            RequireValid(options, settings);
            var mask = AlphaMask.Compute(image, settings.AlphaThreshold);
            var sampled = image;
            var cropped = false;
            if (options.RemoveBackground && mask.HasTransparency && settings.CropToSubject && mask.OpaqueCount > 0
                && (mask.BoundsWidth < image.Width || mask.BoundsHeight < image.Height))
            {
                sampled = image.Crop(mask.BoundsX, mask.BoundsY, mask.BoundsWidth, mask.BoundsHeight);
                cropped = true;
            }

            var sampledMask = cropped ? AlphaMask.Compute(sampled, settings.AlphaThreshold) : mask;
            var size = BoardSize.For(sampled.Width, sampled.Height, options, settings);
            var colors = PixelColors.Build(sampled, sampledMask);

            // Transparency anywhere in the source decides the mode, also when the crop left only opaque pixels.
            var pixels = BackgroundRemoval.Remove(colors, mask, options.RemoveBackground, settings);
            var background = BackgroundRemoval.ToCells(pixels, size.Width, size.Height, settings.CoverageThresholdPerMille);
            var samples = PaletteClustering.Sample(colors, pixels, settings.ClusterSampleLimit);
            return new PreparedImage(image, sampled, mask, cropped, size, colors, pixels, background, samples, SuitabilityCheck.ImageChecks(background, pixels, settings));
        }

        /// <summary>True when thin dark outlines are merged for these options on a Board of this size.</summary>
        public static bool MergesOutlines(BoardSize size, ConversionOptions options, ImageToLevelSettings settings) =>
            !options.KeepOutlines && Math.Max(size.Width, size.Height) < settings.OutlineMergeBelowSide;

        /// <summary>Steps 3 to 7 and the Board for <paramref name="colorCount"/> colours.</summary>
        public static ColorCountResult ForColorCount(
            PreparedImage prepared, int colorCount, ConversionOptions options, IReadOnlyList<NamedColor> master, ImageToLevelSettings settings)
        {
            if (prepared == null || options == null || settings == null)
            {
                throw new ArgumentNullException(prepared == null ? nameof(prepared) : options == null ? nameof(options) : nameof(settings));
            }

            var found = PaletteClustering.Cluster(prepared.Samples, colorCount, settings);
            var merged = options.UseMasterPalette && master != null ? ClusterMerging.Apply(found, master, settings) : null;
            var merges = merged != null ? merged.Decisions : Array.Empty<MergeDecision>();
            var clusters = merged != null ? merged.Clusters : found;
            var labels = CellLabelling.Label(
                prepared.Colors, prepared.Pixels, prepared.Background, clusters, MergesOutlines(prepared.Size, options, settings), settings);
            var mapping = MasterMapping.Map(labels, options.UseMasterPalette, master, settings);
            if (!mapping.Succeeded)
            {
                return new ColorCountResult(colorCount, clusters, labels, mapping, null, null, null, null,
                    SuitabilityCheck.ColorChecks(labels, mapping, null, prepared.Background.ForegroundCount, settings), merges);
            }

            var cleanup = IslandCleanup.Clean(labels.ToGrid(), settings.MinIslandSize, labels.IsDark);

            // Noise is measured on the palette as clustered: merging shades must not hide how busy the picture is.
            var noiseCells = cleanup.NoiseCells;
            if (merges.Count > 0)
            {
                var unmerged = CellLabelling.Label(
                    prepared.Colors, prepared.Pixels, prepared.Background, found, MergesOutlines(prepared.Size, options, settings), settings);
                noiseCells = IslandCleanup.Clean(unmerged.ToGrid(), settings.MinIslandSize, unmerged.IsDark).NoiseCells;
            }
            var details = DarkDetails.Reassign(cleanup.ToGrid(), labels.IsDark, mapping.Colors, settings.RoundingMinColorCells, settings.MinClusterDistance);
            var rounding = CountRounding.Round(details.ToGrid(), labels.Count, settings.RoundingMinColorCells, details.ToMask(), labels.Centroids);
            var board = LevelAssembly.BuildBoard(rounding.ToGrid(), mapping.Colors);
            var checks = SuitabilityCheck.ColorChecks(labels, mapping, noiseCells, prepared.Background.ForegroundCount, settings);
            if (board.CubeCount < settings.MinForegroundCells)
            {
                checks.Add(new CheckResult(
                    CheckKind.TooFewForegroundCells,
                    board.CubeCount,
                    settings.MinForegroundCells,
                    false,
                    string.Format(CultureInfo.InvariantCulture, "{0} Cubes left after cleanup and rounding, at least {1} needed.", board.CubeCount, settings.MinForegroundCells),
                    "Use a larger Board or fewer colours."));
            }

            return new ColorCountResult(colorCount, clusters, labels, mapping, cleanup, details, rounding, board, checks, merges);
        }

        private static void RequireValid(ConversionOptions options, ImageToLevelSettings settings)
        {
            if (!settings.IsValid)
            {
                throw new ArgumentException("Invalid image-to-level settings: " + string.Join(" ", settings.Errors), nameof(settings));
            }

            var errors = options.Validate(settings);
            if (errors.Count > 0)
            {
                throw new ArgumentException("Invalid conversion options: " + string.Join(" ", errors), nameof(options));
            }
        }
    }
}
