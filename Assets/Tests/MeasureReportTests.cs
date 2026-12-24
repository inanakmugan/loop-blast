using System;
using System.Collections.Generic;
using System.Globalization;
using LoopBlast.EditorTools.Capture;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>Module 54: the numbers and the text file of Measure Performance.</summary>
    public sealed class MeasureReportTests
    {
        private const string Situation = "Level 50, standing still, SRP Batcher on";

        private static readonly DateTime Date = new DateTime(2026, 12, 26, 14, 10, 5);
        private static readonly string[] NoHeader = Array.Empty<string>();
        private static readonly PerformanceFile[] NoFiles = Array.Empty<PerformanceFile>();

        // One run of frames that differ only in their time.
        private static IReadOnlyList<FrameSample> Run(params double[] milliseconds)
        {
            var run = new List<FrameSample>();
            foreach (var time in milliseconds)
            {
                run.Add(new FrameSample(time, 1000, 60, 22));
            }

            return run;
        }

        private static SituationResult Frames(string name, params double[] milliseconds) => MeasureReport.OfFrames(name, new[] { Run(milliseconds) });

        private static string Text(SituationResult situation, params PerformanceFile[] earlier) =>
            MeasureReport.Format(Date, NoHeader, new[] { situation }, earlier);

        private static PerformanceFile FileOf(DateTime date, params SituationResult[] situations) =>
            MeasureReport.Read(MeasureReport.Format(date, NoHeader, situations, NoFiles));

        [Test]
        public void Median_OddCount_ReturnsMiddle() => Assert.AreEqual(2.0, MeasureReport.Median(new[] { 9.0, 1.0, 2.0 }));

        [Test]
        public void Median_EvenCount_ReturnsMean() => Assert.AreEqual(2.5, MeasureReport.Median(new[] { 9.0, 1.0, 2.0, 3.0 }));

        [Test]
        public void Median_NoneOrMissing_IsNotANumber()
        {
            Assert.IsNaN(MeasureReport.Median(Array.Empty<double>()));
            Assert.IsNaN(MeasureReport.Median(new[] { 1.0, double.NaN, 2.0 }));
        }

        [Test]
        public void Worst_Frames_ReturnsLargest() => Assert.AreEqual(9.0, MeasureReport.Worst(new[] { 1.0, 9.0, 2.0 }));

        [Test]
        public void OfFrames_SeveralRuns_UsesAllFramesAndShowsTheSpread()
        {
            var result = MeasureReport.OfFrames(Situation, new[] { Run(1, 1, 5), Run(2, 2, 8) });
            Assert.AreEqual(2.0, result.ValueOf(MeasureReport.MedianTime));
            Assert.AreEqual(8.0, result.ValueOf(MeasureReport.WorstTime));
            Assert.AreEqual(60.0, result.ValueOf(MeasureReport.MedianDrawCalls));
            CollectionAssert.Contains(result.Notes, "counted: 6 frames in 2 runs");
            CollectionAssert.Contains(result.Notes, "frame time, lowest and highest run median, ms: 1 to 2");
        }

        [Test]
        public void OfBuilds_SeveralRuns_AddsUpEachRunFirst()
        {
            var result = MeasureReport.OfBuilds("build", new[] { Run(1, 10), Run(2, 20, 2), Run(3, 30) });
            Assert.AreEqual(24.0, result.ValueOf(MeasureReport.BuildTime));
            Assert.AreEqual(20.0, result.ValueOf(MeasureReport.BuildWorstTime));
            Assert.AreEqual(2.0, result.ValueOf(MeasureReport.BuildFrames));
            Assert.AreEqual(2000.0, result.ValueOf(MeasureReport.BuildGarbage));
        }

        [Test]
        public void Format_NoEarlierFile_SaysSo()
        {
            var text = Text(Frames(Situation, 1.25));
            StringAssert.StartsWith("date: 2026-12-26 14:10:05\n", text);
            StringAssert.Contains(MeasureReport.NoEarlierFile, text);
            StringAssert.Contains("frame time, median, ms: 1.25\n", text);
        }

        [Test]
        public void Format_EarlierFile_WritesChange()
        {
            var text = Text(Frames(Situation, 1.21), FileOf(Date.AddDays(-1), Frames(Situation, 1.24)));
            StringAssert.Contains("compared with: the file of 2026-12-25 14:10:05\n", text);
            StringAssert.Contains("frame time, median, ms: 1.21 (before 1.24, -0.03, -2.4%)\n", text);
            StringAssert.Contains("draw calls, median: 60 (before 60, 0, 0%)\n", text);
        }

        [Test]
        public void Format_EarlierValueZero_WritesNoPercent() =>
            StringAssert.Contains("frame time, median, ms: 1.5 (before 0, +1.5)\n",
                Text(Frames(Situation, 1.5), FileOf(Date.AddDays(-1), Frames(Situation, 0))));

        [Test]
        public void Format_NewestFileWithoutTheSituation_ComparesWithTheOneBefore()
        {
            var older = FileOf(Date.AddDays(-2), Frames(Situation, 2));
            var newest = FileOf(Date.AddDays(-1), new SituationResult(Situation, "the Game view lost focus"), Frames("another", 3));
            var text = Text(Frames(Situation, 1), newest, older);
            StringAssert.Contains("compared with: the file of 2026-12-24 14:10:05\n", text);
            StringAssert.Contains("(before 2, -1, -50%)", text);
        }

        [Test]
        public void Format_MissingCounter_SaysNotAvailable()
        {
            var run = new[] { new FrameSample(1, double.NaN, 60, 22) };
            var text = Text(MeasureReport.OfFrames(Situation, new[] { run }));
            StringAssert.Contains(MeasureReport.MedianGarbage + ": not available\n", text);
            StringAssert.Contains(MeasureReport.MedianDrawCalls + ": 60\n", text);
        }

        [Test]
        public void Format_FailedSituation_SaysNotMeasured()
        {
            var text = Text(new SituationResult(Situation, "it timed out"));
            StringAssert.Contains($"[{Situation}]\nnot measured: it timed out\n", text);
        }

        [Test]
        public void Format_LanguageWithDecimalComma_WritesAPoint()
        {
            var before = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
                var text = Text(Frames(Situation, 1.21), FileOf(Date.AddDays(-1), Frames(Situation, 1.24)));
                StringAssert.Contains("1.21 (before 1.24, -0.03, -2.4%)", text);
            }
            finally
            {
                CultureInfo.CurrentCulture = before;
            }
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("[\n]\n: \nnot a file")]
        public void Read_UnreadableFile_ReturnsNoValues(string text) => Assert.IsNull(MeasureReport.Read(text).Find(Situation));

        [Test]
        public void Read_FormattedText_ReturnsSameValues()
        {
            var written = Frames(Situation, 1.234, 5.5, 2.75);
            var read = MeasureReport.Read(Text(written, FileOf(Date, Frames(Situation, 9)))).Find(Situation);
            CollectionAssert.AreEqual(written.ValueNames, read.ValueNames);
            foreach (var name in written.ValueNames)
            {
                Assert.AreEqual(written.ValueOf(name), read.ValueOf(name), name);
            }
        }

        [Test]
        public void IsComplete_OneSituationFailed_IsFalse()
        {
            Assert.IsTrue(MeasureReport.IsComplete(new[] { Frames(Situation, 1) }));
            Assert.IsFalse(MeasureReport.IsComplete(new[] { Frames(Situation, 1), new SituationResult("another", "it timed out") }));
            Assert.IsFalse(MeasureReport.IsComplete(Array.Empty<SituationResult>()));
        }

        [Test]
        public void BatcherLine_BothWays_NamesDrawCallsAndTime()
        {
            var off = MeasureReport.OfFrames("off", new[] { new[] { new FrameSample(1.05, 0, 24, 5) } });
            Assert.AreEqual(
                "Level 50, standing still: 60 draw calls and 1.21 ms with the SRP Batcher on, 24 draw calls and 1.05 ms with it off.",
                MeasureReport.BatcherLine("Level 50, standing still", Frames("on", 1.21), off));
        }

        [Test]
        public void BatcherLine_LevelBuild_NamesOnlyTheTime() =>
            Assert.AreEqual(
                "Level 50, being built: 11 ms with the SRP Batcher on, 22 ms with it off.",
                MeasureReport.BatcherLine("Level 50, being built", MeasureReport.OfBuilds("on", new[] { Run(1, 10) }), MeasureReport.OfBuilds("off", new[] { Run(2, 20) })));

        [Test]
        public void BatcherLine_OneWayFailed_SaysNotMeasured() =>
            StringAssert.EndsWith("not measured with it off.",
                MeasureReport.BatcherLine("Level 50", Frames("on", 1.21), new SituationResult("off", "it timed out")));
    }
}
