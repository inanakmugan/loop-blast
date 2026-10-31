namespace LoopBlast.Runtime
{
    /// <summary>
    /// When the Won or Lost overlay may show (Module 22, view only): the
    /// simulation has already ended the level, but the last projectiles may
    /// still be flying and their pops playing. The overlay waits until the
    /// effects are idle, and never longer than a cap, then shows as before.
    /// Plain C# so its timing can be tested.
    /// </summary>
    public sealed class ResultReveal
    {
        private float maxDelay;
        private float waited;

        /// <summary>True from <see cref="Begin"/> until the overlay is due or the reveal is cleared.</summary>
        public bool IsPending { get; private set; }

        /// <summary>The level ended: the overlay waits at most <paramref name="maxDelaySeconds"/>.</summary>
        public void Begin(float maxDelaySeconds)
        {
            maxDelay = maxDelaySeconds;
            waited = 0f;
            IsPending = true;
        }

        /// <summary>
        /// Advances by <paramref name="deltaSeconds"/>; true exactly once, on the
        /// first call at which nothing is playing (<paramref name="isBusy"/> false)
        /// or the cap has been reached.
        /// </summary>
        public bool Advance(float deltaSeconds, bool isBusy)
        {
            if (!IsPending)
            {
                return false;
            }

            waited += deltaSeconds;
            if (isBusy && waited < maxDelay)
            {
                return false;
            }

            IsPending = false;
            return true;
        }

        /// <summary>Drops a pending reveal (restart).</summary>
        public void Clear() => IsPending = false;
    }
}
