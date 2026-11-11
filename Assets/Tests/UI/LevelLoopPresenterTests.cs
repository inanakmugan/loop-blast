using System;
using LoopBlast.Platform;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class LevelLoopPresenterTests
    {
        [Test]
        public void Play_WithHearts_StartedAndPending()
        {
            var t = new UiTestSession();
            var loop = new LevelLoopPresenter(t.Session);

            Assert.AreEqual(PlayOutcome.Started, loop.Play(1));
            Assert.AreEqual(1, loop.ActiveLevel);
            Assert.AreEqual(1, t.Session.State.PendingAttempt);
        }

        [Test]
        public void Play_NoHearts_NeedsHeartsNothingStarted()
        {
            var t = new UiTestSession();
            t.LoseLevel(1, 5);
            var loop = new LevelLoopPresenter(t.Session);

            Assert.AreEqual(PlayOutcome.NeedsHearts, loop.Play(1));
            Assert.AreEqual(MetaState.NoPendingAttempt, t.Session.State.PendingAttempt);
            Assert.AreEqual(1, loop.ActiveLevel, "Heart refill starts this level after a refill");
        }

        [Test]
        public void Play_NoHeartsButUnlimited_Started()
        {
            var t = new UiTestSession();
            t.LoseLevel(1, 5);
            var state = t.Session.State;
            t.Store.Save(state.WithHearts(state.Hearts.GrantUnlimited(t.Clock.UtcNow, TimeSpan.FromMinutes(15))));
            var loop = new LevelLoopPresenter(t.NewSession());

            Assert.AreEqual(PlayOutcome.Started, loop.Play(1));
        }

        [Test]
        public void Play_LockedLevel_Locked()
        {
            var t = new UiTestSession();

            Assert.AreEqual(PlayOutcome.Locked, new LevelLoopPresenter(t.Session).Play(3));
        }

        [Test]
        public void RecordWin_CalledTwice_RecordsOnce()
        {
            var t = new UiTestSession();
            var loop = new LevelLoopPresenter(t.Session);
            loop.Play(1);

            Assert.IsTrue(loop.RecordWin(300));
            Assert.IsFalse(loop.RecordWin(300));

            Assert.AreEqual(540, t.Session.State.Wallet.Coins, "one win of 40 coins, no x2");
            Assert.AreEqual(1, t.Session.State.Progression.RecordOf(1).Wins);
            Assert.AreEqual(2, t.Session.CurrentLevel);
            Assert.AreEqual(MetaState.NoPendingAttempt, t.Session.State.PendingAttempt);
        }

        [Test]
        public void ContinueAfterWin_ShowsMapAndEndsAttempt()
        {
            var t = new UiTestSession();
            var loop = new LevelLoopPresenter(t.Session);
            loop.Play(1);
            loop.RecordWin(300);

            Assert.AreEqual(AfterLevel.ShowMap, loop.ContinueAfterWin());
            Assert.AreEqual(0, loop.ActiveLevel);
            Assert.AreEqual(540, t.Session.State.Wallet.Coins, "Continue records nothing more");
        }

        [Test]
        public void ChooseAfterLoss_Map_RecordsOneLoss()
        {
            var t = new UiTestSession();
            t.WinLevels(3);
            var loop = new LevelLoopPresenter(t.Session);
            loop.Play(4);

            Assert.AreEqual(AfterLevel.ShowMap, loop.ChooseAfterLoss(LossChoice.Map));
            Assert.AreEqual(AfterLevel.ShowMap, loop.ChooseAfterLoss(LossChoice.Map));

            Assert.AreEqual(4, t.Session.HeartCount);
            Assert.AreEqual(1, t.Session.State.Progression.RecordOf(4).Attempts);
            Assert.AreEqual(MetaState.NoPendingAttempt, t.Session.State.PendingAttempt);
        }

        [Test]
        public void ChooseAfterLoss_RetryWithHearts_LossThenNewAttemptInPlace()
        {
            var t = new UiTestSession();
            t.WinLevels(3);
            var loop = new LevelLoopPresenter(t.Session);
            loop.Play(4);

            Assert.AreEqual(AfterLevel.RestartInPlace, loop.ChooseAfterLoss(LossChoice.Retry));

            Assert.AreEqual(4, t.Session.HeartCount);
            Assert.AreEqual(4, t.Session.State.PendingAttempt, "the retry is a new pending attempt");
            Assert.IsFalse(loop.IsResultRecorded);
        }

        [Test]
        public void ChooseAfterLoss_RetryOnLastHeart_HeartRefill()
        {
            var t = new UiTestSession();
            t.WinLevels(3);
            t.LoseLevel(4, 4);
            var loop = new LevelLoopPresenter(t.Session);
            loop.Play(4);

            Assert.AreEqual(AfterLevel.ShowHeartRefill, loop.ChooseAfterLoss(LossChoice.Retry));

            Assert.AreEqual(0, t.Session.HeartCount);
            Assert.AreEqual(4, loop.ActiveLevel);
        }

        // Module 33 (owner answer 3): a declined continue on levels 1 to 3 is free, like Restart and Return there.
        [Test]
        public void AcceptLoss_LevelTwo_FreeAttemptCancelled()
        {
            var t = new UiTestSession();
            t.WinLevels(1);
            var loop = new LevelLoopPresenter(t.Session);
            loop.Play(2);

            Assert.IsTrue(loop.AcceptLoss());

            Assert.AreEqual(5, t.Session.HeartCount);
            Assert.AreEqual(0, t.Session.State.Progression.RecordOf(2).Attempts, "no lost attempt in the record");
            Assert.AreEqual(MetaState.NoPendingAttempt, t.Session.State.PendingAttempt);
            Assert.AreEqual(2, loop.ActiveLevel, "Retry and Map still follow");
        }

        [Test]
        public void AcceptLoss_LevelFour_OneLossOnce()
        {
            var t = new UiTestSession();
            t.WinLevels(3);
            var loop = new LevelLoopPresenter(t.Session);
            loop.Play(4);

            Assert.IsTrue(loop.AcceptLoss());
            Assert.IsFalse(loop.AcceptLoss(), "recorded once");
            loop.ChooseAfterLoss(LossChoice.Map);

            Assert.AreEqual(4, t.Session.HeartCount);
            Assert.AreEqual(1, t.Session.State.Progression.RecordOf(4).Attempts);
        }

        [Test]
        public void AcceptLoss_ThenRetryOnFreeLevel_StartsAgainInPlace()
        {
            var t = new UiTestSession();
            var loop = new LevelLoopPresenter(t.Session);
            loop.Play(1);
            loop.AcceptLoss();

            Assert.AreEqual(AfterLevel.RestartInPlace, loop.ChooseAfterLoss(LossChoice.Retry));
            Assert.AreEqual(5, t.Session.HeartCount);
            Assert.AreEqual(1, t.Session.State.PendingAttempt);
        }

        [Test]
        public void AcceptLoss_NoAttempt_False()
        {
            Assert.IsFalse(new LevelLoopPresenter(new UiTestSession().Session).AcceptLoss());
        }

        [Test]
        public void ChooseAfterLoss_AfterAWin_NoLossRecorded()
        {
            var t = new UiTestSession();
            var loop = new LevelLoopPresenter(t.Session);
            loop.Play(1);
            loop.RecordWin(100);

            loop.ChooseAfterLoss(LossChoice.Map);

            Assert.AreEqual(5, t.Session.HeartCount);
        }

        [Test]
        public void Restart_LevelThree_FreeAndInPlace()
        {
            var t = new UiTestSession();
            t.WinLevels(2);
            var loop = new LevelLoopPresenter(t.Session);
            loop.Play(3);

            Assert.AreEqual(AfterLevel.RestartInPlace, loop.Restart());

            Assert.AreEqual(5, t.Session.HeartCount, "D65: restart on levels 1 to 3 is free");
            Assert.AreEqual(0, t.Session.State.Progression.RecordOf(3).Attempts);
            Assert.AreEqual(3, t.Session.State.PendingAttempt);
        }

        [Test]
        public void Restart_LevelFour_RecordsLossAndStartsAgain()
        {
            var t = new UiTestSession();
            t.WinLevels(3);
            var loop = new LevelLoopPresenter(t.Session);
            loop.Play(4);

            Assert.AreEqual(AfterLevel.RestartInPlace, loop.Restart());

            Assert.AreEqual(4, t.Session.HeartCount, "D65: a restart is a lost attempt from level 4");
            Assert.AreEqual(1, t.Session.State.Progression.RecordOf(4).Attempts);
            Assert.AreEqual(4, t.Session.State.PendingAttempt);
        }

        [Test]
        public void Restart_LevelFourOnLastHeart_HeartRefill()
        {
            var t = new UiTestSession();
            t.WinLevels(3);
            t.LoseLevel(4, 4);
            var loop = new LevelLoopPresenter(t.Session);
            loop.Play(4);

            Assert.AreEqual(AfterLevel.ShowHeartRefill, loop.Restart());
            Assert.AreEqual(0, t.Session.HeartCount);
        }

        [Test]
        public void Abandon_EndsAttemptWithoutResult()
        {
            var t = new UiTestSession();
            var loop = new LevelLoopPresenter(t.Session);
            loop.Play(1);

            loop.Abandon();

            Assert.AreEqual(0, loop.ActiveLevel);
            Assert.IsFalse(loop.RecordWin(10));
            Assert.AreEqual(5, t.Session.HeartCount);
        }

        // Module 32: a level whose file fails to load cancels the attempt without a loss or a heart.
        [Test]
        public void CancelAttempt_FailedLoad_NoLossNoHeartNothingPending()
        {
            var t = new UiTestSession();
            t.WinLevels(5);
            var loop = new LevelLoopPresenter(t.Session);
            loop.Play(6);

            Assert.IsTrue(loop.CancelAttempt());

            Assert.AreEqual(5, t.Session.HeartCount);
            Assert.AreEqual(Platform.MetaState.NoPendingAttempt, t.Session.State.PendingAttempt);
            Assert.AreEqual(0, t.Session.State.Progression.RecordOf(6).Attempts, "no lost attempt in the record");
            Assert.AreEqual(0, loop.ActiveLevel);
            Assert.IsFalse(loop.RecordWin(10), "nothing more is recorded for it");
        }

        [Test]
        public void CancelAttempt_NextSession_NoLeftoverLoss()
        {
            var t = new UiTestSession();
            t.WinLevels(5);
            var loop = new LevelLoopPresenter(t.Session);
            loop.Play(6);
            loop.CancelAttempt();

            var reloaded = t.NewSession();

            Assert.AreEqual(Platform.MetaState.NoPendingAttempt, reloaded.RecoveredLossLevel);
            Assert.AreEqual(5, reloaded.HeartCount);
        }

        [Test]
        public void CancelAttempt_NoAttempt_False()
        {
            Assert.IsFalse(new LevelLoopPresenter(new UiTestSession().Session).CancelAttempt());
        }
    }
}
