using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace LoopBlast.EditorTools.Capture
{
    /// <summary>What one frame cost. A counter Unity did not have is not a number.</summary>
    public readonly struct FrameSample
    {
        /// <summary>A frame's counters.</summary>
        public FrameSample(double milliseconds, double garbageBytes, double drawCalls, double setPassCalls)
        {
            Milliseconds = milliseconds;
            GarbageBytes = garbageBytes;
            DrawCalls = drawCalls;
            SetPassCalls = setPassCalls;
        }

        /// <summary>The player loop's milliseconds, the wait for vSync left out.</summary>
        public double Milliseconds { get; }

        /// <summary>Bytes of managed garbage.</summary>
        public double GarbageBytes { get; }

        /// <summary>Draw calls.</summary>
        public double DrawCalls { get; }

        /// <summary>SetPass calls.</summary>
        public double SetPassCalls { get; }
    }

    /// <summary>One situation of a performance file: its values by name, or the reason it was not measured.</summary>
    public sealed class SituationResult
    {
        private readonly List<string> names = new List<string>();
        private readonly Dictionary<string, double> values = new Dictionary<string, double>(StringComparer.Ordinal);
        private readonly List<string> notes = new List<string>();

        /// <summary>A situation to be filled; <paramref name="failure"/> is null when it was measured.</summary>
        public SituationResult(string name, string failure = null)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Failure = failure;
        }

        /// <summary>The situation, as in the file's section header.</summary>
        public string Name { get; }

        /// <summary>Why it was not measured; null when it was.</summary>
        public string Failure { get; }

        /// <summary>Whether it holds at least one number, so a later run can be compared with it.</summary>
        public bool IsMeasured => Failure == null && values.Count > 0;

        /// <summary>The names of the values, in file order.</summary>
        public IReadOnlyList<string> ValueNames => names;

        /// <summary>Lines that are not compared with an earlier file.</summary>
        public IReadOnlyList<string> Notes => notes;

        /// <summary>The value called <paramref name="name"/>, or not a number when there is none.</summary>
        public double ValueOf(string name) => values.TryGetValue(name, out var value) ? value : double.NaN;

        /// <summary>Adds or replaces a value.</summary>
        internal void Set(string name, double value)
        {
            if (!values.ContainsKey(name))
            {
                names.Add(name);
            }

            values[name] = value;
        }

        /// <summary>Adds a line that is not compared.</summary>
        internal void AddNote(string line) => notes.Add(line);
    }

    /// <summary>A performance file read back: its date and the situations it has numbers for.</summary>
    public sealed class PerformanceFile
    {
        private readonly Dictionary<string, SituationResult> situations = new Dictionary<string, SituationResult>(StringComparer.Ordinal);

        /// <summary>The date line's text; empty when there is none.</summary>
        public string Date { get; internal set; } = string.Empty;

        /// <summary>The measured situation called <paramref name="name"/>, or null when the file has no number for it.</summary>
        public SituationResult Find(string name) => situations.TryGetValue(name, out var result) && result.IsMeasured ? result : null;

        internal void Add(SituationResult situation) => situations[situation.Name] = situation;
    }

    /// <summary>
    /// The text file of Loop Blast > Dev > Measure Performance (Module 54), as pure functions: medians and worst frames,
    /// writing the file, reading an earlier one back and the change against it. Numbers are written with a point whatever
    /// the computer's language is, and compared as they are written, so a file's arithmetic can be checked by hand.
    /// </summary>
    public static class MeasureReport
    {
        /// <summary>Median milliseconds of a frame.</summary>
        public const string MedianTime = "frame time, median, ms";

        /// <summary>Milliseconds of the slowest frame.</summary>
        public const string WorstTime = "frame time, worst, ms";

        /// <summary>Median garbage of a frame.</summary>
        public const string MedianGarbage = "garbage per frame, median, bytes";

        /// <summary>Median draw calls of a frame.</summary>
        public const string MedianDrawCalls = "draw calls, median";

        /// <summary>Median SetPass calls of a frame.</summary>
        public const string MedianSetPassCalls = "SetPass calls, median";

        /// <summary>Median milliseconds of work a whole level build takes.</summary>
        public const string BuildTime = "all frames together, median run, ms";

        /// <summary>Median of the slowest frame of each level build.</summary>
        public const string BuildWorstTime = "slowest frame, median run, ms";

        /// <summary>Median number of frames of a level build.</summary>
        public const string BuildFrames = "frames, median run";

        /// <summary>Median garbage of a whole level build.</summary>
        public const string BuildGarbage = "garbage, median run, bytes";

        /// <summary>What stands in place of a counter this Unity lacks.</summary>
        public const string NotAvailable = "not available";

        /// <summary>How a situation without numbers starts its reason.</summary>
        public const string NotMeasured = "not measured";

        /// <summary>The line of a situation no earlier file has numbers for.</summary>
        public const string NoEarlierFile = "compared with: no earlier file has this situation";

        private const string DatePrefix = "date: ";
        private const string DateFormat = "yyyy-MM-dd HH:mm:ss";
        private const string Separator = ": ";
        private const string NumberFormat = "0.###";
        private const string ChangeFormat = "+0.###;-0.###;0";
        private const string PercentFormat = "+0.#;-0.#;0";
        private const int Decimals = 3;
        private const int PercentDecimals = 1;
        private const double WholePercent = 100.0;

        /// <summary>The middle value, or the mean of the two middle ones; not a number for none or when any is not a number.</summary>
        public static double Median(IReadOnlyList<double> values)
        {
            if (!AreNumbers(values))
            {
                return double.NaN;
            }

            var sorted = new List<double>(values);
            sorted.Sort();
            var middle = sorted.Count / 2;
            return sorted.Count % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2.0;
        }

        /// <summary>The largest value; not a number for none or when any is not a number.</summary>
        public static double Worst(IReadOnlyList<double> values)
        {
            if (!AreNumbers(values))
            {
                return double.NaN;
            }

            var worst = values[0];
            foreach (var value in values)
            {
                worst = Math.Max(worst, value);
            }

            return worst;
        }

        /// <summary>
        /// A situation of ordinary frames: medians and the worst frame over the frames of all <paramref name="runs"/>, and
        /// the lowest and highest median of a single run, which shows how much the numbers differ with nothing changed.
        /// </summary>
        public static SituationResult OfFrames(string name, IReadOnlyList<IReadOnlyList<FrameSample>> runs)
        {
            var all = new List<FrameSample>();
            var runMedians = new List<double>();
            foreach (var run in runs)
            {
                all.AddRange(run);
                runMedians.Add(Median(Column(run, sample => sample.Milliseconds)));
            }

            var result = new SituationResult(name);
            result.AddNote(string.Format(CultureInfo.InvariantCulture, "counted: {0} frames in {1} runs", all.Count, runs.Count));
            result.AddNote(Spread("frame time, lowest and highest run median, ms", runMedians));
            result.Set(MedianTime, Median(Column(all, sample => sample.Milliseconds)));
            result.Set(WorstTime, Worst(Column(all, sample => sample.Milliseconds)));
            result.Set(MedianGarbage, Median(Column(all, sample => sample.GarbageBytes)));
            result.Set(MedianDrawCalls, Median(Column(all, sample => sample.DrawCalls)));
            result.Set(MedianSetPassCalls, Median(Column(all, sample => sample.SetPassCalls)));
            return result;
        }

        /// <summary>
        /// The situation in which a level is built. Its frames are not alike, so each run is added up first and the medians
        /// are taken over the runs.
        /// </summary>
        public static SituationResult OfBuilds(string name, IReadOnlyList<IReadOnlyList<FrameSample>> runs)
        {
            var times = new List<double>();
            var slowest = new List<double>();
            var frames = new List<double>();
            var garbage = new List<double>();
            foreach (var run in runs)
            {
                var milliseconds = Column(run, sample => sample.Milliseconds);
                times.Add(Sum(milliseconds));
                slowest.Add(Worst(milliseconds));
                frames.Add(run.Count);
                garbage.Add(Sum(Column(run, sample => sample.GarbageBytes)));
            }

            var result = new SituationResult(name);
            result.AddNote(string.Format(CultureInfo.InvariantCulture, "counted: {0} runs", runs.Count));
            result.AddNote(Spread("all frames together, lowest and highest run, ms", times));
            result.Set(BuildTime, Median(times));
            result.Set(BuildWorstTime, Median(slowest));
            result.Set(BuildFrames, Median(frames));
            result.Set(BuildGarbage, Median(garbage));
            return result;
        }

        /// <summary>
        /// Whether every situation has numbers. Only then may the file become the latest one; an incomplete file is kept
        /// under its date and never takes the place of a good one.
        /// </summary>
        public static bool IsComplete(IReadOnlyList<SituationResult> situations)
        {
            foreach (var situation in situations)
            {
                if (!situation.IsMeasured)
                {
                    return false;
                }
            }

            return situations.Count > 0;
        }

        /// <summary>
        /// The file: the date, the <paramref name="header"/> lines, then one section per situation. Each section is
        /// compared with the first of <paramref name="earlierFiles"/> (newest first) that has numbers for it, so a file in
        /// which a situation failed does not break the comparison.
        /// </summary>
        public static string Format(DateTime date, IReadOnlyList<string> header, IReadOnlyList<SituationResult> situations,
            IReadOnlyList<PerformanceFile> earlierFiles)
        {
            var text = new StringBuilder();
            text.Append(DatePrefix).Append(date.ToString(DateFormat, CultureInfo.InvariantCulture)).Append('\n');
            foreach (var line in header)
            {
                text.Append(line).Append('\n');
            }

            foreach (var situation in situations)
            {
                text.Append("\n[").Append(situation.Name).Append("]\n");
                if (situation.Failure != null)
                {
                    text.Append(NotMeasured).Append(Separator).Append(situation.Failure).Append('\n');
                    continue;
                }

                var file = FirstWith(situation.Name, earlierFiles);
                text.Append(file == null ? NoEarlierFile : "compared with: the file of " + file.Date).Append('\n');
                foreach (var note in situation.Notes)
                {
                    text.Append(note).Append('\n');
                }

                var earlier = file?.Find(situation.Name);
                foreach (var name in situation.ValueNames)
                {
                    text.Append(name).Append(Separator).Append(Number(situation.ValueOf(name)));
                    text.Append(Change(situation.ValueOf(name), earlier?.ValueOf(name) ?? double.NaN)).Append('\n');
                }
            }

            return text.ToString();
        }

        /// <summary>A file's numbers. Never throws: what cannot be read as a number is left out, so any other text gives an empty file.</summary>
        public static PerformanceFile Read(string text)
        {
            var file = new PerformanceFile();
            SituationResult section = null;
            foreach (var rawLine in (text ?? string.Empty).Split('\n'))
            {
                var line = rawLine.Trim();
                if (line.Length > 2 && line[0] == '[' && line[line.Length - 1] == ']')
                {
                    section = new SituationResult(line.Substring(1, line.Length - 2));
                    file.Add(section);
                    continue;
                }

                if (section == null)
                {
                    if (line.StartsWith(DatePrefix, StringComparison.Ordinal))
                    {
                        file.Date = line.Substring(DatePrefix.Length);
                    }

                    continue;
                }

                var split = line.IndexOf(Separator, StringComparison.Ordinal);
                if (split <= 0)
                {
                    continue;
                }

                // "1.21 (before 1.24, ...)" holds the value; a note such as "3000 frames" or "1.1 to 1.3" does not.
                var value = line.Substring(split + Separator.Length);
                var bracket = value.IndexOf(" (", StringComparison.Ordinal);
                if (TryParse(bracket < 0 ? value : value.Substring(0, bracket), out var number))
                {
                    section.Set(line.Substring(0, split), number);
                }
            }

            return file;
        }

        /// <summary>
        /// The dialog's line for a situation measured both ways, for example "Level 50, standing still: 60 draw calls and
        /// 1.21 ms with the SRP Batcher on, 24 draw calls and 1.05 ms with it off." A level build has no draw calls to
        /// name, only its time.
        /// </summary>
        public static string BatcherLine(string title, SituationResult on, SituationResult off) =>
            $"{title}: {CostText(on)} with the SRP Batcher on, {CostText(off)} with it off.";

        private static string CostText(SituationResult result)
        {
            if (!result.IsMeasured)
            {
                return NotMeasured;
            }

            var buildTime = result.ValueOf(BuildTime);
            return double.IsNaN(buildTime)
                ? $"{Number(result.ValueOf(MedianDrawCalls))} draw calls and {Number(result.ValueOf(MedianTime))} ms"
                : $"{Number(buildTime)} ms";
        }

        private static PerformanceFile FirstWith(string situation, IReadOnlyList<PerformanceFile> files)
        {
            foreach (var file in files)
            {
                if (file.Find(situation) != null)
                {
                    return file;
                }
            }

            return null;
        }

        // " (before 1.24, -0.03, -2.4%)"; nothing when either side has no number, no percent of 0.
        private static string Change(double now, double before)
        {
            if (double.IsNaN(now) || double.IsNaN(before))
            {
                return string.Empty;
            }

            // Rounded first, so that a change too small to show is written as 0 without a sign.
            var change = Math.Round(Math.Round(now, Decimals) - before, Decimals);
            var text = $" (before {Number(before)}, {change.ToString(ChangeFormat, CultureInfo.InvariantCulture)}";
            if (before != 0.0)
            {
                var percent = Math.Round(change / before * WholePercent, PercentDecimals);
                text += $", {percent.ToString(PercentFormat, CultureInfo.InvariantCulture)}%";
            }

            return text + ")";
        }

        private static string Spread(string name, IReadOnlyList<double> values)
        {
            if (!AreNumbers(values))
            {
                return name + Separator + NotAvailable;
            }

            var lowest = values[0];
            foreach (var value in values)
            {
                lowest = Math.Min(lowest, value);
            }

            return $"{name}{Separator}{Number(lowest)} to {Number(Worst(values))}";
        }

        private static string Number(double value) =>
            double.IsNaN(value) ? NotAvailable : value.ToString(NumberFormat, CultureInfo.InvariantCulture);

        private static bool TryParse(string text, out double value) =>
            double.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value);

        private static double Sum(IReadOnlyList<double> values)
        {
            var sum = 0.0;
            foreach (var value in values)
            {
                sum += value;
            }

            return sum;
        }

        private static List<double> Column(IReadOnlyList<FrameSample> samples, Func<FrameSample, double> valueOf)
        {
            var column = new List<double>(samples.Count);
            foreach (var sample in samples)
            {
                column.Add(valueOf(sample));
            }

            return column;
        }

        private static bool AreNumbers(IReadOnlyList<double> values)
        {
            foreach (var value in values)
            {
                if (double.IsNaN(value))
                {
                    return false;
                }
            }

            return values.Count > 0;
        }
    }
}
