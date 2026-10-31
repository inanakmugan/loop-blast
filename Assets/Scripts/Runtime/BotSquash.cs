using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Turns a Bot's squash, stretch and recoil, defined in its own axes (x
    /// across, y toward the Board), into the upright motion transform that
    /// carries its body, screen and number. The motion transform is never
    /// rotated, so the upright screen squashes with the turned body; at the
    /// corners the two axes mix and the scale stays close to uniform, so no
    /// part skews. Pure, so it can be tested.
    /// </summary>
    public static class BotSquash
    {
        /// <summary>
        /// The upright (world-axis) scale for a Bot turned <paramref name="angleDegrees"/>
        /// (<see cref="BotPose.FacingBoardAngle"/>) whose own-axis scale is
        /// <paramref name="local"/>: unchanged at 0 and 180, swapped at 90 and -90.
        /// </summary>
        public static Vector2 WorldAxisScale(float angleDegrees, Vector2 local)
        {
            var radians = angleDegrees * Mathf.Deg2Rad;
            var c = Mathf.Abs(Mathf.Cos(radians));
            var s = Mathf.Abs(Mathf.Sin(radians));
            return new Vector2(c * local.x + s * local.y, s * local.x + c * local.y);
        }

        /// <summary>An offset in the Bot's own axes (<paramref name="local"/>) turned into the upright frame by <paramref name="angleDegrees"/>.</summary>
        public static Vector2 WorldOffset(float angleDegrees, Vector2 local)
        {
            var radians = angleDegrees * Mathf.Deg2Rad;
            var c = Mathf.Cos(radians);
            var s = Mathf.Sin(radians);
            return new Vector2(c * local.x - s * local.y, s * local.x + c * local.y);
        }
    }
}
