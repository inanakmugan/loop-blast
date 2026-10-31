using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Where the gold Super Shooter Bot is during its flyover (Module 22 pass 2),
    /// as a pure function of the time since the use. Approach: from the
    /// launcher to the Board's left edge at mid height, easing in and out.
    /// Across: a quadratic arc from there to the right edge whose control point
    /// lies above the Board's centre, so its x is linear in time and the Bot is
    /// over each column exactly when <see cref="SuperShooterSweep.Delay"/> pops
    /// it. Exit: on along the arc's end direction at its end speed, shrinking
    /// and fading. Kept apart from the view so it can be tested.
    /// </summary>
    public readonly struct SuperFlyover
    {
        private readonly Vector2 launcher;
        private readonly Vector2 start;
        private readonly Vector2 control;
        private readonly Vector2 end;
        private readonly float approachSeconds;
        private readonly float flightSeconds;
        private readonly float exitSeconds;

        /// <summary>
        /// A flyover from <paramref name="launcherPosition"/> over a Board with
        /// world bounds <paramref name="boardExtent"/>, the arc's control point
        /// <paramref name="arcHeight"/> world units above the Board's top.
        /// </summary>
        public SuperFlyover(
            Vector2 launcherPosition, Rect boardExtent, float arcHeight, float approachSeconds, float flightSeconds, float exitSeconds)
        {
            launcher = launcherPosition;
            start = new Vector2(boardExtent.xMin, boardExtent.center.y);
            end = new Vector2(boardExtent.xMax, boardExtent.center.y);
            control = new Vector2(boardExtent.center.x, boardExtent.yMax + arcHeight);
            this.approachSeconds = approachSeconds;
            this.flightSeconds = flightSeconds;
            this.exitSeconds = exitSeconds;
        }

        /// <summary>Seconds of the whole flyover.</summary>
        public float Seconds => approachSeconds + flightSeconds + exitSeconds;

        /// <summary>The Bot's position <paramref name="elapsed"/> seconds after the use.</summary>
        public Vector2 Position(float elapsed)
        {
            if (elapsed < approachSeconds)
            {
                return Vector2.Lerp(launcher, start, EffectCurves.EaseInOut(elapsed / approachSeconds));
            }

            elapsed -= approachSeconds;
            if (elapsed < flightSeconds)
            {
                return Bezier(elapsed / flightSeconds);
            }

            elapsed -= flightSeconds;
            var exitVelocity = 2f * (end - control) / Mathf.Max(flightSeconds, 1e-4f);
            return end + exitVelocity * Mathf.Min(elapsed, exitSeconds);
        }

        /// <summary>The direction the Bot moves in at <paramref name="elapsed"/> (not normalised; zero only for a degenerate path).</summary>
        public Vector2 Heading(float elapsed)
        {
            if (elapsed < approachSeconds)
            {
                return start - launcher;
            }

            elapsed -= approachSeconds;
            if (elapsed < flightSeconds)
            {
                var u = elapsed / flightSeconds;
                return 2f * (1f - u) * (control - start) + 2f * u * (end - control);
            }

            return end - control;
        }

        /// <summary>The Bot's size and opacity factor: 1 until the exit, then shrinking to 0 over it.</summary>
        public float ExitFade(float elapsed)
        {
            var exitElapsed = elapsed - approachSeconds - flightSeconds;
            if (exitElapsed <= 0f)
            {
                return 1f;
            }

            return exitSeconds <= 0f ? 0f : Mathf.Clamp01(1f - exitElapsed / exitSeconds);
        }

        private Vector2 Bezier(float u)
        {
            var a = 1f - u;
            return a * a * start + 2f * a * u * control + u * u * end;
        }
    }
}
