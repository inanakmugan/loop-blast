using System;
using System.Linq;
using LoopBlast.Meta;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class WinScreenPresenterTests
    {
        private const float AdWait = 1.5f;

        // Wins levels up to the one before level, then wins level and builds its win screen, as the level loop does.
        private static WinScreenPresenter WinOf(UiTestSession t, int level)
        {
            t.WinLevels(level - 1);
            var loop = new LevelLoopPresenter(t.Session);
            Assert.AreEqual(PlayOutcome.Started, loop.Play(level));
            Assert.IsTrue(loop.RecordWin(300));
            return new WinScreenPresenter(t.Session, level, AdWait);
        }

        [Test]
        public void Constructor_Level9_NoDoubleOnlyContinue()
        {
            var win = WinOf(new UiTestSession(), 9);

            Assert.IsFalse(win.HasDouble, "D67: x2 from level 10");
            Assert.IsFalse(win.TapDouble());
            Assert.IsTrue(win.TapContinue());
        }

        [Test]
        public void Constructor_Level10_DoubleOffered()
        {
            var win = WinOf(new UiTestSession(), 10);

            Assert.IsTrue(win.HasDouble);
            Assert.IsTrue(win.IsDoubleEnabled);
            Assert.AreEqual("Level 10", win.TitleText);
        }

        // Owner answer 1: the level won decides, so a replay of level 12 offers x2 and a replay of level 3 does not.
        [Test]
        public void Constructor_ReplayOfEarlyLevel_NoDoubleEvenPastLevel10()
        {
            var t = new UiTestSession();
            t.WinLevels(12);
            var loop = new LevelLoopPresenter(t.Session);
            loop.Play(3);
            loop.RecordWin(100);

            Assert.IsFalse(new WinScreenPresenter(t.Session, 3, AdWait).HasDouble);
        }

        [Test]
        public void Constructor_TakesThisWinsLevelWinEntryLeavesBoosterIntro()
        {
            var t = new UiTestSession();
            t.WinLevels(3);
            var loop = new LevelLoopPresenter(t.Session);
            loop.Play(4);
            loop.RecordWin(300);
            var wins = t.Session.Rewards.Items.Count(g => g.Source == RewardSource.LevelWin);
            var intros = t.Session.Rewards.Items.Count(g => g.Source == RewardSource.BoosterIntro);
            var lastWin = t.Session.Rewards.Items.Last(g => g.Source == RewardSource.LevelWin);

            var win = new WinScreenPresenter(t.Session, 4, AdWait);

            Assert.AreEqual(1, win.Cards.Count);
            Assert.AreEqual(lastWin, win.Cards[0].Grant, "this win's entry, the newest");
            Assert.AreEqual(40, win.ShownCoins);
            Assert.AreEqual(wins - 1, t.Session.Rewards.Items.Count(g => g.Source == RewardSource.LevelWin));
            Assert.AreEqual(intros, t.Session.Rewards.Items.Count(g => g.Source == RewardSource.BoosterIntro), "intro entries wait for Module 35");
            Assert.That(intros, Is.GreaterThan(0), "level 4 brought the Add Tray intro grant");
        }

        [Test]
        public void Double_AfterAdWait_CreditsWinCoinsOnceMore()
        {
            var t = new UiTestSession();
            var win = WinOf(t, 10);
            var coins = t.Session.State.Wallet.Coins;

            Assert.IsTrue(win.TapDouble());
            Assert.IsTrue(win.IsAdBusy);
            Assert.IsFalse(win.IsContinueEnabled, "Continue waits for the ad");
            Assert.IsFalse(win.Advance(AdWait / 2f));
            Assert.AreEqual(coins, t.Session.State.Wallet.Coins, "nothing before the wait ends");

            Assert.IsTrue(win.Advance(AdWait));

            Assert.AreEqual(coins + 40, t.Session.State.Wallet.Coins);
            Assert.AreEqual(80, win.ShownCoins, "the count-up doubles");
            Assert.IsTrue(win.IsDoubled);
            Assert.IsTrue(win.IsContinueEnabled);
        }

        [Test]
        public void Double_SecondTimeInOneWin_Refused()
        {
            var t = new UiTestSession();
            var win = WinOf(t, 10);
            win.TapDouble();
            win.Advance(AdWait);
            var coins = t.Session.State.Wallet.Coins;

            Assert.IsFalse(win.TapDouble(), "one x2 per win");
            Assert.IsFalse(win.Advance(AdWait));
            Assert.AreEqual(coins, t.Session.State.Wallet.Coins);
        }

        [Test]
        public void Double_TapWhileBusy_Refused()
        {
            var win = WinOf(new UiTestSession(), 11);
            win.TapDouble();

            Assert.IsFalse(win.TapDouble());
            Assert.AreEqual(WinScreenPresenter.AdBusyText, win.DoubleText);
        }

        [Test]
        public void Constructor_NegativeAdWait_Throws()
        {
            var t = new UiTestSession();
            Assert.Throws<ArgumentOutOfRangeException>(() => new WinScreenPresenter(t.Session, 1, -1f));
        }

        private static UiTestSession Events() => new UiTestSession(events: EventFixtures.Catalog());

        // Module 37: the event cards only for unlocked events.
        [Test]
        public void EventCards_BeforeLevel9_None()
        {
            var win = WinOf(Events(), 8);

            CollectionAssert.IsEmpty(win.EventCards);
        }

        [Test]
        public void EventCards_Level9_WinStreakOnly()
        {
            var win = WinOf(Events(), 9);

            var card = win.EventCards.Single();
            Assert.AreEqual(EventKind.WinStreak, card.Kind);
            Assert.AreEqual("Win Streak", card.Title);
            Assert.AreEqual("+1", card.GainText, "Module 41 follow-up: a gain badge, no arrow");
            Assert.AreEqual("1/3", card.GoalText, "Module 41 follow-up: the streak against the next checkpoint");
            CollectionAssert.IsEmpty(card.Rewards);
            Assert.AreEqual(string.Empty, card.NoteText);
            Assert.AreEqual(0f, card.FromFraction, 1e-5f);
            Assert.AreEqual(1f / 3f, card.ToFraction, 1e-5f);
            Assert.IsFalse(card.IsGoalReached);
        }

        // A Hard level shows coins, the Win Streak card, then the Pixel Pass card with plus 2 stars.
        [Test]
        public void EventCards_HardLevel_CoinsThenStreakThenPassPlusTwoStars()
        {
            var win = WinOf(Events(), 18);

            Assert.IsTrue(win.Cards.Single().IsCoins, "the coin card first");
            CollectionAssert.AreEqual(new[] { EventKind.WinStreak, EventKind.PixelPass }, win.EventCards.Select(c => c.Kind).ToArray());
            var pass = win.EventCards[1];
            Assert.AreEqual(3, pass.Before);
            Assert.AreEqual(5, pass.After);
            Assert.AreEqual("+2", pass.GainText);
            Assert.AreEqual("Tier 3", pass.GoalText, "5 stars: the bar from tier 2 (4 stars) to tier 3 (6 stars)");
            Assert.AreEqual(0f, pass.FromFraction, 1e-5f, "3 stars is below the bar's start at 4");
            Assert.AreEqual(0.5f, pass.ToFraction, 1e-5f);
        }

        // Module 41 follow-up: a win that passes tier 2 (4 stars) and stops short of tier 3 (6 stars) still names the tier
        // it reached and shows that tier's reward on the Pixel Pass card's note line.
        [Test]
        public void EventCards_PassingATierShortOfTheNext_NoteAndRewardOnTheCard()
        {
            // The earlier wins had no win screen here; in the game each took its own tier rewards.
            var t = Events();
            t.WinLevels(17);
            t.Session.TakeEventTierRewards();
            var loop = new LevelLoopPresenter(t.Session);
            Assert.AreEqual(PlayOutcome.Started, loop.Play(18));
            Assert.IsTrue(loop.RecordWin(300));
            var win = new WinScreenPresenter(t.Session, 18, AdWait);

            var pass = win.EventCards[1];
            Assert.AreEqual(3, pass.Before);
            Assert.AreEqual(5, pass.After);
            Assert.IsFalse(pass.IsGoalReached, "the bar's goal (tier 3) is not reached");
            Assert.AreEqual(string.Format(WinScreenPresenter.TierReachedFormat, 2), pass.NoteText);
            CollectionAssert.AreEqual(new[] { Reward.CoinReward(EventFixtures.FreeCoins[1]) }, pass.Rewards);
        }

        [Test]
        public void EventCards_NormalLevel_PlusOne()
        {
            var win = WinOf(Events(), 15);

            Assert.AreEqual("+1", win.EventCards[1].GainText);
        }

        // Module 41 follow-up: the tiers a move crosses, every threshold above the start and at most the end.
        [TestCase(0, 1, 0, 0)]
        [TestCase(0, 2, 1, 1)]
        [TestCase(1, 4, 1, 2)]
        [TestCase(3, 5, 2, 2)]
        [TestCase(2, 4, 2, 2)]
        [TestCase(4, 9, 3, 3)]
        public void TiersCrossed_EveryThresholdPassed(int before, int after, int first, int last)
        {
            var tiers = new[]
            {
                new RewardTier(2, new[] { Reward.CoinReward(1) }), new RewardTier(4, new[] { Reward.CoinReward(1) }),
                new RewardTier(6, new[] { Reward.CoinReward(1) })
            };

            var isCrossed = WinScreenPresenter.TiersCrossed(tiers, before, after, out var from, out var to);

            Assert.AreEqual(first > 0, isCrossed);
            Assert.AreEqual(first, from);
            Assert.AreEqual(last, to);
        }

        [Test]
        public void RewardsOf_OnlyTheEventsOwn_Merged()
        {
            var grants = new[]
            {
                new RewardGrant(RewardSource.EventFreeTier, Reward.CoinReward(50), "pass"),
                new RewardGrant(RewardSource.EventFreeTier, Reward.CoinReward(100), "streak"),
                new RewardGrant(RewardSource.EventPaidTier, Reward.CoinReward(100), "pass"),
                new RewardGrant(RewardSource.EventPaidTier, Reward.BoosterReward(BoosterId.Hand, 1), "pass")
            };

            var rewards = WinScreenPresenter.RewardsOf(grants, "pass");

            CollectionAssert.AreEqual(new[] { Reward.CoinReward(150), Reward.BoosterReward(BoosterId.Hand, 1) }, rewards);
            CollectionAssert.IsEmpty(WinScreenPresenter.RewardsOf(grants, "other"));
        }

        [Test]
        public void GainText_EveryKind_Plus()
        {
            Assert.AreEqual("+50", EventRewardsPresenter.GainText(Reward.CoinReward(50)));
            Assert.AreEqual("+1,000", EventRewardsPresenter.GainText(Reward.CoinReward(1000)));
            Assert.AreEqual("+2", EventRewardsPresenter.GainText(Reward.BoosterReward(BoosterId.Shuffle, 2)));
            StringAssert.StartsWith("+", EventRewardsPresenter.GainText(Reward.UnlimitedHearts(30)));
        }

        // An event card with nothing added shows no badge.
        [Test]
        public void GainText_NothingAdded_Empty()
        {
            var card = new EventCard(EventKind.PixelPass, 4, 4, 0, 1f, 1f, string.Empty, string.Empty, false);

            Assert.AreEqual(string.Empty, card.GainText);
            CollectionAssert.IsEmpty(card.Rewards);
        }

        // Exit check 3 and item 3 of the owner's first Editor test (D71): after reaching 15, the win screen of a replay of
        // level 10 (Hard) has both cards in order and the Pixel Pass card adds 2 stars.
        [Test]
        public void EventCards_ReplayOfLevel10AfterReaching15_BothCardsAndTwoStars()
        {
            var t = Events();
            t.Session.DevSetCurrentLevel(15);
            var loop = new LevelLoopPresenter(t.Session);
            Assert.AreEqual(PlayOutcome.Started, loop.Play(10));
            Assert.IsTrue(loop.RecordWin(300));

            var win = new WinScreenPresenter(t.Session, 10, AdWait);

            CollectionAssert.AreEqual(new[] { EventKind.WinStreak, EventKind.PixelPass }, win.EventCards.Select(c => c.Kind).ToArray());
            Assert.AreEqual("+2", win.EventCards[1].GainText);
            Assert.AreEqual("+1", win.EventCards[0].GainText);
        }

        // Module 41 follow-up: the chest's reward is on the Win Streak card, on its "Chest earned!" line.
        [Test]
        public void EventCards_ReachingACheckpoint_ChestEarnedAndTheChestOnTheCard()
        {
            var win = WinOf(Events(), 11);

            var streak = win.EventCards.Single();
            Assert.AreEqual("+1", streak.GainText);
            Assert.AreEqual("3/3", streak.GoalText);
            Assert.IsTrue(streak.IsGoalReached);
            Assert.AreEqual(1f, streak.ToFraction, 1e-5f);
            Assert.AreEqual(WinScreenPresenter.ChestEarnedText, streak.NoteText);
            CollectionAssert.AreEqual(new[] { Reward.CoinReward(EventFixtures.ChestCoins[0]) }, streak.Rewards);
        }

        // D71: the win that pays the top checkpoint shows what it reached and the chest; the saved streak is back at 0.
        [Test]
        public void EventCards_TopCheckpoint_ChestEarnedAndTheStreakStartsAgain()
        {
            var t = Events();
            var win = WinOf(t, 18);

            var streak = win.EventCards[0];
            Assert.AreEqual("+1", streak.GainText);
            Assert.AreEqual("10/10", streak.GoalText);
            Assert.AreEqual(WinScreenPresenter.ChestEarnedText, streak.NoteText);
            CollectionAssert.IsNotEmpty(streak.Rewards, "the top chest on the card");
            Assert.IsTrue(streak.IsGoalReached);
            Assert.AreEqual(0, t.Session.ProgressOf(t.Session.ActiveEventOf(EventKind.WinStreak)).Points);
        }

        // Tier rewards are taken from the reward queue by source, merged onto their event's card, and never left for the map.
        [Test]
        public void TierRewards_TakenFromTheQueueAndMergedOntoTheirCard()
        {
            var t = Events();
            t.WinLevels(14);
            var pass = t.Session.ActiveEventOf(EventKind.PixelPass);
            Assert.IsTrue(t.Session.TryUnlockPaidTrack(pass.Id));
            t.WinLevels(1);
            Assert.AreEqual(16, t.Session.CurrentLevel);

            // The earlier wins had no win screen here; in the game each took its own tier rewards.
            t.Session.TakeEventTierRewards();
            var loop = new LevelLoopPresenter(t.Session);
            Assert.AreEqual(PlayOutcome.Started, loop.Play(16));
            Assert.IsTrue(loop.RecordWin(300));

            var win = new WinScreenPresenter(t.Session, 16, AdWait);

            var passCard = win.EventCards.Single(c => c.Kind == EventKind.PixelPass);
            CollectionAssert.AreEqual(new[] { Reward.CoinReward(EventFixtures.FreeCoins[0] + EventFixtures.PaidCoins[0]) }, passCard.Rewards,
                "tier 2: free 50 and paid 100 merged into one coin reward on the Pixel Pass card");
            Assert.IsFalse(t.Session.Rewards.Items.Any(g => g.Source == RewardSource.EventFreeTier || g.Source == RewardSource.EventPaidTier));
        }

        [Test]
        public void BarOf_PastTheTop_Full()
        {
            var tiers = new[] { new RewardTier(2, new[] { Reward.CoinReward(1) }), new RewardTier(4, new[] { Reward.CoinReward(1) }) };

            WinScreenPresenter.BarOf(tiers, 5, 7, out var goal, out var from, out var to);

            Assert.AreEqual(1, goal);
            Assert.AreEqual(1f, from);
            Assert.AreEqual(1f, to);
        }
    }
}
