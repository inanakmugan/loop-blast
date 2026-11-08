using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    public sealed class EffectCurvesTests
    {
        private const float Tolerance = 1e-4f;
        private static readonly Vector2 Stretch = new Vector2(0.9f, 1.15f);
        private static readonly Vector2 Squash = new Vector2(1.1f, 0.9f);

        [Test]
        public void PopScale_AtStart_IsFullSize()
        {
            Assert.AreEqual(1f, EffectCurves.PopScale(0f, 0.05f, 0.12f, 1.15f), Tolerance);
        }

        [Test]
        public void PopScale_AfterGrow_IsThePeak()
        {
            Assert.AreEqual(1.15f, EffectCurves.PopScale(0.05f, 0.05f, 0.12f, 1.15f), Tolerance);
        }

        [Test]
        public void PopScale_AfterShrink_IsGone()
        {
            Assert.AreEqual(0f, EffectCurves.PopScale(0.17f, 0.05f, 0.12f, 1.15f), Tolerance);
            Assert.AreEqual(0f, EffectCurves.PopScale(1f, 0.05f, 0.12f, 1.15f), Tolerance);
        }

        [Test]
        public void DebrisTravelAndAlpha_StartAndEnd_GoFromCentreToFarAndFade()
        {
            Assert.AreEqual(0f, EffectCurves.DebrisTravel(0f, 0.25f), Tolerance);
            Assert.AreEqual(1f, EffectCurves.DebrisTravel(0.25f, 0.25f), Tolerance);
            Assert.AreEqual(1f, EffectCurves.DebrisAlpha(0f, 0.25f), Tolerance);
            Assert.AreEqual(0f, EffectCurves.DebrisAlpha(0.25f, 0.25f), Tolerance);
        }

        [Test]
        public void SquashScale_Launch_StretchesThenSquashesThenSettles()
        {
            Assert.AreEqual(Vector2.one, EffectCurves.SquashScale(0f, Stretch, 0.1f, Squash, 0.1f, 0.1f));
            AssertNear(Stretch, EffectCurves.SquashScale(0.05f, Stretch, 0.1f, Squash, 0.1f, 0.1f));
            AssertNear(Squash, EffectCurves.SquashScale(0.2f, Stretch, 0.1f, Squash, 0.1f, 0.1f));
            AssertNear(Vector2.one, EffectCurves.SquashScale(0.3f, Stretch, 0.1f, Squash, 0.1f, 0.1f));
        }

        [Test]
        public void SquashScale_LandingFirstPhase_KeepsShapeWhileDropping()
        {
            AssertNear(Vector2.one, EffectCurves.SquashScale(0.05f, Vector2.one, 0.1f, Squash, 0.1f, 0.1f));
        }

        [Test]
        public void DropOffset_FallsFromDistanceToZero()
        {
            Assert.AreEqual(0.6f, EffectCurves.DropOffset(0f, 0.1f, 0.6f), Tolerance);
            Assert.AreEqual(0f, EffectCurves.DropOffset(0.1f, 0.1f, 0.6f), Tolerance);
            Assert.AreEqual(0f, EffectCurves.DropOffset(0.3f, 0.1f, 0.6f), Tolerance);
        }

        [Test]
        public void VanishScale_ShrinksToNothing()
        {
            Assert.AreEqual(1f, EffectCurves.VanishScale(0f, 0.15f), Tolerance);
            Assert.AreEqual(0f, EffectCurves.VanishScale(0.15f, 0.15f), Tolerance);
        }

        [Test]
        public void Recoil_KicksAtTheShotAndReturns()
        {
            Assert.AreEqual(0.08f, EffectCurves.Recoil(0f, 0.1f, 0.08f), Tolerance);
            Assert.AreEqual(0f, EffectCurves.Recoil(0.1f, 0.1f, 0.08f), Tolerance);
        }

        [TestCase(-1f, 0f)]
        [TestCase(0f, 1f)]
        [TestCase(0.04f, 0.5f)]
        [TestCase(0.08f, 0f)]
        [TestCase(0.5f, 0f)]
        public void Fade_MuzzleFlash_LinearFromShotToEnd(float elapsed, float expected)
        {
            Assert.AreEqual(expected, EffectCurves.Fade(elapsed, 0.08f), Tolerance);
        }

        [Test]
        public void Punch_PeaksMidwayAndReturns()
        {
            Assert.AreEqual(1f, EffectCurves.Punch(0f, 0.1f, 0.12f), Tolerance);
            Assert.AreEqual(1.12f, EffectCurves.Punch(0.05f, 0.1f, 0.12f), Tolerance);
            Assert.AreEqual(1f, EffectCurves.Punch(0.1f, 0.1f, 0.12f), Tolerance);
        }

        [Test]
        public void SlideRemaining_CoversTheWholeOffset()
        {
            Assert.AreEqual(1f, EffectCurves.SlideRemaining(0f), Tolerance);
            Assert.AreEqual(0f, EffectCurves.SlideRemaining(1f), Tolerance);
            Assert.Less(EffectCurves.SlideRemaining(0.5f), 0.5f);
        }

        [Test]
        public void PopIn_ScalesFromNothingToFull()
        {
            Assert.AreEqual(0f, EffectCurves.PopIn(0f), Tolerance);
            Assert.AreEqual(1f, EffectCurves.PopIn(1f), Tolerance);
        }

        [Test]
        public void PuffSize_GrowsFromHalfToFull()
        {
            Assert.AreEqual(0.5f, EffectCurves.PuffSize(0f, 0.2f, 0.5f), Tolerance);
            Assert.AreEqual(1f, EffectCurves.PuffSize(0.2f, 0.2f, 0.5f), Tolerance);
        }

        // R3 (Module 30): the start is EffectsConfig.VanishPuffStartFraction; its default keeps the half.
        [Test]
        public void PuffSize_StartFraction_StartsThereEndsFull()
        {
            Assert.AreEqual(0.25f, EffectCurves.PuffSize(0f, 0.2f, 0.25f), Tolerance);
            Assert.AreEqual(1f, EffectCurves.PuffSize(0.2f, 0.2f, 0.25f), Tolerance);
            var config = ScriptableObject.CreateInstance<EffectsConfig>();
            try
            {
                Assert.AreEqual(0.5f, config.VanishPuffStartFraction, Tolerance);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        // Module 30: one reject shake for the Board and the Queue: none at the start and the end, the old formula between.
        [TestCase(0f)]
        [TestCase(0.25f)]
        [TestCase(0.05f)]
        [TestCase(0.12f)]
        public void ShakeOffset_MatchesTheFormerFormula(float elapsed)
        {
            const float seconds = 0.25f;
            const float cycles = 3f;
            const float amplitude = 0.2f;
            var t = elapsed / seconds;
            var expected = Mathf.Sin(t * cycles * 2f * Mathf.PI) * amplitude * (1f - t);

            Assert.AreEqual(expected, EffectCurves.ShakeOffset(elapsed, seconds, cycles, amplitude), Tolerance);
        }

        [Test]
        public void Glow_MixesTowardWhiteAtAlpha()
        {
            var glow = EffectCurves.Glow(new Color(1f, 0f, 0f, 1f), 0.5f, 0.4f);

            Assert.AreEqual(1f, glow.r, Tolerance);
            Assert.AreEqual(0.5f, glow.g, Tolerance);
            Assert.AreEqual(0.5f, glow.b, Tolerance);
            Assert.AreEqual(0.4f, glow.a, Tolerance);
        }

        [Test]
        public void Halo_PastelColour_IsFullySaturatedWithSameHueAndBrightness()
        {
            var pink = new Color(0.94f, 0.39f, 0.69f);
            Color.RGBToHSV(pink, out var hue, out _, out var value);

            var halo = EffectCurves.Halo(pink, 0.15f, 0.9f);
            Color.RGBToHSV(halo, out var haloHue, out var haloSaturation, out var haloValue);

            Assert.AreEqual(hue, haloHue, Tolerance);
            Assert.AreEqual(1f, haloSaturation, Tolerance);
            Assert.AreEqual(value, haloValue, Tolerance);
            Assert.AreEqual(0.9f, halo.a, Tolerance);
        }

        // A white or grey Shooter must not get a made-up hue (hue 0 would turn it red).
        [Test]
        public void Halo_GreyColour_KeepsItsColour()
        {
            var halo = EffectCurves.Halo(new Color(0.9f, 0.9f, 0.92f), 0.15f, 0.5f);

            Assert.AreEqual(0.9f, halo.r, Tolerance);
            Assert.AreEqual(0.9f, halo.g, Tolerance);
            Assert.AreEqual(0.92f, halo.b, Tolerance);
            Assert.AreEqual(0.5f, halo.a, Tolerance);
        }

        [Test]
        public void TrailFade_ThreeCopies_FadeStepwiseWithoutVanishing()
        {
            Assert.AreEqual(0.75f, EffectCurves.TrailFade(1, 3), Tolerance);
            Assert.AreEqual(0.5f, EffectCurves.TrailFade(2, 3), Tolerance);
            Assert.AreEqual(0.25f, EffectCurves.TrailFade(3, 3), Tolerance);
        }

        [Test]
        public void TrailFade_NoCopies_IsZero()
        {
            Assert.AreEqual(0f, EffectCurves.TrailFade(1, 0), Tolerance);
        }

        [Test]
        public void EaseInOut_EndsAndMiddle()
        {
            Assert.AreEqual(0f, EffectCurves.EaseInOut(0f), Tolerance);
            Assert.AreEqual(0.5f, EffectCurves.EaseInOut(0.5f), Tolerance);
            Assert.AreEqual(1f, EffectCurves.EaseInOut(1f), Tolerance);
            Assert.Less(EffectCurves.EaseInOut(0.25f), 0.25f, "slow start");
        }

        [Test]
        public void EaseOut_FastStartGentleStop()
        {
            Assert.AreEqual(0f, EffectCurves.EaseOut(0f), Tolerance);
            Assert.Greater(EffectCurves.EaseOut(0.25f), 0.25f);
            Assert.AreEqual(1f, EffectCurves.EaseOut(1f), Tolerance);
        }

        // Surprise flip: full width, nothing at the middle (where the Colour changes), full width again.
        [Test]
        public void FlipScaleX_NarrowsToNothingAtTheMiddle()
        {
            Assert.AreEqual(1f, EffectCurves.FlipScaleX(0f), Tolerance);
            Assert.AreEqual(0f, EffectCurves.FlipScaleX(0.5f), Tolerance);
            Assert.AreEqual(1f, EffectCurves.FlipScaleX(1f), Tolerance);
        }

        // Tube: starts below its place, rises past it, settles exactly on it.
        [Test]
        public void RiseOffset_StartsBelowOvershootsAndSettles()
        {
            Assert.AreEqual(-1f, EffectCurves.RiseOffset(0f, 1f, 0.12f), Tolerance);
            Assert.Greater(EffectCurves.RiseOffset(0.85f, 1f, 0.12f), 0f, "overshoot above its place");
            Assert.AreEqual(0f, EffectCurves.RiseOffset(1f, 1f, 0.12f), Tolerance);
        }

        [Test]
        public void PulseMix_WeakestAtTheEndsStrongestMidway()
        {
            Assert.AreEqual(0.35f, EffectCurves.PulseMix(0f, 0.35f), Tolerance);
            Assert.AreEqual(1f, EffectCurves.PulseMix(0.5f, 0.35f), Tolerance);
            Assert.AreEqual(0.35f, EffectCurves.PulseMix(1f, 0.35f), Tolerance);
        }

        [Test]
        public void Arc_RisesAtTheMiddleAndEndsOnTheTarget()
        {
            var from = new Vector2(0f, 0f);
            var to = new Vector2(4f, 0f);

            AssertNear(from, EffectCurves.Arc(from, to, 0f, 1.2f));
            AssertNear(new Vector2(2f, 1.2f), EffectCurves.Arc(from, to, 0.5f, 1.2f));
            AssertNear(to, EffectCurves.Arc(from, to, 1f, 1.2f));
        }

        [Test]
        public void FlyScale_PeaksMidFlight()
        {
            Assert.AreEqual(1f, EffectCurves.FlyScale(0f, 1.25f), Tolerance);
            Assert.AreEqual(1.25f, EffectCurves.FlyScale(0.5f, 1.25f), Tolerance);
            Assert.AreEqual(1f, EffectCurves.FlyScale(1f, 1.25f), Tolerance);
        }

        [Test]
        public void LandSquash_SquashesMidwayAndSettles()
        {
            var squash = new Vector2(1.15f, 0.85f);

            AssertNear(Vector2.one, EffectCurves.LandSquash(0f, 0.15f, squash));
            AssertNear(squash, EffectCurves.LandSquash(0.075f, 0.15f, squash));
            AssertNear(Vector2.one, EffectCurves.LandSquash(0.15f, 0.15f, squash));
        }

        private static void AssertNear(Vector2 expected, Vector2 actual)
        {
            Assert.AreEqual(expected.x, actual.x, Tolerance);
            Assert.AreEqual(expected.y, actual.y, Tolerance);
        }
    }
}
