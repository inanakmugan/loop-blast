using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 44, third follow-up: a booster's disc is never transparent (off, it is darkened by a tint); a locked icon is
    /// greyed and pale; a disabled booster's icon, badge, plus and count are dimmed over the opaque disc. UiConfig defaults.
    /// </summary>
    public sealed class BoosterDiscStyleTests
    {
        private const float Tolerance = 0.0001f;

        private UiConfig config;

        [SetUp]
        public void SetUp() => config = ScriptableObject.CreateInstance<UiConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        // Enabled, disabled, locked (enabled or not) and empty (an Empty booster is not locked; enabled or not).
        [TestCase(true, false, TestName = "DiscColor_Enabled_Opaque")]
        [TestCase(false, false, TestName = "DiscColor_Disabled_Opaque")]
        [TestCase(true, true, TestName = "DiscColor_LockedEnabled_Opaque")]
        [TestCase(false, true, TestName = "DiscColor_LockedDisabled_Opaque")]
        public void DiscColor_EveryState_AlphaOne(bool isEnabled, bool isLocked)
        {
            var color = BoosterDiscStyle.DiscColor(isEnabled, isLocked, config.BoosterDiscOffTint);

            Assert.AreEqual(1f, color.a, Tolerance, "the Queue never shows through the disc");
        }

        [Test]
        public void DiscColor_OffTintWhileLockedOrDisabled_WhiteWhileUsable()
        {
            var off = config.BoosterDiscOffTint;

            Assert.AreEqual(Color.white, BoosterDiscStyle.DiscColor(true, false, off), "usable (Available or Empty)");
            AssertRgb(off, BoosterDiscStyle.DiscColor(false, false, off), "disabled");
            AssertRgb(off, BoosterDiscStyle.DiscColor(true, true, off), "locked");
            AssertRgb(off, BoosterDiscStyle.DiscColor(false, true, off), "locked and disabled");
        }

        [Test]
        public void DiscColor_TranslucentTint_StillOpaque()
        {
            Assert.AreEqual(1f, BoosterDiscStyle.DiscColor(false, false, new Color(0.5f, 0.5f, 0.5f, 0.2f)).a, Tolerance);
        }

        // Locked: the greying tint at the locked alpha, whether or not the booster could otherwise be used.
        [TestCase(true)]
        [TestCase(false)]
        public void IconColor_Locked_TintAtTheLockedAlpha(bool isEnabled)
        {
            var color = BoosterDiscStyle.IconColor(isEnabled, true, config.BoosterLockedIconTint, config.BoosterLockedIconAlpha, Layout.BoosterDisabledAlpha);

            AssertRgb(config.BoosterLockedIconTint, color, "greyed");
            Assert.AreEqual(config.BoosterLockedIconAlpha, color.a, Tolerance, "pale");
        }

        [Test]
        public void IconColor_DisabledDimmed_EnabledFull()
        {
            var disabled = BoosterDiscStyle.IconColor(false, false, config.BoosterLockedIconTint, config.BoosterLockedIconAlpha, Layout.BoosterDisabledAlpha);
            var enabled = BoosterDiscStyle.IconColor(true, false, config.BoosterLockedIconTint, config.BoosterLockedIconAlpha, Layout.BoosterDisabledAlpha);

            AssertRgb(Color.white, disabled, "its own colours");
            Assert.AreEqual(Layout.BoosterDisabledAlpha, disabled.a, Tolerance);
            Assert.AreEqual(Color.white, enabled);
        }

        // The badge, "+" and count: full while usable, the disabled alpha otherwise.
        [Test]
        public void PartAlpha_DisabledDimmed_EnabledFull()
        {
            Assert.AreEqual(1f, BoosterDiscStyle.PartAlpha(true, Layout.BoosterDisabledAlpha), Tolerance);
            Assert.AreEqual(Layout.BoosterDisabledAlpha, BoosterDiscStyle.PartAlpha(false, Layout.BoosterDisabledAlpha), Tolerance);
        }

        private static void AssertRgb(Color expected, Color actual, string what)
        {
            Assert.AreEqual(expected.r, actual.r, Tolerance, what);
            Assert.AreEqual(expected.g, actual.g, Tolerance, what);
            Assert.AreEqual(expected.b, actual.b, Tolerance, what);
        }
    }
}
