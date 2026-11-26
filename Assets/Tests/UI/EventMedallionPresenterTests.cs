using System;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>The map's event medallions (Module 37): visibility by level, texts, and redraws only on change.</summary>
    public sealed class EventMedallionPresenterTests
    {
        private static UiTestSession Events() => new UiTestSession(events: EventFixtures.Catalog());

        [Test]
        public void Level8_NoMedallion()
        {
            var t = Events();
            t.WinLevels(7);

            var medallions = new EventMedallionPresenter(t.Session);

            Assert.IsFalse(medallions.IsStreakShown);
            Assert.IsFalse(medallions.IsPassShown);
        }

        [Test]
        public void Level9_WinStreakOnly()
        {
            var t = Events();
            t.WinLevels(8);

            var medallions = new EventMedallionPresenter(t.Session);

            Assert.IsTrue(medallions.IsStreakShown);
            Assert.AreEqual("0", medallions.StreakText);
            Assert.IsFalse(medallions.IsPassShown, "Pixel Pass from level 15");
        }

        [Test]
        public void Level14_StillNoPass_Level15_Both()
        {
            var t = Events();
            t.WinLevels(13);
            var medallions = new EventMedallionPresenter(t.Session);
            Assert.IsFalse(medallions.IsPassShown);

            t.WinLevels(1);
            medallions.Refresh();

            Assert.IsTrue(medallions.IsStreakShown);
            Assert.AreEqual("6", medallions.StreakText);
            Assert.IsTrue(medallions.IsPassShown);
            Assert.AreEqual("0", medallions.StarsText);
            Assert.AreEqual("14d 0h", medallions.TimeText, "season 1 starts at the session's start, 14 days long");
        }

        [Test]
        public void Refresh_StarsAfterAWin()
        {
            var t = Events();
            t.WinLevels(14);
            var medallions = new EventMedallionPresenter(t.Session);

            t.WinLevels(1);

            Assert.IsTrue(medallions.Refresh());
            Assert.AreEqual("1", medallions.StarsText);
        }

        [Test]
        public void Refresh_NothingChanged_SameRevision()
        {
            var t = Events();
            t.WinLevels(14);
            t.Clock.Advance(TimeSpan.FromSeconds(30));
            var medallions = new EventMedallionPresenter(t.Session);
            var revision = medallions.Revision;

            t.Clock.Advance(TimeSpan.FromSeconds(20));

            Assert.IsFalse(medallions.Refresh(), "the minute did not change");
            Assert.AreEqual(revision, medallions.Revision);
        }

        [Test]
        public void Refresh_UnderADay_HoursAndMinutes()
        {
            var t = Events();
            t.WinLevels(14);
            var medallions = new EventMedallionPresenter(t.Session);

            t.Clock.Advance(TimeSpan.FromDays(13).Add(TimeSpan.FromHours(18)).Add(TimeSpan.FromMinutes(48)));
            medallions.Refresh();

            Assert.AreEqual("5h 12m", medallions.TimeText);
        }

        [Test]
        public void NoSeasonsCatalog_PassHidden()
        {
            var t = new UiTestSession();
            t.WinLevels(20);

            Assert.IsFalse(new EventMedallionPresenter(t.Session).IsPassShown);
        }

        [TestCase(3 * 24 * 60 + 4 * 60 + 59, "3d 4h")]
        [TestCase(24 * 60, "1d 0h")]
        [TestCase(24 * 60 - 1, "23h 59m")]
        [TestCase(5, "0h 5m")]
        [TestCase(0, "0h 0m")]
        [TestCase(-10, "0h 0m")]
        public void TimeLeftText_DaysAndHoursOrHoursAndMinutes(long minutes, string expected)
        {
            Assert.AreEqual(expected, EventTexts.TimeLeftText(minutes));
            Assert.AreEqual(expected, EventTexts.TimeLeftText(TimeSpan.FromMinutes(minutes).Add(TimeSpan.FromSeconds(30))));
        }

        // D71: the medallions follow the highest level reached; a replay of level 10 (Hard) after reaching 15 adds 2 stars.
        [Test]
        public void Refresh_ReplayOfLevel10AfterReaching15_TwoStars()
        {
            var t = Events();
            t.Session.DevSetCurrentLevel(15);
            var medallions = new EventMedallionPresenter(t.Session);
            Assert.IsTrue(medallions.IsPassShown);

            Assert.IsTrue(t.Session.TryStartLevel(10));
            t.Session.RecordWin(10, 100, false);
            medallions.Refresh();

            Assert.AreEqual("2", medallions.StarsText);
            Assert.AreEqual("1", medallions.StreakText);
        }
    }
}
