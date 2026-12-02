using System;
using System.Collections.Generic;
using LoopBlast.EditorTools.Testing;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>Module 41 review tooling: the text of tests.txt, from plain results (no real test run).</summary>
    public sealed class TestResultsTextTests
    {
        private static readonly DateTime Time = new DateTime(2026, 12, 3, 9, 15, 0);

        [Test]
        public void Lines_TimeThenOneSummaryPerMode()
        {
            var edit = Mode("Edit Mode", 3970, 0, 4, 0, 41.2);
            var play = Mode("Play Mode", 14, 0, 0, 0, 30);

            var lines = TestResultsText.Lines(Time, new[] { edit, play });

            Assert.AreEqual("Test run: 2026-12-03 09:15:00", lines[0]);
            Assert.AreEqual("Edit Mode: 3974 total, 3970 passed, 0 failed, 4 skipped, 0 inconclusive, 41.2 s", lines[2]);
            Assert.AreEqual("Play Mode: 14 total, 14 passed, 0 failed, 0 skipped, 0 inconclusive, 30.0 s", lines[3]);
            Assert.AreEqual(4, lines.Count, "no failure section when nothing failed");
        }

        [Test]
        public void Lines_Failures_NameMessageAndFirstStackLines()
        {
            var edit = Mode("Edit Mode", 1, 1, 0, 1, 2);
            var trace = string.Join("\n", "at A()", "at B()", "at C()", "at D()", "at E()", "at F()", "at G()");
            edit.failures.Add(new TestFailure { fullName = "LoopBlast.Tests.X.Y", status = "Failed", message = "Expected 1\nBut was 2", stackTrace = trace });
            edit.failures.Add(new TestFailure { fullName = "LoopBlast.Tests.X.Z", status = "Inconclusive", message = "maybe", stackTrace = null });

            var lines = TestResultsText.Lines(Time, new[] { edit });

            CollectionAssert.Contains(lines, "Edit Mode failures (2):");
            CollectionAssert.Contains(lines, "- Failed: LoopBlast.Tests.X.Y");
            CollectionAssert.Contains(lines, "    Expected 1");
            CollectionAssert.Contains(lines, "    But was 2");
            CollectionAssert.Contains(lines, "        at E()");
            CollectionAssert.DoesNotContain(lines, "        at F()", "only the first stack trace lines");
            CollectionAssert.Contains(lines, "- Inconclusive: LoopBlast.Tests.X.Z");
        }

        [Test]
        public void Lines_ModeNotRun_SaysWhy()
        {
            var lines = TestResultsText.Lines(Time, new[] { ModeResult.NotRun("Play Mode", "the scripts have compile errors") });

            CollectionAssert.Contains(lines, "Play Mode: did not run (the scripts have compile errors)");
        }

        [Test]
        public void Lines_Unfinished_PartialCountsAndReason()
        {
            var play = Mode("Play Mode", 5, 0, 0, 0, 3);
            play.isFinished = false;
            play.unfinishedReason = "Play Mode ended before the run reported its end.";

            var lines = TestResultsText.Lines(Time, new[] { play });

            StringAssert.EndsWith("(did not finish)", lines[2]);
            StringAssert.Contains("did not finish: Play Mode ended", lines[3]);
        }

        [Test]
        public void ModeResult_SurvivesJson()
        {
            var edit = Mode("Edit Mode", 2, 1, 0, 0, 1);
            edit.failures.Add(new TestFailure { fullName = "T", status = "Failed", message = "m", stackTrace = "s" });

            var back = UnityEngine.JsonUtility.FromJson<ModeResult>(UnityEngine.JsonUtility.ToJson(edit));

            Assert.AreEqual(3, back.Total);
            Assert.AreEqual("T", back.failures[0].fullName);
        }

        private static ModeResult Mode(string name, int passed, int failed, int skipped, int inconclusive, double seconds) =>
            new ModeResult
            {
                mode = name, hasRun = true, isFinished = true, passed = passed, failed = failed, skipped = skipped, inconclusive = inconclusive,
                durationSeconds = seconds, failures = new List<TestFailure>()
            };
    }
}
