using System;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// How many simulation ticks a rendered frame runs, from variable frame time
    /// (D64, Module 30): whole ticks only, at most <see cref="MaxStepsPerFrame"/>;
    /// time beyond that is dropped, so a slow frame slows the game down for that
    /// moment instead of making it catch up. Frame time decides how many ticks
    /// run, never what happens in them (I4). Plain C# so it can be tested.
    /// It also keeps the interpolation alpha the view draws Bots with: when the
    /// level ends (<see cref="Freeze"/>) the alpha of the last frame shown
    /// stays, so no Bot steps back on the Won or Lost frame (M4).
    /// </summary>
    public sealed class FrameClock
    {
        private double tickSeconds = 1.0;
        private double accumulator;
        private float shownAlpha;
        private bool isFrozen;

        /// <summary>Creates a clock that runs at most <paramref name="maxStepsPerFrame"/> ticks per frame (at least 1).</summary>
        public FrameClock(int maxStepsPerFrame)
        {
            if (maxStepsPerFrame < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxStepsPerFrame), maxStepsPerFrame, "At least one tick per frame.");
            }

            MaxStepsPerFrame = maxStepsPerFrame;
        }

        /// <summary>Most ticks one frame runs (SimConfig.MaxStepsPerFrame).</summary>
        public int MaxStepsPerFrame { get; }

        /// <summary>
        /// Fraction of the next tick already elapsed, 0..1, that Bots interpolate by; after
        /// <see cref="Freeze"/> the value of the last frame before the level ended.
        /// </summary>
        public float Alpha => isFrozen ? shownAlpha : (float)(accumulator / tickSeconds);

        /// <summary>Starts over at <paramref name="ticksPerSecond"/>, with no time banked and no freeze (start and restart).</summary>
        public void Reset(int ticksPerSecond)
        {
            if (ticksPerSecond < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(ticksPerSecond), ticksPerSecond, "At least one tick per second.");
            }

            tickSeconds = 1.0 / ticksPerSecond;
            accumulator = 0;
            shownAlpha = 0f;
            isFrozen = false;
        }

        /// <summary>
        /// Adds <paramref name="deltaSeconds"/> of frame time and returns how many whole ticks to run now, at most
        /// <see cref="MaxStepsPerFrame"/>; whole ticks beyond that are dropped, the fraction of a tick is kept.
        /// Nothing runs once frozen.
        /// </summary>
        public int BeginFrame(double deltaSeconds)
        {
            if (isFrozen)
            {
                return 0;
            }

            // The alpha the view drew last frame: kept if the level ends during this one.
            shownAlpha = Alpha;
            accumulator += deltaSeconds;
            var steps = 0;
            while (accumulator >= tickSeconds && steps < MaxStepsPerFrame)
            {
                accumulator -= tickSeconds;
                steps++;
            }

            if (accumulator >= tickSeconds)
            {
                accumulator %= tickSeconds;
            }

            return steps;
        }

        /// <summary>The level ended during this frame: from now on <see cref="Alpha"/> stays at the last frame's value.</summary>
        public void Freeze()
        {
            isFrozen = true;
            accumulator = 0;
        }

        /// <summary>
        /// A continue brought the level back (Module 33): ticks run again from the alpha shown while frozen, so no
        /// Bot jumps on the first frame after it. No time was banked while frozen.
        /// </summary>
        public void Thaw()
        {
            if (!isFrozen)
            {
                return;
            }

            isFrozen = false;
            accumulator = shownAlpha * tickSeconds;
        }
    }
}
