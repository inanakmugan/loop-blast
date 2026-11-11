using System;
using LoopBlast.Meta;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class ProgressionTests
    {
        // Module 33 development tool: the chosen level becomes current, earlier levels count as won, records stay.
        [Test]
        public void WithCurrentLevel_Thirteen_CurrentThirteenRecordsUntouched()
        {
            var progression = Progression.New(40).RecordWin(1, 100).WithCurrentLevel(13);

            Assert.AreEqual(13, progression.CurrentLevel);
            Assert.AreEqual(12, progression.HighestCompleted);
            Assert.IsTrue(progression.CanPlay(12));
            Assert.IsFalse(progression.CanPlay(14));
            Assert.AreEqual(1, progression.RecordOf(1).Wins);
            Assert.AreEqual(0, progression.RecordOf(5).Attempts, "no win invented for skipped levels");
        }

        [Test]
        public void WithCurrentLevel_BackToOne_NothingWon()
        {
            var progression = Progression.New(40).WithCurrentLevel(20).WithCurrentLevel(1);

            Assert.AreEqual(1, progression.CurrentLevel);
            Assert.AreEqual(0, progression.HighestCompleted);
        }

        [Test]
        public void WithCurrentLevel_LastLevel_IsCurrentNotComplete()
        {
            var progression = Progression.New(40).WithCurrentLevel(40);

            Assert.AreEqual(40, progression.CurrentLevel);
            Assert.IsFalse(progression.IsCampaignComplete);
        }

        [TestCase(0)]
        [TestCase(41)]
        public void WithCurrentLevel_OutsideCampaign_Throws(int level)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Progression.New(40).WithCurrentLevel(level));
        }

        [Test]
        public void New_NoWins_CurrentLevelIsOne()
        {
            var progression = Progression.New(40);

            Assert.AreEqual(0, progression.HighestCompleted);
            Assert.AreEqual(1, progression.CurrentLevel);
            Assert.IsTrue(progression.CanPlay(1));
            Assert.IsFalse(progression.CanPlay(2));
        }

        [Test]
        public void RecordWin_CurrentLevel_AdvancesAndRecordsBest()
        {
            var progression = Progression.New(40).RecordWin(1, 500);

            Assert.AreEqual(1, progression.HighestCompleted);
            Assert.AreEqual(2, progression.CurrentLevel);
            Assert.AreEqual(new LevelRecord(1, 1, 500), progression.RecordOf(1));
        }

        [Test]
        public void RecordWin_ReplayFaster_KeepsHighestAndImprovesBest()
        {
            var progression = Progression.New(40).RecordWin(1, 500).RecordWin(2, 700).RecordWin(1, 400).RecordWin(1, 450);

            Assert.AreEqual(2, progression.HighestCompleted);
            Assert.AreEqual(new LevelRecord(3, 3, 400), progression.RecordOf(1));
        }

        [Test]
        public void RecordLoss_CountsAttemptOnly()
        {
            var progression = Progression.New(40).RecordLoss(1).RecordLoss(1);

            Assert.AreEqual(0, progression.HighestCompleted);
            Assert.AreEqual(new LevelRecord(2, 0, LevelRecord.NoBestTicks), progression.RecordOf(1));
        }

        [Test]
        public void RecordWin_LockedLevel_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Progression.New(40).RecordWin(3, 100));
        }

        [Test]
        public void CurrentLevel_CampaignComplete_StaysOnLastLevel()
        {
            var progression = Progression.New(2).RecordWin(1, 1).RecordWin(2, 1);

            Assert.IsTrue(progression.IsCampaignComplete);
            Assert.AreEqual(2, progression.CurrentLevel);
        }

        [Test]
        public void TierOf_DefaultTable_MatchesModule26()
        {
            Assert.AreEqual(DifficultyTier.Normal, Progression.TierOf(LevelTierTable.Default, 1));
            Assert.AreEqual(DifficultyTier.Hard, Progression.TierOf(LevelTierTable.Default, 10));
            Assert.AreEqual(DifficultyTier.VeryHard, Progression.TierOf(LevelTierTable.Default, 28));
        }

        [Test]
        public void WithLevelCount_Grow_KeepsRecordsAndAddsEmpty()
        {
            var progression = Progression.New(2).RecordWin(1, 10).RecordWin(2, 20).WithLevelCount(4);

            Assert.AreEqual(4, progression.LevelCount);
            Assert.AreEqual(2, progression.HighestCompleted);
            Assert.AreEqual(3, progression.CurrentLevel);
            Assert.AreEqual(new LevelRecord(1, 1, 20), progression.RecordOf(2));
            Assert.AreEqual(0, progression.RecordOf(4).Attempts);
        }

        [Test]
        public void WithLevelCount_Shrink_CapsHighest()
        {
            var progression = Progression.New(3).RecordWin(1, 1).RecordWin(2, 1).RecordWin(3, 1).WithLevelCount(2);

            Assert.AreEqual(2, progression.HighestCompleted);
            Assert.AreEqual(2, progression.LevelCount);
        }
    }
}
