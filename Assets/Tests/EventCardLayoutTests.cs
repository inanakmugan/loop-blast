using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 37: the win screen's rows measured from its top edge (the 15-unit screen keeps its Module 33 places) and
    /// the sequence: count-up, then each event card's fill in turn. Module 41 follow-up: no tier reward row; the rewards
    /// sit on their event card's note line.
    /// </summary>
    public sealed class EventCardLayoutTests
    {
        private const float Epsilon = 1e-4f;
        private const float CardHeight = 3.6f;
        private const float CountUp = 0.6f;
        private const float Fill = 0.5f;
        private const float Delay = 0.25f;

        private const float MaxHeight = 26f;

        // Module 39: an event card of UiConfig's default size and parts (Module 41 review fixes: taller, larger texts).
        private static readonly Vector2 CardSize = new Vector2(13.2f, 4.2f);
        private const float IconSize = 1.2f;
        private const float CheckSize = 0.9f;
        private const float Gap = 0.2f;
        private const float NoteIconSize = 1f;
        // Module 45 follow-ups: every text on the cream card at the 38 px card text size, the gain too.
        private const float TitleFont = 6.33f;
        private const float GoalFont = 6.33f;
        private const float GoalWidth = 3.2f;
        private const float NoteFont = 6.33f;
        private const float GainFont = 6.33f;

        [Test]
        public void ScreenSize_WithoutEventCards_TheModule33Size()
        {
            Assert.AreEqual(UiLayout.WinScreenSize, EventCardLayout.ScreenSize(0, CardHeight, MaxHeight));
            Assert.AreEqual(UiLayout.WinScreenSize.x, EventCardLayout.ScreenSize(2, CardHeight, MaxHeight).x, "the width stays");
        }

        // D71: the height follows the cards shown, so there is no empty space under a single event card.
        [Test]
        public void ScreenHeight_FollowsTheCards()
        {
            var one = EventCardLayout.ScreenHeight(1, CardHeight, MaxHeight);
            var two = EventCardLayout.ScreenHeight(2, CardHeight, MaxHeight);

            Assert.Less(one, two, "one card is shorter than two");
            Assert.AreEqual(EventCardLayout.NeededHeight(1, CardHeight), one, Epsilon, "exactly what one card needs");
            Assert.AreEqual(CardHeight + EventCardLayout.RowGap, two - one, Epsilon, "a second card adds its height and a gap");
            Assert.LessOrEqual(two, MaxHeight);
            Assert.GreaterOrEqual(one, UiLayout.WinScreenSize.y);
        }

        [Test]
        public void ScreenHeight_ClampedToTheMaximum()
        {
            Assert.AreEqual(UiLayout.WinScreenSize.y + 1f, EventCardLayout.ScreenHeight(2, CardHeight, UiLayout.WinScreenSize.y + 1f), Epsilon);
            Assert.AreEqual(UiLayout.WinScreenSize.y, EventCardLayout.ScreenHeight(1, 0.1f, MaxHeight), Epsilon, "never below the Module 33 height");
        }

        // The last card sits right above the buttons on the fitted screen: no empty space under it.
        [TestCase(1)]
        [TestCase(2)]
        public void FittedScreen_LastCardRightAboveTheButtons(int cards)
        {
            var height = EventCardLayout.ScreenHeight(cards, CardHeight, MaxHeight);
            var lastBottom = EventCardLayout.EventCardY(height, cards - 1, CardHeight) - CardHeight / 2f;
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
            var height = EventCardLayout.ScreenHeight(2, CardHeight, MaxHeight);
            var coinBottom = EventCardLayout.CoinCardsY(height) - UiLayout.RewardCardSize.y / 2f;
            var first = EventCardLayout.EventCardY(height, 0, CardHeight);
            var second = EventCardLayout.EventCardY(height, 1, CardHeight);
            var buttonsTop = EventCardLayout.ButtonsY(height) + UiLayout.DialogButtonSize.y / 2f;

            Assert.LessOrEqual(first + CardHeight / 2f, coinBottom, "the first card under the coins");
            Assert.LessOrEqual(second + CardHeight / 2f, first - CardHeight / 2f, "the Pixel Pass card under the Win Streak card");
            Assert.Greater(second - CardHeight / 2f, buttonsTop, "above the buttons");
        }

        // Module 39 (D73): the check has its own column and never overlaps a count or a label.
        [Test]
        public void CheckRect_NeverOverlapsTheTexts()
        {
            var check = EventCardLayout.CheckRect(CardSize, CheckSize);

            Assert.IsFalse(check.Overlaps(EventCardLayout.GoalRect(CardSize, CheckSize, Gap, GoalWidth, GoalFont)), "goal");
            Assert.IsFalse(check.Overlaps(EventCardLayout.ValueRect(CardSize, GainFont)), "gain");
            Assert.IsFalse(check.Overlaps(EventCardLayout.TitleRect(CardSize, IconSize, Gap, TitleFont)), "title");
            Assert.IsFalse(check.Overlaps(EventCardLayout.NoteRect(CardSize, NoteIconSize, Gap, NoteFont)), "note");
            Assert.LessOrEqual(check.xMax, CardSize.x / 2f, "inside the card");
        }

        [Test]
        public void IconsAndTexts_EachInItsOwnPlace()
        {
            var titleIcon = EventCardLayout.TitleIconRect(CardSize, IconSize);
            var title = EventCardLayout.TitleRect(CardSize, IconSize, Gap, TitleFont);
            var value = EventCardLayout.ValueRect(CardSize, GainFont);
            var noteIcon = EventCardLayout.NoteIconRect(CardSize, NoteIconSize);
            var note = EventCardLayout.NoteRect(CardSize, NoteIconSize, Gap, NoteFont);

            Assert.IsFalse(titleIcon.Overlaps(title), "the event icon left of the title");
            Assert.IsFalse(title.Overlaps(value), "the title clear of the gain");
            Assert.IsFalse(noteIcon.Overlaps(note), "the chest left of the note");
            Assert.GreaterOrEqual(titleIcon.yMin, -CardSize.y / 2f);
            Assert.LessOrEqual(titleIcon.yMax, CardSize.y / 2f, "the icon inside the card");
            Assert.GreaterOrEqual(noteIcon.yMin, -CardSize.y / 2f, "the chest inside the card");
        }

        [Test]
        public void BarWidth_EndsAtTheGoal()
        {
            var goal = EventCardLayout.GoalRect(CardSize, CheckSize, Gap, GoalWidth, GoalFont);
            var width = EventCardLayout.BarWidth(CardSize, CheckSize, Gap, GoalWidth);

            Assert.Greater(width, 0f);
            Assert.AreEqual(goal.xMin, EventCardLayout.ContentLeft(CardSize) + width, Epsilon);
        }

        // Module 41 review fixes: the larger title, goal and note lines stay inside the card and clear of each other.
        [Test]
        public void Lines_LargerTexts_InsideTheCardAndApart()
        {
            var title = EventCardLayout.TitleRect(CardSize, IconSize, Gap, TitleFont);
            var goal = EventCardLayout.GoalRect(CardSize, CheckSize, Gap, GoalWidth, GoalFont);
            var note = EventCardLayout.NoteRect(CardSize, NoteIconSize, Gap, NoteFont);

            Assert.LessOrEqual(title.yMax, CardSize.y / 2f, "the title inside the card");
            Assert.GreaterOrEqual(note.yMin, -CardSize.y / 2f, "the note inside the card");
            Assert.IsFalse(title.Overlaps(goal), "the title above the goal");
            Assert.IsFalse(goal.Overlaps(note), "the goal above the note");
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
    }
}
