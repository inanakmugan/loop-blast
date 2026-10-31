using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Where a projectile is drawn on its way from the Bot's front to the hit
    /// Cell. The hit was decided when the simulation fired (I2); the flight is
    /// visual only, straight and at constant speed, so it lands exactly when
    /// the Cube is due to pop. Pure, so it can be tested.
    /// </summary>
    public static class ProjectilePath
    {
        /// <summary>Progress 0..1 of a flight of <paramref name="seconds"/> after <paramref name="elapsed"/>; 1 for a zero-length flight.</summary>
        public static float Progress(float elapsed, float seconds) => seconds <= 0f ? 1f : Mathf.Clamp01(elapsed / seconds);

        /// <summary>The point <paramref name="progress"/> (clamped to 0..1) of the way from <paramref name="from"/> to <paramref name="to"/>.</summary>
        public static Vector2 Position(Vector2 from, Vector2 to, float progress) => Vector2.Lerp(from, to, progress);

        /// <summary>
        /// Where a trail copy is drawn: <paramref name="behind"/> world units back
        /// along the path from the head at <paramref name="progress"/>, but never
        /// behind <paramref name="from"/>, so a fresh projectile's trail grows out of the Bot.
        /// </summary>
        public static Vector2 TrailPoint(Vector2 from, Vector2 to, float progress, float behind)
        {
            var length = Vector2.Distance(from, to);
            if (length <= 0f)
            {
                return from;
            }

            var travelled = Mathf.Clamp01(progress) * length;
            return Vector2.Lerp(from, to, Mathf.Max(0f, travelled - behind) / length);
        }
    }
}
