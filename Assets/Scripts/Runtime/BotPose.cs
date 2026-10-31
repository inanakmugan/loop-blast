using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The pure geometry of a turning Bot: the body angle that faces the Board, and how
    /// much its upright screen must shrink to stay inside the rotated screen
    /// area of the body. Kept apart from BotView so it can be tested.
    /// </summary>
    public static class BotPose
    {
        /// <summary>
        /// The body's rotation in degrees (counter-clockwise) for a Conveyor Bot
        /// travelling along <paramref name="heading"/> that faces the Board: the
        /// lap runs counter-clockwise, so the Board lies to the left of travel,
        /// and the image faces up, so travelling right along the bottom edge is 0
        /// (facing up), up the right edge 90 (facing left), along the top 180
        /// (facing down) and down the left edge -90 (facing right).
        /// </summary>
        public static float FacingBoardAngle(Vector2 heading) => Mathf.Atan2(heading.y, heading.x) * Mathf.Rad2Deg;

        /// <summary>
        /// The largest scale, at most 1, at which an upright rectangle of half
        /// size (<paramref name="halfWidth"/>, <paramref name="halfHeight"/>) fits
        /// inside the same rectangle rotated by <paramref name="angleDegrees"/>
        /// about the same centre: 1 at 0 and 180 degrees, about 0.71 at 45 for a
        /// near-square screen, and height over width at 90 for a wide one.
        /// </summary>
        public static float ScreenFitScale(float angleDegrees, float halfWidth, float halfHeight)
        {
            var radians = angleDegrees * Mathf.Deg2Rad;
            var c = Mathf.Abs(Mathf.Cos(radians));
            var s = Mathf.Abs(Mathf.Sin(radians));
            var acrossWidth = halfWidth * c + halfHeight * s;
            var acrossHeight = halfWidth * s + halfHeight * c;
            var scale = 1f;
            if (acrossWidth > 0f)
            {
                scale = Mathf.Min(scale, halfWidth / acrossWidth);
            }

            if (acrossHeight > 0f)
            {
                scale = Mathf.Min(scale, halfHeight / acrossHeight);
            }

            return scale;
        }
    }
}
