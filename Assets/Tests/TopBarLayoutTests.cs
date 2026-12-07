using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 40 (D74): the top bar's parts on one centre line with even spacing, on every aspect (Module 43 sizes).
    /// Module 47 (D82): the avatar button at the far left, the pills narrower but at least their minimum width, nothing
    /// overlapping, on every D61 aspect. Module 48 (D83): the larger sizes.
    /// </summary>
    public sealed class TopBarLayoutTests
    {
        private const float Epsilon = 0.001f;

        // UiConfig's defaults (Module 43; Module 47: margin, gap and the avatar; Module 48: the larger icons, plus, avatar
        // and text, the smaller settings button).
        private const float Margin = 0.5f;
        private const float Gap = 0.6f;
        private const float PillHeight = 1.4f;
        private const float IconSize = 2f;
        private const float Overlap = 0.33f;
        private const float PlusSize = 1.37f;
        private const float SettingsSize = 1.4f;
        private const float PlusInset = 0.46f;
        private const float AvatarSize = 2.333f;
        private const float PillMinWidth = 4.9f;

        // Module 48: the pill text's font size and its minimum. The display font draws 0.1 units per em per font size
        // unit (0.76 at 7.6, Module 43 measure); a digit is about 0.565 em.
        private const float FontSize = 10f;
        private const float MinFontSize = 5f;
        private const float UnitsPerEmPerFontSize = 0.1f;
        private const float DigitEms = 3.955f / 7f;

        private static readonly TopBarSizes Sizes =
            new TopBarSizes(Margin, Gap, PillHeight, IconSize, Overlap, PlusSize, SettingsSize, 0.12f, PlusInset, AvatarSize);

        private static MenuLayout Menu(float width, float height, Rect safe) =>
            MenuLayout.From(ScreenLayout.Compute(new Vector2(width, height), safe), 3.83f, 2.1f, 1.82675f);

        private static MenuLayout Menu(float width, float height) => Menu(width, height, new Rect(0f, 0f, width, height));

        private static TopBarLayout For(Rect bar) => TopBarLayout.From(bar, Sizes);

        [TestCase(1080f, 1920f)]
        [TestCase(1080f, 2400f)]
        [TestCase(1920f, 1080f)]
        public void Parts_OnOneCentreLine(float width, float height)
        {
            var bar = Menu(width, height).TopBar;
            var parts = For(bar);
            var y = bar.center.y;

            Assert.AreEqual(y, parts.Avatar.y, Epsilon);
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

        // Margin, gap, gap, gap, margin between what is drawn: avatar, heart, heart pill, coin, coin pill, settings.
        [TestCase(1080f, 1920f)]
        [TestCase(1080f, 2400f)]
        [TestCase(1920f, 1080f)]
        public void Parts_EvenlySpacedInsideTheColumn(float width, float height)
        {
            var bar = Menu(width, height).TopBar;
            var parts = For(bar);

            Assert.AreEqual(Margin, parts.Avatar.x - AvatarSize / 2f - bar.xMin, Epsilon, "left margin");
            Assert.AreEqual(Gap, parts.HeartIcon.x - IconSize / 2f - (parts.Avatar.x + AvatarSize / 2f), Epsilon, "avatar to heart");
            Assert.AreEqual(Gap, parts.CoinIcon.x - IconSize / 2f - parts.HeartPill.xMax, Epsilon, "heart to coin");
            Assert.AreEqual(Gap, parts.Settings.x - SettingsSize / 2f - parts.CoinPill.xMax, Epsilon, "coin to settings");
            Assert.AreEqual(Margin, bar.xMax - parts.Settings.x - SettingsSize / 2f, Epsilon, "right margin");
        }

        // Module 47: on every D61 aspect, with and without the notch and home bar insets, the avatar sits at the far left,
        // nothing overlaps and both pills keep at least their minimum width (the bar is the 18-unit column everywhere).
        [TestCase(1080f, 1920f, 0f, 0f)]
        [TestCase(1170f, 2532f, 0f, 0f)]
        [TestCase(1170f, 2532f, 141f, 102f)]
        [TestCase(1080f, 2400f, 0f, 0f)]
        [TestCase(1080f, 2520f, 0f, 0f)]
        [TestCase(1920f, 1080f, 0f, 0f)]
        public void Avatar_FarLeft_NothingOverlaps_PillsAtLeastTheirMinimum(float width, float height, float bottomInset, float topInset)
        {
            var bar = Menu(width, height, new Rect(0f, bottomInset, width, height - bottomInset - topInset)).TopBar;
            var parts = For(bar);

            Assert.AreEqual(2f * Layout.ReferenceHalfWidth, bar.width, Epsilon, "the reference column");
            Assert.IsTrue(parts.IsClear(Sizes), "in order, inside the bar, nothing overlapping");
            Assert.Less(parts.Avatar.x, parts.HeartIcon.x, "the avatar first");
            Assert.GreaterOrEqual(parts.HeartPill.width, PillMinWidth, "heart pill");
            Assert.GreaterOrEqual(parts.CoinPill.width, PillMinWidth, "coin pill");
            Assert.LessOrEqual(AvatarSize, bar.height, "the disc fits the bar's height");
        }

        // Module 48: the pills are what the plan computed: (18 - 1 - 2.333 - 1.4 - 1.8 - 1.34) / 2.
        [Test]
        public void PillWidth_ReferenceColumn_AboutFivePointZeroSix()
        {
            var parts = For(Menu(1080f, 1920f).TopBar);

            Assert.AreEqual(5.0635f, parts.HeartPill.width, Epsilon);
        }

        // Module 43: the square "+" sits on the pill's right end, its centre the inset inside it, reaching a little past it.
        [Test]
        public void Icon_OverhangsThePillsLeftEnd_PlusOnItsRightEnd()
        {
            var parts = For(Menu(1080f, 1920f).TopBar);

            Assert.Less(parts.CoinIcon.x - IconSize / 2f, parts.CoinPill.xMin);
            Assert.Greater(parts.CoinIcon.x + IconSize / 2f, parts.CoinPill.xMin);
            Assert.AreEqual(PlusInset, parts.CoinPill.xMax - parts.CoinPlus.x, Epsilon, "coin plus");
            Assert.AreEqual(PlusInset, parts.HeartPill.xMax - parts.HeartPlus.x, Epsilon, "hearts plus");
            Assert.Greater(parts.CoinPlus.x + PlusSize / 2f, parts.CoinPill.xMax, "over the end");
            Assert.Less(parts.CoinPlus.x + PlusSize / 2f, parts.Settings.x - SettingsSize / 2f, "clear of the settings button");
        }

        // Module 48 (replaces Module 47's six digits at full size): at the 60 px text the box holds up to four digits at
        // full size; a six-digit amount shrinks through the pill text's auto-size and still fits above the minimum.
        [Test]
        public void Text_BetweenIconAndPlus_FourDigitsAtFullSize_SixAboveTheMinimum()
        {
            var parts = For(Menu(1080f, 1920f).TopBar);

            Assert.GreaterOrEqual(parts.CoinText.xMin, parts.CoinIcon.x + IconSize / 2f);
            Assert.LessOrEqual(parts.CoinText.xMax, parts.CoinPlus.x - PlusSize / 2f);
            Assert.GreaterOrEqual(parts.CoinText.width, 4f * DigitEms * FontSize * UnitsPerEmPerFontSize, "four digits at full size");
            Assert.Less(parts.CoinText.width, 6f * DigitEms * FontSize * UnitsPerEmPerFontSize, "six digits shrink");
            Assert.GreaterOrEqual(parts.CoinText.width, 6f * DigitEms * MinFontSize * UnitsPerEmPerFontSize, "but fit above the minimum");
            Assert.AreEqual(parts.CoinText.width, parts.HeartText.width, Epsilon);
        }

        // An avatar size of 0 is the bar before Module 47: no room is taken at the left.
        [Test]
        public void NoAvatar_PillsTakeTheRoom()
        {
            var bar = Menu(1080f, 1920f).TopBar;
            var without = TopBarLayout.From(bar, new TopBarSizes(Margin, Gap, PillHeight, IconSize, Overlap, PlusSize, SettingsSize, 0.12f, PlusInset));

            Assert.AreEqual(For(bar).HeartPill.width + (AvatarSize + Gap) / 2f, without.HeartPill.width, Epsilon);
        }
    }
}
