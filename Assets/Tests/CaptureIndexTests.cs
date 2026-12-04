using System;
using LoopBlast.EditorTools.Capture;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>Module 41 review tooling: the lines of latest/index.txt.</summary>
    public sealed class CaptureIndexTests
    {
        private static readonly DateTime Time = new DateTime(2026, 12, 2, 18, 30, 5);

        [Test]
        public void Lines_ImagesThenResolutionTimeAndSkipped()
        {
            var saved = new[]
            {
                new CaptureShot("map", CaptureScene.Menu, 11, "The map"),
                new CaptureShot("credits", CaptureScene.Menu, 0, "Credits over Settings")
            };
            var skipped = new[] { new SkippedCapture("shop_coin_pack", "never opened") };

            var lines = CaptureIndex.Lines(saved, skipped, 1080, 1920, Time);

            CollectionAssert.AreEqual(new[]
            {
                "map.png | Menu | level 11 | The map",
                "credits.png | Menu | level - | Credits over Settings",
                string.Empty,
                "Game view: 1080x1920",
                "Captured: 2026-12-02 18:30:05",
                string.Empty,
                "Skipped (1):",
                "- shop_coin_pack: never opened"
            }, lines);
        }

        [Test]
        public void Lines_NothingSkipped_SaysNone()
        {
            var lines = CaptureIndex.Lines(new[] { new CaptureShot("level", CaptureScene.Game, 12, "The level") }, Array.Empty<SkippedCapture>(),
                720, 1280, Time);

            Assert.AreEqual("level.png | Game | level 12 | The level", lines[0]);
            Assert.AreEqual("Skipped: none", lines[lines.Count - 1]);
        }

        [Test]
        public void Lines_NoImages_StillResolutionAndTime()
        {
            var lines = CaptureIndex.Lines(Array.Empty<CaptureShot>(), Array.Empty<SkippedCapture>(), 1, 2, Time);

            CollectionAssert.Contains(lines, "Game view: 1x2");
            CollectionAssert.Contains(lines, "Captured: 2026-12-02 18:30:05");
        }

        // Module 42: the fps option found on and turned off is noted right after the date.
        [Test]
        public void Lines_Notes_FollowTheDate()
        {
            var lines = CaptureIndex.Lines(Array.Empty<CaptureShot>(), Array.Empty<SkippedCapture>(), 1, 2, Time,
                new[] { CaptureIndex.FpsTurnedOffNote });

            var date = new System.Collections.Generic.List<string>(lines).IndexOf("Captured: 2026-12-02 18:30:05");
            Assert.AreEqual(CaptureIndex.FpsTurnedOffNote, lines[date + 1]);
            StringAssert.Contains("fps", CaptureIndex.FpsTurnedOffNote);
        }
    }
}
