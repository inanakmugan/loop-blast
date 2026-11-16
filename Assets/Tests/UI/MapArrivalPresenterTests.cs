using System;
using LoopBlast.Meta;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 36 (D70): what the map opens by itself: the map cards due and not seen, in level order, then the
    /// calendar on the first map open of a local day; each once.
    /// </summary>
    public sealed class MapArrivalPresenterTests
    {
        private static TutorialScript Script() => TutorialFixtures.WithMapCards(TutorialFixtures.MapCards());

        private static (UiTestSession Test, MapArrivalPresenter Arrivals) At(int level)
        {
            var test = new UiTestSession();
            test.Session.DevSetCurrentLevel(level);
            return (test, new MapArrivalPresenter(Script(), test.Session));
        }

        // The app root opens the calendar and saves the day; a card is closed with a tap.
        private static MapArrival OpenAndClose(UiTestSession test, MapArrivalPresenter arrivals, out Feature? card)
        {
            card = null;
            var next = arrivals.TryNext();
            if (next == MapArrival.Card)
            {
                card = arrivals.Current.Feature.Features[0];
                Assert.AreEqual(IntroCard.NowUnlockedText, arrivals.Current.Heading, "plan review answer 7");
                arrivals.CloseCurrent();
            }
            else if (next == MapArrival.Calendar)
            {
                test.Session.MarkDailyShown();
            }

            return next;
        }

        [Test]
        public void Level3_Nothing()
        {
            var (_, arrivals) = At(3);

            arrivals.Begin();

            Assert.AreEqual(MapArrival.None, arrivals.TryNext());
        }

        // Exit check 3: level 4 shows the Daily rewards card, then the calendar.
        [Test]
        public void Level4_FirstTime_CardThenCalendar()
        {
            var (test, arrivals) = At(4);
            arrivals.Begin();

            Assert.AreEqual(MapArrival.Card, OpenAndClose(test, arrivals, out var card));
            Assert.AreEqual(Feature.DailyRewards, card);
            Assert.AreEqual(MapArrival.Calendar, OpenAndClose(test, arrivals, out _));
            Assert.AreEqual(MapArrival.None, arrivals.TryNext());
        }

        [Test]
        public void Level4_SecondMapOpenSameDay_Nothing()
        {
            var (test, arrivals) = At(4);
            arrivals.Begin();
            OpenAndClose(test, arrivals, out _);
            OpenAndClose(test, arrivals, out _);
            test.Clock.Advance(TimeSpan.FromHours(3));

            arrivals.Begin();

            Assert.AreEqual(MapArrival.None, arrivals.TryNext(), "no card twice and no calendar twice a day");
        }

        [Test]
        public void NextDay_CalendarOnlyAgain()
        {
            var (test, arrivals) = At(4);
            arrivals.Begin();
            OpenAndClose(test, arrivals, out _);
            OpenAndClose(test, arrivals, out _);
            test.Clock.Advance(TimeSpan.FromDays(1));

            arrivals.Begin();

            Assert.AreEqual(MapArrival.Calendar, arrivals.TryNext());
        }

        [Test]
        public void ClaimedBeforeTheCalendarTurn_CalendarSkipped()
        {
            var (test, arrivals) = At(4);
            arrivals.Begin();
            Assert.AreEqual(MapArrival.Card, arrivals.TryNext());
            test.Session.TryClaimDaily();
            arrivals.CloseCurrent();

            Assert.AreEqual(MapArrival.None, arrivals.TryNext(), "checked when its turn comes");
        }

        // Exit check 5: levels 9 and 15 show their cards once.
        [TestCase(9, Feature.WinStreak)]
        [TestCase(15, Feature.PixelPass)]
        public void DevJump_ThatLevelsCardOnce(int level, Feature expected)
        {
            var (test, arrivals) = At(level);
            test.Session.MarkDailyShown();
            arrivals.Begin();

            Assert.AreEqual(MapArrival.Card, OpenAndClose(test, arrivals, out var card));
            Assert.AreEqual(expected, card, "Dev Set current level counts the levels below as seen");
            Assert.AreEqual(MapArrival.None, arrivals.TryNext());
            arrivals.Begin();
            Assert.AreEqual(MapArrival.None, arrivals.TryNext(), "once");
        }

        [Test]
        public void ReachedByWins_EveryDueCardInLevelOrderThenCalendar()
        {
            var test = new UiTestSession();
            test.WinLevels(15);
            var arrivals = new MapArrivalPresenter(Script(), test.Session);
            arrivals.Begin();

            Assert.AreEqual(4, arrivals.Waiting);
            OpenAndClose(test, arrivals, out var first);
            OpenAndClose(test, arrivals, out var second);
            OpenAndClose(test, arrivals, out var third);
            Assert.AreEqual(Feature.DailyRewards, first);
            Assert.AreEqual(Feature.WinStreak, second);
            Assert.AreEqual(Feature.PixelPass, third);
            Assert.AreEqual(MapArrival.Calendar, arrivals.TryNext(), "plan review answer 4: cards first, then the calendar");
        }

        [Test]
        public void SeenFlags_Saved_NextSessionShowsNoCard()
        {
            var (test, arrivals) = At(4);
            arrivals.Begin();
            OpenAndClose(test, arrivals, out _);

            var next = new MapArrivalPresenter(Script(), test.NewSession());
            next.Begin();

            Assert.AreEqual(MapArrival.Calendar, next.TryNext(), "the card is seen; the calendar was not shown yet");
        }

        [Test]
        public void DevTutorialsSeen_NoCards()
        {
            var (test, arrivals) = At(15);
            test.Session.DevSetTutorialsSeen(true);
            arrivals.Begin();

            Assert.AreEqual(MapArrival.Calendar, arrivals.TryNext());
        }

        [Test]
        public void ResetTutorials_CardsShowAgain()
        {
            var (test, arrivals) = At(4);
            arrivals.Begin();
            OpenAndClose(test, arrivals, out _);
            test.Session.DevSetTutorialsSeen(false);

            arrivals.Begin();

            Assert.AreEqual(MapArrival.Card, arrivals.TryNext());
        }

        [Test]
        public void TryNext_WhileACardIsOpen_Nothing()
        {
            var (_, arrivals) = At(4);
            arrivals.Begin();
            arrivals.TryNext();

            Assert.AreEqual(MapArrival.None, arrivals.TryNext());
        }

        [Test]
        public void Clear_DropsEverythingWithoutSaving()
        {
            var (test, arrivals) = At(4);
            arrivals.Begin();
            arrivals.TryNext();

            arrivals.Clear();

            Assert.AreEqual(0, arrivals.Waiting);
            Assert.IsNull(arrivals.Current);
            Assert.IsFalse(test.Session.Tutorials.IsFeatureCardSeen(Feature.DailyRewards, 4));
        }
    }
}
