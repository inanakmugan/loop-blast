using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 37: the win screen's rows measured from its top edge (the 15-unit screen keeps its Module 33 places) and
    /// the sequence: count-up, each event card's fill in turn, then the tier rewards one by one.
    /// </summary>
    public sealed class EventCardLayoutTests
    {
        private const float Epsilon = 1e-4f;
        private const float CardHeight = 3.6f;
        private const float CountUp = 0.6f;
        private const float Fill = 0.5f;
        private const float Delay = 0.25f;
        private const float Reveal = 0.3f;

        private const float MaxHeight = 26f;

        [Test]
        public void ScreenSize_WithoutEventCards_TheModule33Size()
        {
            Assert.AreEqual(UiLayout.WinScreenSize, EventCardLayout.ScreenSize(0, false, CardHeight, MaxHeight));
            Assert.AreEqual(UiLayout.WinScreenSize.x, EventCardLayout.ScreenSize(2, true, CardHeight, MaxHeight).x, "the width stays");
        }

        // D71: the height follows the rows shown, so there is no empty space under a single event card.
        [Test]
        public void ScreenHeight_FollowsTheCardsAndTheTierRow()
        {
            var one = EventCardLayout.ScreenHeight(1, false, CardHeight, MaxHeight);
            var oneWithTier = EventCardLayout.ScreenHeight(1, true, CardHeight, MaxHeight);
            var two = EventCardLayout.ScreenHeight(2, false, CardHeight, MaxHeight);
            var twoWithTier = EventCardLayout.ScreenHeight(2, true, CardHeight, MaxHeight);

            Assert.Less(one, two, "one card is shorter than two");
            Assert.Less(one, oneWithTier, "the tier row adds height");
            Assert.Less(two, twoWithTier);
            Assert.AreEqual(EventCardLayout.NeededHeight(1, false, CardHeight), one, Epsilon, "exactly what one card needs");
            Assert.AreEqual(CardHeight + EventCardLayout.RowGap, two - one, Epsilon, "a second card adds its height and a gap");
            Assert.LessOrEqual(twoWithTier, MaxHeight);
            Assert.GreaterOrEqual(one, UiLayout.WinScreenSize.y);
        }

        [Test]
        public void ScreenHeight_ClampedToTheMaximum()
        {
            Assert.AreEqual(UiLayout.WinScreenSize.y + 1f, EventCardLayout.ScreenHeight(2, true, CardHeight, UiLayout.WinScreenSize.y + 1f), Epsilon);
            Assert.AreEqual(UiLayout.WinScreenSize.y, EventCardLayout.ScreenHeight(1, false, 0.1f, MaxHeight), Epsilon, "never below the Module 33 height");
        }

        // The last row sits right above the buttons on the fitted screen: no empty space under it.
        [TestCase(1, false)]
        [TestCase(1, true)]
        [TestCase(2, false)]
        [TestCase(2, true)]
        public void FittedScreen_LastRowRightAboveTheButtons(int cards, bool hasTierRow)
        {
            var height = EventCardLayout.ScreenHeight(cards, hasTierRow, CardHeight, MaxHeight);
            var lastBottom = hasTierRow
                ? EventCardLayout.TierRowY(height, cards, CardHeight) + EventCardLayout.TierIconSize / 2f - EventCardLayout.TierRowHeight
                : EventCardLayout.EventCardY(height, cards - 1, CardHeight) - CardHeight / 2f;
            var buttonsTop = EventCardLayout.ButtonsY(height) + UiLayout.DialogButtonSize.y / 2f;

            Assert.Greater(lastBottom, buttonsTop, "no overlap");
            Assert.LessOrEqual(lastBottom - buttonsTop, EventCardLayout.RowGap + UiLayout.ButtonShadowDrop + Epsilon, "no empty space");
        }

        // D71: every event card shows at once after the coin count-up; their bars still fill in turn.
        [Test]
        public void AreCardsShown_AllTogetherAfterTheCountUp()
        {
            Assert.IsFalse(EventCardLayout.AreCardsShown(CountUp - 0.01f, CountUp));
            Assert.IsTrue(EventCardLayout.AreCardsShown(CountUp, CountUp));
            Assert.AreEqual(0f, EventCardLayout.CardProgress(CountUp, 1, CountUp, Fill, Delay), "the second card shows unfilled");
        }

        // The rows of Module 33 on the 15-unit screen: subtitle 4.4, coin cards 0.4, buttons -4.6.
        [Test]
        public void Rows_SmallScreen_Module33Places()
        {
            var height = UiLayout.WinScreenSize.y;

            Assert.AreEqual(4.4f, EventCardLayout.SubtitleY(height), Epsilon);
            Assert.AreEqual(0.4f, EventCardLayout.CoinCardsY(height), Epsilon);
            Assert.AreEqual(-4.6f, EventCardLayout.ButtonsY(height), Epsilon);
        }

        [Test]
        public void Rows_TallScreen_StackedWithoutOverlap()
        {
            const float height = 26f;
            var coinBottom = EventCardLayout.CoinCardsY(height) - UiLayout.RewardCardSize.y / 2f;
            var first = EventCardLayout.EventCardY(height, 0, CardHeight);
            var second = EventCardLayout.EventCardY(height, 1, CardHeight);
            var tier = EventCardLayout.TierRowY(height, 2, CardHeight);
            var buttonsTop = EventCardLayout.ButtonsY(height) + UiLayout.DialogButtonSize.y / 2f;

            Assert.LessOrEqual(first + CardHeight / 2f, coinBottom, "the first card under the coins");
            Assert.LessOrEqual(second + CardHeight / 2f, first - CardHeight / 2f, "the Pixel Pass card under the Win Streak card");
            Assert.LessOrEqual(tier + EventCardLayout.TierIconSize / 2f, second - CardHeight / 2f, "the tier rewards under the cards");
            Assert.Greater(tier - EventCardLayout.TierRowHeight + EventCardLayout.TierIconSize / 2f, buttonsTop, "above the buttons");
            Assert.LessOrEqual(EventCardLayout.NeededHeight(2, CardHeight), height);
        }

        [Test]
        public void CardProgress_CountUpFirstThenEachCardInTurn()
        {
            Assert.AreEqual(0f, EventCardLayout.CardProgress(CountUp, 0, CountUp, Fill, Delay), "the count-up runs first");
            Assert.AreEqual(0.5f, EventCardLayout.CardProgress(CountUp + Delay + Fill / 2f, 0, CountUp, Fill, Delay), Epsilon);
            Assert.AreEqual(1f, EventCardLayout.CardProgress(CountUp + Delay + Fill, 0, CountUp, Fill, Delay), Epsilon);
            Assert.AreEqual(0f, EventCardLayout.CardProgress(CountUp + Delay + Fill, 1, CountUp, Fill, Delay), "the Pixel Pass card waits");
            Assert.AreEqual(1f, EventCardLayout.CardProgress(CountUp + 2f * (Delay + Fill), 1, CountUp, Fill, Delay), Epsilon);
        }

        [Test]
        public void RewardsShown_AfterTheCardsOneByOne()
        {
            var start = EventCardLayout.CardStart(2, CountUp, Fill, Delay);

            Assert.AreEqual(0, EventCardLayout.RewardsShown(start - 0.01f, 3, 2, CountUp, Fill, Delay, Reveal));
            Assert.AreEqual(1, EventCardLayout.RewardsShown(start, 3, 2, CountUp, Fill, Delay, Reveal));
            Assert.AreEqual(1, EventCardLayout.RewardsShown(start + Reveal * 0.9f, 3, 2, CountUp, Fill, Delay, Reveal));
            Assert.AreEqual(2, EventCardLayout.RewardsShown(start + Reveal * 1.1f, 3, 2, CountUp, Fill, Delay, Reveal));
            Assert.AreEqual(3, EventCardLayout.RewardsShown(start + 10f, 3, 2, CountUp, Fill, Delay, Reveal), "never more than there are");
            Assert.AreEqual(3, EventCardLayout.RewardsShown(start, 3, 2, CountUp, Fill, Delay, 0f), "no reveal time: all at once");
        }
    }
}
