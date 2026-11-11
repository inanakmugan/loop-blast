using System;
using System.Linq;
using LoopBlast.Meta;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class UnlockScheduleTests
    {
        [Test]
        public void Default_D57Levels_AreRecorded()
        {
            var s = UnlockSchedule.Default;

            Assert.AreEqual(4, s.LevelOf(Feature.AddTray));
            Assert.AreEqual(6, s.LevelOf(Feature.Hand));
            Assert.AreEqual(8, s.LevelOf(Feature.Shuffle));
            Assert.AreEqual(11, s.LevelOf(Feature.SuperShooter));
            Assert.AreEqual(5, s.LevelOf(Feature.SurpriseShooter));
            Assert.AreEqual(7, s.LevelOf(Feature.LinkedShooter));
            Assert.AreEqual(13, s.LevelOf(Feature.Lock));
            Assert.AreEqual(31, s.LevelOf(Feature.ShooterTube));
            Assert.AreEqual(10, s.LevelOf(Feature.HardPixel));
            Assert.AreEqual(13, s.LevelOf(Feature.Key));
            Assert.AreEqual(16, s.LevelOf(Feature.Door));
            Assert.AreEqual(19, s.LevelOf(Feature.PixelPipe));
            Assert.AreEqual(22, s.LevelOf(Feature.SurprisePixel));
            Assert.AreEqual(25, s.LevelOf(Feature.Snake));
            Assert.AreEqual(28, s.LevelOf(Feature.Wall));
            Assert.AreEqual(33, s.LevelOf(Feature.IceBlock));
            Assert.AreEqual(35, s.LevelOf(Feature.PlankAndHammer));
            Assert.AreEqual(37, s.LevelOf(Feature.PipeColourChains));
            Assert.AreEqual(10, s.LevelOf(Feature.HardTier));
            Assert.AreEqual(28, s.LevelOf(Feature.VeryHardTier));
        }

        [Test]
        public void Default_D27MetaScreens_AreRecorded()
        {
            var s = UnlockSchedule.Default;

            Assert.AreEqual(4, s.LevelOf(Feature.DailyRewards));
            Assert.AreEqual(9, s.LevelOf(Feature.WinStreak));
            Assert.AreEqual(15, s.LevelOf(Feature.PixelPass));
        }

        [Test]
        public void IsUnlocked_BeforeAndAtLevel_FalseThenTrue()
        {
            Assert.IsFalse(UnlockSchedule.Default.IsUnlocked(Feature.Door, 15));
            Assert.IsTrue(UnlockSchedule.Default.IsUnlocked(Feature.Door, 16));
        }

        [Test]
        public void IntroducedAt_Level13_LockAndKey()
        {
            CollectionAssert.AreEqual(new[] { Feature.Lock, Feature.Key }, UnlockSchedule.Default.IntroducedAt(13));
        }

        [Test]
        public void Constructor_MissingFeature_Throws()
        {
            var rows = UnlockSchedule.Default.Entries.Where(e => e.Feature != Feature.Snake);

            Assert.Throws<ArgumentException>(() => new UnlockSchedule(rows));
        }

        [Test]
        public void Constructor_DuplicateFeature_Throws()
        {
            var rows = UnlockSchedule.Default.Entries.Concat(new[] { new UnlockEntry(Feature.Snake, 2) });

            Assert.Throws<ArgumentException>(() => new UnlockSchedule(rows));
        }

        [Test]
        public void Constructor_CustomLevels_AreUsed()
        {
            var rows = UnlockSchedule.Default.Entries.Select(e => e.Feature == Feature.Hand ? new UnlockEntry(Feature.Hand, 2) : e);

            Assert.AreEqual(2, new UnlockSchedule(rows).LevelOf(Feature.Hand));
        }

        [Test]
        public void CategoryOf_Samples_AreCorrect()
        {
            Assert.AreEqual(FeatureCategory.Booster, UnlockSchedule.CategoryOf(Feature.Shuffle));
            Assert.AreEqual(FeatureCategory.QueueFeature, UnlockSchedule.CategoryOf(Feature.ShooterTube));
            Assert.AreEqual(FeatureCategory.BoardElement, UnlockSchedule.CategoryOf(Feature.Wall));
            Assert.AreEqual(FeatureCategory.Tier, UnlockSchedule.CategoryOf(Feature.VeryHardTier));
            Assert.AreEqual(FeatureCategory.MetaScreen, UnlockSchedule.CategoryOf(Feature.PixelPass));
            Assert.AreEqual(FeatureCategory.Tutorial, UnlockSchedule.CategoryOf(Feature.TutorialSlotsFull));
        }

        // D65, D67: x2 on the win screen from level 10, as a schedule entry.
        [Test]
        public void Default_WinAdDouble_Level10MetaScreen()
        {
            Assert.AreEqual(10, UnlockSchedule.Default.LevelOf(Feature.WinAdDouble));
            Assert.AreEqual(FeatureCategory.MetaScreen, UnlockSchedule.CategoryOf(Feature.WinAdDouble));
        }
    }
}
