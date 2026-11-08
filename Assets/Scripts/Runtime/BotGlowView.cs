using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The glows of one launched Bot (Module 22): its two antenna LEDs, lit in
    /// its Colour while it rides the Conveyor and pulsing on each hit, and the
    /// muzzle flash at its front. They are glow sprites at
    /// <see cref="Layout.Sorting.EffectGlow"/>, outside the Bot's sorting
    /// group, so every glow on screen draws in one batch; GameView places them
    /// on the Bot's anchors every frame. Created with the Bot, never during play.
    /// </summary>
    public sealed class BotGlowView
    {
        private readonly SpriteRenderer ledLeft;
        private readonly SpriteRenderer ledRight;
        private readonly SpriteRenderer coreLeft;
        private readonly SpriteRenderer coreRight;
        private readonly SpriteRenderer muzzle;

        /// <summary>Creates the hidden glows under <paramref name="parent"/> from <paramref name="sprites"/>: per antenna a saturated halo and a near-white core over it.</summary>
        public BotGlowView(Transform parent, string name, SpriteLibrary sprites)
        {
            if (sprites == null)
            {
                throw new System.ArgumentNullException(nameof(sprites));
            }

            ledLeft = sprites.MakeSprite(parent, name + "LedLeft", sprites.Glow, Color.white, Layout.Sorting.EffectGlow);
            ledRight = sprites.MakeSprite(parent, name + "LedRight", sprites.Glow, Color.white, Layout.Sorting.EffectGlow);
            coreLeft = sprites.MakeSprite(parent, name + "LedCoreLeft", sprites.Glow, Color.white, Layout.Sorting.EffectGlowCore);
            coreRight = sprites.MakeSprite(parent, name + "LedCoreRight", sprites.Glow, Color.white, Layout.Sorting.EffectGlowCore);
            muzzle = sprites.MakeSprite(parent, name + "Muzzle", sprites.Glow, Color.white, Layout.Sorting.EffectGlow);
            Hide();
        }

        /// <summary>
        /// Shows the LEDs on <paramref name="left"/> and <paramref name="right"/> and,
        /// right after a shot, the muzzle flash on <paramref name="front"/> (positions in
        /// the glows' parent space), for a Bot of <paramref name="botSize"/> in
        /// <paramref name="color"/>, <paramref name="kickElapsed"/> seconds after its
        /// last hit (negative: no recent hit).
        /// </summary>
        public void Show(Vector2 left, Vector2 right, Vector2 front, Color color, float botSize, float kickElapsed, EffectsConfig config)
        {
            var pulse = EffectCurves.Fade(kickElapsed, config.LedPulseSeconds);
            var alpha = Mathf.Lerp(config.LedGlowAlpha, config.LedPulseAlpha, pulse);
            var ledColor = EffectCurves.Halo(color, config.HaloMinSaturation, alpha);
            var ledSize = config.LedGlowSizeBots * botSize * Mathf.Lerp(1f, config.LedPulseScale, pulse);
            Place(ledLeft, left, ledSize, ledColor);
            Place(ledRight, right, ledSize, ledColor);
            var coreColor = config.LedCoreColor;
            coreColor.a *= alpha;
            var coreSize = ledSize * config.LedCoreFraction;
            Place(coreLeft, left, coreSize, coreColor);
            Place(coreRight, right, coreSize, coreColor);

            var flash = EffectCurves.Fade(kickElapsed, config.MuzzleFlashSeconds);
            if (flash > 0f)
            {
                Place(muzzle, front, config.MuzzleFlashSizeBots * botSize, EffectCurves.Glow(color, config.GlowLighten, config.MuzzleFlashAlpha * flash));
            }
            else
            {
                SetActive(muzzle, false);
            }
        }

        /// <summary>Hides every glow (a Bot not on the Conveyor, vanishing, or after a restart).</summary>
        public void Hide()
        {
            SetActive(ledLeft, false);
            SetActive(ledRight, false);
            SetActive(coreLeft, false);
            SetActive(coreRight, false);
            SetActive(muzzle, false);
        }

        private static void Place(SpriteRenderer glow, Vector2 position, float size, Color color)
        {
            glow.transform.localPosition = position;
            glow.transform.localScale = new Vector3(size, size, 1f);
            glow.color = color;
            SetActive(glow, true);
        }

        private static void SetActive(SpriteRenderer renderer, bool isActive)
        {
            if (renderer.gameObject.activeSelf != isActive)
            {
                renderer.gameObject.SetActive(isActive);
            }
        }
    }
}
