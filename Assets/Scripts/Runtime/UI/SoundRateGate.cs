namespace LoopBlast.UI
{
    /// <summary>
    /// Lets a repeated sound through at most a given number of times per second (Module 49: the Super bot's shot
    /// and pop sounds, so many Cubes do not blur into one sound). A play that comes sooner than 1 / rate after the
    /// last one that passed is dropped, never queued. Time comes in as an argument (the flight's own clock), so the
    /// result depends only on the times given.
    /// </summary>
    public sealed class SoundRateGate
    {
        private float lastPassed = float.NegativeInfinity;

        /// <summary>True, and recorded, when a sound may play at <paramref name="now"/> under <paramref name="perSecond"/>.</summary>
        public bool TryPass(float now, float perSecond)
        {
            if (!(perSecond > 0f) || now - lastPassed < 1f / perSecond)
            {
                return false;
            }

            lastPassed = now;
            return true;
        }

        /// <summary>Forgets the last play: the next one passes (a new flight, a restart).</summary>
        public void Reset() => lastPassed = float.NegativeInfinity;
    }
}
