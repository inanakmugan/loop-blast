using LoopBlast.Core;
using LoopBlast.ImageToLevel;
using LoopBlast.Simulation;
using LoopBlast.Solver;
using NUnit.Framework;
using static LoopBlast.Tests.ImageToLevel.ImageToLevelTestSupport;

namespace LoopBlast.Tests.ImageToLevel
{
    /// <summary>A small conversion from pixels to a level that validates and that the Lookahead policy wins (D60 Playable).</summary>
    public sealed class ImageToLevelEndToEndTests
    {
        [TestCase(true)]
        [TestCase(false)]
        public void Convert_Badge_ValidAndPlayable(bool transparent)
        {
            var image = transparent ? Badge() : BadgeOnWhite();
            var loop = new PlayabilityLoop(image, "badge.png", Options(), FastLoopSettings(), Master, new RoundRobinQueueBuilder(), SimConfigData.Default);

            var result = loop.RunToEnd();

            Assert.IsNotNull(result.Level, ShowcaseReport.VerdictLine(result));
            CollectionAssert.IsEmpty(LevelValidator.Validate(result.Level));
            // Long side 12; the transparent badge is cropped to its subject (36x46 pixels), so its Board is 10x12.
            Assert.AreEqual(transparent ? (10, 12) : (12, 12), (result.Level.Board.Width, result.Level.Board.Height));
            var play = LevelSolver.Playable(result.Level, SimConfigData.Default, new LookaheadPolicy(result.Level, SimConfigData.Default));
            Assert.AreEqual(PlayOutcome.Won, play.Outcome);
            Assert.IsTrue(play.HitDemandMatches);
            Assert.AreEqual(3, result.Level.Palette.Count);
            Assert.AreEqual(5, result.Level.TrayCount);
            Assert.AreEqual(5, result.Level.SlotCount);
        }

        [Test]
        public void Convert_SameImageTwice_IdenticalReport()
        {
            string Report()
            {
                var loop = new PlayabilityLoop(BadgeOnWhite(), "badge.png", Options(), FastLoopSettings(), Master, new RoundRobinQueueBuilder(), SimConfigData.Default);
                var result = loop.RunToEnd();
                return ShowcaseReport.Markdown("folder", Options(), FastLoopSettings(), new[] { new ShowcaseEntry("badge.png", 48, 48, result) }, false);
            }

            Assert.AreEqual(Report(), Report());
        }

        [Test]
        public void Convert_HardTier_UsesTheHardSlotCount()
        {
            var loop = new PlayabilityLoop(Badge(), "badge.png", Options(tier: TargetTier.Hard), FastLoopSettings(), Master, new RoundRobinQueueBuilder(), SimConfigData.Default);

            var result = loop.RunToEnd();

            Assert.AreEqual(4, result.SlotCount);
            Assert.AreEqual(4, result.Tries[0].Level.SlotCount);
        }
    }
}
