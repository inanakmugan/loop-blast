using LoopBlast.EditorTools;
using LoopBlast.ImageToLevel;
using LoopBlast.Meta;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    // Module 38: the Difficulty Report's verdict per campaign level (D60 bands and the 20% intro cap).
    public sealed class CampaignDifficultyTests
    {
        private static CampaignDifficulty Judge(int level, int rate) =>
            CampaignDifficulty.Judge(level, rate, LevelTierTable.Default, UnlockSchedule.Default, ImageToLevelSettings.Default);

        [Test]
        public void Judge_NormalLevelInsideBand_In()
        {
            var verdict = Judge(12, 10);

            Assert.AreEqual(DifficultyTier.Normal, verdict.Tier);
            Assert.IsFalse(verdict.IsCapped);
            Assert.AreEqual(5, verdict.RangeMin);
            Assert.AreEqual(20, verdict.RangeMax);
            Assert.IsTrue(verdict.IsIn);
        }

        [Test]
        public void Judge_BandEnds_Included()
        {
            Assert.IsTrue(Judge(14, 20).IsIn, "Hard bottom");
            Assert.IsTrue(Judge(14, 40).IsIn, "Hard top");
            Assert.IsFalse(Judge(14, 41).IsIn);
            Assert.IsFalse(Judge(32, 38).IsIn, "Very Hard starts at 40");
        }

        // D60: levels 1 to 9 are held to at most 20%, with no lower bound.
        [Test]
        public void Judge_EarlyLevelAtZero_CappedAndIn()
        {
            var verdict = Judge(1, 0);

            Assert.IsTrue(verdict.IsCapped);
            Assert.AreEqual(0, verdict.RangeMin);
            Assert.AreEqual(20, verdict.RangeMax);
            Assert.IsTrue(verdict.IsIn);
            Assert.IsFalse(Judge(3, 22).IsIn);
        }

        // D60: a feature intro level (Door, 16) is capped; a plain Normal level is not.
        [Test]
        public void IsCappedLevel_FeatureIntro_True_PlainLevel_False()
        {
            Assert.IsTrue(CampaignDifficulty.IsCappedLevel(16, LevelTierTable.Default, UnlockSchedule.Default));
            Assert.IsFalse(CampaignDifficulty.IsCappedLevel(17, LevelTierTable.Default, UnlockSchedule.Default));
        }

        // Module 38: the first Hard (10) and first Very Hard (28) levels are judged by their band, not the cap.
        [Test]
        public void Judge_FirstHardAndFirstVeryHard_JudgedByBand()
        {
            var hard = Judge(10, 30);
            var veryHard = Judge(28, 50);

            Assert.IsFalse(hard.IsCapped);
            Assert.IsTrue(hard.IsIn);
            Assert.IsFalse(veryHard.IsCapped);
            Assert.IsTrue(veryHard.IsIn);
        }

        // Meta-screen unlocks (Win Streak at 9 is early anyway; Pixel Pass at 15) do not make a level an intro level.
        [Test]
        public void IsCappedLevel_MetaScreenUnlockOnly_False()
        {
            Assert.IsFalse(CampaignDifficulty.IsCappedLevel(15, LevelTierTable.Default, UnlockSchedule.Default));
        }

        [Test]
        public void ToText_NamesRangeSourceAndVerdict()
        {
            Assert.AreEqual("level 016 Normal mistakeLoss 24% introCap 0-20% OUT", Judge(16, 24).ToText());
            Assert.AreEqual("level 014 Hard mistakeLoss 30% band 20-40% IN", Judge(14, 30).ToText());
        }

        [Test]
        public void Judge_LevelOutsideTable_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => Judge(0, 10));
            Assert.Throws<System.ArgumentNullException>(() => CampaignDifficulty.Judge(1, 0, null, UnlockSchedule.Default, ImageToLevelSettings.Default));
        }
    }
}
