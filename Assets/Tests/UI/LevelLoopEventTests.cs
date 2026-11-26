using LoopBlast.Meta;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// D71: every way of leaving a level through the level loop goes through the event loss rule and resets the Win
    /// Streak to 0 with its chests unpaid: a declined continue or Give up (AcceptLoss), the loss result's Map and Retry,
    /// a pause-menu Restart and Return to map above the free levels, and an attempt left over when the game closed.
    /// </summary>
    public sealed class LevelLoopEventTests
    {
        private const int StreakBeforeLeaving = 4;

        // Levels 1 to 8 (no streak yet), then four wins with the streak: level 13 is current and the 3-win chest is paid.
        private static (UiTestSession Session, LevelLoopPresenter Loop, int Level) InLevelWithStreak()
        {
            var t = new UiTestSession(events: EventFixtures.Catalog());
            t.WinLevels(8 + StreakBeforeLeaving);
            Assert.AreEqual(StreakBeforeLeaving, Streak(t));
            var loop = new LevelLoopPresenter(t.Session);
            var level = t.Session.CurrentLevel;
            Assert.AreEqual(PlayOutcome.Started, loop.Play(level));
            return (t, loop, level);
        }

        private static int Streak(UiTestSession t) => t.Session.State.EventOf(EventFixtures.StreakId)?.Points ?? 0;

        private static void AssertReset(UiTestSession t)
        {
            var progress = t.Session.State.EventOf(EventFixtures.StreakId);
            Assert.AreEqual(0, progress.Points, "D71: the streak resets to 0");
            Assert.AreEqual(0, progress.FreeTiersPaid, "its chests pay again on the next run");
        }

        // A declined continue, and Give up on the loss warning, accept the loss.
        [Test]
        public void AcceptLoss_DeclinedContinueOrGiveUp_StreakResets()
        {
            var (t, loop, _) = InLevelWithStreak();

            Assert.IsTrue(loop.AcceptLoss());

            AssertReset(t);
        }

        [Test]
        public void ChooseAfterLoss_Map_StreakResets()
        {
            var (t, loop, _) = InLevelWithStreak();

            Assert.AreEqual(AfterLevel.ShowMap, loop.ChooseAfterLoss(LossChoice.Map));

            AssertReset(t);
        }

        [Test]
        public void ChooseAfterLoss_Retry_StreakResets()
        {
            var (t, loop, level) = InLevelWithStreak();

            Assert.AreEqual(AfterLevel.RestartInPlace, loop.ChooseAfterLoss(LossChoice.Retry));

            AssertReset(t);
            Assert.AreEqual(level, loop.ActiveLevel, "the retry runs");
        }

        [Test]
        public void Restart_PaidLevel_StreakResets()
        {
            var (t, loop, level) = InLevelWithStreak();
            Assert.IsFalse(t.Session.IsRestartFree(level));

            Assert.AreEqual(AfterLevel.RestartInPlace, loop.Restart());

            AssertReset(t);
        }

        [Test]
        public void LeaveToMap_PaidLevel_StreakResets()
        {
            var (t, loop, _) = InLevelWithStreak();

            Assert.AreEqual(AfterLevel.ShowMap, loop.LeaveToMap());

            AssertReset(t);
        }

        // The game closed in the level: the next session settles the attempt as a loss at load.
        [Test]
        public void LeftoverAttemptAtLoad_StreakResets()
        {
            var (t, _, level) = InLevelWithStreak();

            var next = t.NewSession();

            Assert.AreEqual(level, next.RecoveredLossLevel);
            var progress = next.State.EventOf(EventFixtures.StreakId);
            Assert.AreEqual(0, progress.Points);
            Assert.AreEqual(0, progress.FreeTiersPaid);
        }

        // A win is not a leave: the streak grows, and a later loss resets it from there.
        [Test]
        public void RecordWin_ThenLoss_ResetsFromTheNewStreak()
        {
            var (t, loop, _) = InLevelWithStreak();
            Assert.IsTrue(loop.RecordWin(300));
            loop.ContinueAfterWin();
            Assert.AreEqual(StreakBeforeLeaving + 1, Streak(t));
            Assert.AreEqual(PlayOutcome.Started, loop.Play(t.Session.CurrentLevel));

            loop.LeaveToMap();

            AssertReset(t);
            Assert.AreEqual(EventKind.WinStreak, t.Session.ActiveEventOf(EventKind.WinStreak).Kind);
        }
    }
}
