using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The shapes of the Module 22 effects over time, as pure functions of the
    /// seconds elapsed (or the progress) and the EffectsConfig values. DOTween
    /// only drives the clock; every scale, offset and opacity comes from here,
    /// so the motion can be tested without Unity running.
    /// </summary>
    public static class EffectCurves
    {
        /// <summary>
        /// A popping Cube's scale: 1 to <paramref name="peak"/> over
        /// <paramref name="growSeconds"/>, then down to 0 over
        /// <paramref name="shrinkSeconds"/> (easing in), 0 afterwards.
        /// </summary>
        public static float PopScale(float elapsed, float growSeconds, float shrinkSeconds, float peak)
        {
            if (elapsed <= 0f)
            {
                return 1f;
            }

            if (elapsed < growSeconds)
            {
                return Mathf.Lerp(1f, peak, elapsed / growSeconds);
            }

            var u = Fraction(elapsed - growSeconds, shrinkSeconds);
            return peak * (1f - u * u);
        }

        /// <summary>How far debris has travelled, 0 to 1, easing out over <paramref name="seconds"/>.</summary>
        public static float DebrisTravel(float elapsed, float seconds) => EaseOut(Fraction(elapsed, seconds));

        /// <summary>Debris opacity: 1 falling to 0 over <paramref name="seconds"/>.</summary>
        public static float DebrisAlpha(float elapsed, float seconds) => 1f - Fraction(elapsed, seconds);

        /// <summary>
        /// A Bot's scale in its own axes (x across, y toward the Board) through a
        /// launch or a landing: a bump out to <paramref name="first"/> and back over
        /// <paramref name="firstSeconds"/> (the launch stretch; pass (1, 1) for a
        /// landing, whose first phase is the drop), then into <paramref name="squash"/>
        /// over <paramref name="squashSeconds"/>, then back to (1, 1) over
        /// <paramref name="settleSeconds"/>, easing out. (1, 1) outside.
        /// </summary>
        public static Vector2 SquashScale(
            float elapsed, Vector2 first, float firstSeconds, Vector2 squash, float squashSeconds, float settleSeconds)
        {
            if (elapsed <= 0f)
            {
                return Vector2.one;
            }

            if (elapsed < firstSeconds)
            {
                return Vector2.LerpUnclamped(Vector2.one, first, Mathf.Sin(Mathf.PI * elapsed / firstSeconds));
            }

            elapsed -= firstSeconds;
            if (elapsed < squashSeconds)
            {
                return Vector2.LerpUnclamped(Vector2.one, squash, Mathf.Sin(0.5f * Mathf.PI * elapsed / squashSeconds));
            }

            elapsed -= squashSeconds;
            return Vector2.LerpUnclamped(squash, Vector2.one, EaseOut(Fraction(elapsed, settleSeconds)));
        }

        /// <summary>
        /// How far above its Slot a parking Bot is drawn: <paramref name="distance"/>
        /// at 0, falling (easing in, like a drop) to 0 at <paramref name="dropSeconds"/>, 0 after.
        /// </summary>
        public static float DropOffset(float elapsed, float dropSeconds, float distance)
        {
            var u = Fraction(elapsed, dropSeconds);
            return distance * (1f - u * u);
        }

        /// <summary>A vanishing Bot's scale: 1 shrinking to 0 over <paramref name="seconds"/>, easing in.</summary>
        public static float VanishScale(float elapsed, float seconds)
        {
            var u = Fraction(elapsed, seconds);
            return 1f - u * u;
        }

        /// <summary>How far the Bot body is kicked back by a shot: <paramref name="distance"/> at the shot, back to 0 over <paramref name="seconds"/>, easing out.</summary>
        public static float Recoil(float elapsed, float seconds, float distance)
        {
            var u = Fraction(elapsed, seconds);
            return distance * (1f - u) * (1f - u);
        }

        /// <summary>
        /// A shot's weight that fades linearly from 1 at the shot to 0 at
        /// <paramref name="seconds"/>; 0 before the first shot (negative elapsed)
        /// and after. Drives the muzzle flash and the LED pulse.
        /// </summary>
        public static float Fade(float elapsed, float seconds)
        {
            if (elapsed < 0f || seconds <= 0f || elapsed >= seconds)
            {
                return 0f;
            }

            return 1f - elapsed / seconds;
        }

        /// <summary>
        /// The vanish puff's diameter as a share of its final size: from <paramref name="startFraction"/>
        /// (EffectsConfig.VanishPuffStartFraction, a half by default), easing out to all of it.
        /// </summary>
        public static float PuffSize(float elapsed, float seconds, float startFraction) =>
            startFraction + (1f - startFraction) * EaseOut(Fraction(elapsed, seconds));

        /// <summary>
        /// The refusal shake's sideways offset <paramref name="elapsed"/> seconds into a shake of
        /// <paramref name="seconds"/>: <paramref name="cycles"/> sine swings of <paramref name="amplitude"/>
        /// dying out linearly to 0 at the end. One rule for the Board's Cube and the Queue entry shakes.
        /// </summary>
        public static float ShakeOffset(float elapsed, float seconds, float cycles, float amplitude)
        {
            var t = Fraction(elapsed, seconds);
            return Mathf.Sin(t * cycles * 2f * Mathf.PI) * amplitude * (1f - t);
        }

        /// <summary>An element's hit squash: 1 + <paramref name="amount"/> at the middle of <paramref name="seconds"/>, 1 at both ends.</summary>
        public static float Punch(float elapsed, float seconds, float amount) =>
            1f + amount * Mathf.Sin(Mathf.PI * Fraction(elapsed, seconds));

        /// <summary>Share of a Queue slide's offset still to cover at <paramref name="progress"/> (0..1): 1 at the start, 0 at the end, easing out.</summary>
        public static float SlideRemaining(float progress)
        {
            var u = 1f - Mathf.Clamp01(progress);
            return u * u;
        }

        /// <summary>A refilled Cube's scale as it lands at <paramref name="progress"/> (0..1): 0 to 1, easing out.</summary>
        public static float PopIn(float progress) => EaseOut(Mathf.Clamp01(progress));

        /// <summary>
        /// The glow colour for a Shooter or element Colour: mixed toward white by
        /// <paramref name="lighten"/>, at <paramref name="alpha"/>, the faked additive look of D52.
        /// </summary>
        public static Color Glow(Color color, float lighten, float alpha)
        {
            var glow = Color.Lerp(color, Color.white, lighten);
            glow.a = alpha;
            return glow;
        }

        /// <summary>
        /// The halo colour of a projectile or LED: the Shooter Colour at full
        /// saturation, same hue and brightness, at <paramref name="alpha"/>. A Colour
        /// less saturated than <paramref name="minSaturation"/> (white, grey, black)
        /// keeps its own saturation, so it is never given a hue it does not have.
        /// </summary>
        public static Color Halo(Color color, float minSaturation, float alpha)
        {
            Color.RGBToHSV(color, out var hue, out var saturation, out var value);
            var halo = saturation >= minSaturation && saturation > 0f ? Color.HSVToRGB(hue, 1f, value) : color;
            halo.a = alpha;
            return halo;
        }

        /// <summary>
        /// Share of a trail copy's opacity and of its size step for copy
        /// <paramref name="index"/> (1 is right behind the head) of <paramref name="count"/>:
        /// 1 - index / (count + 1), so the last copy is the faintest and never vanishes outright.
        /// </summary>
        public static float TrailFade(int index, int count) => count <= 0 ? 0f : 1f - (float)index / (count + 1);

        /// <summary>Quadratic ease-out of <paramref name="u"/> (0..1): fast start, gentle stop. Door and Snake steps, debris.</summary>
        public static float EaseOut(float u)
        {
            u = Mathf.Clamp01(u);
            return 1f - (1f - u) * (1f - u);
        }

        /// <summary>Quadratic ease-in-out of <paramref name="u"/> (0..1): the camera pull-back and the flyover's approach.</summary>
        public static float EaseInOut(float u)
        {
            u = Mathf.Clamp01(u);
            return u < 0.5f ? 2f * u * u : 1f - 2f * (1f - u) * (1f - u);
        }

        /// <summary>
        /// A Surprise Cube's x scale through its flip at <paramref name="progress"/>
        /// (0..1): 1 down to 0 at the middle, where its Colour changes, and back to 1.
        /// </summary>
        public static float FlipScaleX(float progress) => Mathf.Abs(Mathf.Cos(Mathf.PI * Mathf.Clamp01(progress)));

        /// <summary>
        /// The vertical offset of a Tube's rising Shooter at <paramref name="progress"/>
        /// (0..1): from <paramref name="start"/> below its place (a negative offset),
        /// rising past it by up to about <paramref name="overshoot"/> and settling at 0.
        /// </summary>
        public static float RiseOffset(float progress, float start, float overshoot)
        {
            var u = Mathf.Clamp01(progress);
            return -start * (1f - u) * (1f - u) + overshoot * Mathf.Sin(Mathf.PI * u) * u;
        }

        /// <summary>
        /// How red a pulsing Slot frame is at <paramref name="progress"/> (0..1) of one
        /// pulse: <paramref name="minMix"/> at the start and end, 1 in the middle.
        /// </summary>
        public static float PulseMix(float progress, float minMix) =>
            minMix + (1f - minMix) * (0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * Mathf.Clamp01(progress)));

        /// <summary>A point <paramref name="progress"/> (0..1) along a straight line lifted into an arc <paramref name="height"/> high at its middle.</summary>
        public static Vector2 Arc(Vector2 from, Vector2 to, float progress, float height)
        {
            var u = Mathf.Clamp01(progress);
            return Vector2.Lerp(from, to, u) + new Vector2(0f, Mathf.Sin(Mathf.PI * u) * height);
        }

        /// <summary>A flying piece's scale at <paramref name="progress"/> (0..1): 1 at both ends, <paramref name="peak"/> at the middle.</summary>
        public static float FlyScale(float progress, float peak) => 1f + (peak - 1f) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(progress));

        /// <summary>
        /// A landing squash over <paramref name="seconds"/>: from (1, 1) into
        /// <paramref name="squash"/> over the first half, back to (1, 1) over the
        /// second (the top gate Tray when the Add Tray flight lands).
        /// </summary>
        public static Vector2 LandSquash(float elapsed, float seconds, Vector2 squash) =>
            Vector2.LerpUnclamped(Vector2.one, squash, Mathf.Sin(Mathf.PI * Fraction(elapsed, seconds)));

        private static float Fraction(float elapsed, float seconds) => seconds <= 0f ? 1f : Mathf.Clamp01(elapsed / seconds);
    }
}
