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
            serialized.FindProperty("dailyColumns").intValue = 0;
            serialized.FindProperty("dailyClaimedDim").floatValue = 2f;
            serialized.FindProperty("dailyTodayColor").colorValue = new Color(1f, 1f, 0f, 0.5f);
            serialized.FindProperty("leaderboardRowHeight").floatValue = 0f;
            serialized.FindProperty("leaderboardMaxRows").intValue = 0;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("tabBarHeight", errors);
            StringAssert.Contains("tabSlideSeconds", errors);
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
            serialized.FindProperty("eventScreenHeaderHeight").floatValue = 40f;
            serialized.FindProperty("winScreenEventsHeight").floatValue = 10f;
            serialized.FindProperty("passLockedDim").floatValue = 2f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("eventScreenHeaderHeight", errors);
            StringAssert.Contains("winScreenEventsHeight", errors);
            StringAssert.Contains("passLockedDim", errors);
        }

        // Module 37: the tall win screen holds both event cards with the defaults (Module 41 follow-up: no tier row).
        [Test]
        public void Defaults_WinScreenEventsHeight_HoldsTwoCards()
        {
            Assert.LessOrEqual(EventCardLayout.NeededHeight(2, config.EventCardSize.y), config.WinScreenEventsHeight);
            Assert.LessOrEqual(config.EventCardSize.x, DialogLayout.FaceRect(UiLayout.WinScreenSize, config.DialogFrameInset).width);
        }

        // Module 41: the dialog kit.
        [Test]
        public void Defaults_Module41Values()
        {
            Assert.AreEqual(1.95f, config.DialogFrameScale);
            Assert.AreEqual(new Vector2(0.55f, 0.78f), config.DialogFrameInset);
            Assert.AreEqual((Color)new Color32(0xE8, 0xE6, 0xFB, 0xFF), config.DialogFaceColor);
            Assert.AreEqual(2.4f, config.RibbonHeight);
            Assert.AreEqual(0.4f, config.RibbonDrop);
            Assert.AreEqual(11f, config.RibbonMaxWidth);
            Assert.AreEqual(0.3f, config.RibbonSideGap);
            Assert.AreEqual(0.6f, config.RibbonTextInset);
            Assert.AreEqual(0.26f, config.RibbonTitleLift);
            Assert.AreEqual(9f, config.RibbonTitleFontSize);
            Assert.AreEqual(1.6f, config.CloseButtonSize);
            Assert.AreEqual(7f, config.KitButtonFontSize);
            Assert.AreEqual(1.1f, config.KitButtonIconSize);
            Assert.AreEqual(1.66f, config.CardScale);
            Assert.AreEqual(0.21f, config.BarFillInsetFraction);
            Assert.AreEqual(0.8f, config.SliderBarHeight);
            Assert.AreEqual(1.5f, config.RowIconDiscSize);
            Assert.AreEqual(0.8f, config.EventCardBarHeight, "room for the track's rim");
            Assert.AreEqual(1.1f, config.StreakBarSize.y);
        }

        // The whole frame image fits the smallest dialog's corners: 125 px borders at the frame's scale.
        [Test]
        public void Defaults_FrameCorners_FitTheSmallestDialogs()
        {
            const float BorderUnits = 125f / 128f;
            var corners = 2f * BorderUnits * config.DialogFrameScale;

            Assert.Less(corners, UiLayout.ResultPanelSize.y);
            Assert.Less(corners, UiLayout.NoticeSize.y);
            Assert.Less(corners, config.FeatureCardSize.x);
        }

        // The card's borders (44 and 50 px up and down) fit the lowest card, a Pixel Pass row.
        [Test]
        public void Defaults_CardBorders_FitTheLowestCard()
        {
            const float BorderUnits = 94f / 128f;

            Assert.Less(BorderUnits * config.CardScale, DialogLayout.ConfirmCardHeight(1, config.ConfirmSizes));
            Assert.Less(BorderUnits * config.CardScale, config.StreakChestSize);
        }

        // Module 41 follow-up: the confirm card, the loss rows, the settings rows and switch, the rewards on an event card.
        [Test]
        public void Defaults_Module41FollowUpValues()
        {
            Assert.AreEqual(0.6f, config.ConfirmGap);
            Assert.AreEqual(2.2f, config.LossRowIconSize);
            Assert.AreEqual(9f, config.LossAmountFontSize);
            Assert.AreEqual(5f, config.LossCaptionFontSize);
            Assert.AreEqual(0.4f, config.LossRowGap);
            Assert.AreEqual(new Vector2(2.6f, 0.9f), config.SoundSwitchSize);
            Assert.AreEqual(0.9f, config.EventCardRewardIconSize);
            Assert.AreEqual(5.4f, config.EventCardRewardFontSize, "raised by the review fixes");
            Assert.AreEqual(config.ConfirmGap, config.ConfirmSizes.Gap);
            Assert.AreEqual(config.DialogFrameInset.y, config.ConfirmSizes.FrameBottom);
            Assert.Less(DialogLayout.ConfirmHeight(2, config.ConfirmSizes), UiLayout.LossWarningSize.y + 1f, "a two-row warning about as tall as before");
        }

        [Test]
        public void Validate_BrokenModule41FollowUpValues_NamesTheFields()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("confirmGap").floatValue = 0f;
            serialized.FindProperty("lossRowIconSize").floatValue = 0f;
            serialized.FindProperty("lossRowGap").floatValue = -1f;
            serialized.FindProperty("soundSwitchSize").vector2Value = new Vector2(0.5f, 0.9f);
            serialized.FindProperty("eventCardRewardIconSize").floatValue = 3f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("confirmGap", errors);
            StringAssert.Contains("lossRowIconSize", errors);
            StringAssert.Contains("lossRowGap", errors);
            StringAssert.Contains("soundSwitchSize", errors);
            StringAssert.Contains("eventCardRewardIconSize", errors);
        }

        // Module 41 review fixes: the content-sized dialogs, the intro card, the larger texts.
        [Test]
        public void Defaults_Module41ReviewFixValues()
        {
            Assert.AreEqual(0.6f, config.DialogStackGap);
            Assert.AreEqual(8f, config.IntroTitleFontSize);
            Assert.Greater(config.IntroTitleFontSize, UiLayout.DialogBodyFontSize, "the title clearly larger than the body");
            Assert.AreEqual(0.9f, config.IntroArtFill);
            Assert.AreEqual(6.5f, config.StreakRewardFontSize);
            Assert.AreEqual(5.4f, config.EventCardTitleFontSize);
            Assert.AreEqual(5.2f, config.EventCardGoalFontSize);
            Assert.AreEqual(3.2f, config.EventCardGoalWidth);
            Assert.AreEqual(4.8f, config.EventCardNoteFontSize);
            Assert.AreEqual(5f, config.CreditsFontSize);
            Assert.AreEqual(2.6f, config.CreditsPageLabelWidth);
            Assert.AreEqual(0.4f, config.CreditsPageGap);
            Assert.AreEqual(new Vector2(13.2f, 4.2f), config.EventCardSize);
            CollectionAssert.IsEmpty(config.Validate());
        }

        [Test]
        public void Validate_BrokenModule41ReviewFixValues_NamesTheFields()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("dialogStackGap").floatValue = -1f;
            serialized.FindProperty("introTitleFontSize").floatValue = 0f;
            serialized.FindProperty("introArtFill").floatValue = 1.5f;
            serialized.FindProperty("streakRewardFontSize").floatValue = 0f;
            serialized.FindProperty("eventCardGoalWidth").floatValue = 0f;
            serialized.FindProperty("creditsFontSize").floatValue = 0f;
            serialized.FindProperty("creditsPageLabelWidth").floatValue = 20f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("dialogStackGap", errors);
            StringAssert.Contains("introTitleFontSize", errors);
            StringAssert.Contains("introArtFill", errors);
            StringAssert.Contains("streakRewardFontSize", errors);
            StringAssert.Contains("eventCardGoalWidth", errors);
            StringAssert.Contains("creditsFontSize", errors);
            StringAssert.Contains("creditsPageLabelWidth", errors, "a label too wide for the page row");
        }

        // A warning with every row stays on the screen.
        [Test]
        public void Validate_HugeLossRows_NamesTheGap()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("lossRowIconSize").floatValue = 8f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            StringAssert.Contains("confirmGap", string.Join(" ", config.Validate()));
        }

        [Test]
        public void Validate_BrokenModule41Values_NamesTheFields()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("dialogFrameScale").floatValue = 0f;
            serialized.FindProperty("dialogFaceColor").colorValue = new Color(1f, 1f, 1f, 0.5f);
            serialized.FindProperty("ribbonTextInset").floatValue = 5f;
            serialized.FindProperty("closeIconFraction").floatValue = 2f;
            serialized.FindProperty("kitButtonPadding").floatValue = 3f;
            serialized.FindProperty("cardScale").floatValue = -1f;
            serialized.FindProperty("barFillInsetFraction").floatValue = 0.5f;
            serialized.FindProperty("rowIconDiscSize").floatValue = 4f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("dialogFrameScale", errors);
            StringAssert.Contains("dialogFaceColor", errors);
            StringAssert.Contains("ribbonTextInset", errors);
            StringAssert.Contains("closeIconFraction", errors);
            StringAssert.Contains("kitButtonPadding", errors);
            StringAssert.Contains("cardScale", errors);
            StringAssert.Contains("barFillInsetFraction", errors);
            StringAssert.Contains("rowIconDiscSize", errors);
        }

        [Test]
        public void Validate_Module41ThickerFrame_NamesWhatNoLongerFits()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("dialogFrameInset").vector2Value = new Vector2(2f, 0.78f);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("eventCardSize", errors);
            StringAssert.Contains("dailyDaySpacing", errors);
            StringAssert.Contains("passRowWidth", errors);
        }

        // Module 39: icon sizes, the win screen and the gentler pulse.
        [Test]
        public void Defaults_Module39Values()
        {
            Assert.AreEqual(1.05f, config.CurrentPulseScale);
            Assert.AreEqual(1.2f, config.TabCurrentIconScale);
            Assert.AreEqual(8f, config.WinCompletedFontSize);
            Assert.AreEqual(0.9f, config.EventCardCheckSize);
        }

        // Module 40: the kit map.
        [Test]
        public void Defaults_Module40Values()
        {
            Assert.AreEqual(3.2f, config.NodeSize);
            Assert.AreEqual(1.2f, config.CurrentNodeScale);
            Assert.AreEqual(5.2f, config.MapNodeSpacing);
            Assert.AreEqual(0.15f, config.LockedNodeDim);
            Assert.AreEqual(1.2f, config.PlayPillHeight);
            Assert.AreEqual(8.5f, config.PlayPillFontSize);
            Assert.AreEqual(0.6f, config.PlayPillTextPadding);
            Assert.AreEqual(1.45f, config.PlayPillDrop);
            Assert.AreEqual(1.45f + 0.6f + 0.04f + 0.375f, config.CurrentLabelDrop, 1e-4f);
            Assert.AreEqual(0.12f, config.PlayPillBounce);
            Assert.AreEqual(1.4f, config.PlayPillBounceSeconds);
            Assert.AreEqual(1.25f, config.PathWidth);
            Assert.AreEqual(12, config.PathPiecesPerGap);
            Assert.AreEqual((Color)new Color32(0xFF, 0xC9, 0x3C, 0xFF), config.PathWalkedColor);
            Assert.AreEqual((Color)new Color32(0xFF, 0xF4, 0xDC, 0xFF), config.PathAheadColor);
            Assert.AreEqual(1.75f, config.NodeShadowSizeFraction);
            Assert.AreEqual(1.6f, config.EdgeFadeTopHeight);
            Assert.AreEqual(2f, config.EdgeFadeBottomHeight);
            Assert.AreEqual(2.9f, config.MedallionSize);
            Assert.AreEqual(1.9f, config.DevButtonDiameter);
            Assert.AreEqual(0.95f, config.MedallionIconFraction);
            Assert.AreEqual(0.05f, config.MedallionIconLift);
            Assert.AreEqual(0.36f, config.DailyBadgeOffset);
            Assert.AreEqual(0.8f, config.TabRaise);
            Assert.AreEqual(2.2f, config.TabIconSize);
            Assert.AreEqual(5.4f, config.TabSelectedWidth);
            Assert.AreEqual((Color)new Color32(0xFF, 0xB0, 0x3A, 0xFF), config.HardLabelColor);
            Assert.AreEqual((Color)new Color32(0xFF, 0x6B, 0x6B, 0xFF), config.VeryHardLabelColor);
        }

        [Test]
        public void Validate_BrokenModule40Values_NamesTheFields()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("nodeSize").floatValue = 0f;
            serialized.FindProperty("pathWidth").floatValue = -1f;
            serialized.FindProperty("hardLabelColor").colorValue = new Color(1f, 0.5f, 0f, 0.5f);
            serialized.FindProperty("playPillHeight").floatValue = 0.5f;
            serialized.FindProperty("playPillDrop").floatValue = 0f;
            serialized.FindProperty("playPillBounceSeconds").floatValue = 0f;
            serialized.FindProperty("pathPiecesPerGap").intValue = 0;
            serialized.FindProperty("pathWalkedColor").colorValue = new Color(1f, 0.8f, 0.2f, 0.5f);
            serialized.FindProperty("nodeShadowSizeFraction").floatValue = 0f;
            serialized.FindProperty("edgeFadeTopHeight").floatValue = 0f;
            serialized.FindProperty("devButtonDiameter").floatValue = 4f;
            serialized.FindProperty("topBarMinFontSize").floatValue = 20f;
            serialized.FindProperty("topBarGap").floatValue = 8f;
            serialized.FindProperty("medallionGap").floatValue = 0.2f;
            serialized.FindProperty("medallionIconLift").floatValue = 1.5f;
            serialized.FindProperty("dailyBadgeOffset").floatValue = -1f;
            serialized.FindProperty("tabSelectedWidth").floatValue = 7f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join("\n", config.Validate());

            StringAssert.Contains("nodeSize", errors);
            StringAssert.Contains("pathWidth", errors);
            StringAssert.Contains("hardLabelColor", errors);
            StringAssert.Contains("playPillHeight", errors);
            StringAssert.Contains("playPillDrop", errors);
            StringAssert.Contains("playPillBounceSeconds", errors);
            StringAssert.Contains("pathPiecesPerGap", errors);
            StringAssert.Contains("pathWalkedColor", errors);
            StringAssert.Contains("nodeShadowSizeFraction", errors);
            StringAssert.Contains("edgeFadeTopHeight", errors);
            StringAssert.Contains("devButtonDiameter", errors);
            StringAssert.Contains("topBarMinFontSize", errors);
            StringAssert.Contains("topBarGap", errors);
            StringAssert.Contains("medallionGap", errors);
            StringAssert.Contains("medallionIconLift", errors);
            StringAssert.Contains("dailyBadgeOffset", errors);
            StringAssert.Contains("tabSelectedWidth", errors);
        }

        // The current node's tier label, under the PLAY pill, may not reach the node below it.
        [Test]
        public void Validate_NodesTooClose_NamesTheSpacing()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("mapNodeSpacing").floatValue = 4.8f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            StringAssert.Contains("mapNodeSpacing", string.Join(" ", config.Validate()));
        }

        [Test]
        public void Validate_BrokenModule39Values_NamesTheFields()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("tabCurrentIconScale").floatValue = 0.5f;
            serialized.FindProperty("tabLabelDrop").floatValue = 0f;
            serialized.FindProperty("medallionIconFraction").floatValue = 2f;
            serialized.FindProperty("winCoinFontSize").floatValue = 0f;
            serialized.FindProperty("eventCardCheckSize").floatValue = 20f;
            serialized.FindProperty("streakWinsPillHeight").floatValue = 0f;
            serialized.FindProperty("lineIconGap").floatValue = -1f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("tabCurrentIconScale", errors);
            StringAssert.Contains("tabLabelDrop", errors);
            StringAssert.Contains("medallionIconFraction", errors);
            StringAssert.Contains("winCoinFontSize", errors);
            StringAssert.Contains("eventCardCheckSize", errors);
            StringAssert.Contains("streakWinsPillHeight", errors);
            StringAssert.Contains("lineIconGap", errors);
        }

        // Module 39 follow-up: the win screen glow, the shared amount size and the calendar rows.
        [Test]
        public void Defaults_Module39FollowUpValues()
        {
            Assert.AreEqual(2.8f, config.WinRewardIconSize);
            Assert.AreEqual(8.5f, config.WinCoinFontSize);
            Assert.AreEqual(0.9f, config.RewardGlowAlpha);
            Assert.AreEqual(2.1f, config.RewardGlowSizeFraction);
            Assert.Greater(config.RewardGlowColor.r, config.RewardGlowColor.b, "a warm glow");
            Assert.AreEqual(3.6f, config.RewardAmountFontPerSide);
            Assert.AreEqual(2, config.DailyRewardsPerRow);
            Assert.IsTrue(RewardCardLayout.Fits(config.WinRewardIconSize, config.WinCoinFontSize));
        }

        // Module 39 follow-up 2: the larger pill numbers.
        [Test]
        public void Defaults_Module39FollowUp2Values()
        {
            Assert.AreEqual(5.2f, config.StreakWinsFontSize);
            Assert.AreEqual(1f, config.StreakWinsPillHeight);
            Assert.LessOrEqual(UiLayout.LineHeight(config.StreakWinsFontSize), config.StreakWinsPillHeight, "the wins fit the pill");
            Assert.LessOrEqual(RewardIconLayout.GlowCoreFraction * config.RewardGlowSizeFraction, 1f, "the glow's core stays under the coin");
        }

        [Test]
        public void Validate_BrokenModule39FollowUp2Values_NamesTheFields()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("streakWinsFontSize").floatValue = 12f;
            serialized.FindProperty("rewardGlowSizeFraction").floatValue = 5f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("streakWinsFontSize", errors);
            StringAssert.Contains("rewardGlowSizeFraction", errors);
        }

        [Test]
        public void Validate_BrokenModule39FollowUpValues_NamesTheFields()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("winRewardIconSize").floatValue = 10f;
            serialized.FindProperty("rewardGlowAlpha").floatValue = 2f;
            serialized.FindProperty("rewardGlowSizeFraction").floatValue = 0f;
            serialized.FindProperty("rewardAmountFontPerSide").floatValue = 0f;
            serialized.FindProperty("dailyRewardsPerRow").intValue = 0;
            serialized.FindProperty("dailyRewardGap").floatValue = -1f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("winRewardIconSize", errors);
            StringAssert.Contains("rewardGlowAlpha", errors);
            StringAssert.Contains("rewardGlowSizeFraction", errors);
            StringAssert.Contains("rewardAmountFontPerSide", errors);
            StringAssert.Contains("dailyRewardsPerRow", errors);
            StringAssert.Contains("dailyRewardGap", errors);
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
