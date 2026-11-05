using LoopBlast.Meta;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class BoosterInventoryTests
    {
        private static readonly MetaConfig Config = MetaConfig.Default;
        private static readonly UnlockSchedule Schedule = UnlockSchedule.Default;

        [Test]
        public void Empty_AllCountsZero()
        {
            var inventory = BoosterInventory.Empty();

            for (var i = 0; i < BoosterIds.Count; i++)
            {
                Assert.AreEqual(0, inventory.Count((BoosterId)i));
                Assert.IsFalse(inventory.IsIntroClaimed((BoosterId)i));
            }
        }

        [Test]
        public void TryUse_Held_DecrementsOnlyThatBooster()
        {
            var inventory = BoosterInventory.Empty().Add(BoosterId.Hand, 2).Add(BoosterId.Shuffle, 1);

            var ok = inventory.TryUse(BoosterId.Hand, out var after);

            Assert.IsTrue(ok);
            Assert.AreEqual(1, after.Count(BoosterId.Hand));
            Assert.AreEqual(1, after.Count(BoosterId.Shuffle));
        }

        [Test]
        public void TryUse_None_ReturnsFalse()
        {
            var inventory = BoosterInventory.Empty();

            Assert.IsFalse(inventory.TryUse(BoosterId.SuperShooter, out var after));
            Assert.AreSame(inventory, after);
        }

        [Test]
        public void IsUnlocked_D57Schedule_FollowsBoosterLevels()
        {
            // D57: boosters 4 Add Tray, 6 Hand, 8 Shuffle, 11 Super Shooter.
            Assert.IsFalse(BoosterInventory.IsUnlocked(BoosterId.AddTray, Schedule, 3));
            Assert.IsTrue(BoosterInventory.IsUnlocked(BoosterId.AddTray, Schedule, 4));
            Assert.IsFalse(BoosterInventory.IsUnlocked(BoosterId.Hand, Schedule, 5));
            Assert.IsTrue(BoosterInventory.IsUnlocked(BoosterId.Hand, Schedule, 6));
            Assert.IsTrue(BoosterInventory.IsUnlocked(BoosterId.Shuffle, Schedule, 8));
            Assert.IsFalse(BoosterInventory.IsUnlocked(BoosterId.SuperShooter, Schedule, 10));
            Assert.IsTrue(BoosterInventory.IsUnlocked(BoosterId.SuperShooter, Schedule, 11));
        }

        [Test]
        public void TryBuyPack_UnlockedAndAffordable_AddsPackAndCharges()
        {
            var ok = BoosterInventory.Empty().TryBuyPack(BoosterId.Hand, Config, Schedule, 6, new Wallet(2000),
                out var inventory, out var wallet);

            Assert.IsTrue(ok);
            Assert.AreEqual(Config.BoosterPackSize, inventory.Count(BoosterId.Hand));
            Assert.AreEqual(2000 - Config.BoosterPackPrice, wallet.Coins);
        }

        [Test]
        public void TryBuyPack_Locked_FailsWithoutCharge()
        {
            var ok = BoosterInventory.Empty().TryBuyPack(BoosterId.Hand, Config, Schedule, 5, new Wallet(5000),
                out var inventory, out var wallet);

            Assert.IsFalse(ok);
            Assert.AreEqual(0, inventory.Count(BoosterId.Hand));
            Assert.AreEqual(5000, wallet.Coins);
        }

        [Test]
        public void TryBuyPack_ShortOfCoins_Fails()
        {
            var ok = BoosterInventory.Empty().TryBuyPack(BoosterId.AddTray, Config, Schedule, 10, new Wallet(10),
                out var inventory, out var wallet);

            Assert.IsFalse(ok);
            Assert.AreEqual(0, inventory.Count(BoosterId.AddTray));
            Assert.AreEqual(10, wallet.Coins);
        }

        [Test]
        public void ClaimIntroGrants_AtUnlockLevel_GrantsOnceInBarOrder()
        {
            // MECHANICS 9: the intro dialog grants one for free.
            var inventory = BoosterInventory.Empty().ClaimIntroGrants(Config, Schedule, 6, out var granted);

            CollectionAssert.AreEqual(new[] { BoosterId.AddTray, BoosterId.Hand }, granted);
            Assert.AreEqual(1, inventory.Count(BoosterId.AddTray));
            Assert.AreEqual(1, inventory.Count(BoosterId.Hand));

            var again = inventory.ClaimIntroGrants(Config, Schedule, 6, out var none);

            Assert.IsEmpty(none);
            Assert.AreSame(inventory, again);
        }

        [Test]
        public void ClaimIntroGrants_BeforeAnyUnlock_GrantsNothing()
        {
            BoosterInventory.Empty().ClaimIntroGrants(Config, Schedule, 3, out var granted);

            Assert.IsEmpty(granted);
        }
    }
}
