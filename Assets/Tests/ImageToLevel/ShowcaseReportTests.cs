using LoopBlast.ImageToLevel;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.ImageToLevel.ImageToLevelTestSupport;

namespace LoopBlast.Tests.ImageToLevel
{
    public sealed class ShowcaseReportTests
    {
        private static ConversionResult Convert(ImageToLevelSettings settings, RgbaImage image = null) =>
            new PlayabilityLoop(image ?? Badge(), "badge.png", Options(), settings, Master, new RoundRobinQueueBuilder(), SimConfigData.Default).RunToEnd();

        [Test]
        public void Markdown_ConvertedImage_HasPicturesLevelAndTries()
        {
            var settings = FastLoopSettings();
            var text = ShowcaseReport.Markdown("C:/showcase", Options(), settings, new[] { new ShowcaseEntry("badge.png", 48, 48, Convert(settings)) }, false);

            StringAssert.Contains("## Showcase images used", text);
            StringAssert.Contains("- badge.png (48x48)", text);
            StringAssert.Contains("![source](images/img_badge_source.png) ![board](images/img_badge_board.png)", text);
            StringAssert.Contains("- Level: levels/img_badge.json, Board 10x12, 3 colours.", text);
            StringAssert.Contains("- Cells removed by rounding:", text);
            StringAssert.Contains("Trays and Slots per tier (medians of the shipped campaign): Normal 5/5, Hard 5/4, Very Hard 5/4.", text);
            StringAssert.Contains("closer than 0.120 (OKLab) to the board panel colour #3B3F6B are excluded", text);
            StringAssert.Contains("excluded near the panel: navy, black.", text);
            StringAssert.Contains("4 Cells by pixel vote:", text);
            StringAssert.Contains("  - try 1:", text);
            StringAssert.DoesNotContain("\r", text);
        }

        [Test]
        public void Markdown_RefusedImage_ListsReasonsWithNumbers()
        {
            var settings = FastLoopSettings(v => v.minForegroundCells = 1000);
            var text = ShowcaseReport.Markdown("C:/showcase", Options(), settings, new[] { new ShowcaseEntry("badge.png", 48, 48, Convert(settings)) }, false);

            StringAssert.Contains("- Verdict: Refused.", text);
            StringAssert.Contains("REFUSED TooFewForegroundCells:", text);
            StringAssert.Contains("at least 1000 needed", text);
            StringAssert.DoesNotContain("![board]", text);
        }

        [Test]
        public void Markdown_UndecodedFileAndCancel_AreSaid()
        {
            var text = ShowcaseReport.Markdown("C:/showcase", Options(), FastLoopSettings(), new[] { new ShowcaseEntry("broken.png", "not an image") }, true);

            StringAssert.Contains("The run was cancelled", text);
            StringAssert.Contains("Could not decode: not an image", text);
        }

        [Test]
        public void StepLines_NameEveryStep()
        {
            var lines = ShowcaseReport.StepLines(Convert(FastLoopSettings()));

            Assert.AreEqual(8, lines.Count);
            StringAssert.StartsWith("1 Alpha:", lines[0]);
            StringAssert.StartsWith("2 Background (on pixels):", lines[1]);
            Assert.AreEqual("3b Merged before mapping: nothing.", lines[3]);
            StringAssert.StartsWith("6b Small dark colours:", lines[7]);
        }

        [Test]
        public void VerdictLine_Measured_ShowsBothSeedCounts()
        {
            var line = ShowcaseReport.VerdictLine(Convert(FastLoopSettings()));
            StringAssert.Contains("with 2 seeds", line);
            StringAssert.Contains("with 3 seeds", line);
            StringAssert.Contains("Normal band 5-20%", line);
        }
    }
}
