using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Draws a launched linked group as one rigid toy (view only): each follower
    /// sits at the arc length behind the member ahead of it whose straight-line
    /// distance to that member is exactly the group gap, so Bots and connector
    /// keep one length through corners, on the exit stub and around the lap end.
    /// The simulation's positions and firing are unchanged.
    /// </summary>
    public static class RigidGroup
    {
        // Bisection steps; enough for well under a thousandth of a world unit on any lap.
        private const int SearchSteps = 24;

        // A chord across a quarter turn is at least 2 * sqrt(2) / pi (0.9) of its arc, so the follower lies within
        // gap / 0.9 behind; a little more margin keeps the bracket safe.
        private const float MaxArcOverChord = 1.2f;

        /// <summary>
        /// The arc length of a follower <paramref name="gap"/> world units (straight
        /// line) behind the member at <paramref name="aheadArc"/> on <paramref name="path"/>.
        /// </summary>
        public static float FollowerArc(ConveyorVisualPath path, float aheadArc, float gap, bool wrapLap)
        {
            if (gap <= 0f)
            {
                return aheadArc;
            }

            var ahead = path.PointAt(aheadArc, wrapLap, out _);
            var near = aheadArc - gap;
            var far = aheadArc - gap * MaxArcOverChord;
            for (var step = 0; step < SearchSteps; step++)
            {
                var middle = (near + far) * 0.5f;
                var chord = Vector2.Distance(path.PointAt(middle, wrapLap, out _), ahead);
                if (chord < gap)
                {
                    near = middle;
                }
                else
                {
                    far = middle;
                }
            }

            return (near + far) * 0.5f;
        }
    }
}
