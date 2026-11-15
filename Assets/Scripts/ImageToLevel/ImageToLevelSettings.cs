using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using LoopBlast.Core;

namespace LoopBlast.ImageToLevel
{
    /// <summary>
    /// The serialized form of <see cref="ImageToLevelSettings"/>: every
    /// threshold and limit of the pipeline as a public field, so the Editor's
    /// config asset can hold it (a DTO, the CONVENTIONS exception for public
    /// fields). Field initialisers are the defaults; per-tier arrays are indexed
    /// by <see cref="TargetTier"/>.
    /// </summary>
    [Serializable]
    public sealed class ImageToLevelSettingsValues
    {
        /// <summary>Pixels with alpha below this are background (step 1).</summary>
        public int alphaThreshold = ImageToLevelSettings.DefaultAlphaThreshold;

        /// <summary>In transparency mode, crop the image to its opaque bounding box before resampling.</summary>
        public bool cropToSubject = true;

        /// <summary>A cell is background when its opaque share is below this, per mille (steps 2 and 3).</summary>
        public int coverageThresholdPerMille = ImageToLevelSettings.DefaultCoverageThresholdPerMille;

        /// <summary>OKLab distance within which a cell matches the dominant edge colour (flood mode).</summary>
        public double edgeColorTolerance = ImageToLevelSettings.DefaultEdgeColorTolerance;

        /// <summary>Least share of border cells near the dominant edge colour, per mille, below which subject and background are not separable.</summary>
        public int minEdgeDominancePerMille = ImageToLevelSettings.DefaultMinEdgeDominancePerMille;

        /// <summary>Seed of the first k-means++ start; later restarts add 1 each.</summary>
        public int kMeansSeed = ImageToLevelSettings.DefaultKMeansSeed;

        /// <summary>k-means runs per colour count; the lowest error wins.</summary>
        public int kMeansRestarts = ImageToLevelSettings.DefaultKMeansRestarts;

        /// <summary>Most Lloyd iterations per k-means run.</summary>
        public int kMeansMaxIterations = ImageToLevelSettings.DefaultKMeansMaxIterations;

        /// <summary>Islands of one colour with fewer cells than this join their neighbouring majority colour.</summary>
        public int minIslandSize = ImageToLevelSettings.DefaultMinIslandSize;

        /// <summary>Most cells in small islands, per mille of foreground cells, before the image is refused as noisy.</summary>
        public int maxNoisePerMille = ImageToLevelSettings.DefaultMaxNoisePerMille;

        /// <summary>Least OKLab distance between two clusters before the image is refused as having colours too close.</summary>
        public double minClusterDistance = ImageToLevelSettings.DefaultMinClusterDistance;

        /// <summary>Fewest foreground cells after background removal.</summary>
        public int minForegroundCells = ImageToLevelSettings.DefaultMinForegroundCells;

        /// <summary>A colour with fewer cells is merged into its neighbours before counts are rounded to multiples of 10.</summary>
        public int roundingMinColorCells = ImageToLevelSettings.DefaultRoundingMinColorCells;

        /// <summary>Warn when the off-colour pixels removed with the background pass this share of the foreground pixels, per mille.</summary>
        public int subjectEatenWarnPerMille = ImageToLevelSettings.DefaultSubjectEatenWarnPerMille;

        /// <summary>Smallest Board side.</summary>
        public int boardMinSide = ImageToLevelSettings.DefaultBoardMinSide;

        /// <summary>Largest Board side.</summary>
        public int boardMaxSide = ImageToLevelSettings.DefaultBoardMaxSide;

        /// <summary>Board long side a new panel starts with.</summary>
        public int defaultLongSide = ImageToLevelSettings.DefaultDefaultLongSide;

        /// <summary>Fewest colours any conversion may use.</summary>
        public int colorCountMin = ImageToLevelSettings.DefaultColorCountMin;

        /// <summary>Most colours any conversion may use.</summary>
        public int colorCountMax = ImageToLevelSettings.DefaultColorCountMax;

        /// <summary>Lower end of the colour range a new panel starts with.</summary>
        public int defaultColorMin = ImageToLevelSettings.DefaultDefaultColorMin;

        /// <summary>Upper end of the colour range a new panel starts with.</summary>
        public int defaultColorMax = ImageToLevelSettings.DefaultDefaultColorMax;

        /// <summary>Queue columns of a generated level.</summary>
        public int queueColumnCount = ImageToLevelSettings.DefaultQueueColumnCount;

        /// <summary>Tray count per tier: Normal, Hard, Very Hard (medians of the shipped campaign).</summary>
        public int[] trayCounts = { 5, 5, 5 };

        /// <summary>Slot count per tier: Normal, Hard, Very Hard (medians of the shipped campaign).</summary>
        public int[] slotCounts = { 5, 4, 4 };

        /// <summary>Lowest mistake-loss percent inside each tier's band (D60).</summary>
        public int[] bandMinPercent = { 5, 20, 40 };

        /// <summary>Highest mistake-loss percent inside each tier's band (D60).</summary>
        public int[] bandMaxPercent = { 20, 40, 65 };

        /// <summary>First queue seed tried per profile.</summary>
        public int queueSeedStart = ImageToLevelSettings.DefaultQueueSeedStart;

        /// <summary>Queue seeds tried per profile and colour count.</summary>
        public int seedsPerProfile = ImageToLevelSettings.DefaultSeedsPerProfile;

        /// <summary>Most measured tries per conversion.</summary>
        public int tryLimit = ImageToLevelSettings.DefaultTryLimit;

        /// <summary>Slip runs of the search measure.</summary>
        public int measureSeeds = ImageToLevelSettings.DefaultMeasureSeeds;

        /// <summary>Slip runs of the confirmation measure of the best try (D60: seeds 1 to 50); 0 skips it.</summary>
        public int confirmSeeds = ImageToLevelSettings.DefaultConfirmSeeds;

        /// <summary>A removed pixel farther than this OKLab distance from the dominant edge colour is off-colour: part of the subject, not background.</summary>
        public double backgroundExactTolerance = ImageToLevelSettings.DefaultBackgroundExactTolerance;

        /// <summary>A colour that would land farther than this OKLab distance from its master entry joins its nearest colour instead.</summary>
        public double maxMappingDistance = ImageToLevelSettings.DefaultMaxMappingDistance;

        /// <summary>Master entries a dark colour takes, in order, when no allowed entry is itself dark; then the darkest allowed entry.</summary>
        public string[] preferredDarkEntries = { "brown" };

        /// <summary>Master entries closer than this OKLab distance to the board panel colour (<see cref="previewBackgroundHex"/>) are never used.</summary>
        public double panelExclusionDistance = ImageToLevelSettings.DefaultPanelExclusionDistance;

        /// <summary>Most foreground pixels the palette clustering looks at; more are subsampled with a fixed stride.</summary>
        public int clusterSampleLimit = ImageToLevelSettings.DefaultClusterSampleLimit;

        /// <summary>A cluster whose OKLab lightness is below this is dark (outline and dark detail rules).</summary>
        public double darkLightnessMax = ImageToLevelSettings.DefaultDarkLightnessMax;

        /// <summary>A dark pixel is outline when its run of dark pixels, across or down, is at most this share of a cell side, per mille.</summary>
        public int outlineMaxThicknessPerMille = ImageToLevelSettings.DefaultOutlineMaxThicknessPerMille;

        /// <summary>Thin dark pixels are outline only in connected parts of at least this share of a cell's area, per mille.</summary>
        public int outlineMinAreaPerMille = ImageToLevelSettings.DefaultOutlineMinAreaPerMille;

        /// <summary>Dark outlines are merged into their neighbours on Boards whose longer side is below this.</summary>
        public int outlineMergeBelowSide = ImageToLevelSettings.DefaultOutlineMergeBelowSide;

        /// <summary>A compact dark part covering at least this share of a cell, per mille, always keeps a cell.</summary>
        public int darkDetailMinAreaPerMille = ImageToLevelSettings.DefaultDarkDetailMinAreaPerMille;

        /// <summary>Fewest Slots the playability loop goes down to from the tier's count.</summary>
        public int minSlotCount = ImageToLevelSettings.DefaultMinSlotCount;

        /// <summary>Hidden Shooter percentages the loop steps through after the Slot counts; the first is the starting value.</summary>
        public int[] hiddenPercentSteps = { 0 };

        /// <summary>Linked pair counts the loop steps through after the hidden steps; the first is the starting value.</summary>
        public int[] linkCountSteps = { 0, 1, 2 };

        /// <summary>Pixels per Cell of the Board pictures.</summary>
        public int previewCellPixels = ImageToLevelSettings.DefaultPreviewCellPixels;

        /// <summary>Pixels between Cells of the Board pictures.</summary>
        public int previewGapPixels = ImageToLevelSettings.DefaultPreviewGapPixels;

        /// <summary>Longest side of a source thumbnail, in pixels.</summary>
        public int thumbnailMaxPixels = ImageToLevelSettings.DefaultThumbnailMaxPixels;

        /// <summary>Background of the Board pictures: the board panel colour.</summary>
        public string previewBackgroundHex = ImageToLevelSettings.DefaultPreviewBackgroundHex;
    }

    /// <summary>
    /// Every threshold and limit of the image-to-level pipeline, validated.
    /// An immutable snapshot of <see cref="ImageToLevelSettingsValues"/>; the
    /// constants are the defaults the Apply Defaults command restores.
    /// </summary>
    public sealed class ImageToLevelSettings
    {
        /// <summary>Default <see cref="AlphaThreshold"/>: the level editor's PNG import cutoff.</summary>
        public const int DefaultAlphaThreshold = 128;

        /// <summary>Default <see cref="CoverageThresholdPerMille"/>: half a cell.</summary>
        public const int DefaultCoverageThresholdPerMille = 500;

        /// <summary>Default <see cref="EdgeColorTolerance"/>.</summary>
        public const double DefaultEdgeColorTolerance = 0.06;

        /// <summary>Default <see cref="MinEdgeDominancePerMille"/>.</summary>
        public const int DefaultMinEdgeDominancePerMille = 600;

        /// <summary>Default <see cref="KMeansSeed"/>.</summary>
        public const int DefaultKMeansSeed = 1;

        /// <summary>Default <see cref="KMeansRestarts"/>.</summary>
        public const int DefaultKMeansRestarts = 3;

        /// <summary>Default <see cref="KMeansMaxIterations"/>.</summary>
        public const int DefaultKMeansMaxIterations = 50;

        /// <summary>Default <see cref="MinIslandSize"/>.</summary>
        public const int DefaultMinIslandSize = 3;

        /// <summary>Default <see cref="MaxNoisePerMille"/>.</summary>
        public const int DefaultMaxNoisePerMille = 110;

        /// <summary>Default <see cref="MinClusterDistance"/>.</summary>
        public const double DefaultMinClusterDistance = 0.08;

        /// <summary>Default <see cref="MinForegroundCells"/>.</summary>
        public const int DefaultMinForegroundCells = 60;

        /// <summary>Default <see cref="RoundingMinColorCells"/>: one Shooter of the smallest Ammo.</summary>
        public const int DefaultRoundingMinColorCells = 10;

        /// <summary>Default <see cref="SubjectEatenWarnPerMille"/>.</summary>
        public const int DefaultSubjectEatenWarnPerMille = 50;

        /// <summary>Default <see cref="BackgroundExactTolerance"/>: a quarter of the flood tolerance.</summary>
        public const double DefaultBackgroundExactTolerance = 0.015;

        /// <summary>Default <see cref="MaxMappingDistance"/>.</summary>
        public const double DefaultMaxMappingDistance = 0.16;

        /// <summary>Default <see cref="BoardMinSide"/> (D68).</summary>
        public const int DefaultBoardMinSide = 10;

        /// <summary>Default <see cref="BoardMaxSide"/> (D68).</summary>
        public const int DefaultBoardMaxSide = 40;

        /// <summary>Default <see cref="DefaultLongSide"/>.</summary>
        public const int DefaultDefaultLongSide = 20;

        /// <summary>Default <see cref="ColorCountMin"/> (D68).</summary>
        public const int DefaultColorCountMin = 3;

        /// <summary>Default <see cref="ColorCountMax"/> (D68).</summary>
        public const int DefaultColorCountMax = 8;

        /// <summary>Default <see cref="DefaultColorMin"/>.</summary>
        public const int DefaultDefaultColorMin = 4;

        /// <summary>Default <see cref="DefaultColorMax"/>.</summary>
        public const int DefaultDefaultColorMax = 6;

        /// <summary>Default <see cref="QueueColumnCount"/>.</summary>
        public const int DefaultQueueColumnCount = 4;

        /// <summary>Default <see cref="QueueSeedStart"/>.</summary>
        public const int DefaultQueueSeedStart = 1;

        /// <summary>Default <see cref="SeedsPerProfile"/>.</summary>
        public const int DefaultSeedsPerProfile = 1;

        /// <summary>Default <see cref="PanelExclusionDistance"/>: excludes navy (0.081) and black (0.099); the next entry is purple at 0.189.</summary>
        public const double DefaultPanelExclusionDistance = 0.12;

        /// <summary>Default <see cref="ClusterSampleLimit"/>.</summary>
        public const int DefaultClusterSampleLimit = 16384;

        /// <summary>Default <see cref="DarkLightnessMax"/>.</summary>
        public const double DefaultDarkLightnessMax = 0.36;

        /// <summary>Default <see cref="OutlineMaxThicknessPerMille"/>: one cell.</summary>
        public const int DefaultOutlineMaxThicknessPerMille = 1000;

        /// <summary>Default <see cref="OutlineMinAreaPerMille"/>: two cells.</summary>
        public const int DefaultOutlineMinAreaPerMille = 2000;

        /// <summary>Default <see cref="OutlineMergeBelowSide"/>.</summary>
        public const int DefaultOutlineMergeBelowSide = 32;

        /// <summary>Default <see cref="DarkDetailMinAreaPerMille"/>: a quarter of a cell.</summary>
        public const int DefaultDarkDetailMinAreaPerMille = 250;

        /// <summary>Default <see cref="MinSlotCount"/>: the fewest Slots a shipped level has (D60).</summary>
        public const int DefaultMinSlotCount = 3;

        /// <summary>Default <see cref="TryLimit"/>.</summary>
        public const int DefaultTryLimit = 24;

        /// <summary>Default <see cref="MeasureSeeds"/>: the difficulty measure's own default.</summary>
        public const int DefaultMeasureSeeds = 20;

        /// <summary>Default <see cref="ConfirmSeeds"/> (D60).</summary>
        public const int DefaultConfirmSeeds = 50;

        /// <summary>Default <see cref="PreviewCellPixels"/>.</summary>
        public const int DefaultPreviewCellPixels = 12;

        /// <summary>Default <see cref="PreviewGapPixels"/>.</summary>
        public const int DefaultPreviewGapPixels = 1;

        /// <summary>Default <see cref="ThumbnailMaxPixels"/>.</summary>
        public const int DefaultThumbnailMaxPixels = 128;

        /// <summary>Default <see cref="PreviewBackgroundHex"/>: the board panel colour.</summary>
        public const string DefaultPreviewBackgroundHex = "#3B3F6B";

        /// <summary>Tiers, and so entries of every per-tier array.</summary>
        public const int TierCount = 3;

        private const int PerMille = 1000;
        private const int MaxAlpha = 255;
        private const int MaxPercent = 100;
        private const int MaxBoardSide = 64;
        private const double MaxOkLabDistance = 1.0;
        private const int MaxRestarts = 20;
        private const int MaxIterations = 1000;
        private const int MaxIslandSize = 50;
        private const int MaxSeedsPerProfile = 20;
        private const int MaxTryLimit = 200;
        private const int MaxMeasureSeeds = 100;
        private const int MaxPreviewPixels = 64;
        private const int MinThumbnailPixels = 16;
        private const int MaxThumbnailPixels = 1024;
        private const int MaxColorCount = 16;
        private const int MinClusterSamples = 64;
        private const int MaxClusterSamples = 4000000;
        private const int MaxLinkCount = 20;
        private const int MaxOutlinePerMille = 100000;

        private readonly int[] trayCounts;
        private readonly int[] slotCounts;
        private readonly int[] bandMinPercent;
        private readonly int[] bandMaxPercent;

        /// <summary>The defaults.</summary>
        public static ImageToLevelSettings Default { get; } = new ImageToLevelSettings(new ImageToLevelSettingsValues());

        /// <summary>See <see cref="ImageToLevelSettingsValues.alphaThreshold"/>.</summary>
        public int AlphaThreshold { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.cropToSubject"/>.</summary>
        public bool CropToSubject { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.coverageThresholdPerMille"/>.</summary>
        public int CoverageThresholdPerMille { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.edgeColorTolerance"/>.</summary>
        public double EdgeColorTolerance { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.minEdgeDominancePerMille"/>.</summary>
        public int MinEdgeDominancePerMille { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.kMeansSeed"/>.</summary>
        public int KMeansSeed { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.kMeansRestarts"/>.</summary>
        public int KMeansRestarts { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.kMeansMaxIterations"/>.</summary>
        public int KMeansMaxIterations { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.minIslandSize"/>.</summary>
        public int MinIslandSize { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.maxNoisePerMille"/>.</summary>
        public int MaxNoisePerMille { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.minClusterDistance"/>.</summary>
        public double MinClusterDistance { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.minForegroundCells"/>.</summary>
        public int MinForegroundCells { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.roundingMinColorCells"/>.</summary>
        public int RoundingMinColorCells { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.subjectEatenWarnPerMille"/>.</summary>
        public int SubjectEatenWarnPerMille { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.boardMinSide"/>.</summary>
        public int BoardMinSide { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.boardMaxSide"/>.</summary>
        public int BoardMaxSide { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.defaultLongSide"/>.</summary>
        public int DefaultLongSide { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.colorCountMin"/>.</summary>
        public int ColorCountMin { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.colorCountMax"/>.</summary>
        public int ColorCountMax { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.defaultColorMin"/>.</summary>
        public int DefaultColorMin { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.defaultColorMax"/>.</summary>
        public int DefaultColorMax { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.queueColumnCount"/>.</summary>
        public int QueueColumnCount { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.queueSeedStart"/>.</summary>
        public int QueueSeedStart { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.seedsPerProfile"/>.</summary>
        public int SeedsPerProfile { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.tryLimit"/>.</summary>
        public int TryLimit { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.measureSeeds"/>.</summary>
        public int MeasureSeeds { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.confirmSeeds"/>.</summary>
        public int ConfirmSeeds { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.backgroundExactTolerance"/>.</summary>
        public double BackgroundExactTolerance { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.maxMappingDistance"/>.</summary>
        public double MaxMappingDistance { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.preferredDarkEntries"/>.</summary>
        public IReadOnlyList<string> PreferredDarkEntries { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.panelExclusionDistance"/>.</summary>
        public double PanelExclusionDistance { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.clusterSampleLimit"/>.</summary>
        public int ClusterSampleLimit { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.darkLightnessMax"/>.</summary>
        public double DarkLightnessMax { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.outlineMaxThicknessPerMille"/>.</summary>
        public int OutlineMaxThicknessPerMille { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.outlineMinAreaPerMille"/>.</summary>
        public int OutlineMinAreaPerMille { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.outlineMergeBelowSide"/>.</summary>
        public int OutlineMergeBelowSide { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.darkDetailMinAreaPerMille"/>.</summary>
        public int DarkDetailMinAreaPerMille { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.minSlotCount"/>.</summary>
        public int MinSlotCount { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.hiddenPercentSteps"/>.</summary>
        public IReadOnlyList<int> HiddenPercentSteps { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.linkCountSteps"/>.</summary>
        public IReadOnlyList<int> LinkCountSteps { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.previewCellPixels"/>.</summary>
        public int PreviewCellPixels { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.previewGapPixels"/>.</summary>
        public int PreviewGapPixels { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.thumbnailMaxPixels"/>.</summary>
        public int ThumbnailMaxPixels { get; }

        /// <summary>See <see cref="ImageToLevelSettingsValues.previewBackgroundHex"/>.</summary>
        public string PreviewBackgroundHex { get; }

        /// <summary>Every problem in the values, by field name; empty when the settings can run.</summary>
        public IReadOnlyList<string> Errors { get; }

        /// <summary>True when <see cref="Errors"/> is empty.</summary>
        public bool IsValid => Errors.Count == 0;

        /// <summary>Snapshots <paramref name="values"/> (arrays copied) and validates them; never throws for bad values.</summary>
        public ImageToLevelSettings(ImageToLevelSettingsValues values)
        {
            if (values == null)
            {
                throw new ArgumentNullException(nameof(values));
            }

            AlphaThreshold = values.alphaThreshold;
            CropToSubject = values.cropToSubject;
            CoverageThresholdPerMille = values.coverageThresholdPerMille;
            EdgeColorTolerance = values.edgeColorTolerance;
            MinEdgeDominancePerMille = values.minEdgeDominancePerMille;
            KMeansSeed = values.kMeansSeed;
            KMeansRestarts = values.kMeansRestarts;
            KMeansMaxIterations = values.kMeansMaxIterations;
            MinIslandSize = values.minIslandSize;
            MaxNoisePerMille = values.maxNoisePerMille;
            MinClusterDistance = values.minClusterDistance;
            MinForegroundCells = values.minForegroundCells;
            RoundingMinColorCells = values.roundingMinColorCells;
            SubjectEatenWarnPerMille = values.subjectEatenWarnPerMille;
            BoardMinSide = values.boardMinSide;
            BoardMaxSide = values.boardMaxSide;
            DefaultLongSide = values.defaultLongSide;
            ColorCountMin = values.colorCountMin;
            ColorCountMax = values.colorCountMax;
            DefaultColorMin = values.defaultColorMin;
            DefaultColorMax = values.defaultColorMax;
            QueueColumnCount = values.queueColumnCount;
            trayCounts = Copy(values.trayCounts);
            slotCounts = Copy(values.slotCounts);
            bandMinPercent = Copy(values.bandMinPercent);
            bandMaxPercent = Copy(values.bandMaxPercent);
            QueueSeedStart = values.queueSeedStart;
            SeedsPerProfile = values.seedsPerProfile;
            TryLimit = values.tryLimit;
            MeasureSeeds = values.measureSeeds;
            ConfirmSeeds = values.confirmSeeds;
            BackgroundExactTolerance = values.backgroundExactTolerance;
            MaxMappingDistance = values.maxMappingDistance;
            PreferredDarkEntries = Array.AsReadOnly(values.preferredDarkEntries == null ? new string[0] : (string[])values.preferredDarkEntries.Clone());
            PanelExclusionDistance = values.panelExclusionDistance;
            ClusterSampleLimit = values.clusterSampleLimit;
            DarkLightnessMax = values.darkLightnessMax;
            OutlineMaxThicknessPerMille = values.outlineMaxThicknessPerMille;
            OutlineMinAreaPerMille = values.outlineMinAreaPerMille;
            OutlineMergeBelowSide = values.outlineMergeBelowSide;
            DarkDetailMinAreaPerMille = values.darkDetailMinAreaPerMille;
            MinSlotCount = values.minSlotCount;
            HiddenPercentSteps = Array.AsReadOnly(Copy(values.hiddenPercentSteps));
            LinkCountSteps = Array.AsReadOnly(Copy(values.linkCountSteps));
            PreviewCellPixels = values.previewCellPixels;
            PreviewGapPixels = values.previewGapPixels;
            ThumbnailMaxPixels = values.thumbnailMaxPixels;
            PreviewBackgroundHex = values.previewBackgroundHex;
            Errors = Validate().AsReadOnly();
        }

        /// <summary>Tray count of a level built for <paramref name="tier"/>.</summary>
        public int TrayCount(TargetTier tier) => trayCounts[(int)tier];

        /// <summary>Slot count of a level built for <paramref name="tier"/>.</summary>
        public int SlotCount(TargetTier tier) => slotCounts[(int)tier];

        /// <summary>Lowest mistake-loss percent inside <paramref name="tier"/>'s band.</summary>
        public int BandMin(TargetTier tier) => bandMinPercent[(int)tier];

        /// <summary>Highest mistake-loss percent inside <paramref name="tier"/>'s band.</summary>
        public int BandMax(TargetTier tier) => bandMaxPercent[(int)tier];

        /// <summary>
        /// Names of the public fields where <paramref name="a"/> and <paramref name="b"/>
        /// differ (arrays compared element by element), in declaration order. The
        /// Apply Defaults command lists these before it saves anything.
        /// </summary>
        public static IReadOnlyList<string> Differences(ImageToLevelSettingsValues a, ImageToLevelSettingsValues b)
        {
            if (a == null || b == null)
            {
                throw new ArgumentNullException(a == null ? nameof(a) : nameof(b));
            }

            var names = new List<string>();
            foreach (var field in typeof(ImageToLevelSettingsValues).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (!ValueEquals(field.GetValue(a), field.GetValue(b)))
                {
                    names.Add(field.Name);
                }
            }

            return names.AsReadOnly();
        }

        private static bool ValueEquals(object x, object y)
        {
            if (x is IList listX && y is IList listY)
            {
                if (listX.Count != listY.Count)
                {
                    return false;
                }

                for (var i = 0; i < listX.Count; i++)
                {
                    if (!Equals(listX[i], listY[i]))
                    {
                        return false;
                    }
                }

                return true;
            }

            return Equals(x, y);
        }

        private static int[] Copy(int[] values) => values == null ? new int[0] : (int[])values.Clone();

        private List<string> Validate()
        {
            var errors = new List<string>();
            void Range(string name, double value, double min, double max)
            {
                if (double.IsNaN(value) || value < min || value > max)
                {
                    errors.Add(string.Format(CultureInfo.InvariantCulture, "{0} must be {1}..{2}, got {3}.", name, min, max, value));
                }
            }

            Range("alphaThreshold", AlphaThreshold, 1, MaxAlpha);
            Range("coverageThresholdPerMille", CoverageThresholdPerMille, 1, PerMille);
            Range("edgeColorTolerance", EdgeColorTolerance, 0.01, MaxOkLabDistance);
            Range("minEdgeDominancePerMille", MinEdgeDominancePerMille, 1, PerMille);
            Range("kMeansRestarts", KMeansRestarts, 1, MaxRestarts);
            Range("kMeansMaxIterations", KMeansMaxIterations, 1, MaxIterations);
            Range("minIslandSize", MinIslandSize, 2, MaxIslandSize);
            Range("maxNoisePerMille", MaxNoisePerMille, 0, PerMille);
            Range("minClusterDistance", MinClusterDistance, 0.01, MaxOkLabDistance);
            Range("boardMinSide", BoardMinSide, 1, MaxBoardSide);
            Range("boardMaxSide", BoardMaxSide, BoardMinSide, MaxBoardSide);
            Range("minForegroundCells", MinForegroundCells, LevelValidator.AmmoUnit, BoardMaxSide * BoardMaxSide);
            Range("roundingMinColorCells", RoundingMinColorCells, LevelValidator.AmmoUnit, BoardMaxSide * BoardMaxSide);
            if (RoundingMinColorCells % LevelValidator.AmmoUnit != 0)
            {
                errors.Add($"roundingMinColorCells must be a multiple of {LevelValidator.AmmoUnit}, got {RoundingMinColorCells}.");
            }

            Range("subjectEatenWarnPerMille", SubjectEatenWarnPerMille, 0, PerMille);
            Range("backgroundExactTolerance", BackgroundExactTolerance, 0, EdgeColorTolerance);
            Range("maxMappingDistance", MaxMappingDistance, 0.01, MaxOkLabDistance);
            Range("panelExclusionDistance", PanelExclusionDistance, 0, MaxOkLabDistance);
            Range("clusterSampleLimit", ClusterSampleLimit, MinClusterSamples, MaxClusterSamples);
            Range("darkLightnessMax", DarkLightnessMax, 0, MaxOkLabDistance);
            Range("outlineMaxThicknessPerMille", OutlineMaxThicknessPerMille, 0, MaxOutlinePerMille);
            Range("outlineMinAreaPerMille", OutlineMinAreaPerMille, 0, MaxOutlinePerMille);
            Range("outlineMergeBelowSide", OutlineMergeBelowSide, 0, MaxBoardSide + 1);
            Range("darkDetailMinAreaPerMille", DarkDetailMinAreaPerMille, 1, PerMille);
            Range("minSlotCount", MinSlotCount, LevelValidator.MinSlotCount, LevelValidator.MaxSlotCount);
            Steps("hiddenPercentSteps", HiddenPercentSteps, MaxPercent);
            Steps("linkCountSteps", LinkCountSteps, MaxLinkCount);

            void Steps(string name, IReadOnlyList<int> steps, int max)
            {
                if (steps.Count == 0)
                {
                    errors.Add($"{name} needs at least one entry.");
                }

                for (var i = 0; i < steps.Count; i++)
                {
                    if (steps[i] < 0 || steps[i] > max || (i > 0 && steps[i] <= steps[i - 1]))
                    {
                        errors.Add(string.Format(CultureInfo.InvariantCulture, "{0} must rise strictly within 0..{1}, got {2} at entry {3}.", name, max, steps[i], i));
                    }
                }
            }
            Range("defaultLongSide", DefaultLongSide, BoardMinSide, BoardMaxSide);
            Range("colorCountMin", ColorCountMin, 1, ColorCountMax);
            Range("colorCountMax", ColorCountMax, ColorCountMin, MaxColorCount);
            Range("defaultColorMin", DefaultColorMin, ColorCountMin, DefaultColorMax);
            Range("defaultColorMax", DefaultColorMax, DefaultColorMin, ColorCountMax);
            Range("queueColumnCount", QueueColumnCount, QueueLayout.MinColumnCount, QueueLayout.MaxColumnCount);
            Range("seedsPerProfile", SeedsPerProfile, 1, MaxSeedsPerProfile);
            Range("tryLimit", TryLimit, 1, MaxTryLimit);
            Range("measureSeeds", MeasureSeeds, 1, MaxMeasureSeeds);
            Range("confirmSeeds", ConfirmSeeds, 0, MaxMeasureSeeds);
            Range("previewCellPixels", PreviewCellPixels, 2, MaxPreviewPixels);
            Range("previewGapPixels", PreviewGapPixels, 0, PreviewCellPixels - 1);
            Range("thumbnailMaxPixels", ThumbnailMaxPixels, MinThumbnailPixels, MaxThumbnailPixels);
            if (!ColorSpace.TryParseHex(PreviewBackgroundHex, out _, out _, out _))
            {
                errors.Add($"previewBackgroundHex must be #RRGGBB, got '{PreviewBackgroundHex}'.");
            }

            foreach (var (name, array) in new[] { ("trayCounts", trayCounts), ("slotCounts", slotCounts), ("bandMinPercent", bandMinPercent), ("bandMaxPercent", bandMaxPercent) })
            {
                if (array.Length != TierCount)
                {
                    errors.Add($"{name} needs {TierCount} entries (Normal, Hard, Very Hard), got {array.Length}.");
                }
            }

            if (errors.Count > 0)
            {
                return errors;
            }

            foreach (TargetTier tier in Enum.GetValues(typeof(TargetTier)))
            {
                var t = (int)tier;
                Range("trayCounts[" + tier + "]", trayCounts[t], LevelValidator.MinTrayCount, LevelValidator.MaxTrayCount);
                Range("slotCounts[" + tier + "]", slotCounts[t], LevelValidator.MinSlotCount, trayCounts[t]);
                Range("bandMinPercent[" + tier + "]", bandMinPercent[t], 0, MaxPercent);
                Range("bandMaxPercent[" + tier + "]", bandMaxPercent[t], bandMinPercent[t], MaxPercent);
            }

            return errors;
        }
    }
}
