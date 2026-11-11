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
    }
}
