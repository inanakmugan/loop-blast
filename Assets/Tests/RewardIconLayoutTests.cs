using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>Module 39 follow-up: the shared amount size under reward icons, and an icon left of a centred line.</summary>
    public sealed class RewardIconLayoutTests
    {
        private const float FontPerSide = 3.6f;
        private const float GapFraction = 0.08f;
        private const float Epsilon = 1e-4f;

        [Test]
        public void Amount_GrowsWithTheIcon()
        {
            Assert.AreEqual(2f * RewardIconLayout.AmountFontSize(1f, FontPerSide), RewardIconLayout.AmountFontSize(2f, FontPerSide), Epsilon);
        }

        // The amount line's top stays under the icon's bottom by the gap, at any icon side.
        [TestCase(0.9f)]
        [TestCase(1.1f)]
        [TestCase(1.6f)]
        public void AmountDrop_ClearOfTheIcon(float side)
        {
            var amountTop = -RewardIconLayout.AmountDrop(side, FontPerSide, GapFraction) + RewardIconLayout.AmountHeight(side, FontPerSide) / 2f;

            Assert.AreEqual(-side / 2f - side * GapFraction, amountTop, Epsilon);
        }

        [Test]
        public void StackHeight_IconGapAndAmount()
        {
            Assert.AreEqual(1f + GapFraction + RewardIconLayout.AmountHeight(1f, FontPerSide), RewardIconLayout.StackHeight(1f, FontPerSide, GapFraction), Epsilon);
        }

        // Module 39 follow-up 2: the reward glow is full at the core's edge, clear at the rim, falling all the way.
        [Test]
        public void GlowFalloff_FullAtTheCoreClearAtTheRim_Decreasing()
        {
            Assert.AreEqual(1f, RewardIconLayout.GlowFalloff(0f), Epsilon);
            Assert.AreEqual(0f, RewardIconLayout.GlowFalloff(1f), Epsilon);
            var previous = 1f;
            for (var t = 0.1f; t <= 1f; t += 0.1f)
            {
                var value = RewardIconLayout.GlowFalloff(t);
                Assert.LessOrEqual(value, previous, $"falls at {t}");
                previous = value;
            }
        }

        // Softer than the effects glow ((1 - t)^2): brighter through the middle, so it reads as light.
        [Test]
        public void GlowFalloff_BrighterMidwayThanTheEffectsGlow()
        {
            Assert.Greater(RewardIconLayout.GlowFalloff(0.5f), (1f - 0.5f) * (1f - 0.5f));
        }

        // The loss warning's heart and flame and the Win Streak screen's flame: left of the drawn text, a gap apart.
        [Test]
        public void LineIconX_LeftOfTheTextWithTheGap()
        {
            const float width = 6f;
            const float icon = 1.3f;
            const float gap = 0.3f;

            var x = RewardIconLayout.LineIconX(width, icon, gap);

            Assert.AreEqual(-width / 2f - gap, x + icon / 2f, Epsilon);
        }
    }
}
