using System;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The math behind the development FPS readout (Module 24), free of Unity so
    /// it is tested in Edit Mode. Frames are gathered in blocks of a fixed
    /// length; each completed block publishes its average frame rate, and the
    /// worst frame time is the longest frame of the last few completed blocks.
    /// The readout changes its text only when a block completes, so at most
    /// once per block. Fixed arrays only: adding a frame never allocates.
    /// </summary>
    public sealed class FrameStats
    {
        private readonly double blockSeconds;
        private readonly double[] blockWorst;
        private int filledBlocks;
        private int nextBlock;
        private double blockTime;
        private int blockFrames;
        private double blockMax;

        /// <summary>Average frames per second of the last completed block; 0 before the first.</summary>
        public float AverageFps { get; private set; }

        /// <summary>Longest frame, in milliseconds, of the last completed blocks; 0 before the first.</summary>
        public float WorstMs { get; private set; }

        /// <summary>
        /// Creates the stats for blocks of <paramref name="blockSeconds"/> and a
        /// worst frame taken over the last <paramref name="worstBlocks"/> blocks.
        /// </summary>
        public FrameStats(double blockSeconds, int worstBlocks)
        {
            if (!(blockSeconds > 0))
            {
                throw new ArgumentOutOfRangeException(nameof(blockSeconds), blockSeconds, "The block length must be positive.");
            }

            if (worstBlocks < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(worstBlocks), worstBlocks, "At least one block is needed for the worst frame.");
            }

            this.blockSeconds = blockSeconds;
            blockWorst = new double[worstBlocks];
        }

        /// <summary>
        /// Adds one frame of <paramref name="deltaSeconds"/> (a negative value
        /// counts as 0). Returns true when this frame completed a block, so
        /// <see cref="AverageFps"/> and <see cref="WorstMs"/> hold new values.
        /// A single frame longer than a block completes that block on its own.
        /// </summary>
        public bool Add(double deltaSeconds)
        {
            var delta = deltaSeconds > 0 ? deltaSeconds : 0;
            blockTime += delta;
            blockFrames++;
            if (delta > blockMax)
            {
                blockMax = delta;
            }

            if (blockTime < blockSeconds)
            {
                return false;
            }

            AverageFps = (float)(blockFrames / blockTime);
            blockWorst[nextBlock] = blockMax;
            nextBlock = (nextBlock + 1) % blockWorst.Length;
            if (filledBlocks < blockWorst.Length)
            {
                filledBlocks++;
            }

            var worst = 0.0;
            for (var i = 0; i < filledBlocks; i++)
            {
                if (blockWorst[i] > worst)
                {
                    worst = blockWorst[i];
                }
            }

            WorstMs = (float)(worst * 1000.0);
            blockTime = 0;
            blockFrames = 0;
            blockMax = 0;
            return true;
        }
    }
}
