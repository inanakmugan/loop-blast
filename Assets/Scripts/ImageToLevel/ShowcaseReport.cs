using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace LoopBlast.ImageToLevel
{
    /// <summary>One image of a batch run, for the report.</summary>
    public sealed class ShowcaseEntry
    {
        /// <summary>Source file name.</summary>
        public string FileName { get; }

        /// <summary>Source pixels across.</summary>
        public int ImageWidth { get; }

        /// <summary>Source pixels down.</summary>
        public int ImageHeight { get; }

        /// <summary>The conversion; null when the file could not be decoded.</summary>
        public ConversionResult Result { get; }

        /// <summary>Why the file could not be decoded; null otherwise.</summary>
        public string DecodeError { get; }

        /// <summary>An entry for a converted image.</summary>
        public ShowcaseEntry(string fileName, int imageWidth, int imageHeight, ConversionResult result)
        {
            FileName = fileName ?? throw new ArgumentNullException(nameof(fileName));
            ImageWidth = imageWidth;
            ImageHeight = imageHeight;
            Result = result ?? throw new ArgumentNullException(nameof(result));
        }

        /// <summary>An entry for a file that could not be decoded.</summary>
        public ShowcaseEntry(string fileName, string decodeError)
        {
            FileName = fileName ?? throw new ArgumentNullException(nameof(fileName));
            DecodeError = decodeError ?? throw new ArgumentNullException(nameof(decodeError));
        }
    }

    /// <summary>
    /// Text of a conversion for the panel and the showcase report: the numbers
    /// of each pipeline step, the checks and the tries, and the whole
    /// REPORT.md of a batch run. Invariant culture, LF endings, no timestamps
    /// or timings, so the same run gives the same text.
    /// </summary>
    public static class ShowcaseReport
    {
        private const string Newline = "\n";

        /// <summary>One line per pipeline step with its numbers.</summary>
        public static IReadOnlyList<string> StepLines(ConversionResult result)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            var p = result.Prepared;
            var lines = new List<string>
            {
                I($"1 Alpha: {p.Source.Width}x{p.Source.Height} pixels, {p.SourceMask.TransparentCount} transparent{(p.WasCropped ? I($", cropped to {p.Sampled.Width}x{p.Sampled.Height}") : string.Empty)}."),
                I($"2 Background (on pixels): {p.Pixels.Mode}, {p.Pixels.ForegroundCount} foreground pixels of {p.Sampled.Width * p.Sampled.Height}") +
                (p.Pixels.Mode == BackgroundMode.Flood ? I($", edge dominance {CheckResult.Percent(p.Pixels.EdgeDominancePerMille)}") : string.Empty) +
                I($"; Board {p.Size.Width}x{p.Size.Height} (aspect error {CheckResult.Percent(p.Size.AspectErrorPerMille)}), {p.Background.ForegroundCount} foreground cells.")
            };

            var colors = result.BestColors;
            if (colors == null && result.ColorResults.Count > 0)
            {
                colors = result.ColorResults[result.ColorResults.Count - 1];
            }

            if (colors == null)
            {
                return lines.AsReadOnly();
            }

            var c = colors.Clusters;
            lines.Add(I($"3 Palette ({colors.RequestedColors} asked, on {c.PointCount} pixels): {c.Count} clusters, sizes {Join(c.Sizes)}, {c.Iterations} iterations ({c.Stop}), restart {c.WinningRestart + 1}."));
            lines.Add("3b Merged before mapping: " + MergeText(colors) + ".");
            var l = colors.Labels;
            lines.Add(I($"4 Cells by pixel vote: {l.Count} of {l.ClusterCount} clusters kept a cell, cells {Join(l.CellCounts)}. {DarkText(l)}"));
            if (colors.Mapping.Succeeded)
            {
                var mapped = new List<string>();
                for (var i = 0; i < colors.Mapping.Colors.Count; i++)
                {
                    var rule = colors.Mapping.Rules[i] == MappingRule.DarkEntry ? ", dark entry"
                        : colors.Mapping.Rules[i] == MappingRule.PreferredDark ? ", dark: preferred entry"
                        : colors.Mapping.Rules[i] == MappingRule.DarkestAllowed ? ", dark: darkest allowed entry"
                        : string.Empty;
                    mapped.Add(I($"{colors.Mapping.Colors[i].Name} {colors.Mapping.Colors[i].Hex} ({colors.Mapping.Distances[i]:0.000}{rule})"));
                }

                lines.Add((colors.Mapping.UsedMaster ? "5 Master mapping: " : "5 Own colours: ") + string.Join(", ", mapped) +
                          (colors.Mapping.UsedMaster ? I($", total {colors.Mapping.TotalDistance:0.000}; excluded near the panel: {ExcludedText(colors.Mapping)}.") : "."));
            }
            else
            {
                lines.Add("5 Master mapping failed: " + colors.Mapping.Error);
            }

            if (colors.Cleanup != null)
            {
                lines.Add(I($"6 Cleanup: {colors.Cleanup.ChangedCells} cells changed, {colors.Cleanup.IslandsMerged} islands merged, {colors.Cleanup.SpecksRemoved} specks removed, {colors.Cleanup.Passes} passes."));
                lines.Add(I($"6b Small dark colours: {colors.Details.RecolouredCells} cells kept in another colour, {colors.Details.LostCells} lost. Rounding: {RoundingText(colors)}."));
            }

            return lines.AsReadOnly();
        }

        /// <summary>The clusters merged before mapping (same nearest entry, or too far from one), or "nothing".</summary>
        public static string MergeText(ColorCountResult colors)
        {
            if (colors == null)
            {
                throw new ArgumentNullException(nameof(colors));
            }

            if (colors.Merges.Count == 0)
            {
                return "nothing";
            }

            var parts = new List<string>();
            foreach (var merge in colors.Merges)
            {
                parts.Add(merge.Line());
            }

            return string.Join("; ", parts);
        }

        /// <summary>The outline and dark-detail decisions of one labelling, with their numbers.</summary>
        public static string DarkText(LabelResult labels)
        {
            if (labels == null)
            {
                throw new ArgumentNullException(nameof(labels));
            }

            if (labels.DarkPixels == 0)
            {
                return "No dark cluster.";
            }

            return I($"Dark: {labels.DarkPixels} pixels, {CheckResult.Percent(labels.ThinSharePerMille)} thin (runs of at most {labels.ThinRunPixels} pixels); outlines {(labels.OutlinesMerged ? "merged" : "kept")}, {labels.OutlineCells} cells where the outline had the largest area; {labels.DarkDetails} dark details, {labels.DarkDetailsForced} given a cell.");
        }

        /// <summary>The excluded master entries of a mapping, or "none".</summary>
        public static string ExcludedText(MappingResult mapping) =>
            mapping == null || mapping.Excluded.Count == 0 ? "none" : string.Join(", ", mapping.Excluded);

        /// <summary>"red -3, lime merged 7, blue -0"... per colour of the step 5 mapping.</summary>
        public static string RoundingText(ColorCountResult colors)
        {
            if (colors?.Rounding == null)
            {
                return "not run";
            }

            var parts = new List<string>();
            for (var i = 0; i < colors.Rounding.RemovedPerColor.Count; i++)
            {
                var label = colors.Mapping.Succeeded ? colors.Mapping.Colors[i].Name : (i + 1).ToString(CultureInfo.InvariantCulture);
                var text = I($"{label} {colors.Rounding.FinalCounts[i]} cells, {colors.Rounding.RemovedPerColor[i]} removed");
                if (colors.Rounding.MergedPerColor[i] > 0)
                {
                    var into = colors.Rounding.MergedInto[i];
                    var target = into < 0 ? "the background" : colors.Mapping.Succeeded ? colors.Mapping.Colors[into].Name : (into + 1).ToString(CultureInfo.InvariantCulture);
                    text += I($", {colors.Rounding.MergedPerColor[i]} merged into {target} (its nearest neighbouring colour)");
                }

                parts.Add(text);
            }

            return string.Join("; ", parts);
        }

        /// <summary>One line: the verdict with its numbers.</summary>
        public static string VerdictLine(ConversionResult result)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            var tier = ConversionOptions.TierName(result.Options.Tier);
            var band = I($"{tier} band {result.BandMin}-{result.BandMax}%");
            var cancelled = result.Cancelled ? " (cancelled)" : string.Empty;
            switch (result.Verdict)
            {
                case Verdict.Refused:
                    return "Refused" + cancelled + ".";
                case Verdict.NoPlayableTry:
                    return I($"No playable try{cancelled}: the clean Lookahead run lost on every built level ({band}).");
                default:
                    var b = result.Best;
                    var confirmed = result.ConfirmedPercent.HasValue
                        ? I($", {result.ConfirmedPercent}% with {result.ConfirmSeeds} seeds")
                        : I($" (not confirmed with {result.ConfirmSeeds} seeds)");
                    return I($"{(result.Verdict == Verdict.InBand ? "In band" : "Closest")}{cancelled}: mistake loss {b.MistakeLossPercent}% with {result.MeasureSeeds} seeds{confirmed}; {band}; try {b.Number}, {b.BoardColors} colours, {b.Profile} seed {b.Seed}, {b.Shooters} Shooters, Trays {result.TrayCount}, {b.KnobText()}.");
            }
        }

        /// <summary>
        /// REPORT.md of a batch run. Pictures are referenced as
        /// images/&lt;id&gt;_source.png and images/&lt;id&gt;_board.png.
        /// </summary>
        public static string Markdown(
            string sourceFolder, ConversionOptions options, ImageToLevelSettings settings, IReadOnlyList<ShowcaseEntry> entries, bool cancelled)
        {
            if (options == null || settings == null || entries == null)
            {
                throw new ArgumentNullException(options == null ? nameof(options) : settings == null ? nameof(settings) : nameof(entries));
            }

            var text = new StringBuilder();
            Line(text, "# Image to level showcase");
            Line(text, string.Empty);
            Line(text, "Source folder: " + sourceFolder);
            Line(text, string.Empty);
            Line(text, "Settings: " + options.Describe() + ".");
            Line(text, I($"Trays and Slots per tier (medians of the shipped campaign): Normal {settings.TrayCount(TargetTier.Normal)}/{settings.SlotCount(TargetTier.Normal)}, Hard {settings.TrayCount(TargetTier.Hard)}/{settings.SlotCount(TargetTier.Hard)}, Very Hard {settings.TrayCount(TargetTier.VeryHard)}/{settings.SlotCount(TargetTier.VeryHard)}."));
            Line(text, I($"Master entries closer than {settings.PanelExclusionDistance:0.000} (OKLab) to the board panel colour {settings.PreviewBackgroundHex} are excluded; each image lists them in step 5."));
            Line(text, I($"Difficulty: Lookahead mistake-loss rate, search with {settings.MeasureSeeds} seeds, best try confirmed with {settings.ConfirmSeeds}; at most {settings.TryLimit} tries; Slots from the tier's count down to {settings.MinSlotCount}, hidden steps {Join(settings.HiddenPercentSteps)}, linked pair steps {Join(settings.LinkCountSteps)}."));
            if (cancelled)
            {
                Line(text, string.Empty);
                Line(text, "The run was cancelled; images after the last entry were not converted.");
            }

            Line(text, string.Empty);
            Line(text, "## Showcase images used");
            Line(text, string.Empty);
            foreach (var entry in entries)
            {
                Line(text, entry.DecodeError == null ? I($"- {entry.FileName} ({entry.ImageWidth}x{entry.ImageHeight})") : I($"- {entry.FileName} (not decoded)"));
            }

            foreach (var entry in entries)
            {
                Line(text, string.Empty);
                Line(text, "## " + entry.FileName);
                Line(text, string.Empty);
                if (entry.DecodeError != null)
                {
                    Line(text, "Could not decode: " + entry.DecodeError);
                    continue;
                }

                var result = entry.Result;
                var images = OutputPaths.ImagesFolder + "/" + result.Id;
                var board = result.PreviewBoard != null;
                Line(text, I($"![source]({images}{OutputPaths.SourceSuffix})") + (board ? I($" ![board]({images}{OutputPaths.BoardSuffix})") : string.Empty));
                Line(text, string.Empty);
                Line(text, "- Verdict: " + VerdictLine(result));
                if (result.Level != null)
                {
                    Line(text, I($"- Level: {OutputPaths.LevelsFolder}/{result.Id}.json, Board {result.Level.Board.Width}x{result.Level.Board.Height}, {result.Level.Palette.Count} colours."));
                    var used = new List<string>();
                    foreach (var color in result.BestColors.Board.Palette)
                    {
                        used.Add(color.Name + " " + color.Hex);
                    }

                    Line(text, "- Colours: " + string.Join(", ", used) + ".");
                    Line(text, "- Cells removed by rounding: " + RoundingText(result.BestColors) + ".");
                }

                foreach (var warning in result.WarningLines())
                {
                    Line(text, "- " + warning);
                }

                foreach (var refusal in result.RefusalLines())
                {
                    Line(text, "- " + refusal);
                }

                Line(text, "- Steps:");
                foreach (var step in StepLines(result))
                {
                    Line(text, "  - " + step);
                }

                if (result.Tries.Count > 0)
                {
                    Line(text, "- Tries:");
                    foreach (var entryTry in result.Tries)
                    {
                        Line(text, "  - " + entryTry.Line());
                    }
                }
            }

            Line(text, string.Empty);
            Line(text, "## Summary");
            Line(text, string.Empty);
            foreach (var entry in entries)
            {
                Line(text, "- " + entry.FileName + ": " + (entry.DecodeError != null ? "not decoded" : VerdictLine(entry.Result)));
            }

            return text.ToString();
        }

        private static void Line(StringBuilder text, string line) => text.Append(line).Append(Newline);

        private static string Join(IReadOnlyList<int> values)
        {
            var parts = new string[values.Count];
            for (var i = 0; i < values.Count; i++)
            {
                parts[i] = values[i].ToString(CultureInfo.InvariantCulture);
            }

            return string.Join("/", parts);
        }

        private static string I(FormattableString text) => FormattableString.Invariant(text);
    }
}
