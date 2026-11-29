using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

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

        // UiConfig tierRewardCardScale's default (Module 39).
        private const float TierScale = 0.6f;

        // Module 39: an event card of UiConfig's default size and parts.
        private static readonly Vector2 CardSize = new Vector2(13.5f, 3.6f);
        private const float IconSize = 1.2f;
        private const float CheckSize = 0.9f;
        private const float Gap = 0.2f;
        private const float NoteIconSize = 1f;

        [Test]
        public void ScreenSize_WithoutEventCards_TheModule33Size()
        {
            Assert.AreEqual(UiLayout.WinScreenSize, EventCardLayout.ScreenSize(0, 0, CardHeight, TierScale, MaxHeight));
            Assert.AreEqual(UiLayout.WinScreenSize.x, EventCardLayout.ScreenSize(2, 1, CardHeight, TierScale, MaxHeight).x, "the width stays");
        }

        // D71: the height follows the rows shown, so there is no empty space under a single event card.
        [Test]
        public void ScreenHeight_FollowsTheCardsAndTheTierRow()
        {
            var one = EventCardLayout.ScreenHeight(1, 0, CardHeight, TierScale, MaxHeight);
            var oneWithTier = EventCardLayout.ScreenHeight(1, 1, CardHeight, TierScale, MaxHeight);
            var two = EventCardLayout.ScreenHeight(2, 0, CardHeight, TierScale, MaxHeight);
            var twoWithTier = EventCardLayout.ScreenHeight(2, 1, CardHeight, TierScale, MaxHeight);

            Assert.Less(one, two, "one card is shorter than two");
            Assert.Less(one, oneWithTier, "the tier row adds height");
            Assert.Less(two, twoWithTier);
            Assert.AreEqual(EventCardLayout.NeededHeight(1, 0, CardHeight, TierScale), one, Epsilon, "exactly what one card needs");
            Assert.AreEqual(CardHeight + EventCardLayout.RowGap, two - one, Epsilon, "a second card adds its height and a gap");
            Assert.LessOrEqual(twoWithTier, MaxHeight);
            Assert.GreaterOrEqual(one, UiLayout.WinScreenSize.y);
        }

        [Test]
        public void ScreenHeight_ClampedToTheMaximum()
        {
            Assert.AreEqual(UiLayout.WinScreenSize.y + 1f, EventCardLayout.ScreenHeight(2, 1, CardHeight, TierScale, UiLayout.WinScreenSize.y + 1f), Epsilon);
            Assert.AreEqual(UiLayout.WinScreenSize.y, EventCardLayout.ScreenHeight(1, 0, 0.1f, TierScale, MaxHeight), Epsilon, "never below the Module 33 height");
        }

        // Module 39: tier reward cards are coin cards at most TierScale large, smaller when many share the row.
        [Test]
        public void TierRowHeight_CardsAtMostTheTierScale_SmallerWhenCrowded()
        {
            Assert.AreEqual(0f, EventCardLayout.TierRowHeight(0, TierScale));
            Assert.AreEqual(UiLayout.RewardCardSize.y * TierScale, EventCardLayout.TierRowHeight(1, TierScale), Epsilon);
            Assert.LessOrEqual(EventCardLayout.TierRowHeight(UiConfig.MaxTierRewardCardCapacity, TierScale), EventCardLayout.TierRowHeight(1, TierScale));
        }

        // The last row sits right above the buttons on the fitted screen: no empty space under it.
        [TestCase(1, 0)]
        [TestCase(1, 1)]
        [TestCase(2, 0)]
        [TestCase(2, 3)]
        public void FittedScreen_LastRowRightAboveTheButtons(int cards, int tierCount)
        {
            var height = EventCardLayout.ScreenHeight(cards, tierCount, CardHeight, TierScale, MaxHeight);
            var lastBottom = tierCount > 0
                ? EventCardLayout.TierRowY(height, cards, CardHeight, tierCount, TierScale) - EventCardLayout.TierRowHeight(tierCount, TierScale) / 2f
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
            var tier = EventCardLayout.TierRowY(height, 2, CardHeight, 1, TierScale);
            var tierHalf = EventCardLayout.TierRowHeight(1, TierScale) / 2f;
            var buttonsTop = EventCardLayout.ButtonsY(height) + UiLayout.DialogButtonSize.y / 2f;

            Assert.LessOrEqual(first + CardHeight / 2f, coinBottom, "the first card under the coins");
            Assert.LessOrEqual(second + CardHeight / 2f, first - CardHeight / 2f, "the Pixel Pass card under the Win Streak card");
            Assert.LessOrEqual(tier + tierHalf, second - CardHeight / 2f, "the tier rewards under the cards");
            Assert.Greater(tier - tierHalf, buttonsTop, "above the buttons");
            Assert.LessOrEqual(EventCardLayout.NeededHeight(2, 1, CardHeight, TierScale), height);
        }

        // Module 39 (D73): the check has its own column and never overlaps a count or a label.
        [Test]
        public void CheckRect_NeverOverlapsTheTexts()
        {
            var check = EventCardLayout.CheckRect(CardSize, CheckSize);

            Assert.IsFalse(check.Overlaps(EventCardLayout.GoalRect(CardSize, CheckSize, Gap)), "goal");
            Assert.IsFalse(check.Overlaps(EventCardLayout.ValueRect(CardSize)), "value");
            Assert.IsFalse(check.Overlaps(EventCardLayout.AddedRect(CardSize)), "added");
            Assert.IsFalse(check.Overlaps(EventCardLayout.TitleRect(CardSize, IconSize, Gap)), "title");
            Assert.IsFalse(check.Overlaps(EventCardLayout.NoteRect(CardSize, NoteIconSize, Gap)), "note");
            Assert.LessOrEqual(check.xMax, CardSize.x / 2f, "inside the card");
        }

        [Test]
        public void IconsAndTexts_EachInItsOwnPlace()
        {
            var titleIcon = EventCardLayout.TitleIconRect(CardSize, IconSize);
            var title = EventCardLayout.TitleRect(CardSize, IconSize, Gap);
            var value = EventCardLayout.ValueRect(CardSize);
            var noteIcon = EventCardLayout.NoteIconRect(CardSize, NoteIconSize);
            var note = EventCardLayout.NoteRect(CardSize, NoteIconSize, Gap);
            var added = EventCardLayout.AddedRect(CardSize);

            Assert.IsFalse(titleIcon.Overlaps(title), "the event icon left of the title");
            Assert.IsFalse(title.Overlaps(value), "the title clear of the value");
            Assert.IsFalse(noteIcon.Overlaps(note), "the chest left of the note");
            Assert.IsFalse(note.Overlaps(added), "the note clear of the added line");
            Assert.GreaterOrEqual(titleIcon.yMin, -CardSize.y / 2f);
            Assert.LessOrEqual(titleIcon.yMax, CardSize.y / 2f, "the icon inside the card");
            Assert.GreaterOrEqual(noteIcon.yMin, -CardSize.y / 2f, "the chest inside the card");
        }

        [Test]
        public void BarWidth_EndsAtTheGoal()
        {
            var goal = EventCardLayout.GoalRect(CardSize, CheckSize, Gap);
            var width = EventCardLayout.BarWidth(CardSize, CheckSize, Gap);

            Assert.Greater(width, 0f);
            Assert.AreEqual(goal.xMin, EventCardLayout.ContentLeft(CardSize) + width, Epsilon);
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
