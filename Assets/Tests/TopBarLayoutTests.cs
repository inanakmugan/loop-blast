using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>Module 40 (D74): the top bar's parts on one centre line with even spacing, on every aspect.</summary>
    public sealed class TopBarLayoutTests
    {
        private const float Epsilon = 0.001f;

        // UiConfig's defaults.
        private const float Margin = 0.5f;
        private const float Gap = 0.55f;
        private const float PillHeight = 1.5f;
        private const float IconSize = 1.8f;
        private const float Overlap = 0.55f;
        private const float PlusSize = 1.25f;
        private const float SettingsSize = 1.6f;

        private static MenuLayout Menu(float width, float height) =>
            MenuLayout.From(ScreenLayout.Compute(new Vector2(width, height), new Rect(0f, 0f, width, height)), 3.2f);

        private static TopBarLayout For(Rect bar) =>
            TopBarLayout.From(bar, new TopBarSizes(Margin, Gap, PillHeight, IconSize, Overlap, PlusSize, SettingsSize, 0.12f));

        [TestCase(1080f, 1920f)]
        [TestCase(1080f, 2400f)]
        [TestCase(1920f, 1080f)]
        public void Parts_OnOneCentreLine(float width, float height)
        {
            var bar = Menu(width, height).TopBar;
            var parts = For(bar);
            var y = bar.center.y;

            Assert.AreEqual(y, parts.HeartPill.center.y, Epsilon);
            Assert.AreEqual(y, parts.CoinPill.center.y, Epsilon);
            Assert.AreEqual(y, parts.HeartIcon.y, Epsilon);
            Assert.AreEqual(y, parts.CoinIcon.y, Epsilon);
            Assert.AreEqual(y, parts.HeartPlus.y, Epsilon);
            Assert.AreEqual(y, parts.CoinPlus.y, Epsilon);
            Assert.AreEqual(y, parts.HeartText.center.y, Epsilon);
            Assert.AreEqual(y, parts.CoinText.center.y, Epsilon);
            Assert.AreEqual(y, parts.Settings.y, Epsilon);
            Assert.AreEqual(parts.HeartPill.size, parts.CoinPill.size, "both pills alike");
        }

        // Margin, gap, gap, margin between what is drawn: heart, heart pill, coin, coin pill, settings.
        [TestCase(1080f, 1920f)]
        [TestCase(1080f, 2400f)]
        [TestCase(1920f, 1080f)]
        public void Parts_EvenlySpacedInsideTheColumn(float width, float height)
        {
            var bar = Menu(width, height).TopBar;
            var parts = For(bar);

            Assert.AreEqual(Margin, parts.HeartIcon.x - IconSize / 2f - bar.xMin, Epsilon, "left margin");
            Assert.AreEqual(Gap, parts.CoinIcon.x - IconSize / 2f - parts.HeartPill.xMax, Epsilon, "heart to coin");
            Assert.AreEqual(Gap, parts.Settings.x - SettingsSize / 2f - parts.CoinPill.xMax, Epsilon, "coin to settings");
            Assert.AreEqual(Margin, bar.xMax - parts.Settings.x - SettingsSize / 2f, Epsilon, "right margin");
        }

        [Test]
        public void Icon_OverhangsThePillsLeftEnd_PlusInsideItsRightEnd()
        {
            var parts = For(Menu(1080f, 1920f).TopBar);

            Assert.Less(parts.CoinIcon.x - IconSize / 2f, parts.CoinPill.xMin);
            Assert.Greater(parts.CoinIcon.x + IconSize / 2f, parts.CoinPill.xMin);
            Assert.AreEqual(parts.CoinPill.yMax - parts.CoinPlus.y, parts.CoinPill.xMax - parts.CoinPlus.x, Epsilon, "centred in the round end");
            Assert.LessOrEqual(parts.CoinPlus.x + PlusSize / 2f, parts.CoinPill.xMax + Epsilon);
        }

        // The longest amount (MaxCoins is seven digits) at the default font: 3.955 em of Lilita One, 0.85 units per em.
        [Test]
        public void Text_BetweenIconAndPlus_HoldsTheLongestAmount()
        {
            var parts = For(Menu(1080f, 1920f).TopBar);

            Assert.GreaterOrEqual(parts.CoinText.xMin, parts.CoinIcon.x + IconSize / 2f);
            Assert.LessOrEqual(parts.CoinText.xMax, parts.CoinPlus.x - PlusSize / 2f);
            Assert.GreaterOrEqual(parts.CoinText.width, 3.955f * 0.85f);
            Assert.AreEqual(parts.CoinText.width, parts.HeartText.width, Epsilon);
        }
    }
}
