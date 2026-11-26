using LoopBlast.Meta;
using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>UiConfig's defaults and validation (Module 31).</summary>
    public sealed class UiConfigTests
    {
        private UiConfig config;

        [SetUp]
        public void SetUp() => config = ScriptableObject.CreateInstance<UiConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        [Test]
        public void Validate_Defaults_NoErrors()
        {
            CollectionAssert.IsEmpty(config.Validate());
        }

        [Test]
        public void Validate_BrokenValue_NamesTheField()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("dialogInSeconds").floatValue = 0f;
            serialized.FindProperty("pressSquashScale").floatValue = 1.5f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("dialogInSeconds", errors);
            StringAssert.Contains("pressSquashScale", errors);
        }

        // Module 32: slider step, slider and ribbon colours, coin burst.
        [Test]
        public void Defaults_Module32Values()
        {
            Assert.AreEqual(0.05f, config.SliderStep);
            Assert.AreEqual(8, config.CoinBurstCount);
            Assert.AreEqual(0.6f, config.CoinBurstSeconds);
            Assert.AreEqual(0.05f, config.CoinBurstStagger);
        }

        [Test]
        public void Validate_BrokenModule32Values_NamesTheFields()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("sliderStep").floatValue = 0f;
            serialized.FindProperty("coinBurstCount").intValue = UiConfig.MaxCoinBurstCount + 1;
            serialized.FindProperty("coinBurstSeconds").floatValue = 0f;
            serialized.FindProperty("coinBurstStagger").floatValue = -1f;
            serialized.FindProperty("ribbonBestColor").colorValue = new Color(1f, 0f, 0f, 0.5f);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("sliderStep", errors);
            StringAssert.Contains("coinBurstCount", errors);
            StringAssert.Contains("coinBurstSeconds", errors);
            StringAssert.Contains("coinBurstStagger", errors);
            StringAssert.Contains("ribbonBestColor", errors);
        }

        // Module 33: the result flow and the temporary Slot row.
        [Test]
        public void Defaults_Module33Values()
        {
            Assert.AreEqual(0.6f, config.WinCountUpSeconds);
            Assert.AreEqual(4, config.RewardCardCapacity);
            Assert.AreEqual(0.6f, config.HeartLeaveSeconds);
            Assert.AreEqual(1.2f, config.HeartLeaveRise);
            Assert.AreEqual(0.8f, config.TemporaryRowScale);
            Assert.AreEqual(2.3f, config.TemporaryRowYOffset);
            Assert.AreEqual(1f, config.TemporaryRowFrameColor.a);
        }

        [Test]
        public void Validate_BrokenModule33Values_NamesTheFields()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("winCountUpSeconds").floatValue = 0f;
            serialized.FindProperty("rewardCardCapacity").intValue = UiConfig.MaxRewardCardCapacity + 1;
            serialized.FindProperty("heartLeaveSeconds").floatValue = 0f;
            serialized.FindProperty("heartLeaveRise").floatValue = -1f;
            serialized.FindProperty("temporaryRowScale").floatValue = UiConfig.MinTemporaryRowScale / 2f;
            serialized.FindProperty("temporaryRowYOffset").floatValue = -1f;
            serialized.FindProperty("temporaryRowFrameColor").colorValue = new Color(1f, 1f, 1f, 0.5f);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("winCountUpSeconds", errors);
            StringAssert.Contains("rewardCardCapacity", errors);
            StringAssert.Contains("heartLeaveSeconds", errors);
            StringAssert.Contains("heartLeaveRise", errors);
            StringAssert.Contains("temporaryRowScale", errors);
            StringAssert.Contains("temporaryRowYOffset", errors);
            StringAssert.Contains("temporaryRowFrameColor", errors);
        }

        // Module 35: tutorial steps and intro cards.
        [Test]
        public void Defaults_Module35Values()
        {
            Assert.AreEqual(0.6f, config.TutorialDimColor.a);
            Assert.AreEqual(0.25f, config.TutorialHoleMargin);
            Assert.AreEqual(0.2f, config.TutorialFadeSeconds);
            Assert.AreEqual(1.4f, config.HandSize);
            Assert.AreEqual(0.8f, config.HandBobSeconds);
            Assert.AreEqual(12f, config.TutorialPanelWidth);
            Assert.AreEqual(new Vector2(13f, 15f), config.FeatureCardSize);
            Assert.AreEqual(6, config.FeaturePictureCapacity);
            Assert.AreEqual(6f, config.BoosterHintSeconds);
        }

        [Test]
        public void Validate_BrokenModule35Values_NamesTheFields()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("tutorialHoleMargin").floatValue = -1f;
            serialized.FindProperty("tutorialFadeSeconds").floatValue = 0f;
            serialized.FindProperty("handSize").floatValue = 0f;
            serialized.FindProperty("handBobSeconds").floatValue = 0f;
            serialized.FindProperty("tutorialPanelPadding").floatValue = 7f;
            serialized.FindProperty("featurePictureBox").floatValue = 0f;
            serialized.FindProperty("featurePictureCapacity").intValue = TutorialScript.MaxPictureParts + 1;
            serialized.FindProperty("boosterHintSeconds").floatValue = 0f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("tutorialHoleMargin", errors);
            StringAssert.Contains("tutorialFadeSeconds", errors);
            StringAssert.Contains("handSize", errors);
            StringAssert.Contains("handBobSeconds", errors);
            StringAssert.Contains("tutorialPanelWidth", errors);
            StringAssert.Contains("featurePictureBox", errors);
            StringAssert.Contains("featurePictureCapacity", errors);
            StringAssert.Contains("boosterHintSeconds", errors);
        }

        // Module 36: tabs, the daily calendar and the leaderboard.
        [Test]
        public void Defaults_Module36Values()
        {
            Assert.AreEqual(3.2f, config.TabBarHeight);
            Assert.AreEqual(0.2f, config.TabSlideSeconds);
            Assert.AreEqual(4, config.DailyColumns);
            Assert.AreEqual(2, config.DailyRows);
            Assert.AreEqual(3, config.DailyMaxRewardsPerDay);
            Assert.AreEqual(1.7f, config.LeaderboardRowHeight);
            Assert.AreEqual(100, config.LeaderboardMaxRows);
        }

        [Test]
        public void Validate_BrokenModule36Values_NamesTheFields()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("tabBarHeight").floatValue = 0f;
            serialized.FindProperty("tabSlideSeconds").floatValue = -1f;
            serialized.FindProperty("tabButtonSize").vector2Value = new Vector2(7f, 2f);
            serialized.FindProperty("dailyColumns").intValue = 0;
            serialized.FindProperty("dailyClaimedDim").floatValue = 2f;
            serialized.FindProperty("dailyTodayColor").colorValue = new Color(1f, 1f, 0f, 0.5f);
            serialized.FindProperty("leaderboardRowHeight").floatValue = 0f;
            serialized.FindProperty("leaderboardMaxRows").intValue = 0;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("tabBarHeight", errors);
            StringAssert.Contains("tabSlideSeconds", errors);
            StringAssert.Contains("tabButtonSize", errors);
            StringAssert.Contains("dailyColumns", errors);
            StringAssert.Contains("dailyClaimedDim", errors);
            StringAssert.Contains("dailyTodayColor", errors);
            StringAssert.Contains("leaderboardRowHeight", errors);
            StringAssert.Contains("leaderboardMaxRows", errors);
        }

        [Test]
        public void ValidateCalendar_DefaultCalendar_Fits()
        {
            CollectionAssert.IsEmpty(config.ValidateCalendar(MetaConfig.Default));
        }

        [Test]
        public void ValidateCalendar_TooManyDaysOrRewards_Named()
        {
            var day = new[] { Reward.CoinReward(1), Reward.CoinReward(2), Reward.CoinReward(3), Reward.CoinReward(4) };
            var days = new System.Collections.Generic.List<System.Collections.Generic.IReadOnlyList<Reward>>();
            for (var i = 0; i < 9; i++)
            {
                days.Add(day);
            }

            var errors = string.Join(" ", config.ValidateCalendar(new MetaConfig(dailyCalendar: days)));

            StringAssert.Contains("9 days", errors);
            StringAssert.Contains("4 rewards", errors);
        }

        [Test]
        public void TintOf_HardAndVeryHard_RedFamilyAndDistinct()
        {
            var hard = config.TintOf(DifficultyTier.Hard);
            var veryHard = config.TintOf(DifficultyTier.VeryHard);

            // D65: both tints are red family.
            Assert.Greater(hard.r, hard.g);
            Assert.Greater(hard.r, hard.b);
            Assert.Greater(veryHard.r, veryHard.g);
            Assert.Greater(veryHard.r, veryHard.b);
            Assert.AreNotEqual(hard, veryHard);
        }

        // Module 37: the event views' capacities hold the shipped event data.
        [Test]
        public void ValidateEvents_ShippedFile_Fits()
        {
            var settings = LoopBlast.Serialization.EventsJson.Read(SimTestHelpers.ShippedEventsJson());

            CollectionAssert.IsEmpty(config.ValidateEvents(settings));
        }

        [Test]
        public void ValidateEvents_MoreThanTheViewsHold_Named()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("passMaxTiers").intValue = 2;
            serialized.FindProperty("streakMaxCheckpoints").intValue = 1;
            serialized.FindProperty("passRewardsPerSide").intValue = 0;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.ValidateEvents(EventFixtures.Settings()));

            StringAssert.Contains("passMaxTiers", errors);
            StringAssert.Contains("streakMaxCheckpoints", errors);
            StringAssert.Contains("passRewardsPerSide", errors);
        }

        [Test]
        public void Validate_BrokenModule37Values_NamesTheFields()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("tierRewardCardCapacity").intValue = 3;
            serialized.FindProperty("eventScreenHeaderHeight").floatValue = 40f;
            serialized.FindProperty("winScreenEventsHeight").floatValue = 10f;
            serialized.FindProperty("passLockedDim").floatValue = 2f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("tierRewardCardCapacity", errors);
            StringAssert.Contains("eventScreenHeaderHeight", errors);
            StringAssert.Contains("winScreenEventsHeight", errors);
            StringAssert.Contains("passLockedDim", errors);
        }

        // Module 37: the tall win screen holds both event cards and the tier reward row with the defaults.
        [Test]
        public void Defaults_WinScreenEventsHeight_HoldsTwoCardsAndTheTierRow()
        {
            Assert.LessOrEqual(EventCardLayout.NeededHeight(2, config.EventCardSize.y), config.WinScreenEventsHeight);
            Assert.GreaterOrEqual(config.TierRewardCardCapacity, LoopBlast.UI.EventRewardsPresenter.MaxCards);
            Assert.LessOrEqual(config.EventCardSize.x, UiLayout.WinScreenSize.x - 2f * UiLayout.PanelInnerInset);
        }

        [Test]
        public void Tinted_Normal_Unchanged()
        {
            var own = new Color(0.2f, 0.4f, 0.6f, 0.5f);

            Assert.AreEqual(own, config.Tinted(own, DifficultyTier.Normal));
        }

        [Test]
        public void Tinted_Hard_MovesTowardTheTierColourKeepingAlpha()
        {
            var own = new Color(0.2f, 0.4f, 0.6f, 0.5f);

            var tinted = config.Tinted(own, DifficultyTier.Hard);

            Assert.AreEqual(own.a, tinted.a);
            Assert.AreEqual(Mathf.Lerp(own.r, config.HardTint.r, config.TierTintStrength), tinted.r, 0.0001f);
        }
    }
}
