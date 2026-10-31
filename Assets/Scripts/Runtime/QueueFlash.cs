using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The Lock-open flash of a Queue Bot: a white silhouette behind the Bot
    /// that starts at full strength and fades out. It never tints the Bot's
    /// body, so the opened Shooter shows its own Colour from the first frame
    /// (a body tint read as another Shooter's Colour). Plain so it can be tested.
    /// </summary>
    public static class QueueFlash
    {
        /// <summary>
        /// Silhouette alpha with <paramref name="secondsLeft"/> of a flash of
        /// <paramref name="duration"/> seconds left: 1 at the start, 0 when over.
        /// </summary>
        public static float OpenFlashAlpha(float secondsLeft, float duration) =>
            duration <= 0f ? 0f : Mathf.Clamp01(secondsLeft / duration);
    }
}
