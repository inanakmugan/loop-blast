using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 33 follow-up: the win screen's reward card keeps its coin icon and its amount inside the card with a
    /// margin, and a full row at any reward card capacity fits the win screen the same way (scaled as one).
    /// </summary>
    public sealed class RewardCardLayoutTests
    {
        private const float Epsilon = 1e-4f;

        private static float HalfWidth => UiLayout.RewardCardSize.x / 2f;

        private static float HalfHeight => UiLayout.RewardCardSize.y / 2f;

        [Test]
        public void Icon_InsideTheCardWithPadding()
        {
            var center = RewardCardLayout.IconCenter;
            var half = UiLayout.RewardCardIconSize / 2f;

            Assert.LessOrEqual(center.y + half, HalfHeight - UiLayout.RewardCardPadding + Epsilon, "top margin");
            Assert.LessOrEqual(half, HalfWidth - UiLayout.RewardCardPadding + Epsilon, "side margins");
            Assert.AreEqual(0f, center.x, Epsilon);
        }

        [Test]
        public void Amount_UnderTheIconAndInsideTheCard()
        {
            var icon = RewardCardLayout.IconCenter;
            var amount = RewardCardLayout.AmountCenter;
            var textHalf = UiLayout.RewardCardTextHeight / 2f;

            Assert.Less(amount.y + textHalf, icon.y - UiLayout.RewardCardIconSize / 2f + Epsilon, "under the icon");
            Assert.GreaterOrEqual(amount.y - textHalf, -HalfHeight + UiLayout.RewardCardPadding - Epsilon, "above the bottom margin");
        }

        [Test]
        public void RowScale_OneCard_Unscaled()
        {
            Assert.AreEqual(1f, RewardCardLayout.RowScale(1));
        }

        // Every count up to the largest capacity UiConfig accepts: the scaled row stays inside the win screen.
        [Test]
        public void Row_EveryCountUpToMaxCapacity_FitsTheWinScreen()
        {
            for (var count = 1; count <= UiConfig.MaxRewardCardCapacity; count++)
            {
                var scale = RewardCardLayout.RowScale(count);
                var left = RewardCardLayout.CardX(0, count) - HalfWidth * scale;
                var right = RewardCardLayout.CardX(count - 1, count) + HalfWidth * scale;

                Assert.That(scale, Is.GreaterThan(0f).And.LessThanOrEqualTo(1f), $"{count} cards");
                Assert.LessOrEqual(right - left, RewardCardLayout.AvailableWidth + Epsilon, $"{count} cards fit");
                Assert.AreEqual(0f, (left + right) / 2f, Epsilon, $"{count} cards are centred");
            }
        }

        [Test]
        public void CardX_TwoCards_SymmetricAroundTheCentre()
        {
            Assert.AreEqual(-RewardCardLayout.CardX(1, 2), RewardCardLayout.CardX(0, 2), Epsilon);
        }
    }
}
