using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    // Module 24: the FPS readout math. Blocks of 0.5 s give the average; the worst frame is taken over the
    // last 4 blocks (2 s). Frame times are powers of two so the sums are exact.
    public sealed class FrameStatsTests
    {
        private const double Block = 0.5;
        private const int WorstBlocks = 4;
        private const double Frame = 1.0 / 64.0;

        private static FrameStats Stats() => new FrameStats(Block, WorstBlocks);

        // Adds frames of frameSeconds until a block completes; returns how many frames that took.
        private static int AddBlock(FrameStats stats, double frameSeconds)
        {
            var frames = 0;
            do
            {
                frames++;
            }
            while (!stats.Add(frameSeconds));

            return frames;
        }

        [Test]
        public void Add_BeforeBlockFull_NoValue()
        {
            var stats = Stats();

            for (var i = 0; i < 31; i++)
            {
                Assert.IsFalse(stats.Add(Frame), $"frame {i}: 31/64 s is under the block");
            }

            Assert.AreEqual(0f, stats.AverageFps);
            Assert.AreEqual(0f, stats.WorstMs);
        }

        [Test]
        public void Add_SteadyFrames_AverageFpsOncePerBlock()
        {
            var stats = Stats();

            var frames = AddBlock(stats, Frame);

            Assert.AreEqual(32, frames, "the 32nd frame of 1/64 s completes 0.5 s");
            Assert.AreEqual(64f, stats.AverageFps, 1e-4f);
            Assert.AreEqual(1000f / 64f, stats.WorstMs, 1e-4f);
        }

        [Test]
        public void Add_SpikeFrame_WorstMsReportedAndAverageIncludesIt()
        {
            var stats = Stats();

            stats.Add(0.125);
            var frames = 1 + AddBlock(stats, Frame);

            Assert.AreEqual(25, frames, "0.125 s plus 24 frames of 1/64 s");
            Assert.AreEqual(125f, stats.WorstMs, 1e-3f);
            Assert.AreEqual(50f, stats.AverageFps, 1e-3f);
        }

        [Test]
        public void Add_SpikeOlderThanWorstWindow_Dropped()
        {
            var stats = Stats();
            stats.Add(0.125);
            AddBlock(stats, Frame);

            for (var i = 0; i < WorstBlocks - 1; i++)
            {
                AddBlock(stats, Frame);
                Assert.AreEqual(125f, stats.WorstMs, 1e-3f, $"block {i + 2}: the spike is within the last 2 s");
            }

            AddBlock(stats, Frame);

            Assert.AreEqual(1000f / 64f, stats.WorstMs, 1e-4f, "five blocks later the spike block has left the window");
        }

        [Test]
        public void Add_OneFrameLongerThanBlock_PublishesOnce()
        {
            var stats = Stats();

            Assert.IsTrue(stats.Add(1.0));
            Assert.AreEqual(1f, stats.AverageFps, 1e-6f);
            Assert.AreEqual(1000f, stats.WorstMs, 1e-3f);
            Assert.IsFalse(stats.Add(Frame), "the next block starts empty");
        }

        [Test]
        public void Constructor_NonPositiveBlockOrNoBlocks_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new FrameStats(0, WorstBlocks));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new FrameStats(Block, 0));
        }
    }
}
