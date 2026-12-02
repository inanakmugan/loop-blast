using System;
using System.Collections.Generic;
using System.Globalization;

namespace LoopBlast.EditorTools.Testing
{
    /// <summary>
    /// One failed or inconclusive test of a run (Loop Blast > Dev > Run Tests And Save Results). Public fields: it is
    /// kept in SessionState as JSON between domain reloads.
    /// </summary>
    [Serializable]
    public sealed class TestFailure
    {
        /// <summary>The test's full name.</summary>
        public string fullName;

        /// <summary>"Failed" or "Inconclusive".</summary>
        public string status;

        /// <summary>The result's message.</summary>
        public string message;

        /// <summary>The result's stack trace.</summary>
        public string stackTrace;
    }

    /// <summary>
    /// What is known about one mode's run: its counts and failures, or why it did not run or did not finish. Public
    /// fields: kept in SessionState as JSON between domain reloads.
    /// </summary>
    [Serializable]
    public sealed class ModeResult
    {
        /// <summary>"Edit Mode" or "Play Mode".</summary>
        public string mode;

        /// <summary>Whether the run started; when false, <see cref="notRunReason"/> says why.</summary>
        public bool hasRun;

        /// <summary>Why the mode could not run.</summary>
        public string notRunReason;

        /// <summary>Whether the run reached its end; when false, <see cref="unfinishedReason"/> says why and the counts are partial.</summary>
        public bool isFinished;

        /// <summary>Why the run did not finish.</summary>
        public string unfinishedReason;

        /// <summary>Passed tests.</summary>
        public int passed;

        /// <summary>Failed tests.</summary>
        public int failed;

        /// <summary>Skipped tests.</summary>
        public int skipped;

        /// <summary>Inconclusive tests.</summary>
        public int inconclusive;

        /// <summary>The run's duration in seconds.</summary>
        public double durationSeconds;

        /// <summary>Every failed or inconclusive test.</summary>
        public List<TestFailure> failures = new List<TestFailure>();

        /// <summary>Passed, failed, skipped and inconclusive together.</summary>
        public int Total => passed + failed + skipped + inconclusive;

        /// <summary>A mode that could not run, and why.</summary>
        public static ModeResult NotRun(string mode, string reason) => new ModeResult { mode = mode, hasRun = false, notRunReason = reason };
    }

    /// <summary>
    /// The text of Claude outputs/tests.txt (Module 41 review tooling): the date and time; per mode the total, passed,
    /// failed, skipped and inconclusive counts and the duration, or why it did not run or finish; then every failed or
    /// inconclusive test with its full name, its message and the first lines of its stack trace. Pure text.
    /// </summary>
    public static class TestResultsText
    {
        /// <summary>The date and time format of the first line.</summary>
        public const string TimeFormat = "yyyy-MM-dd HH:mm:ss";

        /// <summary>How many lines of each stack trace the file keeps.</summary>
        public const int StackTraceLines = 5;

        private const string Indent = "    ";

        /// <summary>Every line of tests.txt, in order.</summary>
        public static IReadOnlyList<string> Lines(DateTime time, IReadOnlyList<ModeResult> modes)
        {
            if (modes == null)
            {
                throw new ArgumentNullException(nameof(modes));
            }

            var lines = new List<string> { "Test run: " + time.ToString(TimeFormat, CultureInfo.InvariantCulture), string.Empty };
            foreach (var mode in modes)
            {
                lines.Add(SummaryLine(mode));
                if (mode.hasRun && !mode.isFinished)
                {
                    lines.Add(Indent + "The " + mode.mode + " run did not finish: " + mode.unfinishedReason + " The counts are what had run.");
                }
            }

            foreach (var mode in modes)
            {
                if (mode.failures == null || mode.failures.Count == 0)
                {
                    continue;
                }

                lines.Add(string.Empty);
                lines.Add(mode.mode + " failures (" + mode.failures.Count.ToString(CultureInfo.InvariantCulture) + "):");
                foreach (var failure in mode.failures)
                {
                    lines.AddRange(FailureLines(failure));
                }
            }

            return lines;
        }

        /// <summary>
        /// "Edit Mode: 3974 total, 3974 passed, 0 failed, 0 skipped, 0 inconclusive, 41.2 s", or
        /// "Play Mode: did not run (reason)".
        /// </summary>
        public static string SummaryLine(ModeResult mode)
        {
            if (!mode.hasRun)
            {
                return mode.mode + ": did not run (" + mode.notRunReason + ")";
            }

            return string.Format(CultureInfo.InvariantCulture, "{0}: {1} total, {2} passed, {3} failed, {4} skipped, {5} inconclusive, {6:0.0} s{7}",
                mode.mode, mode.Total, mode.passed, mode.failed, mode.skipped, mode.inconclusive, mode.durationSeconds,
                mode.isFinished ? string.Empty : " (did not finish)");
        }

        /// <summary>One failure: its status and full name, the message, then the first stack trace lines, indented.</summary>
        public static IReadOnlyList<string> FailureLines(TestFailure failure)
        {
            var lines = new List<string> { "- " + failure.status + ": " + failure.fullName };
            foreach (var line in SplitLines(failure.message, int.MaxValue))
            {
                lines.Add(Indent + line);
            }

            foreach (var line in SplitLines(failure.stackTrace, StackTraceLines))
            {
                lines.Add(Indent + Indent + line);
            }

            return lines;
        }

        private static IEnumerable<string> SplitLines(string text, int max)
        {
            if (string.IsNullOrEmpty(text))
            {
                yield break;
            }

            var count = 0;
            foreach (var raw in text.Replace("\r\n", "\n").Split('\n'))
            {
                var line = raw.TrimEnd();
                if (line.Length == 0)
                {
                    continue;
                }

                if (count++ >= max)
                {
                    yield break;
                }

                yield return line;
            }
        }
    }
}
