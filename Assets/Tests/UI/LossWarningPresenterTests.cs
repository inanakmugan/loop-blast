using System;
using System.Linq;
using LoopBlast.Platform;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class LossWarningPresenterTests
    {
        // The three openers: declining the continue, the pause panel's Restart and its Return to map.
        private static LossAction[] Openers => new[] { LossAction.GiveUp, LossAction.Restart, LossAction.Leave };

        // A player whose current level is <paramref name="level"/>, in an attempt of it.
        private static MetaSession InLevel(UiTestSession t, int level)
        {
            t.WinLevels(level - 1);
            Assert.IsTrue(t.Session.TryStartLevel(level));
            return t.Session;
        }

        // The same player with unlimited hearts running, as the next launch loads them.
        private static MetaSession WithUnlimited(UiTestSession t)
        {
            var state = t.Session.State;
            t.Store.Save(state.WithHearts(state.Hearts.GrantUnlimited(t.Clock.UtcNow, TimeSpan.FromMinutes(15))));
            return t.NewSession();
        }

        [Test]
        public void Level4_EveryOpener_ListsTheHeartAndShows()
        {
            var session = InLevel(new UiTestSession(), 4);
            foreach (var action in Openers)
            {
                var warning = new LossWarningPresenter(session, 4, action);

                Assert.IsFalse(warning.IsSkipped, action.ToString());
                Assert.AreEqual(1, warning.Lines.Count, action.ToString());
                Assert.IsTrue(warning.Lines[0].Item.IsHeart);
                Assert.AreEqual(5, warning.Lines[0].Item.Before);
                Assert.AreEqual(4, warning.Lines[0].Item.After);
                Assert.AreEqual("-1 | Hearts left: 4", Row(warning.Lines[0]), "Module 41 follow-up: the loss and what is left, no arrow");
            }
        }

        private static string Row(LossLine line) => line.AmountText + " | " + line.CaptionText;

        // Module 41 follow-up: the row texts of each kind of line.
        [Test]
        public void LineOf_HeartAndStreak_LossAndCaption()
        {
            var heart = LossWarningPresenter.LineOf(new LoopBlast.Meta.LossItem(true, null, default, 1, 0));
            var streak = LossWarningPresenter.LineOf(new LoopBlast.Meta.LossItem(false, "win-streak", LoopBlast.Meta.EventKind.WinStreak, 7, 0));

            Assert.AreEqual("-1 | Hearts left: 0", Row(heart));
            Assert.AreEqual("-7 | Win Streak goes back to 0", Row(streak));
            StringAssert.DoesNotContain("->", Row(heart) + Row(streak));
        }

        // Module 41 follow-up: "Keep playing" in front of the pause panel closes it too; in front of the continue offer
        // it goes back to the offer.
        [Test]
        public void KeepPlayingClosesBelow_OnlyThePausePanel()
        {
            Assert.IsTrue(LossWarningPresenter.KeepPlayingClosesBelow(ScreenId.Pause));
            Assert.IsFalse(LossWarningPresenter.KeepPlayingClosesBelow(ScreenId.ContinueOffer));
            Assert.IsFalse(LossWarningPresenter.KeepPlayingClosesBelow(ScreenId.Level));
        }

        // D65, Module 32, owner answer 3: levels 1 to 3 cost nothing, so the warning is skipped from every opener.
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void FreeLevel_EveryOpener_Skipped(int level)
        {
            var session = InLevel(new UiTestSession(), level);
            foreach (var action in Openers)
            {
                Assert.IsTrue(new LossWarningPresenter(session, level, action).IsSkipped, action.ToString());
            }
        }

        [Test]
        public void UnlimitedHearts_EveryOpener_Skipped()
        {
            var t = new UiTestSession();
            InLevel(t, 6);
            var session = WithUnlimited(t);
            foreach (var action in Openers)
            {
                Assert.IsTrue(new LossWarningPresenter(session, 6, action).IsSkipped, action.ToString());
            }
        }

        [Test]
        public void TitleAndAction_PerOpener()
        {
            var session = InLevel(new UiTestSession(), 5);

            Assert.AreEqual(LossWarningPresenter.GiveUpLabel, new LossWarningPresenter(session, 5, LossAction.GiveUp).ActionLabel);
            Assert.AreEqual(LossWarningPresenter.RestartLabel, new LossWarningPresenter(session, 5, LossAction.Restart).ActionLabel);
            Assert.AreEqual(LossWarningPresenter.LeaveLabel, new LossWarningPresenter(session, 5, LossAction.Leave).ActionLabel);
            Assert.AreEqual(LossWarningPresenter.GiveUpTitle, new LossWarningPresenter(session, 5, LossAction.GiveUp).Title);
            Assert.AreEqual(LossWarningPresenter.RestartTitle, new LossWarningPresenter(session, 5, LossAction.Restart).Title);
            Assert.AreEqual(LossWarningPresenter.LeaveTitle, new LossWarningPresenter(session, 5, LossAction.Leave).Title);
        }

        [Test]
        public void Constructor_NullSession_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new LossWarningPresenter(null, 4, LossAction.GiveUp));
        }

        // Module 37, D71: event lines under the heart line, "Win Streak 4 -> 0" (exit check 4).
        [Test]
        public void Streak4_EveryOpener_HeartThenTheStreakLine()
        {
            var t = new UiTestSession(events: EventFixtures.Catalog());
            var session = InLevel(t, 13);
            foreach (var action in Openers)
            {
                var warning = new LossWarningPresenter(session, 13, action);

                Assert.AreEqual(2, warning.Lines.Count, action.ToString());
                Assert.IsTrue(warning.Lines[0].Item.IsHeart);
                Assert.AreEqual("-4 | Win Streak goes back to 0", Row(warning.Lines[1]));
            }
        }

        // D71: the unlock follows the highest level reached; leaving a replay of level 10 after reaching 15 warns about the streak.
        [Test]
        public void ReplayBelowTheUnlockLevel_StreakLineShown()
        {
            var t = new UiTestSession(events: EventFixtures.Catalog());
            t.Session.DevSetCurrentLevel(15);
            Assert.IsTrue(t.Session.TryStartLevel(10));
            t.Session.RecordWin(10, 100, false);
            Assert.IsTrue(t.Session.TryStartLevel(10));

            var warning = new LossWarningPresenter(t.Session, 10, LossAction.Leave);

            Assert.AreEqual("-1 | Win Streak goes back to 0", Row(warning.Lines.Last()));
        }

        // D71: the Pixel Pass keeps its stars on a loss, so it never has a line.
        [Test]
        public void PixelPassStars_NoLine()
        {
            var t = new UiTestSession(events: EventFixtures.Catalog());
            var session = InLevel(t, 18);

            var warning = new LossWarningPresenter(session, 18, LossAction.Restart);

            Assert.IsFalse(warning.Lines.Any(l => !l.Item.IsHeart && l.Item.EventKind == LoopBlast.Meta.EventKind.PixelPass));
        }

        // Module 37: the warning shows when it has any line; with unlimited hearts the streak line alone shows it.
        [Test]
        public void UnlimitedHeartsStreakAtRisk_ShownWithOnlyTheStreakLine()
        {
            var t = new UiTestSession(events: EventFixtures.Catalog());
            t.WinLevels(13);
            var session = WithUnlimited(t);
            Assert.IsTrue(session.TryStartLevel(14));

            var warning = new LossWarningPresenter(session, 14, LossAction.GiveUp);

            Assert.IsFalse(warning.IsSkipped);
            Assert.AreEqual(1, warning.Lines.Count);
            Assert.AreEqual("-5 | Win Streak goes back to 0", Row(warning.Lines[0]));
        }

        // D71: a streak on a checkpoint is lost too (no fallback).
        [Test]
        public void StreakOnACheckpoint_LineToZero()
        {
            var t = new UiTestSession(events: EventFixtures.Catalog());
            t.WinLevels(11);
            var session = WithUnlimited(t);
            Assert.IsTrue(session.TryStartLevel(12));

            var warning = new LossWarningPresenter(session, 12, LossAction.Leave);

            Assert.AreEqual("-3 | Win Streak goes back to 0", Row(warning.Lines.Single()));
        }

        // A streak at 0 loses nothing: no line, and with unlimited hearts no warning.
        [Test]
        public void StreakAtZero_NoLine()
        {
            var t = new UiTestSession(events: EventFixtures.Catalog());
            t.WinLevels(8);
            var session = WithUnlimited(t);
            Assert.IsTrue(session.TryStartLevel(9));

            Assert.IsTrue(new LossWarningPresenter(session, 9, LossAction.Leave).IsSkipped, "streak 0 stays 0");
        }

        // Module 41 follow-up: with a streak of 0 and hearts to lose, only the heart row shows.
        [Test]
        public void StreakAtZeroWithHearts_HeartRowOnly()
        {
            var t = new UiTestSession(events: EventFixtures.Catalog());
            var session = InLevel(t, 9);

            var warning = new LossWarningPresenter(session, 9, LossAction.Restart);

            Assert.AreEqual(1, warning.Lines.Count);
            Assert.IsTrue(warning.Lines[0].Item.IsHeart);
        }
    }
}
