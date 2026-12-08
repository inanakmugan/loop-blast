using LoopBlast.Meta;
using LoopBlast.Platform;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 50: free play against a real MetaSession, through the pieces a free play level is built from (the rules
    /// table, the free play booster strip, the intro cards in free play mode, the result card). Nothing of the campaign or
    /// the economy changes: the session's state stays the same object and the store sees no save, except for the tutorial
    /// seen flags, which may be saved. A reload afterwards settles no attempt.
    /// </summary>
    public sealed class FreePlayMetaTests
    {
        private const LevelMode Mode = LevelMode.FreePlay;

        // The free play run of level as the Game scene builds it: its strip, its intro cards; nothing else touches the session.
        private static (BoosterStripPresenter Strip, LevelIntroPresenter Intro) Run(UiTestSession t, int level)
        {
            Assert.IsFalse(LevelModeRules.RecordsResult(Mode), "free play starts no attempt");
            var strip = BoosterStripPresenter.FreePlay(t.Session.Schedule, level, t.Session.Config.FreePlayBoosterCount);
            var intro = LevelIntroPresenter.ForLevel(TutorialFixtures.Valid(), t.Session, level, Mode);
            return (strip, intro);
        }

        [Test]
        public void Start_NoHeartsLeft_NeedsNoHeartAndSavesNothing()
        {
            var t = new UiTestSession();
            t.LoseLevel(1, MetaConfig.Default.MaxHearts);
            Assert.AreEqual(0, t.Session.HeartCount);
            var state = t.Session.State;
            var saves = t.Store.SaveCount;

            Assert.IsFalse(LevelModeRules.SpendsHearts(Mode), "the heart gate does not block free play");
            Run(t, 9);

            Assert.AreSame(state, t.Session.State);
            Assert.AreEqual(saves, t.Store.SaveCount);
            Assert.AreEqual(MetaState.NoPendingAttempt, t.Session.State.PendingAttempt, "no pending attempt");
            Assert.AreEqual(0, t.Session.HeartCount);
        }

        [Test]
        public void WinPastTheCurrentLevel_NothingChangesNoRewardQueued()
        {
            var t = new UiTestSession(events: EventFixtures.Catalog());
            t.WinLevels(9);
            var state = t.Session.State;
            var saves = t.Store.SaveCount;
            var rewards = t.Session.Rewards.Count;
            var lastWin = t.Session.LastWinLevel;

            var (strip, _) = Run(t, 30);
            var card = FreePlayResultPresenter.Won(30, t.Session.Tiers.LevelCount);
            strip.Spend(BoosterId.Hand);

            Assert.IsFalse(LevelModeRules.PaysRewards(Mode));
            Assert.AreEqual(31, card.NextLevel);
            Assert.AreSame(state, t.Session.State, "progress, coins, hearts, events and Daily stay the same object");
            Assert.AreEqual(10, t.Session.CurrentLevel);
            Assert.AreEqual(saves, t.Store.SaveCount);
            Assert.AreEqual(rewards, t.Session.Rewards.Count);
            Assert.AreEqual(lastWin, t.Session.LastWinLevel);
        }

        [Test]
        public void LossRestartAndLeave_NothingChanges()
        {
            var t = new UiTestSession(events: EventFixtures.Catalog());
            t.WinLevels(12);
            var state = t.Session.State;
            var saves = t.Store.SaveCount;

            Run(t, 20);
            var card = FreePlayResultPresenter.Lost(20, t.Session.Tiers.LevelCount);
            Run(t, 20);

            Assert.IsFalse(LevelModeRules.OffersContinue(Mode), "no continue offer, no loss warning");
            Assert.IsFalse(LevelModeRules.WarnsBeforeLoss(Mode));
            Assert.AreEqual(FreePlayResultPresenter.RetryLabel, card.MainLabel);
            Assert.AreSame(state, t.Session.State);
            Assert.AreEqual(saves, t.Store.SaveCount);
        }

        [Test]
        public void BoostersUsed_InventoryUnchanged()
        {
            var t = new UiTestSession();
            t.Session.DevSetCurrentLevel(12);
            Assert.IsTrue(t.Session.TryStartLevel(12));
            t.Session.RecordWin(12, 100, false);
            var inventory = t.Session.State.Boosters;
            var saves = t.Store.SaveCount;

            var (strip, _) = Run(t, 12);
            for (var i = 0; i < BoosterIds.Count; i++)
            {
                Assert.IsFalse(strip.Spend((BoosterId)i));
            }

            Assert.AreSame(inventory, t.Session.State.Boosters);
            Assert.AreEqual(saves, t.Store.SaveCount);
            Assert.AreEqual(t.Session.Config.FreePlayBoosterCount, strip.StartCount(BoosterId.Hand), "the free set, not the inventory");
        }

        // Module 50 follow-up: a booster card of a level past the current one: no grant, no "1 free", and no seen flag, so
        // nothing of the session changes and the store sees no save.
        [Test]
        public void BoosterCardPastTheCurrentLevel_NoGrantNoSeenFlag()
        {
            var t = new UiTestSession();
            var state = t.Session.State;
            var saves = t.Store.SaveCount;
            var (_, intro) = Run(t, 6);

            Assert.IsTrue(intro.TryOpenNext());

            Assert.AreEqual(BoosterId.Hand, intro.Current.Booster.Booster);
            Assert.IsFalse(intro.Current.HasFreeGift);
            intro.CloseCurrent();
            Assert.AreEqual(BoosterId.Hand, intro.HintBooster, "the hand still rests on the booster's button");
            Assert.AreEqual(0, t.Session.State.Boosters.Count(BoosterId.Hand), "nothing granted to the real inventory");
            Assert.IsFalse(t.Session.Tutorials.IsBoosterCardSeen(BoosterId.Hand, 6), "the flag stays unset");
            Assert.AreSame(state, t.Session.State);
            Assert.AreEqual(saves, t.Store.SaveCount);
        }

        // Module 50 follow-up: the card seen in free play shows again when the campaign reaches its level, with "1 free".
        [Test]
        public void BoosterCardSeenInFreePlay_CampaignShowsItWithItsFreeLine()
        {
            var t = new UiTestSession();
            var (_, freeIntro) = Run(t, 6);
            Assert.IsTrue(freeIntro.TryOpenNext());
            freeIntro.CloseCurrent();

            t.Session.DevSetCurrentLevel(6);
            Assert.IsTrue(t.Session.TryStartLevel(6));
            var campaign = LevelIntroPresenter.ForLevel(TutorialFixtures.Valid(), t.Session, 6, LevelMode.Campaign);

            Assert.IsTrue(campaign.TryOpenNext());
            Assert.AreEqual(BoosterId.Hand, campaign.Current.Booster.Booster);
            Assert.AreEqual(1, campaign.Current.FreeAmount);
            Assert.AreEqual("1 free", campaign.Current.FreeText);
            campaign.CloseCurrent();
            Assert.IsTrue(t.Session.Tutorials.IsBoosterCardSeen(BoosterId.Hand, 6), "the campaign saves it");
        }

        // A campaign grant waiting in the queue is left for the campaign's own card.
        [Test]
        public void BoosterCard_WaitingCampaignGrantStaysQueued()
        {
            var t = new UiTestSession();
            t.Session.DevSetCurrentLevel(6);
            Assert.IsTrue(t.Session.TryStartLevel(6));
            t.Session.CancelPendingAttempt(6);
            var waiting = t.Session.Rewards.Count;
            var hand = t.Session.State.Boosters.Count(BoosterId.Hand);

            var (_, intro) = Run(t, 6);
            Assert.IsTrue(intro.TryOpenNext());

            Assert.AreEqual(0, intro.Current.FreeAmount);
            Assert.AreEqual(waiting, t.Session.Rewards.Count);
            Assert.AreEqual(hand, t.Session.State.Boosters.Count(BoosterId.Hand));
        }

        [Test]
        public void FeatureCard_SeenFlagSavedProgressUntouched()
        {
            var t = new UiTestSession();
            var progression = t.Session.State.Progression;
            var (_, intro) = Run(t, 16);

            Assert.IsTrue(intro.TryOpenNext());
            intro.CloseCurrent();

            Assert.IsTrue(t.Session.Tutorials.IsFeatureCardSeen(Feature.Door, 16));
            Assert.AreSame(progression, t.Session.State.Progression);
        }

        // A reload in the middle of a free play level counts as nothing: no attempt was pending.
        [Test]
        public void ReloadDuringFreePlay_NoLossSettled()
        {
            var t = new UiTestSession();
            t.WinLevels(3);
            var hearts = t.Session.HeartCount;
            Run(t, 25);

            var reloaded = t.NewSession();

            Assert.AreEqual(MetaState.NoPendingAttempt, reloaded.RecoveredLossLevel);
            Assert.AreEqual(hearts, reloaded.HeartCount);
            Assert.AreEqual(4, reloaded.CurrentLevel);
        }
    }
}
