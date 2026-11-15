using System;
using System.Collections.Generic;
using System.Globalization;

namespace LoopBlast.ImageToLevel
{
    /// <summary>The difficulty tier a conversion aims for (D60 bands).</summary>
    public enum TargetTier
    {
        /// <summary>Normal (blue).</summary>
        Normal = 0,

        /// <summary>Hard (purple).</summary>
        Hard = 1,

        /// <summary>Very Hard (red).</summary>
        VeryHard = 2
    }

    /// <summary>
    /// The owner's choices for one conversion, as the panel shows them: Board
    /// size, colour count range, target tier and the two switches. Thresholds
    /// and limits live in <see cref="ImageToLevelSettings"/>. Immutable.
    /// </summary>
    public sealed class ConversionOptions
    {
        /// <summary>Board cells along the image's longer side; the shorter side follows the aspect.</summary>
        public int LongSide { get; }

        /// <summary>True to use <see cref="Width"/> and <see cref="Height"/> instead of the aspect.</summary>
        public bool OverrideSize { get; }

        /// <summary>Board width when <see cref="OverrideSize"/> is set.</summary>
        public int Width { get; }

        /// <summary>Board height when <see cref="OverrideSize"/> is set.</summary>
        public int Height { get; }

        /// <summary>Fewest colours the loop may try.</summary>
        public int ColorMin { get; }

        /// <summary>Most colours the loop may try; it starts here.</summary>
        public int ColorMax { get; }

        /// <summary>Tier whose band the loop aims for.</summary>
        public TargetTier Tier { get; }

        /// <summary>Map the colours to distinct master palette entries (on by default).</summary>
        public bool UseMasterPalette { get; }

        /// <summary>Remove the background (transparent cells, else a flood fill from the edges).</summary>
        public bool RemoveBackground { get; }

        /// <summary>Keep thin dark outlines instead of merging them into their neighbours on small Boards (off by default).</summary>
        public bool KeepOutlines { get; }

        /// <summary>Creates the options; <see cref="Validate"/> checks them against the settings.</summary>
        public ConversionOptions(
            int longSide,
            int colorMin,
            int colorMax,
            TargetTier tier,
            bool useMasterPalette = true,
            bool removeBackground = true,
            bool overrideSize = false,
            int width = 0,
            int height = 0,
            bool keepOutlines = false)
        {
            LongSide = longSide;
            ColorMin = colorMin;
            ColorMax = colorMax;
            Tier = tier;
            UseMasterPalette = useMasterPalette;
            RemoveBackground = removeBackground;
            OverrideSize = overrideSize;
            Width = width;
            Height = height;
            KeepOutlines = keepOutlines;
        }

        /// <summary>The settings' default size and colour range, Normal tier, both switches on.</summary>
        public static ConversionOptions Defaults(ImageToLevelSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            return new ConversionOptions(settings.DefaultLongSide, settings.DefaultColorMin, settings.DefaultColorMax, TargetTier.Normal);
        }

        /// <summary>Every problem with these options under <paramref name="settings"/>; empty when they can run.</summary>
        public IReadOnlyList<string> Validate(ImageToLevelSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            var errors = new List<string>();
            void Side(string name, int value)
            {
                if (value < settings.BoardMinSide || value > settings.BoardMaxSide)
                {
                    errors.Add(string.Format(CultureInfo.InvariantCulture, "{0} must be {1}..{2}, got {3}.", name, settings.BoardMinSide, settings.BoardMaxSide, value));
                }
            }

            if (OverrideSize)
            {
                Side("Board width", Width);
                Side("Board height", Height);
            }
            else
            {
                Side("Board long side", LongSide);
            }

            if (ColorMin < settings.ColorCountMin || ColorMax > settings.ColorCountMax || ColorMin > ColorMax)
            {
                errors.Add(string.Format(
                    CultureInfo.InvariantCulture, "Colour range must lie in {0}..{1} with min <= max, got {2}..{3}.",
                    settings.ColorCountMin, settings.ColorCountMax, ColorMin, ColorMax));
            }

            if (!Enum.IsDefined(typeof(TargetTier), Tier))
            {
                errors.Add($"Unknown tier {(int)Tier}.");
            }

            return errors;
        }

        /// <summary>One line for reports: size, colours, tier and switches.</summary>
        public string Describe() => string.Format(
            CultureInfo.InvariantCulture,
            "{0}, colours {1}..{2}, tier {3}, master palette {4}, background removal {5}, outlines {6}",
            OverrideSize
                ? string.Format(CultureInfo.InvariantCulture, "Board {0}x{1}", Width, Height)
                : string.Format(CultureInfo.InvariantCulture, "long side {0}", LongSide),
            ColorMin,
            ColorMax,
            TierName(Tier),
            UseMasterPalette ? "on" : "off",
            RemoveBackground ? "on" : "off",
            KeepOutlines ? "kept" : "merged");

        /// <summary>"Normal", "Hard" or "Very Hard".</summary>
        public static string TierName(TargetTier tier) => tier == TargetTier.VeryHard ? "Very Hard" : tier.ToString();
    }
}
