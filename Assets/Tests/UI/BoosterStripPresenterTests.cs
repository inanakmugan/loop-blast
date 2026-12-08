using System.Linq;
using LoopBlast.Meta;
using LoopBlast.Platform;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    // Module 32: the level's booster strip from the inventory and the D57 unlocks (4 Add Tray, 6 Hand, 8 Shuffle,
    // 11 Super Shooter), the development counts (D34) and the use taken only after the simulation accepted it.
    public sealed class BoosterStripPresenterTests
    {
        private static BoosterStripPresenter AtLevel(UiTestSession t, int currentLevel)
        {
            t.WinLevels(currentLevel - 1);
            return BoosterStripPresenter.Inventory(t.Session);
        }

        [Test]
        public void Button_Level1_EveryBoosterLockedWithItsLevel()
        {
            var strip = AtLevel(new UiTestSession(), 1);

            var expected = new[] { (BoosterId.AddTray, 4), (BoosterId.Hand, 6), (BoosterId.Shuffle, 8), (BoosterId.SuperShooter, 11) };
            foreach (var (id, level) in expected)
            {
                var button = strip.Button(id, strip.StartCount(id));
                Assert.AreEqual(BoosterButtonState.Locked, button.State, id.ToString());
                Assert.AreEqual(level, button.UnlockLevel);
                Assert.AreEqual("Lv " + level, button.LockText);
                Assert.IsFalse(strip.IsUnlocked(id));
            }
        }

        // D66: the first booster of its intro level is added silently by TryStartLevel.
        [Test]
        public void Button_Level4Started_AddTrayAvailableWithTheSilentIntroGrant()
        {
            var t = new UiTestSession();
            var strip = AtLevel(t, 4);
            Assert.IsTrue(t.Session.TryStartLevel(4));

            var button = strip.Button(BoosterId.AddTray, strip.StartCount(BoosterId.AddTray));

            Assert.AreEqual(1, strip.StartCount(BoosterId.AddTray));
            Assert.AreEqual(BoosterButtonState.Available, button.State);
            Assert.AreEqual(1, button.Count);
            Assert.AreEqual(string.Empty, button.LockText);
            Assert.AreEqual(BoosterButtonState.Locked, strip.Button(BoosterId.Hand, 0).State, "Hand unlocks at 6");
        }

        [Test]
        public void Button_UnlockedAtZero_EmptyWithPlus()
        {
            var t = new UiTestSession();
            var strip = AtLevel(t, 5);

            Assert.AreEqual(BoosterButtonState.Empty, strip.Button(BoosterId.AddTray, 0).State);
        }

        [Test]
        public void Button_InFlightUseLeavesZero_Empty()
        {
            var strip = AtLevel(new UiTestSession(), 12);

            Assert.AreEqual(BoosterButtonState.Empty, strip.Button(BoosterId.SuperShooter, 0).State);
            Assert.AreEqual(BoosterButtonState.Available, strip.Button(BoosterId.SuperShooter, 2).State);
        }

        [Test]
        public void Spend_TakesOneFromTheInventory()
        {
            var t = new UiTestSession();
            var strip = AtLevel(t, 4);
            t.Session.TryStartLevel(4);

            Assert.IsTrue(strip.Spend(BoosterId.AddTray));

            Assert.AreEqual(0, t.Session.State.Boosters.Count(BoosterId.AddTray));
            Assert.IsFalse(strip.Spend(BoosterId.AddTray), "nothing left to take");
        }

        [Test]
        public void Dev_FixedCountsIgnoreLocksAndNeverOfferPlus()
        {
            var t = new UiTestSession();
            var strip = BoosterStripPresenter.Dev(new[] { 3, 3, 0, 3 });

            Assert.IsTrue(strip.IsDev);
            Assert.AreEqual(3, strip.StartCount(BoosterId.Hand));
            Assert.IsTrue(strip.IsUnlocked(BoosterId.SuperShooter), "D34: unlocks ignored");
            Assert.AreEqual(BoosterButtonState.Available, strip.Button(BoosterId.Shuffle, 0).State, "no + in development");
            Assert.IsFalse(strip.Spend(BoosterId.Hand));
            Assert.AreEqual(0, t.Session.State.Boosters.Count(BoosterId.Hand), "the save is never touched");
        }

        [Test]
        public void Dev_NegativeCountsReadAsZero()
        {
            Assert.AreEqual(0, BoosterStripPresenter.Dev(new[] { -1, 0, 0, 0 }).StartCount(BoosterId.AddTray));
        }

        [Test]
        public void Dev_WrongLength_Throws()
        {
            Assert.Throws<System.ArgumentException>(() => BoosterStripPresenter.Dev(new[] { 1, 2 }));
        }

        // Plan condition 4: TryStartLevel queues each intro grant in session.Rewards; Module 32 never consumes them.
        [Test]
        public void IntroGrants_StayQueuedForModule33And35()
        {
            var t = new UiTestSession();
            t.WinLevels(3);
            t.Session.TryStartLevel(4);

            var intro = t.Session.Rewards.Items.Where(g => g.Source == RewardSource.BoosterIntro).ToList();

            Assert.AreEqual(1, intro.Count);
            Assert.AreEqual(Reward.BoosterReward(BoosterId.AddTray, 1), intro[0].Reward);
        }

        // Module 50: free play at level 6: Add Tray and Hand unlocked there start with the free set, the later two locked.
        [Test]
        public void FreePlay_UnlocksOfThePlayedLevel_FreeCountsNoPlus()
        {
            var strip = BoosterStripPresenter.FreePlay(UnlockSchedule.Default, 6, 3);

            Assert.IsTrue(strip.IsFreePlay);
            Assert.IsFalse(strip.IsDev);
            Assert.IsFalse(strip.CanOfferPurchase);
            Assert.AreEqual(3, strip.StartCount(BoosterId.AddTray));
            Assert.AreEqual(3, strip.StartCount(BoosterId.Hand));
            Assert.AreEqual(BoosterButtonState.Available, strip.Button(BoosterId.Hand, 3).State);
            Assert.AreEqual(BoosterButtonState.Available, strip.Button(BoosterId.Hand, 0).State, "at 0 no green \"+\"");
            Assert.AreEqual(0, strip.StartCount(BoosterId.Shuffle));
            Assert.AreEqual(BoosterButtonState.Locked, strip.Button(BoosterId.Shuffle, 0).State);
            Assert.AreEqual("Lv 8", strip.Button(BoosterId.Shuffle, 0).LockText);
            Assert.IsFalse(strip.Spend(BoosterId.Hand), "nothing is spent");
            Assert.AreEqual(3, strip.StartCount(BoosterId.Hand), "a restart starts from the same count");
        }

        // Module 50: a free play level past the current one follows its own unlocks, not the player's.
        [Test]
        public void FreePlay_PastTheCurrentLevel_ItsOwnUnlocks()
        {
            var t = new UiTestSession();
            var strip = BoosterStripPresenter.FreePlay(t.Session.Schedule, 11, t.Session.Config.FreePlayBoosterCount);

            for (var i = 0; i < BoosterIds.Count; i++)
            {
                Assert.IsTrue(strip.IsUnlocked((BoosterId)i), ((BoosterId)i).ToString());
            }

            Assert.AreEqual(0, t.Session.State.Boosters.Count(BoosterId.SuperShooter), "the inventory is untouched");
        }

        [Test]
        public void FreePlay_BadArguments_Throw()
        {
            Assert.Throws<System.ArgumentNullException>(() => BoosterStripPresenter.FreePlay(null, 1, 3));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => BoosterStripPresenter.FreePlay(UnlockSchedule.Default, 0, 3));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => BoosterStripPresenter.FreePlay(UnlockSchedule.Default, 1, -1));
        }

        [Test]
        public void CanOfferPurchase_InventoryOnly()
        {
            Assert.IsTrue(BoosterStripPresenter.Inventory(new UiTestSession().Session).CanOfferPurchase);
            Assert.IsFalse(BoosterStripPresenter.Dev(new[] { 1, 1, 1, 1 }).CanOfferPurchase);
        }
    }
}
