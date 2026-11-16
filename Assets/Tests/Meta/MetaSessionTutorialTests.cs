using LoopBlast.Meta;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>MetaSession's tutorial and intro card calls (Module 35).</summary>
    public sealed class MetaSessionTutorialTests
    {
        [Test]
        public void MarkTutorialStepsDone_SavedForTheNextSession()
        {
            var test = new UiTestSession();

            test.Session.MarkTutorialStepsDone(1, 2);
            test.Session.MarkFeatureCardSeen(Feature.Door);
            test.Session.MarkBoosterCardSeen(BoosterId.Hand);
            var next = test.NewSession();

            Assert.AreEqual(2, next.Tutorials.StepsDone(1));
            Assert.IsTrue(next.Tutorials.IsFeatureCardSeen(Feature.Door, 16));
            Assert.IsTrue(next.Tutorials.IsBoosterCardSeen(BoosterId.Hand, 6));
        }

        [Test]
        public void MarkTutorialStepsDone_NoChange_NoSave()
        {
            var test = new UiTestSession();
            test.Session.MarkTutorialStepsDone(1, 2);
            var saves = test.Store.SaveCount;

            test.Session.MarkTutorialStepsDone(1, 1);
            test.Session.MarkTutorialStepsDone(1, 2);

            Assert.AreEqual(saves, test.Store.SaveCount);
        }

        // A jump to level 11 grants all four boosters at once: the Super Shooter card takes only its own entry.
        [Test]
        public void TryTakeBoosterIntro_SeveralWaiting_TakesExactlyItsEntry()
        {
            var test = new UiTestSession();
            test.Session.DevSetCurrentLevel(11);
            Assert.IsTrue(test.Session.TryStartLevel(11));
            Assert.AreEqual(BoosterIds.Count, test.Session.Rewards.Count);

            Assert.IsTrue(test.Session.TryTakeBoosterIntro(BoosterId.SuperShooter, out var grant));

            Assert.AreEqual(RewardSource.BoosterIntro, grant.Source);
            Assert.AreEqual(BoosterId.SuperShooter, grant.Reward.Booster);
            Assert.AreEqual(BoosterIds.Count - 1, test.Session.Rewards.Count);
            Assert.AreEqual(BoosterId.AddTray, test.Session.Rewards.Items[0].Reward.Booster, "the others stay in order");
            Assert.AreEqual(BoosterId.Hand, test.Session.Rewards.Items[1].Reward.Booster);
            Assert.AreEqual(BoosterId.Shuffle, test.Session.Rewards.Items[2].Reward.Booster);
            Assert.IsFalse(test.Session.TryTakeBoosterIntro(BoosterId.SuperShooter, out _), "taken once");
            Assert.AreEqual(1, test.Session.State.Boosters.Count(BoosterId.SuperShooter), "the inventory is not touched");
        }

        [Test]
        public void TryTakeBoosterIntro_NoneWaiting_False()
        {
            var test = new UiTestSession();

            Assert.IsFalse(test.Session.TryTakeBoosterIntro(BoosterId.AddTray, out _));
        }

        // Plan review answer 7: Dev "Set current level" counts the levels below as seen.
        [Test]
        public void DevSetCurrentLevel_SeenThroughTheLevelBelow()
        {
            var test = new UiTestSession();

            test.Session.DevSetCurrentLevel(13);

            Assert.AreEqual(12, test.Session.Tutorials.SeenThroughLevel);
            Assert.IsTrue(test.Session.Tutorials.IsFeatureCardSeen(Feature.Door, 12));
            Assert.IsFalse(test.Session.Tutorials.IsFeatureCardSeen(Feature.Key, 13));
        }

        [Test]
        public void DevSetTutorialsSeen_TrueCoversEverything_FalseResetsEverything()
        {
            var test = new UiTestSession();
            test.Session.MarkTutorialStepsDone(1, 3);
            test.Session.MarkFeatureCardSeen(Feature.Door);

            test.Session.DevSetTutorialsSeen(true);
            Assert.IsTrue(test.Session.Tutorials.IsLevelCovered(test.Tiers.LevelCount));

            test.Session.DevSetTutorialsSeen(false);
            Assert.AreEqual(0, test.Session.Tutorials.SeenThroughLevel);
            Assert.AreEqual(0, test.Session.Tutorials.StepsDone(1));
            Assert.IsFalse(test.Session.Tutorials.IsFeatureCardSeen(Feature.Door, 16));
            Assert.AreEqual(0, test.NewSession().Tutorials.StepsDone(1), "saved");
        }

        [Test]
        public void RewardQueue_TryTakeLastForBooster_SkipsOtherBoostersAndSources()
        {
            var queue = RewardQueue.Empty.Enqueue(new[]
            {
                new RewardGrant(RewardSource.BoosterIntro, Reward.BoosterReward(BoosterId.Hand, 1)),
                new RewardGrant(RewardSource.LevelWin, Reward.CoinReward(40)),
                new RewardGrant(RewardSource.BoosterIntro, Reward.BoosterReward(BoosterId.AddTray, 1))
            });

            Assert.IsTrue(queue.TryTakeLast(RewardSource.BoosterIntro, BoosterId.Hand, out var grant, out var rest));
            Assert.AreEqual(BoosterId.Hand, grant.Reward.Booster);
            Assert.AreEqual(2, rest.Count);
            Assert.AreEqual(RewardSource.LevelWin, rest.Items[0].Source);
            Assert.IsFalse(queue.TryTakeLast(RewardSource.BoosterIntro, BoosterId.Shuffle, out _, out var same));
            Assert.AreSame(queue, same);
        }
    }
}
