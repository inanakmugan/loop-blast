using System;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class TopBarPresenterTests
    {
        [Test]
        public void Hearts_NewPlayer_FullShowsMaxAndNoPlus()
        {
            var t = new UiTestSession();
            var hearts = new TopBarPresenter(t.Session, t.Clock).Hearts();

            Assert.AreEqual(5, hearts.Count);
            Assert.AreEqual("5", hearts.CountText);
            Assert.AreEqual(TopBarPresenter.MaxText, hearts.TimerText);
            Assert.IsFalse(hearts.CanAddHearts);
        }

        [Test]
        public void Hearts_AfterOneLoss_CountdownAndPlus()
        {
            var t = new UiTestSession();
            t.LoseLevel(1, 1);

            var hearts = new TopBarPresenter(t.Session, t.Clock).Hearts();

            Assert.AreEqual("4", hearts.CountText);
            Assert.AreEqual("30:00", hearts.TimerText);
            Assert.IsTrue(hearts.CanAddHearts);
        }

        [Test]
        public void Hearts_CountdownAcrossRegenBoundary_CountUpAndTimerRestarts()
        {
            var t = new UiTestSession();
            t.LoseLevel(1, 2);
            var presenter = new TopBarPresenter(t.Session, t.Clock);

            t.Clock.Advance(TimeSpan.FromMinutes(29) + TimeSpan.FromSeconds(59));
            var before = presenter.Hearts();
            t.Clock.Advance(TimeSpan.FromSeconds(1));
            var after = presenter.Hearts();

            Assert.AreEqual(3, before.Count);
            Assert.AreEqual("0:01", before.TimerText);
            Assert.AreEqual(4, after.Count);
            Assert.AreEqual("30:00", after.TimerText, "the next heart starts counting at the boundary");
        }

        [Test]
        public void Hearts_PartSecondLeft_RoundsUpNeverShowsZero()
        {
            var t = new UiTestSession();
            t.LoseLevel(1, 1);
            t.Clock.Advance(TimeSpan.FromMinutes(30) - TimeSpan.FromMilliseconds(200));

            Assert.AreEqual("0:01", new TopBarPresenter(t.Session, t.Clock).Hearts().TimerText);
        }

        [Test]
        public void Hearts_Unlimited_InfinityAndTimeLeftNoPlus()
        {
            var t = new UiTestSession();
            t.LoseLevel(1, 1);
            var state = t.Session.State;
            var unlimited = state.WithHearts(state.Hearts.GrantUnlimited(t.Clock.UtcNow, TimeSpan.FromMinutes(90)));
            t.Store.Save(unlimited);
            var session = t.NewSession();

            var hearts = new TopBarPresenter(session, t.Clock).Hearts();

            Assert.IsTrue(hearts.IsUnlimited);
            Assert.AreEqual(TopBarPresenter.UnlimitedSign, hearts.CountText);
            Assert.AreEqual("1:30:00", hearts.TimerText);
            Assert.IsFalse(hearts.CanAddHearts);
        }

        [Test]
        public void Coins_NewPlayer_StartingCoins()
        {
            var t = new UiTestSession();

            Assert.AreEqual(500, new TopBarPresenter(t.Session, t.Clock).Coins);
        }

        [TestCase(0, "0:00")]
        [TestCase(59, "0:59")]
        [TestCase(600, "10:00")]
        [TestCase(3599, "59:59")]
        [TestCase(3600, "1:00:00")]
        [TestCase(-5, "0:00")]
        public void Countdown_Seconds_Formatted(int seconds, string expected)
        {
            Assert.AreEqual(expected, TopBarPresenter.Countdown(seconds));
        }

        [Test]
        public void Status_SameMoment_Equal()
        {
            var t = new UiTestSession();
            var presenter = new TopBarPresenter(t.Session, t.Clock);

            Assert.AreEqual(presenter.Hearts(), presenter.Hearts());
        }
    }
}
