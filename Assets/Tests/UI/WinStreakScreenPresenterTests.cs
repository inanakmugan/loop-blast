using System.Linq;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>The Win Streak screen (Module 37): streak, checkpoints paid in this run, the rules line (D71).</summary>
    public sealed class WinStreakScreenPresenterTests
    {
        private static UiTestSession Events() => new UiTestSession(events: EventFixtures.Catalog());

        [Test]
        public void BeforeLevel9_NotAvailable()
        {
            var t = Events();
            t.WinLevels(7);

            Assert.IsFalse(new WinStreakScreenPresenter(t.Session).IsAvailable);
        }

        [Test]
        public void Streak4_FirstCheckpointPaid()
        {
            var t = Events();
            t.WinLevels(8 + 4);

            var screen = new WinStreakScreenPresenter(t.Session);

            Assert.IsTrue(screen.IsAvailable);
            Assert.AreEqual("Streak 4", screen.StreakText);
            CollectionAssert.AreEqual(new[] { 3, 6, 10 }, screen.Checkpoints.Select(c => c.Wins).ToArray());
            CollectionAssert.AreEqual(new[] { true, false, false }, screen.Checkpoints.Select(c => c.IsPaid).ToArray());
            Assert.AreEqual(0.4f, screen.BarFraction, 1e-5f);
            Assert.AreEqual(0.6f, screen.CheckpointFraction(1), 1e-5f);
            Assert.AreEqual("100 coins", screen.Checkpoints[0].RewardsText);
        }

        // D71: after the top checkpoint the streak starts again at 0 with nothing paid.
        [Test]
        public void AfterTheTopCheckpoint_StreakZeroAndNothingPaid()
        {
            var t = Events();
            t.WinLevels(8 + 10);

            var screen = new WinStreakScreenPresenter(t.Session);

            Assert.AreEqual("Streak 0", screen.StreakText);
            Assert.IsTrue(screen.Checkpoints.All(c => !c.IsPaid), "the next run pays its checkpoints again");
            Assert.AreEqual(0f, screen.BarFraction);
        }

        // D71: a loss resets the streak and its chests.
        [Test]
        public void AfterALoss_StreakZeroAndNothingPaid()
        {
            var t = Events();
            t.WinLevels(8 + 4);
            t.LoseLevel(t.Session.CurrentLevel, 1);

            var screen = new WinStreakScreenPresenter(t.Session);

            Assert.AreEqual("Streak 0", screen.StreakText);
            Assert.IsTrue(screen.Checkpoints.All(c => !c.IsPaid));
        }

        [Test]
        public void RulesText_ALossOrLeavingResets()
        {
            Assert.AreEqual("A loss, or leaving a level, resets the streak to 0.", WinStreakScreenPresenter.RulesText);
        }

        [Test]
        public void Refresh_ReadsTheSessionAgain()
        {
            var t = Events();
            t.WinLevels(8);
            var screen = new WinStreakScreenPresenter(t.Session);

            t.WinLevels(2);
            screen.Refresh();

            Assert.AreEqual(2, screen.Streak);
        }
    }
}
