using System;
using System.Collections.Generic;
using System.Globalization;

namespace LoopBlast.ImageToLevel
{
    /// <summary>The named checks of step 7 (D68). All but the last are refusals.</summary>
    public enum CheckKind
    {
        /// <summary>Too few cells left after background removal.</summary>
        TooFewForegroundCells,

        /// <summary>The Board edge has no dominant colour, so subject and background cannot be told apart (flood mode).</summary>
        NotSeparable,

        /// <summary>The master palette has fewer usable entries than colours.</summary>
        MasterPaletteTooSmall,

        /// <summary>Two colours are closer than the minimum distance.</summary>
        ColorsTooClose,

        /// <summary>Too many cells sit in tiny islands.</summary>
        TooNoisy,

        /// <summary>Warning: the flood fill removed off-colour pixels, parts of the subject close to the background colour (flood mode).</summary>
        SubjectEatenByBackground
    }

    /// <summary>One check: its measured value next to its threshold. Immutable.</summary>
    public sealed class CheckResult
    {
        private const double PerMilleToPercent = 10.0;

        /// <summary>Which check.</summary>
        public CheckKind Kind { get; }

        /// <summary>The measured value, in the check's unit (cells, per mille, OKLab distance or entries).</summary>
        public double Value { get; }

        /// <summary>The configured threshold, same unit.</summary>
        public double Threshold { get; }

        /// <summary>True when the check passes (a warning that passes is not raised).</summary>
        public bool Passed { get; }

        /// <summary>True for a warning, which never refuses.</summary>
        public bool IsWarning => Kind == CheckKind.SubjectEatenByBackground;

        /// <summary>What was measured and how it compares, one line.</summary>
        public string Text { get; }

        /// <summary>Advice for a failed check or a raised warning; null otherwise.</summary>
        public string Advice { get; }

        internal CheckResult(CheckKind kind, double value, double threshold, bool passed, string text, string advice)
        {
            Kind = kind;
            Value = value;
            Threshold = threshold;
            Passed = passed;
            Text = text;
            Advice = passed ? null : advice;
        }

        /// <summary>"pass", "REFUSED" or "WARNING" and the text.</summary>
        public string Line() => (Passed ? "pass" : IsWarning ? "WARNING" : "REFUSED") + " " + Kind + ": " + Text + (Advice == null ? string.Empty : " " + Advice);

        internal static string Percent(double perMille) => (perMille / PerMilleToPercent).ToString("0.0", CultureInfo.InvariantCulture) + "%";
    }

    /// <summary>
    /// Step 7: the suitability checks. Each reports its value and threshold
    /// whether it passes or not. <see cref="ImageChecks"/> do not depend on the
    /// colour count; <see cref="ColorChecks"/> run per colour count.
    /// </summary>
    public static class SuitabilityCheck
    {
        private const int PerMille = 1000;

        /// <summary>Line advising a cleaner source when the subject touches a background of its own colour.</summary>
        public const string SubjectEatenAdvice =
            "Parts of the subject close to the background colour were removed with it; use a transparent background or outline the subject.";

        /// <summary>
        /// Foreground count, separation (flood mode) and the subject-eaten warning
        /// (flood mode). The warning measures, on pixels, the removed pixels that
        /// are off-colour (<see cref="PixelForeground.OffColourRemovedCount"/>) as a
        /// share of the foreground pixels: true background has the background's
        /// colour, while a subject part merely close to it (a cream stem, an
        /// off-white hull) does not. Gaps between parts of the subject are plain
        /// background and are never counted.
        /// </summary>
        public static List<CheckResult> ImageChecks(BackgroundResult background, PixelForeground pixels, ImageToLevelSettings settings)
        {
            if (background == null || pixels == null || settings == null)
            {
                throw new ArgumentNullException(background == null ? nameof(background) : pixels == null ? nameof(pixels) : nameof(settings));
            }

            var checks = new List<CheckResult>
            {
                new CheckResult(
                    CheckKind.TooFewForegroundCells,
                    background.ForegroundCount,
                    settings.MinForegroundCells,
                    background.ForegroundCount >= settings.MinForegroundCells,
                    Invariant($"{background.ForegroundCount} foreground cells, at least {settings.MinForegroundCells} needed."),
                    "Use a larger Board, turn background removal off, or pick an image with a bigger subject.")
            };

            if (background.Mode != BackgroundMode.Flood)
            {
                return checks;
            }

            checks.Add(new CheckResult(
                CheckKind.NotSeparable,
                background.EdgeDominancePerMille,
                settings.MinEdgeDominancePerMille,
                background.EdgeDominancePerMille >= settings.MinEdgeDominancePerMille,
                Invariant($"{CheckResult.Percent(background.EdgeDominancePerMille)} of the edge cells match the dominant edge colour, at least {CheckResult.Percent(settings.MinEdgeDominancePerMille)} needed."),
                "The image has no plain background; use a transparent background or turn background removal off."));

            var eaten = pixels.OffColourRemovedCount;
            var share = pixels.ForegroundCount == 0
                ? (eaten > 0 ? PerMille : 0)
                : (int)Math.Min(int.MaxValue, (long)eaten * PerMille / pixels.ForegroundCount);
            checks.Add(new CheckResult(
                CheckKind.SubjectEatenByBackground,
                share,
                settings.SubjectEatenWarnPerMille,
                share <= settings.SubjectEatenWarnPerMille,
                Invariant($"{eaten} removed pixels are more than {settings.BackgroundExactTolerance:0.000} from the background colour, {CheckResult.Percent(share)} of the {pixels.ForegroundCount} foreground pixels, warning above {CheckResult.Percent(settings.SubjectEatenWarnPerMille)}."),
                SubjectEatenAdvice));
            return checks;
        }

        /// <summary>
        /// Master palette size (when used), colour distance and noise, for one
        /// colour count. <paramref name="noiseCells"/> is the count of cells in
        /// islands below the minimum size, measured on the palette as clustered
        /// (before shades are merged, which would hide a busy picture's detail);
        /// null skips the noise check.
        /// </summary>
        public static List<CheckResult> ColorChecks(
            LabelResult clusters, MappingResult mapping, int? noiseCells, int foregroundCount, ImageToLevelSettings settings)
        {
            if (clusters == null || mapping == null || settings == null)
            {
                throw new ArgumentNullException(clusters == null ? nameof(clusters) : mapping == null ? nameof(mapping) : nameof(settings));
            }

            var checks = new List<CheckResult>();
            if (mapping.UsedMaster)
            {
                checks.Add(new CheckResult(
                    CheckKind.MasterPaletteTooSmall,
                    mapping.AvailableEntries,
                    clusters.Count,
                    mapping.Succeeded,
                    Invariant($"{mapping.AvailableEntries} usable master entries for {clusters.Count} colours."),
                    "Use fewer colours, lower the panel exclusion distance, or turn the master palette off."));
            }

            var (closest, first, second) = Closest(clusters);
            if (first >= 0)
            {
                var names = mapping.Succeeded
                    ? Invariant($" ({mapping.Colors[first].Name} and {mapping.Colors[second].Name}, mapped {mapping.Colors[first].Lab.Distance(mapping.Colors[second].Lab):0.000} apart)")
                    : string.Empty;
                checks.Add(new CheckResult(
                    CheckKind.ColorsTooClose,
                    closest,
                    settings.MinClusterDistance,
                    closest >= settings.MinClusterDistance,
                    Invariant($"closest colours {first + 1} and {second + 1} are {closest:0.000} apart{names}, at least {settings.MinClusterDistance:0.000} needed."),
                    "Use fewer colours or an image with clearly different colours."));
            }

            if (noiseCells.HasValue)
            {
                var noise = foregroundCount == 0 ? 0 : (int)((long)noiseCells.Value * PerMille / foregroundCount);
                checks.Add(new CheckResult(
                    CheckKind.TooNoisy,
                    noise,
                    settings.MaxNoisePerMille,
                    noise <= settings.MaxNoisePerMille,
                    Invariant($"{noiseCells.Value} cells in islands below {settings.MinIslandSize} cells, {CheckResult.Percent(noise)} of the foreground, at most {CheckResult.Percent(settings.MaxNoisePerMille)} allowed."),
                    "The image is too detailed for this Board; use a simpler illustration, fewer colours or a larger Board."));
            }

            return checks;
        }

        /// <summary>True when any check other than a warning failed.</summary>
        public static bool IsRefused(IEnumerable<CheckResult> checks)
        {
            foreach (var check in checks)
            {
                if (!check.Passed && !check.IsWarning)
                {
                    return true;
                }
            }

            return false;
        }


        private static (double Distance, int First, int Second) Closest(LabelResult clusters)
        {
            var best = double.PositiveInfinity;
            var first = -1;
            var second = -1;
            for (var i = 0; i < clusters.Count; i++)
            {
                for (var j = i + 1; j < clusters.Count; j++)
                {
                    var d = clusters.Centroids[i].Distance(clusters.Centroids[j]);
                    if (d < best)
                    {
                        best = d;
                        first = i;
                        second = j;
                    }
                }
            }

            return (best, first, second);
        }

        private static string Invariant(FormattableString text) => FormattableString.Invariant(text);
    }
}
