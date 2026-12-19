using System;

namespace LoopBlast.UI
{
    /// <summary>
    /// The Super bot's jet level over its flight (Module 50 device fixes): it rises from 0 to 1 over the launch phase,
    /// holds 1 through the sweep and falls back to 0 over the exit phase, following <see cref="SuperBotTiming"/>'s phase
    /// lengths; 0 before the launch and after the end. A phase of no length is a step. Pure.
    /// </summary>
    public static class SuperBotJet
    {
        /// <summary>The jet's level, 0..1, at <paramref name="seconds"/> of flight time.</summary>
        public static float Level(in SuperBotTiming timing, float seconds)
        {
            if (seconds < 0f || seconds >= timing.TotalSeconds)
            {
                return 0f;
            }

            if (seconds < timing.LaunchSeconds)
            {
                return Clamp01(seconds / timing.LaunchSeconds);
            }

            var sweepEnd = timing.LaunchSeconds + timing.SweepSeconds;
            if (seconds < sweepEnd)
            {
                return 1f;
            }

            return timing.ExitSeconds > 0f ? Clamp01(1f - (seconds - sweepEnd) / timing.ExitSeconds) : 0f;
        }

        private static float Clamp01(float value) => Math.Max(0f, Math.Min(1f, value));
    }
}
