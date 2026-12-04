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
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("sliderStep", errors);
            StringAssert.Contains("coinBurstCount", errors);
            StringAssert.Contains("coinBurstSeconds", errors);
            StringAssert.Contains("coinBurstStagger", errors);
        }

        // Module 42 (D76): the old code-drawn ribbon colours are gone with their ribbons.
        [Test]
        public void Module42_RibbonColoursRemoved()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            Assert.IsNull(serialized.FindProperty("ribbonPopularColor"));
            Assert.IsNull(serialized.FindProperty("ribbonBestColor"));
        }

        // Module 42 follow-up: the booster bar is untinted on every tier, and the tier tint colours went with it.
        [Test]
        public void Module42FollowUp_TierTintsRemoved()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            Assert.IsNull(serialized.FindProperty("boosterBarTintStrength"));
            Assert.IsNull(serialized.FindProperty("normalTint"));
            Assert.IsNull(serialized.FindProperty("hardTint"));
            Assert.IsNull(serialized.FindProperty("veryHardTint"));
            Assert.IsNull(serialized.FindProperty("tierTintStrength"));
        }

        // Module 42 (D76): the level screen, shop and leaderboard defaults; the follow-up's gaps, medal and tag colour.
        [Test]
        public void Defaults_Module42Values()
        {
            Assert.AreEqual(2, config.ShopColumns);
            Assert.AreEqual(6, config.CoinPackPriceCount);
            var prices = new[] { "$0.99", "$4.99", "$9.99", "$19.99", "$39.99", "$79.99" };
            for (var i = 0; i < prices.Length; i++)
            {
                Assert.AreEqual(prices[i], config.CoinPackPriceOf(i));
            }

            Assert.AreEqual(string.Empty, config.CoinPackPriceOf(prices.Length));
            Assert.AreEqual(string.Empty, config.CoinPackPriceOf(-1));
            Assert.AreEqual(0.34f, config.MedalFaceCenterY);
            Assert.AreEqual(0.9f, config.LeaderboardMedalHeightFraction);
            Assert.AreEqual(0.9f, config.CoinCardRowGap);
            Assert.AreEqual(0.9f, config.ShopRowGap);
            Assert.AreEqual(0.4f, config.ShopCardGap);
            Assert.AreEqual((Color)new Color32(0xFF, 0xC9, 0x3C, 0xFF), config.CoinColor);
        }

        [Test]
        public void Validate_BrokenModule42Values_NamesTheFields()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("levelTitleFontSize").floatValue = 0f;
            serialized.FindProperty("shopArtFill").floatValue = 0f;
            serialized.FindProperty("medalFaceCenterY").floatValue = -0.1f;
            serialized.FindProperty("leaderboardMedalHeightFraction").floatValue = 1.2f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("levelTitleFontSize", errors);
            StringAssert.Contains("shopArtFill", errors);
            StringAssert.Contains("medalFaceCenterY", errors);
            StringAssert.Contains("leaderboardMedalHeightFraction", errors);
        }

        // Module 44 (D79): the level screen on the toy kit, at the approved draft's sizes (60 px per unit).
        [Test]
        public void Defaults_Module44Values()
        {
            Assert.AreEqual(10f, config.LevelTitleFontSize);
            Assert.AreEqual(5.3f, config.BoosterCountFontSize);
            Assert.AreEqual(0.6f, config.BoosterLockIconSize);
            Assert.AreEqual(5f, config.BoosterLockFontSize);
            Assert.AreEqual(1.867f, config.PauseFaceWidth);
            Assert.AreEqual(new Vector2(-7.2f, 14.3f), config.PauseFaceCenter);
            Assert.AreEqual(new Vector2(0f, 14.3f), config.TitlePlateCenter);
            Assert.AreEqual(1.467f, config.TitlePlateFaceHeight);
            Assert.AreEqual(6f, config.TitlePlateMinWidth);
            Assert.AreEqual(0.5f, config.TitlePlatePadding);
            Assert.AreEqual(0f, config.TitleLabelLift);
            Assert.AreEqual(0.5f, config.SlotWellCornerRadius);
            Assert.AreEqual(0.6f, config.SlotWarnFillAlpha);
            Assert.AreEqual(0.1f, config.BoosterSafeMargin);
            Assert.AreEqual((Color)new Color32(0xFF, 0xC8, 0x6E, 0xFF), config.TemporaryRowFrameColor);
            Assert.AreEqual((Color)new Color32(0x90, 0x94, 0xB8, 0xFF), config.BoosterLockedIconTint);
            Assert.AreEqual(0.5f, config.BoosterLockedIconAlpha);
            Assert.AreEqual((Color)new Color32(0xB4, 0xB4, 0xC8, 0xFF), config.BoosterDiscOffTint);
            Assert.AreEqual((Color)new Color32(0x16, 0x14, 0x3E, 0xFF), config.BoosterBandColor);
            Assert.AreEqual((Color)new Color32(0x46, 0x48, 0xAA, 0xFF), config.BoosterBandEdgeColor);
            var row = config.BoosterRow;
            Assert.AreEqual(4f, row.DiscPitch);
            Assert.AreEqual(2.4f, row.DiscFaceSize);
            Assert.AreEqual(new Vector2(1.867f, 1.667f), row.IconBox);
            Assert.AreEqual(0.1f, row.IconLift);
            Assert.AreEqual(0.767f, row.BadgeFaceHeight);
            Assert.AreEqual(0.933f, row.BadgeMinWidth);
            Assert.AreEqual(0.4f, row.BadgeDigitWidth);
            Assert.AreEqual(new Vector2(0.833f, -0.833f), row.BadgeCenterOffset);
            Assert.AreEqual(new Vector2(0.7f, 0.767f), row.LockOffset);
            Assert.AreEqual(1.333f, row.LockLabelDrop);
            Assert.AreEqual(0.5f, row.LockLabelEm, 0.0001f, "30 px");
            Assert.AreEqual(0.083f, row.BandEdgeHeight);
            Assert.IsEmpty(config.Validate(), "the defaults pass");
        }

        // Module 44: the fields only the round buttons, the bar image, the tiles, sockets and fade read are gone.
        [Test]
        public void Defaults_OldBarAndTileFieldsRemoved()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            foreach (var name in new[]
                     {
                         "boosterBarImageHeight", "boosterBadgeSize", "boosterBadgeOffset", "pauseIconFraction", "boosterTilePitch",
                         "boosterTileFaceSize", "boosterSocketSize", "boosterTileDrop", "boosterBadgeCornerOffset", "boosterIconFraction",
                         "boosterLockGap", "boosterFadeRise", "boosterFadeColor"
                     })
            {
                Assert.IsNull(serialized.FindProperty(name), name);
            }
        }

        // A badge pushed past the disc reaches the next disc; one pushed down leaves the 9:16 safe area.
        [Test]
        public void Validate_BadgeReachingTheNextDiscOrBelowTheSafeBottom_Named()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("boosterBadgeCenterOffset").vector2Value = new Vector2(3f, -2.5f);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("next booster disc", errors);
            StringAssert.Contains("below the 9:16 safe bottom", errors);
        }

        [Test]
        public void Validate_RowWiderThanTheScreenOrDiscsOverlapping_Named()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("boosterDiscPitch").floatValue = 6f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            StringAssert.Contains("wider than the reference width", string.Join(" ", config.Validate()));

            serialized.FindProperty("boosterDiscPitch").floatValue = 2f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            StringAssert.Contains("overlap", string.Join(" ", config.Validate()));
        }

        // "Lv N" must keep the safe margin above the 9:16 safe bottom (80 px under the disc centre keeps 7 px).
        [Test]
        public void Validate_LockLabelBelowTheSafeMargin_Named()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("boosterLockLabelDrop").floatValue = 1.433f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            StringAssert.Contains("closer to the 9:16 safe bottom", string.Join(" ", config.Validate()));
        }

        // Third follow-up: the locked icon's alpha in (0, 1]; the disc's off tint opaque.
        [TestCase(0f)]
        [TestCase(1.2f)]
        public void Validate_LockedIconAlphaOutOfRange_Named(float alpha)
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("boosterLockedIconAlpha").floatValue = alpha;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            StringAssert.Contains("boosterLockedIconAlpha", string.Join(" ", config.Validate()));
        }

        [Test]
        public void Validate_DiscOffTintNotOpaque_Named()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("boosterDiscOffTint").colorValue = new Color(0.7f, 0.7f, 0.8f, 0.5f);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            StringAssert.Contains("boosterDiscOffTint", string.Join(" ", config.Validate()));
        }

        [Test]
        public void Validate_IconOutsideTheDiscOrBandNotOpaque_Named()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("boosterIconLift").floatValue = 1f;
            serialized.FindProperty("boosterBandColor").colorValue = new Color(0f, 0f, 0f, 0.5f);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("outside the disc", errors);
            StringAssert.Contains("boosterBandColor", errors);
        }

        [Test]
        public void Validate_PlateReachingThePauseButtonOrTextTooSmall_Named()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("titlePlateMinWidth").floatValue = 13f;
            serialized.FindProperty("boosterCountFontSize").floatValue = 4f;
            serialized.FindProperty("slotWarnFillAlpha").floatValue = 0f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("reaches the pause or Dev button", errors);
            StringAssert.Contains("boosterCountFontSize", errors);
            StringAssert.Contains("slotWarnFillAlpha", errors);
        }

        // A price button so tall the shop card has no room left for the picture.
        [Test]
        public void Validate_ShopCardWithoutRoom_Named()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("shopPriceButtonHeight").floatValue = 20f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            StringAssert.Contains("shop cards leave no room", string.Join(" ", config.Validate()));
        }

        // Module 42 follow-up: a gap no more than half a tag lets the tag touch the card above.
        [Test]
        public void Validate_ShopRowGapUnderHalfTag_Named()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("shopRowGap").floatValue = config.ShopTagSize.y / 2f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            StringAssert.Contains("shopRowGap", string.Join(" ", config.Validate()));
        }

        // Module 42 follow-up: the same for the coin-pack card's rows (the case seen in the first captures, 0.4).
        [Test]
        public void Validate_CoinCardRowGapUnderHalfTag_Named()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("coinCardRowGap").floatValue = 0.4f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            StringAssert.Contains("coinCardRowGap", string.Join(" ", config.Validate()));
        }

        // Module 42 follow-up: rows so tall they run into the note line.
        [Test]
        public void Validate_CoinCardStackTooTall_Named()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("coinCardRowHeight").floatValue = 5f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            StringAssert.Contains("reach its note line", string.Join(" ", config.Validate()));
        }

        // Module 42 follow-up: the default stack fits and keeps every tag clear of what is above it.
        [Test]
        public void CoinCardStack_Defaults_FitWithTagsClear()
        {
            var places = config.CoinCardStack(LoopBlast.UI.CoinPackCardPresenter.MaxOffers);
            Assert.IsTrue(places.Fits);
            var tagTop = places.RowY(0) + config.CoinCardRowHeight / 2f + config.ShopTagSize.y / 2f;
            Assert.Less(tagTop, places.MissingY - UiLayout.LineHeight(UiLayout.DialogBodyFontSize) / 2f);
            var secondTagTop = places.RowY(1) + config.CoinCardRowHeight / 2f + config.ShopTagSize.y / 2f;
            Assert.Less(secondTagTop, places.RowY(0) - config.CoinCardRowHeight / 2f);
        }

        [Test]
        public void ValidateCoinPacks_DefaultPacks_OnePricePerPack()
        {
            CollectionAssert.IsEmpty(config.ValidateCoinPacks(MetaConfig.Default));
        }

        [Test]
        public void ValidateCoinPacks_PriceCountDiffers_Named()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("coinPackPrices").arraySize = 5;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            StringAssert.Contains("coinPackPrices", string.Join(" ", config.ValidateCoinPacks(MetaConfig.Default)));
        }

        [Test]
        public void ValidateCoinPacks_EmptyPrice_Named()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("coinPackPrices").GetArrayElementAtIndex(2).stringValue = " ";
            serialized.ApplyModifiedPropertiesWithoutUndo();

            StringAssert.Contains("coinPackPrices[2]", string.Join(" ", config.ValidateCoinPacks(MetaConfig.Default)));
        }

        // The map's tier label colours (Module 42); since Module 44 the level title is white on every tier, its plate tinted.
        [Test]
        public void TierLabelColours_TheMapLabelColours()
        {
            Assert.AreEqual((Color)new Color32(0xFF, 0xB0, 0x3A, 0xFF), config.HardLabelColor);
            Assert.AreEqual((Color)new Color32(0xFF, 0x6B, 0x6B, 0xFF), config.VeryHardLabelColor);
        }

        // The shop's default grid holds a card for every kit picture, every card with room for its parts.
        [Test]
        public void ShopGrid_DefaultsFitSixCards()
        {
            var area = config.ShopGridArea;
            var rows = ShopLayout.RowsFor(UiKitSet.CoinPackArtCount, config.ShopColumns);
            for (var i = 0; i < UiKitSet.CoinPackArtCount; i++)
            {
                var cell = ShopLayout.Cell(area, i, config.ShopColumns, rows, config.ShopCardGap, config.ShopRowGap);
                Assert.IsTrue(ShopLayout.CardParts(cell.size, config.PackSizes(config.CoinCardPriceWidth)).Fits, "card " + i);
            }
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
            Assert.AreEqual(2.1f, config.TabBarHeight, "Module 43: the toy bar's 126 px");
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
            Assert.AreEqual(1.17f, config.TabCurrentIconScale, "Module 43: 140 px over 120 px");
            Assert.AreEqual(8f, config.WinCompletedFontSize);
            Assert.AreEqual(0.9f, config.EventCardCheckSize);
        }

        // Module 40: the kit map, at Module 43's toy sizes (60 px per unit at 1080 x 1920).
        [Test]
        public void Defaults_Module40Values()
        {
            Assert.AreEqual(2.73f, config.NodeSize, "164 px face");
            Assert.AreEqual(1.22f, config.CurrentNodeScale, "200 px face");
            Assert.AreEqual(3.65f, config.MapNodeSpacing);
            Assert.AreEqual(0.15f, config.LockedNodeDim);
            Assert.AreEqual(0.9f, config.PathWidth, "54 px");
            Assert.AreEqual(12, config.PathPiecesPerGap);
            Assert.AreEqual(1.6f, config.EdgeFadeTopHeight);
            Assert.AreEqual(4.7f, config.EdgeFadeBottomHeight, "Module 43 follow-up: up behind the raised Play button");
            Assert.AreEqual(2.47f, config.MedallionSize, "148 px face");
            Assert.AreEqual(1.9f, config.DevButtonDiameter);
            Assert.AreEqual(0.8f, config.MedallionIconFraction);
            Assert.AreEqual(0.04f, config.MedallionIconLift);
            Assert.AreEqual(0.38f, config.DailyBadgeOffset);
            Assert.AreEqual(0.67f, config.TabRaise, "40 px");
            Assert.AreEqual(2f, config.TabIconSize, "120 px");
            Assert.AreEqual(4.17f, config.TabSelectedWidth, "250 px face");
            Assert.AreEqual((Color)new Color32(0xFF, 0xB0, 0x3A, 0xFF), config.HardLabelColor);
            Assert.AreEqual((Color)new Color32(0xFF, 0x6B, 0x6B, 0xFF), config.VeryHardLabelColor);
        }

        // Module 43 (D78): the Play button, the glow, the raised tab, the toy top bar, plates and node text.
        [Test]
        public void Defaults_Module43Values()
        {
            Assert.AreEqual(new Vector2(8.33f, 2.13f), config.PlayButtonSize, "500 x 128 px face");
            Assert.AreEqual(0.33f, config.PlayIconClearance, "20 px");
            Assert.AreEqual(0.23f, config.PlayButtonLip, "14 px");
            Assert.AreEqual(1.45f + 0.33f + 0.23f, config.PlayButtonFaceLift, 1e-3f, "above the selected icon, its clearance and the lip");
            Assert.AreEqual(14f, config.PlayButtonFontSize, "84 px");
            Assert.AreEqual(0.3f, config.MapScrollPadding);
            Assert.AreEqual(6.6f, config.NodeGlowSize);
            Assert.AreEqual(new Color(1f, 1f, 1f, 0.75f), config.NodeGlowColor);
            Assert.AreEqual(2.5f, config.TabSelectedHeight, "150 px face");
            Assert.AreEqual((Color)new Color32(0x0E, 0x10, 0x28, 0xFF), config.TabBarFillColor);
            Assert.AreEqual(0.4f, config.TopBarPlusInset);
            Assert.AreEqual(2.57f, config.NodeFaceHeight);
            Assert.AreEqual(1.4f, config.TopBarPillHeight, "84 px face");
            Assert.AreEqual(1.2f, config.TopBarPlusSize, "72 px face");
            Assert.AreEqual(1.67f, config.TopBarSettingsSize, "100 px face");
            Assert.AreEqual(7.6f, config.TopBarFontSize, "46 px");
            Assert.AreEqual(0.77f, config.SidePillHeight, "46 px plate face");
            Assert.AreEqual(2.07f, config.SidePillMinWidth, "124 px plate face");
            Assert.AreEqual(1.45f, config.NodeLabelDrop, "the plate over the node's lower edge");
            Assert.AreEqual(9.2f, config.NodeNumberFontSize);
            Assert.AreEqual(1.5f, config.NodeCheckSize);
            Assert.AreEqual((Color)new Color32(0x28, 0xCE, 0xEC, 0xFF), config.EdgeFadeTopColor, "the gradient's top");
            Assert.AreEqual((Color)new Color32(0x22, 0x6E, 0xE2, 0xFF), config.EdgeFadeBottomColor, "the gradient's bottom");
        }

        // Module 43 (D78): the PLAY pill, the code-drawn node shadow and the path tints have no reader any more.
        [Test]
        public void Module43_PlayPillShadowAndPathTintsRemoved()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            foreach (var name in new[]
                     {
                         "playPillHeight", "playPillFontSize", "playPillTextPadding", "playPillDrop", "playPillLabelGap", "playPillBounce",
                         "playPillBounceSeconds", "nodeShadowColor", "nodeShadowSizeFraction", "nodeShadowDrop", "pathWalkedColor", "pathAheadColor"
                     })
            {
                Assert.IsNull(serialized.FindProperty(name), name);
            }
        }

        [Test]
        public void Validate_BrokenModule43Values_NamesTheFields()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("playButtonSize").vector2Value = new Vector2(20f, 0f);
            serialized.FindProperty("playIconClearance").floatValue = -0.5f;
            serialized.FindProperty("playButtonLip").floatValue = -0.1f;
            serialized.FindProperty("mapScrollPadding").floatValue = -1f;
            serialized.FindProperty("nodeGlowSize").floatValue = 0f;
            serialized.FindProperty("nodeGlowColor").colorValue = new Color(1f, 1f, 1f, 2f);
            serialized.FindProperty("tabSelectedHeight").floatValue = 0.5f;
            serialized.FindProperty("tabBarFillColor").colorValue = new Color(0f, 0f, 0f, 0.5f);
            serialized.FindProperty("topBarPlusInset").floatValue = -1f;
            serialized.FindProperty("nodeFaceHeight").floatValue = 0f;
            serialized.FindProperty("sidePillFontSize").floatValue = 4f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join("\n", config.Validate());

            StringAssert.Contains("playButtonSize", errors);
            StringAssert.Contains("playIconClearance", errors);
            StringAssert.Contains("playButtonLip", errors);
            StringAssert.Contains("mapScrollPadding", errors);
            StringAssert.Contains("nodeGlowSize", errors);
            StringAssert.Contains("nodeGlowColor", errors);
            StringAssert.Contains("tabSelectedHeight", errors);
            StringAssert.Contains("tabBarFillColor", errors);
            StringAssert.Contains("topBarPlusInset", errors);
            StringAssert.Contains("nodeFaceHeight", errors);
            StringAssert.Contains("sidePillFontSize", errors);
        }

        // Module 43: the selected tab's label stays on its plate; the band above the Play button holds the current node.
        [Test]
        public void Validate_LabelOffThePlateOrNoRoomAboveThePlayButton_Named()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("tabLabelDrop").floatValue = 1.2f;
            serialized.FindProperty("playIconClearance").floatValue = 22f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join("\n", config.Validate());

            StringAssert.Contains("below its plate", errors);
            StringAssert.Contains("for the current node above the Play button", errors);
        }

        // Module 43 follow-up: the Play button's face and lip clear the selected tab's icon at the defaults, and the
        // bottom fade reaches up behind the whole button.
        [Test]
        public void Defaults_PlayButtonClearsTheSelectedIcon_FadeCoversIt()
        {
            var iconTop = TabBarLayout.SelectedIconTop(config.TabBarHeight, config.TabIconLift, config.TabIconSize, config.TabCurrentIconScale);

            Assert.GreaterOrEqual(config.PlayButtonFaceLift - config.PlayButtonLip, iconTop + config.PlayIconClearance - 1e-4f);
            Assert.GreaterOrEqual(config.EdgeFadeBottomHeight, config.PlayButtonFaceLift + config.PlayButtonSize.y);
        }

        // The bottom fade must follow the button up; a fade that stops below the button's top is named.
        [Test]
        public void Validate_FadeShortOfThePlayButton_Named()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("edgeFadeBottomHeight").floatValue = 3.8f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            StringAssert.Contains("edgeFadeBottomHeight", string.Join("\n", config.Validate()));
        }

        // The lip the placement uses is the drawn one: toy_kit.py's 14 px under the yellow button's 128 px face, at the face's size.
        [Test]
        public void PlayButtonLip_MatchesTheToyKitAtTheFaceSize()
        {
            var kit = ScriptableObject.CreateInstance<LoopBlast.EditorTools.Art.UiKitImportConfig>();
            try
            {
                var entry = kit.ToyEntryOf(LoopBlast.EditorTools.Art.UiKitRecipe.Files.ToyButtonYellow);
                var lip = config.PlayButtonSize.y * entry.Lip / entry.Face.Rect.height;

                Assert.AreEqual(lip, config.PlayButtonLip, 0.01f);
            }
            finally
            {
                Object.DestroyImmediate(kit);
            }
        }

        [Test]
        public void Validate_BrokenModule40Values_NamesTheFields()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("nodeSize").floatValue = 0f;
            serialized.FindProperty("pathWidth").floatValue = -1f;
            serialized.FindProperty("hardLabelColor").colorValue = new Color(1f, 0.5f, 0f, 0.5f);
            serialized.FindProperty("pathPiecesPerGap").intValue = 0;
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
            StringAssert.Contains("pathPiecesPerGap", errors);
            StringAssert.Contains("edgeFadeTopHeight", errors);
            StringAssert.Contains("devButtonDiameter", errors);
            StringAssert.Contains("topBarMinFontSize", errors);
            StringAssert.Contains("topBarGap", errors);
            StringAssert.Contains("medallionGap", errors);
            StringAssert.Contains("medallionIconLift", errors);
            StringAssert.Contains("dailyBadgeOffset", errors);
            StringAssert.Contains("tabSelectedWidth", errors);
        }

        // The current node's tier plate, at its largest pulse, may not reach the node below it (Module 43: 3.65 just fits).
        [Test]
        public void Validate_NodesTooClose_NamesTheSpacing()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("mapNodeSpacing").floatValue = 3.5f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            StringAssert.Contains("mapNodeSpacing", string.Join(" ", config.Validate()));
        }

        [Test]
        public void Validate_BrokenModule39Values_NamesTheFields()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("tabCurrentIconScale").floatValue = 0.5f;
            // Module 43: at the toy tab's sizes a drop of 0 still clears the icon, so a negative drop names the field.
            serialized.FindProperty("tabLabelDrop").floatValue = -0.5f;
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
    }
}
