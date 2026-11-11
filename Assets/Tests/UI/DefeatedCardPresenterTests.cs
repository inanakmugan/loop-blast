using System;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class DefeatedCardPresenterTests
    {
        // The flow of a declined continue: the card is built, then the loss is accepted once.
        private static DefeatedCardPresenter Decline(UiTestSession t, LevelLoopPresenter loop, int level)
        {
            var card = new DefeatedCardPresenter(t.Session, level);
            Assert.IsTrue(loop.AcceptLoss());
            return card;
        }

        [Test]
        public void Level4_HeartLeavesAndOneLossRecorded()
        {
            var t = new UiTestSession();
            t.WinLevels(3);
            var loop = new LevelLoopPresenter(t.Session);
            loop.Play(4);

            var card = Decline(t, loop, 4);

            Assert.AreEqual("Level 4", card.TitleText);
            Assert.IsTrue(card.IsHeartLost);
            Assert.AreEqual("5", card.BeforeText);
            Assert.AreEqual("4", card.AfterText);
            Assert.AreEqual(DefeatedCardPresenter.HeartLostText, card.LostText);
            Assert.AreEqual(4, t.Session.HeartCount, "RecordLoss once");
            Assert.AreEqual(1, t.Session.State.Progression.RecordOf(4).Attempts);
        }

        [Test]
        public void UnlimitedHearts_InfinityAndNoHeartLost()
        {
            var t = new UiTestSession();
            t.WinLevels(5);
            var state = t.Session.State;
            t.Store.Save(state.WithHearts(state.Hearts.GrantUnlimited(t.Clock.UtcNow, TimeSpan.FromMinutes(30))));
            var session = t.NewSession();
            var loop = new LevelLoopPresenter(session);
            loop.Play(6);

            var card = new DefeatedCardPresenter(session, 6);
            loop.AcceptLoss();

            Assert.IsTrue(card.IsUnlimited);
            Assert.IsFalse(card.IsHeartLost);
            Assert.AreEqual(TopBarPresenter.UnlimitedSign, card.BeforeText);
            Assert.AreEqual(TopBarPresenter.UnlimitedSign, card.AfterText);
            Assert.AreEqual(string.Empty, card.LostText);
            Assert.AreEqual(5, session.HeartCount);
        }

        // Owner answer 3: on levels 1 to 3 no heart leaves.
        [Test]
        public void Level2_NoHeartLeaves()
        {
            var t = new UiTestSession();
            t.WinLevels(1);
            var loop = new LevelLoopPresenter(t.Session);
            loop.Play(2);

            var card = Decline(t, loop, 2);

            Assert.IsFalse(card.IsHeartLost);
            Assert.AreEqual("5", card.AfterText);
            Assert.AreEqual(5, t.Session.HeartCount);
        }

        [Test]
        public void Retry_WithHeart_RestartsInPlace()
        {
            var t = new UiTestSession();
            t.WinLevels(3);
            var loop = new LevelLoopPresenter(t.Session);
            loop.Play(4);
            Decline(t, loop, 4);

            Assert.AreEqual(AfterLevel.RestartInPlace, loop.ChooseAfterLoss(LossChoice.Retry));
            Assert.AreEqual(4, t.Session.HeartCount, "the loss is not recorded twice");
            Assert.AreEqual(4, t.Session.State.PendingAttempt);
        }

        [Test]
        public void Retry_LastHeartLost_HeartRefillFromPlay()
        {
            var t = new UiTestSession();
            t.WinLevels(3);
            t.LoseLevel(4, 4);
            var loop = new LevelLoopPresenter(t.Session);
            loop.Play(4);
            var card = Decline(t, loop, 4);

            Assert.AreEqual("1", card.BeforeText);
            Assert.AreEqual("0", card.AfterText);
            Assert.AreEqual(AfterLevel.ShowHeartRefill, loop.ChooseAfterLoss(LossChoice.Retry));
            Assert.AreEqual(4, loop.ActiveLevel, "Heart refill starts this level after a refill");
        }

        [Test]
        public void Map_AfterAccept_ShowsMapWithoutSecondLoss()
        {
            var t = new UiTestSession();
            t.WinLevels(3);
            var loop = new LevelLoopPresenter(t.Session);
            loop.Play(4);
            Decline(t, loop, 4);

            Assert.AreEqual(AfterLevel.ShowMap, loop.ChooseAfterLoss(LossChoice.Map));
            Assert.AreEqual(4, t.Session.HeartCount);
            Assert.AreEqual(0, loop.ActiveLevel);
        }

        [Test]
        public void Constructor_NullSession_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new DefeatedCardPresenter(null, 4));
        }
    }
}
