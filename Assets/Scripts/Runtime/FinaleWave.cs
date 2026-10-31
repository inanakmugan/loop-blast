using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The light wave that runs once around the track when the Finale starts
    /// (Module 22 pass 2): how bright each chevron is, from where it sits on
    /// the lap and how far the wave has run. Pure, so it can be tested.
    /// </summary>
    public static class FinaleWave
    {
        /// <summary>
        /// Brightness 0..1 of a chevron at <paramref name="lapFraction"/> (0 at
        /// the Gate, the wave's start, growing along the direction of travel)
        /// while the wave's head is at <paramref name="waveProgress"/> of the lap:
        /// 1 under the head, falling smoothly to 0 at <paramref name="halfWidth"/>
        /// of the lap on either side; 0 everywhere before the wave starts and after it ends.
        /// </summary>
        public static float Brightness(float lapFraction, float waveProgress, float halfWidth)
        {
            if (halfWidth <= 0f || waveProgress <= 0f || waveProgress >= 1f)
            {
                return 0f;
            }

            var distance = Mathf.Abs(Mathf.Repeat(lapFraction, 1f) - waveProgress);
            return distance >= halfWidth ? 0f : 0.5f + 0.5f * Mathf.Cos(Mathf.PI * distance / halfWidth);
        }
    }
}
