using System;

namespace LoopBlast.UI
{
    /// <summary>
    /// The curves of the menu motion (Module 31), as pure functions of progress so
    /// they can be tested; every amount and duration comes from UiConfig.
    /// </summary>
    public static class UiMotion
    {
        /// <summary>
        /// Ease-out with overshoot (the classic "back" curve): 0 at <paramref name="t"/> 0, 1 at 1,
        /// past 1 in between by an amount set by <paramref name="overshoot"/> (0 gives a plain cubic ease-out).
        /// </summary>
        public static float OutBack(float t, float overshoot)
        {
            var x = Clamp01(t) - 1f;
            return 1f + x * x * ((overshoot + 1f) * x + overshoot);
        }

        /// <summary>Plain quadratic ease-in-out of <paramref name="t"/>, clamped to 0..1.</summary>
        public static float InOut(float t)
        {
            var x = Clamp01(t);
            return x < 0.5f ? 2f * x * x : 1f - 2f * (1f - x) * (1f - x);
        }

        /// <summary>Linear blend from <paramref name="from"/> to <paramref name="to"/> by <paramref name="t"/> clamped to 0..1.</summary>
        public static float Lerp(float from, float to, float t) => from + (to - from) * Clamp01(t);

        /// <summary>
        /// The current node's pulse: a scale that swings between 1 and <paramref name="peakScale"/> once per
        /// <paramref name="periodSeconds"/>, starting at 1.
        /// </summary>
        public static float Pulse(float timeSeconds, float periodSeconds, float peakScale)
        {
            if (periodSeconds <= 0f)
            {
                return 1f;
            }

            var phase = timeSeconds / periodSeconds;
            var wave = 0.5f - 0.5f * (float)Math.Cos(2.0 * Math.PI * (phase - Math.Floor(phase)));
            return 1f + (peakScale - 1f) * wave;
        }

        /// <summary><paramref name="value"/> limited to 0..1 (NaN gives 0).</summary>
        public static float Clamp01(float value) => value > 0f ? (value < 1f ? value : 1f) : 0f;
    }

    /// <summary>
    /// The map's vertical scroll (Module 31): a position limited to the content,
    /// moved by drags and the mouse wheel, with an inertia that decays after a
    /// drag is released. Plain C#: the view feeds pointer deltas and frame time
    /// and moves one content transform by <see cref="Position"/>.
    /// </summary>
    public sealed class MapScroll
    {
        private readonly float decayPerSecond;
        private float velocity;

        /// <summary>Creates a scroll between <paramref name="min"/> and <paramref name="max"/>, inertia decaying at <paramref name="decayPerSecond"/>.</summary>
        public MapScroll(float min, float max, float decayPerSecond)
        {
            if (!(decayPerSecond > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(decayPerSecond), decayPerSecond, "Decay must be positive.");
            }

            this.decayPerSecond = decayPerSecond;
            SetBounds(min, max);
        }

        /// <summary>Lowest position.</summary>
        public float Min { get; private set; }

        /// <summary>Highest position.</summary>
        public float Max { get; private set; }

        /// <summary>The scroll position, always within <see cref="Min"/>..<see cref="Max"/>.</summary>
        public float Position { get; private set; }

        /// <summary>Whether the inertia still moves the position.</summary>
        public bool IsCoasting => velocity != 0f;

        /// <summary>Changes the limits (a screen change) and keeps the position inside them.</summary>
        public void SetBounds(float min, float max)
        {
            Min = Math.Min(min, max);
            Max = Math.Max(min, max);
            Position = Clamp(Position);
        }

        /// <summary>Jumps to <paramref name="position"/> (clamped) and stops any inertia.</summary>
        public void JumpTo(float position)
        {
            velocity = 0f;
            Position = Clamp(position);
        }

        /// <summary>A drag or wheel step of <paramref name="delta"/>; stops the inertia.</summary>
        public void Move(float delta)
        {
            velocity = 0f;
            Position = Clamp(Position + delta);
        }

        /// <summary>A drag was released at <paramref name="releaseVelocity"/> units per second: it coasts on.</summary>
        public void Release(float releaseVelocity) => velocity = float.IsNaN(releaseVelocity) ? 0f : releaseVelocity;

        /// <summary>Advances the inertia by <paramref name="deltaSeconds"/>; it stops at a limit or when it has decayed.</summary>
        public void Advance(float deltaSeconds)
        {
            if (velocity == 0f || deltaSeconds <= 0f)
            {
                return;
            }

            var next = Position + velocity * deltaSeconds;
            Position = Clamp(next);
            velocity *= (float)Math.Exp(-decayPerSecond * deltaSeconds);
            if (Position != next || Math.Abs(velocity) < StopSpeed)
            {
                velocity = 0f;
            }
        }

        /// <summary>
        /// The whole-row position nearest the current one for rows <paramref name="pitch"/> apart (Module 46): a multiple of
        /// the pitch, clamped to the limits. A pitch of 0 or less keeps the position.
        /// </summary>
        public float SnapTarget(float pitch) => pitch > 0f ? Clamp((float)Math.Round(Position / pitch) * pitch) : Position;

        /// <summary>
        /// Eases the resting position toward <see cref="SnapTarget"/> by <paramref name="deltaSeconds"/> at the inertia's
        /// decay rate, so a list scrolled with whole rows only settles with a whole row at its top (Module 46). Does nothing
        /// while coasting; lands exactly on the target once within a float epsilon.
        /// </summary>
        public void SettleTo(float pitch, float deltaSeconds)
        {
            if (velocity != 0f || deltaSeconds <= 0f)
            {
                return;
            }

            var target = SnapTarget(pitch);
            var next = Position + (target - Position) * (1f - (float)Math.Exp(-decayPerSecond * deltaSeconds));
            Position = Math.Abs(target - next) < SettleDistance ? target : next;
        }

        // Below this speed (world units per second) the coast ends: far below a visible movement, a float epsilon.
        private const float StopSpeed = 0.01f;

        // Within this distance (world units) a settle lands on its target: far below a visible movement, a float epsilon.
        private const float SettleDistance = 0.001f;

        private float Clamp(float value) => value < Min ? Min : (value > Max ? Max : value);
    }
}
