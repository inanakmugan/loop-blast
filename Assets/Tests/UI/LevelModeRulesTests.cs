using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    // Module 50: the one table of which meta writes each level mode makes. Free play changes nothing of the campaign or
    // the economy; only its tutorial seen flags are saved.
    public sealed class LevelModeRulesTests
    {
        [Test]
        public void Campaign_EveryMetaWrite()
        {
            const LevelMode mode = LevelMode.Campaign;

            Assert.IsTrue(LevelModeRules.SpendsHearts(mode));
            Assert.IsTrue(LevelModeRules.RecordsResult(mode));
            Assert.IsTrue(LevelModeRules.PaysRewards(mode));
            Assert.IsTrue(LevelModeRules.OffersContinue(mode));
            Assert.IsTrue(LevelModeRules.SpendsBoosters(mode));
            Assert.IsTrue(LevelModeRules.OffersBoosterPurchase(mode));
            Assert.IsTrue(LevelModeRules.TakesBoosterIntroGrant(mode));
            Assert.IsTrue(LevelModeRules.SavesTutorialFlags(mode));
            Assert.IsTrue(LevelModeRules.SavesBoosterCardFlag(mode));
            Assert.IsTrue(LevelModeRules.WarnsBeforeLoss(mode));
            Assert.IsTrue(LevelModeRules.IsHostedResult(mode));
            Assert.IsFalse(LevelModeRules.IsFreePlay(mode));
            Assert.IsFalse(LevelModeRules.ShowsLevelList(mode));
        }

        [Test]
        public void FreePlay_OnlyTutorialFlags()
        {
            const LevelMode mode = LevelMode.FreePlay;

            Assert.IsFalse(LevelModeRules.SpendsHearts(mode), "no heart gate and no heart lost");
            Assert.IsFalse(LevelModeRules.RecordsResult(mode), "no pending attempt, no win, loss, restart or leave");
            Assert.IsFalse(LevelModeRules.PaysRewards(mode), "no coins, x2, chests, event points or tier rewards");
            Assert.IsFalse(LevelModeRules.OffersContinue(mode), "no continue, paid or free");
            Assert.IsFalse(LevelModeRules.SpendsBoosters(mode));
            Assert.IsFalse(LevelModeRules.OffersBoosterPurchase(mode));
            Assert.IsFalse(LevelModeRules.TakesBoosterIntroGrant(mode));
            Assert.IsFalse(LevelModeRules.WarnsBeforeLoss(mode));
            Assert.IsTrue(LevelModeRules.SavesTutorialFlags(mode), "tutorials and cards run, their seen flags are saved");
            Assert.IsFalse(LevelModeRules.SavesBoosterCardFlag(mode), "Module 50 follow-up: a booster card stays unseen for the campaign");
            Assert.IsTrue(LevelModeRules.IsHostedResult(mode), "the free play cards, not the development overlay");
            Assert.IsTrue(LevelModeRules.IsFreePlay(mode));
            Assert.IsFalse(LevelModeRules.ShowsLevelList(mode));
        }

        [Test]
        public void Development_NoMetaWrite()
        {
            const LevelMode mode = LevelMode.Development;

            Assert.IsFalse(LevelModeRules.SpendsHearts(mode));
            Assert.IsFalse(LevelModeRules.RecordsResult(mode));
            Assert.IsFalse(LevelModeRules.PaysRewards(mode));
            Assert.IsFalse(LevelModeRules.OffersContinue(mode));
            Assert.IsFalse(LevelModeRules.SpendsBoosters(mode));
            Assert.IsFalse(LevelModeRules.OffersBoosterPurchase(mode));
            Assert.IsFalse(LevelModeRules.TakesBoosterIntroGrant(mode));
            Assert.IsFalse(LevelModeRules.SavesTutorialFlags(mode));
            Assert.IsFalse(LevelModeRules.SavesBoosterCardFlag(mode));
            Assert.IsFalse(LevelModeRules.WarnsBeforeLoss(mode));
            Assert.IsFalse(LevelModeRules.IsHostedResult(mode));
            Assert.IsTrue(LevelModeRules.ShowsLevelList(mode));
        }

        [TestCase(LevelMode.Campaign, false, LevelRun.Campaign)]
        [TestCase(LevelMode.FreePlay, false, LevelRun.FreePlay)]
        [TestCase(LevelMode.Development, true, LevelRun.LevelList)]
        [TestCase(LevelMode.Development, false, LevelRun.Direct)]
        public void PauseRun_PerMode(LevelMode mode, bool hasLevelList, LevelRun expected)
        {
            Assert.AreEqual(expected, LevelModeRules.PauseRun(mode, hasLevelList));
        }
    }
}
