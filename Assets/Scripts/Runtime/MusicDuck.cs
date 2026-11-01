namespace LoopBlast.Runtime
{
    /// <summary>
    /// How far the music is ducked, as a mix from 0 (normal volume) to 1 (duck
    /// volume), ramping linearly toward its target (Module 23). SoundPlayer
    /// turns the mix into a volume each frame from the current SoundConfig, so
    /// the volumes can be tuned in play. Pure; time comes in as an argument.
    /// </summary>
    public sealed class MusicDuck
    {
        private float from;
        private float target;
        private float seconds;
        private float elapsed;

        /// <summary>The current mix: 0 normal, 1 fully ducked.</summary>
        public float Mix { get; private set; }

        /// <summary>The mix it is ramping to.</summary>
        public float Target => target;

        /// <summary>Starts a ramp from the current mix to <paramref name="mix"/> (clamped to 0..1) over <paramref name="rampSeconds"/>; 0 or less jumps.</summary>
        public void RampTo(float mix, float rampSeconds)
        {
            from = Mix;
            target = mix < 0f ? 0f : mix > 1f ? 1f : mix;
            seconds = rampSeconds;
            elapsed = 0f;
            if (rampSeconds <= 0f)
            {
                Mix = target;
            }
        }

        /// <summary>Advances the ramp by <paramref name="deltaSeconds"/> and returns the new mix.</summary>
        public float Advance(float deltaSeconds)
        {
            if (Mix == target)
            {
                return Mix;
            }

            elapsed += deltaSeconds;
            var t = seconds > 0f ? elapsed / seconds : 1f;
            Mix = t >= 1f ? target : from + (target - from) * t;
            return Mix;
        }
    }
}
