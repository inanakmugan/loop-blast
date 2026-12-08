using System;
using LoopBlast.Meta;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>The intro cards of a level start and the booster hint (Module 35, D69).</summary>
    public sealed class LevelIntroPresenterTests
    {
        private static LevelIntroPresenter At(UiTestSession test, int level) =>
            LevelIntroPresenter.ForLevel(TutorialFixtures.Valid(), test.Session, level);

        // The player reaches level by the Dev jump (the levels below count as seen) and starts it.
        private static UiTestSession StartedAt(int level)
        {
            var test = new UiTestSession();
            test.Session.DevSetCurrentLevel(level);
            Assert.IsTrue(test.Session.TryStartLevel(level));
            return test;
        }

        [Test]
        public void ForLevel_DoorLevel_OneFeatureCardThenNothing()
        {
            var test = StartedAt(16);
            var intro = At(test, 16);

            Assert.AreEqual(1, intro.Waiting);
            Assert.IsTrue(intro.TryOpenNext());
            Assert.IsFalse(intro.Current.IsBooster);
            Assert.AreEqual(IntroCard.NewFeatureText, intro.Current.Heading);
            Assert.AreEqual(Feature.Door, intro.Current.Feature.Features[0]);
            Assert.IsFalse(intro.TryOpenNext(), "one card at a time");

            intro.CloseCurrent();

            Assert.IsFalse(intro.TryOpenNext());
            Assert.IsTrue(test.Session.Tutorials.IsFeatureCardSeen(Feature.Door, 16));
            Assert.AreEqual(0, At(test, 16).Waiting, "seen once: a retry or replay shows nothing");
            Assert.IsNull(intro.HintBooster, "no hand after a feature card");
        }

        [Test]
        public void ForLevel_KeyAndLockLevel_OneCardMarksBoth()
        {
            var test = StartedAt(13);
            var intro = At(test, 13);

            Assert.AreEqual(1, intro.Waiting);
            intro.TryOpenNext();
            intro.CloseCurrent();

            Assert.IsTrue(test.Session.Tutorials.IsFeatureCardSeen(Feature.Key, 13));
            Assert.IsTrue(test.Session.Tutorials.IsFeatureCardSeen(Feature.Lock, 13));
        }

        // Level 10 brings Hard Pixel, the Hard tier and x2: only Hard Pixel has a card (D65).
        [Test]
        public void ForLevel_Level10_OnlyTheHardPixelCard()
        {
            var intro = At(StartedAt(10), 10);

            Assert.AreEqual(1, intro.Waiting);
            intro.TryOpenNext();
            Assert.AreEqual(Feature.HardPixel, intro.Current.Feature.Features[0]);
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(9)]
        public void ForLevel_LevelsWithoutCards_Nothing(int level)
        {
            Assert.AreEqual(0, At(StartedAt(level), level).Waiting);
        }

        // The booster card consumes exactly its own BoosterIntro entry; the jump to 6 also granted Add Tray, whose entry stays.
        [Test]
        public void BoosterCard_ConsumesExactlyItsEntry_ThenTheHand()
        {
            var test = StartedAt(6);
            Assert.AreEqual(2, test.Session.Rewards.Count, "Add Tray and Hand granted at the start of 6");
            var intro = At(test, 6);

            Assert.IsTrue(intro.TryOpenNext());

            Assert.IsTrue(intro.Current.IsBooster);
            Assert.AreEqual(IntroCard.NewBoosterText, intro.Current.Heading);
            Assert.AreEqual(BoosterId.Hand, intro.Current.Booster.Booster);
            Assert.AreEqual(1, intro.Current.FreeAmount);
            Assert.AreEqual("1 free", intro.Current.FreeText);
            Assert.AreEqual(1, test.Session.Rewards.Count);
            Assert.AreEqual(BoosterId.AddTray, test.Session.Rewards.Items[0].Reward.Booster);
            Assert.AreEqual(1, test.Session.State.Boosters.Count(BoosterId.Hand), "the grant was already in the inventory");

            intro.CloseCurrent();

            Assert.AreEqual(BoosterId.Hand, intro.HintBooster);
            Assert.IsTrue(test.Session.Tutorials.IsBoosterCardSeen(BoosterId.Hand, 6));
            Assert.AreEqual(0, At(test, 6).Waiting);
        }

        // Plan review answer 6: the card always shows at its unlock level; "1 free" only when an entry was taken.
        [Test]
        public void BoosterCard_NoEntryWaiting_ShowsWithoutTheFreeLine()
        {
            var test = new UiTestSession();
            test.Session.DevSetCurrentLevel(8);
            var intro = At(test, 8);

            Assert.IsTrue(intro.TryOpenNext());

            Assert.AreEqual(BoosterId.Shuffle, intro.Current.Booster.Booster);
            Assert.IsFalse(intro.Current.HasFreeGift);
            Assert.AreEqual(string.Empty, intro.Current.FreeText);
        }

        [Test]
        public void ResetTutorials_CardsShowAgain()
        {
            var test = StartedAt(16);
            var intro = At(test, 16);
            intro.TryOpenNext();
            intro.CloseCurrent();

            test.Session.DevSetTutorialsSeen(false);

            Assert.AreEqual(1, At(test, 16).Waiting);
        }

        [Test]
        public void ForLevel_LevelCoveredBySeenThrough_Nothing()
        {
            var test = new UiTestSession();
            test.Session.DevSetCurrentLevel(20);

            Assert.AreEqual(0, At(test, 16).Waiting);
            Assert.AreEqual(0, At(test, 6).Waiting);
        }

        [Test]
        public void BoosterHint_EndsOnItsButtonOrAfterItsTime()
        {
            var byTime = new BoosterHintPresenter(BoosterId.Hand, 6f);
            byTime.Advance(5.9f);
            Assert.IsTrue(byTime.IsShowing);
            byTime.Advance(0.2f);
            Assert.IsFalse(byTime.IsShowing);

            var byTap = new BoosterHintPresenter(BoosterId.Hand, 6f);
            byTap.NotifyBoosterTap(BoosterId.AddTray);
            Assert.IsTrue(byTap.IsShowing, "another button leaves it");
            byTap.NotifyBoosterTap(BoosterId.Hand);
            Assert.IsFalse(byTap.IsShowing);
        }

        [Test]
        public void BoosterHint_NoTime_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new BoosterHintPresenter(BoosterId.Hand, 0f));
        }

        // Module 50: in free play the booster card shows without "1 free" and leaves the campaign's entry waiting.
        [Test]
        public void BoosterCard_FreePlay_TakesNoEntry()
        {
            var test = StartedAt(6);
            var intro = LevelIntroPresenter.ForLevel(TutorialFixtures.Valid(), test.Session, 6, LevelMode.FreePlay);

            Assert.IsTrue(intro.TryOpenNext());

            Assert.AreEqual(BoosterId.Hand, intro.Current.Booster.Booster);
            Assert.AreEqual(0, intro.Current.FreeAmount);
            Assert.AreEqual(2, test.Session.Rewards.Count, "both entries still wait");
            intro.CloseCurrent();
            Assert.IsFalse(test.Session.Tutorials.IsBoosterCardSeen(BoosterId.Hand, 6), "Module 50 follow-up: free play saves no booster card flag");
            Assert.AreEqual(1, LevelIntroPresenter.ForLevel(TutorialFixtures.Valid(), test.Session, 6).Waiting, "the campaign still has the card");
        }

        // Module 50 follow-up: New Feature cards still save their flag in free play.
        [Test]
        public void FeatureCard_FreePlay_SavesItsFlag()
        {
            var test = new UiTestSession();
            var intro = LevelIntroPresenter.ForLevel(TutorialFixtures.Valid(), test.Session, 16, LevelMode.FreePlay);

            Assert.IsTrue(intro.TryOpenNext());
            intro.CloseCurrent();

            Assert.IsTrue(test.Session.Tutorials.IsFeatureCardSeen(Feature.Door, 16));
        }

        // Module 50: the campaign overload is the campaign mode.
        [Test]
        public void BoosterCard_CampaignMode_TakesItsEntry()
        {
            var test = StartedAt(6);
            var intro = LevelIntroPresenter.ForLevel(TutorialFixtures.Valid(), test.Session, 6, LevelMode.Campaign);

            Assert.IsTrue(intro.TryOpenNext());

            Assert.AreEqual(1, intro.Current.FreeAmount);
            Assert.AreEqual(1, test.Session.Rewards.Count);
        }
    }
}
