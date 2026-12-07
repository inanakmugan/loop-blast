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

        // Module 46 (D81): the old kit's fields nothing reads any more are gone.
        [Test]
        public void Module46_OldKitFieldsRemoved()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            foreach (var name in new[]
                     {
                         "dialogFrameScale", "dialogFrameInset", "dialogFaceColor", "ribbonHeight", "ribbonDrop", "ribbonMaxWidth", "ribbonSideGap",
                         "ribbonTextInset", "ribbonTitleLift", "ribbonTitleFontSize", "closeButtonSize", "closeIconFraction", "cardScale",
                         "sliderKnobDrawSize", "rowIconDiscSize", "rowIconFraction", "leaderboardRibbonWidth", "leaderboardDemoGap",
                         "leaderboardHeaderHeight", "leaderboardRowHeight", "leaderboardRowWidth", "leaderboardRowColor", "leaderboardPlayerRowColor",
                         "topBarColor", "dailyTodayColor", "dailyClaimedDim", "panelInnerColor", "starColor", "coinColor", "streakWinsPillHeight"
                     })
            {
                Assert.IsNull(serialized.FindProperty(name), name);
            }
        }

        // Module 46 (D81): the pages' defaults: rows of 150 px, the avatar slot, the Daily fade, the larger labels.
        [Test]
        public void Defaults_Module46Values()
        {
            CollectionAssert.IsEmpty(config.Validate());
            Assert.AreEqual(2.5f, config.MinListRowHeight);
            Assert.AreEqual(2.5f, config.LeaderboardRowFaceHeight);
            Assert.AreEqual(0.25f, config.LeaderboardRowGap);
            Assert.AreEqual(2.5f + config.CardLip + 0.25f, config.LeaderboardRowPitch, 1e-5f, "face, lip and gap");
            Assert.AreEqual(2f, config.AvatarDiscFaceSize, "Module 47: 120 px");
            Assert.AreEqual(0.45f, config.DailyClaimedAlpha);
            Assert.AreEqual(6.33f, config.LeaderboardFontSize);
            Assert.AreEqual(6.33f, config.MedalNumberFontSize);
            Assert.AreEqual(6.33f, config.PassFontSize);
            Assert.AreEqual(5.67f, config.ShopTagFontSize);
            Assert.AreEqual(5.67f, config.ShopNoteFontSize);
            Assert.AreEqual(new Vector2(3.4f, 0.9f), config.ShopTagSize);
            Assert.AreEqual(3f, config.PassRowHeight);
            Assert.AreEqual(new Vector2(3.4f, 5.5f), config.DailyDayBoxSize);
            Assert.AreEqual(new Vector2(3.6f, 5.9f), config.DailyDaySpacing);
            Assert.IsTrue(LeaderboardRowLayout.Parts(config.LeaderboardListArea.width, config.LeaderboardRowFaceHeight, config.LeaderboardRowSizes).Fits);
        }

        // Module 46 second follow-up: the larger reward icons fit, Day 7 keeps its size, and the Pixel Pass list draws every
        // row its layout fits with only the padding under the last one.
        [Test]
        public void Defaults_Module46SecondFollowUp()
        {
            CollectionAssert.IsEmpty(config.Validate());
            Assert.AreEqual(2f, config.DailySingleRewardIconSize, "120 px");
            Assert.AreEqual(2f, config.DailyMaxIconSideFor(1));
            Assert.AreEqual(config.DailyRewardIconSize, config.DailyMaxIconSideFor(3), "Day 7 keeps its sizes");
            Assert.AreEqual(1.85f, config.StreakRewardIconSize, "111 px");
            Assert.AreEqual(3.4f, config.StreakChestSize);
            Assert.LessOrEqual(DailyBoxLayout.StackHeight(config.StreakRewardIconSize, config.StreakRewardFontSize, config.RewardAmountGapFraction),
                config.StreakChestSize, "the icon and its amount fit the chest card");

            var size = config.PixelPassScreenSize;
            var listTop = size.y / 2f - config.PixelPassListTopDrop;
            var listBottom = -size.y / 2f + config.DialogPadding.y;
            var pitch = config.PassRowHeight;
            var fits = PixelPassLayout.RowsThatFit(listTop - listBottom, pitch, config.CardLip);
            var shown = 0;
            for (var i = 0; i < config.PassMaxTiers; i++)
            {
                if (PixelPassLayout.IsRowShown(PixelPassLayout.RowCenterY(i, listTop, pitch, 0f), listTop, listBottom, pitch, config.CardLip))
                {
                    shown++;
                }
            }

            Assert.AreEqual(fits, shown, "every row that fits is drawn");
            var lastBottom = PixelPassLayout.RowCenterY(shown - 1, listTop, pitch, 0f) - PixelPassLayout.CardFace(pitch) / 2f - config.CardLip;
            Assert.LessOrEqual(lastBottom - -size.y / 2f, config.DialogPadding.y + 1e-4f, "at most the padding under the last row");
            var plateReach = config.DialogTitleStackDrop + config.DialogTitleFaceHeight / 2f;
            Assert.AreEqual(config.DialogStackGap, config.PixelPassInfoDrop - UiLayout.LineHeight(config.PanelLineFontSize) / 2f - plateReach, 1e-4f,
                "the plate's lip, then one stack gap, then \"Ends in\"");
        }

        [Test]
        public void Validate_BrokenModule46SecondFollowUpValues_Named()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("dailySingleRewardIconSize").floatValue = 4f;
            serialized.FindProperty("streakRewardIconSize").floatValue = 3f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("dailySingleRewardIconSize", errors);
            StringAssert.Contains("streakRewardIconSize", errors);
        }

        [Test]
        public void Validate_BrokenModule46Values_NamesTheFields()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("leaderboardFontSize").floatValue = 5f;
            serialized.FindProperty("shopTagFontSize").floatValue = 4.4f;
            serialized.FindProperty("leaderboardLevelsWidth").floatValue = 20f;
            serialized.FindProperty("passRowHeight").floatValue = 2f;
            serialized.FindProperty("dailyDayBoxSize").vector2Value = new Vector2(3.4f, 4.6f);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("leaderboardFontSize", errors);
            StringAssert.Contains("shopTagFontSize", errors);
            StringAssert.Contains("leaderboardLevelsWidth", errors);
            StringAssert.Contains("passRowHeight", errors);
            StringAssert.Contains("dailyMinRewardIconSize", errors);
        }

        // Module 47 (D82): the avatar colours and the initial are gone with the initial discs.
        [Test]
        public void Module47_InitialDiscFieldsRemoved()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            Assert.IsNull(serialized.FindProperty("avatarColors"));
            Assert.IsNull(serialized.FindProperty("avatarInitialFontSize"));
        }

        // Module 47 (D82): the profile and avatar defaults, valid together.
        [Test]
        public void Defaults_Module47Values()
        {
            CollectionAssert.IsEmpty(config.Validate());
            Assert.AreEqual(2.333f, config.TopBarAvatarSize, "Module 48: 140 px");
            Assert.AreEqual(4.9f, config.TopBarHeartPillMinWidth);
            Assert.AreEqual(4.9f, config.TopBarCoinPillMinWidth);
            Assert.AreEqual(0.5f, config.TopBarSizes.Margin);
            Assert.AreEqual(0.6f, config.TopBarSizes.Gap);
            Assert.AreEqual(0.08f, config.AvatarPictureMargin);
            Assert.AreEqual(9.33f, config.ProfileNameFontSize);
            Assert.AreEqual(9.33f, config.ProfileStatValueFontSize);
            var sizes = config.ProfileSizes;
            Assert.AreEqual(16f, sizes.Width);
            Assert.AreEqual(4f, sizes.AvatarSize, "240 px");
            Assert.AreEqual(new Vector2(3.6f, 2.133f), sizes.EditButtonSize);
            Assert.AreEqual(0.6f, sizes.NameGap);
            Assert.AreEqual(4, sizes.PickerColumns);
            Assert.AreEqual(2.4f, sizes.PickerAvatarSize, "144 px");
            Assert.AreEqual(new Vector2(0.5f, 0.5f), sizes.PickerGap);
            Assert.AreEqual(0.2f, sizes.MarkPadding);
            Assert.AreEqual(3f, sizes.StatCardHeight);
        }

        [Test]
        public void Validate_BrokenModule47Values_NamesTheFields()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("topBarAvatarSize").floatValue = 4f;
            serialized.FindProperty("topBarHeartPillMinWidth").floatValue = 6f;
            serialized.FindProperty("pickerMarkPadding").floatValue = 0.6f;
            serialized.FindProperty("profileNameFontSize").floatValue = 7f;
            serialized.FindProperty("profileStatCardHeight").floatValue = 1.5f;
            serialized.FindProperty("avatarPictureMargin").floatValue = 0.4f;
            serialized.FindProperty("avatarDiscFaceSize").floatValue = 2.4f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("topBarAvatarSize", errors);
            StringAssert.Contains("topBarHeartPillMinWidth", errors);
            StringAssert.Contains("pickerMarkPadding", errors);
            StringAssert.Contains("profileNameFontSize", errors);
            StringAssert.Contains("profileStatCardHeight", errors);
            StringAssert.Contains("avatarPictureMargin", errors);
            StringAssert.Contains("avatarDiscFaceSize", errors);
        }

        // Module 47 third follow-up: the name dialog's defaults, valid together.
        [Test]
        public void Defaults_NameDialog()
        {
            CollectionAssert.IsEmpty(config.Validate());
            var sizes = config.NameEditSizes;
            Assert.AreEqual(14f, sizes.Width);
            Assert.AreEqual(2.4f, sizes.FieldHeight, "144 px");
            Assert.AreEqual(0.6f, sizes.ButtonGap);
            Assert.AreEqual(config.DialogButtonSize, sizes.ButtonSize);
            Assert.AreEqual(7.6f, config.NameFieldFontSize);
            Assert.AreEqual(0.4f, config.NameFieldPadding);
            Assert.AreEqual(0.1f, config.NameCaretWidth);
            Assert.AreEqual(0.8f, config.NameCaretHeightFraction);
            Assert.AreEqual(0.06f, config.NameCaretGap);
            Assert.AreEqual(0.5f, config.NameCaretBlinkSeconds);
            Assert.AreEqual((Color)new Color32(0x16, 0x1C, 0x3A, 0xFF), config.NameCaretColor);
        }

        [Test]
        public void Validate_BrokenNameDialogValues_NamesTheFields()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("nameDialogWidth").floatValue = 10f;
            serialized.FindProperty("nameFieldHeight").floatValue = 1f;
            serialized.FindProperty("nameFieldFontSize").floatValue = 5f;
            serialized.FindProperty("nameCaretBlinkSeconds").floatValue = 0f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("nameDialogWidth", errors);
            StringAssert.Contains("nameFieldHeight", errors);
            StringAssert.Contains("nameFieldFontSize", errors);
            StringAssert.Contains("nameCaretBlinkSeconds", errors);
        }

        // Fourth follow-up: a card too short for a line at the name's size is named on its own, every other value at its default.
        [Test]
        public void Validate_NameFieldHeightAloneTooShort_Named()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            const float JustShorterThanTheLine = 0.9f;
            serialized.FindProperty("nameFieldHeight").floatValue = UiLayout.LineHeight(config.NameFieldFontSize) * JustShorterThanTheLine;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = config.Validate();

            Assert.AreEqual(1, errors.Count, string.Join(" ", errors));
            StringAssert.Contains("nameFieldHeight", errors[0]);
        }

        [Test]
        public void Validate_PickerTooWide_Named()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("pickerColumns").intValue = 6;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            StringAssert.Contains("pickerColumns", string.Join(" ", config.Validate()));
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
            Assert.AreEqual(3.83f, config.TabBarHeight, "Module 48: 230 px");
            Assert.AreEqual(0.2f, config.TabSlideSeconds);
            Assert.AreEqual(4, config.DailyColumns);
            Assert.AreEqual(2, config.DailyRows);
            Assert.AreEqual(3, config.DailyMaxRewardsPerDay);
            Assert.AreEqual(2.5f, config.LeaderboardRowFaceHeight, "Module 46: 150 px");
            Assert.AreEqual(100, config.LeaderboardMaxRows);
        }

        [Test]
        public void Validate_BrokenModule36Values_NamesTheFields()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("tabBarHeight").floatValue = 0f;
            serialized.FindProperty("tabSlideSeconds").floatValue = -1f;
            serialized.FindProperty("dailyColumns").intValue = 0;
            serialized.FindProperty("dailyClaimedAlpha").floatValue = 2f;
            serialized.FindProperty("leaderboardRowFaceHeight").floatValue = 2f;
            serialized.FindProperty("leaderboardMaxRows").intValue = 0;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("tabBarHeight", errors);
            StringAssert.Contains("tabSlideSeconds", errors);
            StringAssert.Contains("dailyColumns", errors);
            StringAssert.Contains("dailyClaimedAlpha", errors);
            StringAssert.Contains("leaderboardRowFaceHeight", errors);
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
            // Module 46 follow-up: eventScreenHeaderHeight is gone; a screen too short for one Pixel Pass row is named instead.
            serialized.FindProperty("eventScreenSize").vector2Value = new Vector2(17f, 10f);
            serialized.FindProperty("winScreenEventsHeight").floatValue = 10f;
            serialized.FindProperty("passLockedDim").floatValue = 2f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("leaves no room for a Pixel Pass row", errors);
            StringAssert.Contains("winScreenEventsHeight", errors);
            StringAssert.Contains("passLockedDim", errors);
        }

        // Module 37: the tall win screen holds both event cards with the defaults (Module 41 follow-up: no tier row).
        [Test]
        public void Defaults_WinScreenEventsHeight_HoldsTwoCards()
        {
            Assert.LessOrEqual(EventCardLayout.NeededHeight(2, config.EventCardSize.y), config.WinScreenEventsHeight);
            Assert.LessOrEqual(config.EventCardSize.x, DialogLayout.FaceRect(UiLayout.WinScreenSize, config.DialogPadding).width);
        }

        // Module 41: the dialog kit.
        [Test]
        public void Defaults_Module41Values()
        {
            Assert.AreEqual(8.67f, config.KitButtonFontSize, "Module 45: 52 px");
            Assert.AreEqual(1.1f, config.KitButtonIconSize);
            Assert.AreEqual(0.12f, config.BarFillInsetFraction, "Module 45: the toy track's 4 px rim of 34");
            Assert.AreEqual(0.8f, config.SliderBarHeight);
            Assert.AreEqual(0.8f, config.EventCardBarHeight, "room for the track's rim");
            Assert.AreEqual(1.1f, config.StreakBarSize.y);
        }

        // Module 45: the toy panel's fixed corners (its border less the room and the lip) fit the smallest dialogs at the
        // panel's scale, so it is never shrunk below its drawn look.
        [Test]
        public void Defaults_PanelCorners_FitTheSmallestDialogs()
        {
            var kitConfig = ScriptableObject.CreateInstance<LoopBlast.EditorTools.Art.UiKitImportConfig>();
            try
            {
                var panel = kitConfig.ToyEntryOf(LoopBlast.EditorTools.Art.UiKitRecipe.Files.ToyPanelBlue);
                var ppu = kitConfig.ToyPixelsPerUnit;
                var across = (panel.Border.x + panel.Border.z - 2f * panel.Room) / ppu * config.DialogPanelScale;
                var upDown = (panel.Border.y + panel.Border.w - 2f * panel.Room - panel.Lip) / ppu * config.DialogPanelScale;

                Assert.Less(upDown, UiLayout.ResultPanelSize.y);
                Assert.Less(upDown, UiLayout.NoticeSize.y);
                Assert.Less(across, config.FeatureCardSize.x);
            }
            finally
            {
                Object.DestroyImmediate(kitConfig);
            }
        }

        // Module 45: the cream card's fixed corners fit the lowest cards (a one-row warning card, a Win Streak chest row, a
        // leaderboard row) at the card's scale.
        [Test]
        public void Defaults_CardCorners_FitTheLowestCard()
        {
            var kitConfig = ScriptableObject.CreateInstance<LoopBlast.EditorTools.Art.UiKitImportConfig>();
            try
            {
                var card = kitConfig.ToyEntryOf(LoopBlast.EditorTools.Art.UiKitRecipe.Files.ToyCardCream);
                var upDown = (card.Border.y + card.Border.w - 2f * card.Room - card.Lip) / kitConfig.ToyPixelsPerUnit * config.CardPartScale;

                Assert.Less(upDown, DialogLayout.ConfirmCardHeight(1, config.ConfirmSizes));
                Assert.Less(upDown, config.StreakChestSize);
                Assert.Less(upDown, config.LeaderboardRowFaceHeight);
            }
            finally
            {
                Object.DestroyImmediate(kitConfig);
            }
        }

        // Module 45 (D80): the toy dialog values, in the 60 px per unit of the capture size.
        [Test]
        public void Defaults_Module45Values()
        {
            Assert.AreEqual(1f, config.DialogPanelScale);
            Assert.AreEqual(new Vector2(0.6f, 0.6f), config.DialogPadding);
            Assert.AreEqual((Color)new Color32(0x56, 0xB0, 0xFF, 0xFF), config.DialogPanelFaceColor, "toy_panel_blue's face");
            Assert.AreEqual(1.467f, config.DialogTitleFaceHeight, "88 px, as drawn");
            Assert.AreEqual(0f, config.DialogTitleDrop, "on the top edge");
            Assert.AreEqual(6f, config.DialogTitleMinWidth, "360 px, as drawn");
            Assert.AreEqual(11f, config.DialogTitleMaxWidth);
            Assert.AreEqual(0.5f, config.DialogTitlePadding);
            Assert.AreEqual(0.3f, config.DialogTitleSideGap);
            Assert.AreEqual(10f, config.DialogTitleFontSize, "60 px");
            Assert.AreEqual(1.467f, config.CloseFaceWidth, "88 px, as drawn");
            Assert.AreEqual(new Vector2(-0.3f, -0.25f), config.CloseFaceOffset);
            Assert.AreEqual(new Vector2(5.6f, 2.133f), config.DialogButtonSize, "widths as before, the face 128 px");
            Assert.AreEqual(new Vector2(10f, 2.133f), config.WideButtonSize);
            Assert.AreEqual(1f, config.CardPartScale);
            Assert.AreEqual((Color)new Color32(0x16, 0x1C, 0x3A, 0xFF), config.CardTextColor, "navy");
            Assert.AreEqual((Color)new Color32(0x16, 0x1C, 0x3A, 0xFF), config.CardIconColor, "navy");
            Assert.AreEqual(1f, config.RowIconSize);
            Assert.AreEqual(1.067f, config.SliderKnobFaceSize, "64 px");
            Assert.AreEqual(0f, config.KitButtonLabelLift, "centred on the toy face");
            Assert.AreEqual(config.DialogTitleDrop + config.DialogTitleFaceHeight / 2f, config.DialogTitleReach, 1e-5f);
            Assert.AreEqual(config.DialogTitleStackDrop, config.ConfirmSizes.TitlePlateDrop, 1e-5f, "the confirm card starts under the plate's lip");
            Assert.AreEqual(config.DialogTitleFaceHeight, config.ConfirmSizes.TitlePlateHeight);
            Assert.AreEqual(config.DialogButtonSize.y, config.ConfirmSizes.ButtonHeight);
            CollectionAssert.IsEmpty(config.Validate());
        }

        // Module 45 follow-up: the dialog text minimums in px (1 font unit is 6 px) and the sizes that meet them.
        [Test]
        public void Defaults_Module45FollowUpTextSizes()
        {
            const float PixelsPerFontUnit = 6f;
            Assert.AreEqual(56f, config.MinHeadlineFontSize * PixelsPerFontUnit, 0.1f);
            Assert.AreEqual(40f, config.MinPanelLineFontSize * PixelsPerFontUnit, 0.1f);
            Assert.AreEqual(38f, config.MinCardTextFontSize * PixelsPerFontUnit, 0.1f);
            Assert.AreEqual(34f, config.MinNoteFontSize * PixelsPerFontUnit, 0.1f);
            Assert.AreEqual(9.33f, config.PanelHeadlineFontSize);
            Assert.AreEqual(6.67f, config.PanelLineFontSize);
            Assert.AreEqual(6.33f, config.CardTextFontSize);
            Assert.AreEqual(5.67f, config.DialogNoteFontSize);
            Assert.AreEqual(32f, config.CreditsFontSize * PixelsPerFontUnit, 0.1f, "the long Credits text on its card");
            Assert.AreEqual(52f, config.KitButtonFontSize * PixelsPerFontUnit, 0.1f, "button labels stay 52 px");
            foreach (var headline in new[] { config.WinCompletedFontSize, config.IntroTitleFontSize, config.PanelHeadlineFontSize })
            {
                Assert.GreaterOrEqual(headline, config.MinHeadlineFontSize);
            }

            foreach (var card in new[]
                     {
                         config.CardTextFontSize, config.LossCaptionFontSize, config.EventCardTitleFontSize, config.EventCardGoalFontSize,
                         config.EventCardNoteFontSize, config.EventCardRewardFontSize, config.EventCardGainFontSize
                     })
            {
                Assert.GreaterOrEqual(card, config.MinCardTextFontSize);
            }

            Assert.GreaterOrEqual(config.LossAmountFontSize, config.MinCardTextFontSize, "the red -1 keeps its larger size");
            Assert.AreEqual(0.167f, config.DialogTitleLip, "10 px, as drawn");
            Assert.AreEqual(0.1f, config.CardLip, "6 px, as drawn");
            Assert.AreEqual(config.DialogTitleDrop + config.DialogTitleLip, config.DialogTitleStackDrop, 1e-5f);
            Assert.AreEqual(config.CardLip, config.ConfirmSizes.CardLip);
            Assert.AreEqual(config.DialogTitleStackDrop, config.ConfirmSizes.TitlePlateDrop, 1e-5f);
            CollectionAssert.IsEmpty(config.Validate(), "every fixed-size dialog takes its text at the defaults");
        }

        // The lips the stacks reserve are the drawn ones of the title plate and the cream card.
        [Test]
        public void Defaults_Lips_MatchTheDrawnParts()
        {
            var kitConfig = ScriptableObject.CreateInstance<LoopBlast.EditorTools.Art.UiKitImportConfig>();
            try
            {
                var ppu = kitConfig.ToyPixelsPerUnit;
                var plate = kitConfig.ToyEntryOf(LoopBlast.EditorTools.Art.UiKitRecipe.Files.ToyPlatePurple);
                var card = kitConfig.ToyEntryOf(LoopBlast.EditorTools.Art.UiKitRecipe.Files.ToyCardCream);
                Assert.AreEqual(plate.Lip / ppu * config.DialogTitleFaceHeight * ppu / plate.Face.Rect.height, config.DialogTitleLip, 1e-3f);
                Assert.AreEqual(card.Lip / ppu * config.CardPartScale, config.CardLip, 1e-3f);
            }
            finally
            {
                Object.DestroyImmediate(kitConfig);
            }
        }

        // A text size below its kind's minimum is named with the minimum.
        [TestCase("panelHeadlineFontSize", "minHeadlineFontSize")]
        [TestCase("winCompletedFontSize", "minHeadlineFontSize")]
        [TestCase("introTitleFontSize", "minHeadlineFontSize")]
        [TestCase("panelLineFontSize", "minPanelLineFontSize")]
        [TestCase("cardTextFontSize", "minCardTextFontSize")]
        [TestCase("lossCaptionFontSize", "minCardTextFontSize")]
        [TestCase("eventCardTitleFontSize", "minCardTextFontSize")]
        [TestCase("eventCardGoalFontSize", "minCardTextFontSize")]
        [TestCase("eventCardNoteFontSize", "minCardTextFontSize")]
        [TestCase("eventCardRewardFontSize", "minCardTextFontSize")]
        [TestCase("eventCardGainFontSize", "minCardTextFontSize")]
        [TestCase("dialogNoteFontSize", "minNoteFontSize")]
        public void Validate_TextBelowItsMinimum_Named(string field, string minimum)
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty(field).floatValue = 4f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains(field + " 4 is below " + minimum, errors);
        }

        // A fixed-size dialog whose text no longer fits is named with the part that does not fit.
        [TestCase("cardTextFontSize", 12f, "Heart refill: the timer value overlaps the timer label")]
        [TestCase("panelHeadlineFontSize", 20f, "Booster purchase: \"x3\" overlaps")]
        [TestCase("dialogNoteFontSize", 14f, "the coin note overlaps")]
        [TestCase("panelLineFontSize", 40f, "The notice: the notice line reaches the title plate")]
        public void Validate_FixedDialogTextTooLarge_NamesThePart(string field, float value, string part)
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty(field).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            StringAssert.Contains(part, string.Join(" ", config.Validate()));
        }

        [Test]
        public void Validate_BrokenPanelTextStyle_NamesTheFields()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("panelTextOutlineWidth").floatValue = 2f;
            serialized.FindProperty("panelTextDropOffset").vector2Value = new Vector2(0f, -3f);
            serialized.FindProperty("panelTextDropColor").colorValue = new Color(0f, 0f, 0f, 0.5f);
            serialized.FindProperty("cardLip").floatValue = -1f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("panelTextOutlineWidth", errors);
            StringAssert.Contains("panelTextDropOffset", errors);
            StringAssert.Contains("panelTextDropColor", errors);
            StringAssert.Contains("cardLip", errors);
        }

        // The face height of a dialog button and of the title plate match the drawn toy parts at the panel's 1:1 scale.
        [Test]
        public void Defaults_ToyFaceHeights_MatchTheDrawnParts()
        {
            var kitConfig = ScriptableObject.CreateInstance<LoopBlast.EditorTools.Art.UiKitImportConfig>();
            try
            {
                var ppu = kitConfig.ToyPixelsPerUnit;
                var button = kitConfig.ToyEntryOf(LoopBlast.EditorTools.Art.UiKitRecipe.Files.ToyButtonBlue).Face.Rect;
                var plate = kitConfig.ToyEntryOf(LoopBlast.EditorTools.Art.UiKitRecipe.Files.ToyPlatePurple).Face.Rect;
                var close = kitConfig.ToyEntryOf(LoopBlast.EditorTools.Art.UiKitRecipe.Files.ToyButtonClose).Face.Rect;
                Assert.AreEqual(button.height / ppu, config.DialogButtonSize.y, 1e-3f);
                Assert.AreEqual(plate.height / ppu, config.DialogTitleFaceHeight, 1e-3f);
                Assert.AreEqual(plate.width / ppu, config.DialogTitleMinWidth, 1e-3f);
                Assert.AreEqual(close.width / ppu, config.CloseFaceWidth, 1e-3f);
            }
            finally
            {
                Object.DestroyImmediate(kitConfig);
            }
        }

        [Test]
        public void Validate_BrokenModule45Values_NamesTheFields()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("dialogPanelScale").floatValue = 0f;
            serialized.FindProperty("dialogPadding").vector2Value = new Vector2(-1f, 0.6f);
            serialized.FindProperty("dialogTitleFaceHeight").floatValue = 0f;
            serialized.FindProperty("dialogTitleFontSize").floatValue = 0f;
            serialized.FindProperty("cardPartScale").floatValue = 0f;
            serialized.FindProperty("sliderKnobFaceSize").floatValue = 0f;
            serialized.FindProperty("cardTextColor").colorValue = new Color(0f, 0f, 0f, 0.5f);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("dialogPanelScale", errors);
            StringAssert.Contains("dialogPadding", errors);
            StringAssert.Contains("dialogTitleFaceHeight", errors);
            StringAssert.Contains("dialogTitleFontSize", errors);
            StringAssert.Contains("cardPartScale", errors);
            StringAssert.Contains("sliderKnobFaceSize", errors);
            StringAssert.Contains("cardTextColor", errors);
        }

        // The close button past the screen's edge on the widest dialog with a close.
        [Test]
        public void Validate_CloseOffScreen_Named()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("closeFaceOffset").vector2Value = new Vector2(0.5f, -0.25f);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            StringAssert.Contains("past the screen's edge", string.Join(" ", config.Validate()));
        }

        // A close so wide that the title plate has less room than the drawn plate on the narrowest dialog.
        [Test]
        public void Validate_PlateCrowdedByTheClose_Named()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("closeFaceWidth").floatValue = 6f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            StringAssert.Contains("leave the title plate", string.Join(" ", config.Validate()));
        }

        [Test]
        public void Validate_TitleMaxBelowMin_Named()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("dialogTitleMaxWidth").floatValue = 4f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            StringAssert.Contains("dialogTitleMaxWidth", string.Join(" ", config.Validate()));
        }

        [Test]
        public void Validate_RowIconReachesTheLabel_Named()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("rowIconSize").floatValue = 4f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            StringAssert.Contains("rowIconSize", string.Join(" ", config.Validate()));
        }

        // Module 41 follow-up: the confirm card, the loss rows, the settings rows and switch, the rewards on an event card.
        [Test]
        public void Defaults_Module41FollowUpValues()
        {
            Assert.AreEqual(0.6f, config.ConfirmGap);
            Assert.AreEqual(2.2f, config.LossRowIconSize);
            Assert.AreEqual(9f, config.LossAmountFontSize);
            Assert.AreEqual(6.33f, config.LossCaptionFontSize, "Module 45 follow-up: 38 px on the cream card");
            Assert.AreEqual(0.4f, config.LossRowGap);
            Assert.AreEqual(new Vector2(2.6f, 0.9f), config.SoundSwitchSize);
            Assert.AreEqual(0.9f, config.EventCardRewardIconSize);
            Assert.AreEqual(6.33f, config.EventCardRewardFontSize, "Module 45 follow-up: 38 px on the cream card");
            Assert.AreEqual(config.ConfirmGap, config.ConfirmSizes.Gap);
            Assert.AreEqual(config.DialogPadding.y, config.ConfirmSizes.FrameBottom, "Module 45: the panel's padding");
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
            Assert.AreEqual(9.33f, config.IntroTitleFontSize, "Module 45 follow-up: a 56 px headline");
            Assert.Greater(config.IntroTitleFontSize, UiLayout.DialogBodyFontSize, "the title clearly larger than the body");
            Assert.AreEqual(0.9f, config.IntroArtFill);
            Assert.AreEqual(6.5f, config.StreakRewardFontSize);
            Assert.AreEqual(6.33f, config.EventCardTitleFontSize, "Module 45 follow-up: 38 px");
            Assert.AreEqual(6.33f, config.EventCardGoalFontSize, "Module 45 follow-up: 38 px");
            Assert.AreEqual(3.2f, config.EventCardGoalWidth);
            Assert.AreEqual(6.33f, config.EventCardNoteFontSize, "Module 45 follow-up: 38 px");
            Assert.AreEqual(5.33f, config.CreditsFontSize, "Module 45 follow-up: 32 px on its cream card");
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
            // Module 45: the toy panel, title plate, close and button checks stand where the frame and ribbon checks were.
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("dialogPanelScale").floatValue = 0f;
            serialized.FindProperty("dialogPanelFaceColor").colorValue = new Color(1f, 1f, 1f, 0.5f);
            serialized.FindProperty("dialogTitleSideGap").floatValue = 5f;
            serialized.FindProperty("closeFaceOffset").vector2Value = new Vector2(1f, -0.25f);
            serialized.FindProperty("kitButtonPadding").floatValue = 3f;
            serialized.FindProperty("cardPartScale").floatValue = -1f;
            serialized.FindProperty("barFillInsetFraction").floatValue = 0.5f;
            serialized.FindProperty("rowIconSize").floatValue = 4f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("dialogPanelScale", errors);
            StringAssert.Contains("dialogPanelFaceColor", errors);
            StringAssert.Contains("dialogTitleSideGap", errors, "the plate no longer fits beside the close");
            StringAssert.Contains("closeFaceOffset", errors, "the close off the screen");
            StringAssert.Contains("kitButtonPadding", errors);
            StringAssert.Contains("cardPartScale", errors);
            StringAssert.Contains("barFillInsetFraction", errors);
            StringAssert.Contains("rowIconSize", errors);
        }

        [Test]
        public void Validate_Module45WiderPadding_NamesWhatNoLongerFits()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("dialogPadding").vector2Value = new Vector2(2f, 0.6f);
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
            Assert.AreEqual(9.33f, config.WinCompletedFontSize, "Module 45 follow-up: a 56 px headline");
            Assert.AreEqual(0.9f, config.EventCardCheckSize);
        }

        // Module 40: the kit map, at Module 48's sizes (60 px per unit at 1080 x 1920).
        [Test]
        public void Defaults_Module40Values()
        {
            Assert.AreEqual(3f, config.NodeSize, "Module 48 follow-up: 180 px face, about 190 px drawn");
            Assert.AreEqual(1.1f, config.CurrentNodeScale, "Module 48: about 210 px drawn");
            Assert.AreEqual(5f, config.MapNodeSpacing, "Module 48 follow-up: 300 px");
            Assert.AreEqual(0.15f, config.LockedNodeDim);
            Assert.AreEqual(0.9f, config.PathWidth, "54 px");
            Assert.AreEqual(12, config.PathPiecesPerGap);
            Assert.AreEqual(1.6f, config.EdgeFadeTopHeight);
            Assert.AreEqual(5.8f, config.EdgeFadeBottomHeight, "Module 48: up behind the taller Play button");
            Assert.AreEqual(3.33f, config.MedallionSize, "Module 48: 200 px face");
            Assert.AreEqual(1.9f, config.DevButtonDiameter);
            Assert.AreEqual(0.8f, config.MedallionIconFraction);
            Assert.AreEqual(0.04f, config.MedallionIconLift);
            Assert.AreEqual(0.38f, config.DailyBadgeOffset);
            Assert.AreEqual(0.67f, config.TabRaise, "40 px");
            Assert.AreEqual(2.55f, config.TabIconSize, "Module 48: 153 px box");
            Assert.AreEqual(5.3f, config.TabSelectedWidth, "Module 48: 318 px face");
            Assert.AreEqual((Color)new Color32(0xFF, 0xB0, 0x3A, 0xFF), config.HardLabelColor);
            Assert.AreEqual((Color)new Color32(0xFF, 0x6B, 0x6B, 0xFF), config.VeryHardLabelColor);
        }

        // Module 43 (D78): the Play button, the glow, the raised tab, the toy top bar, plates and node text.
        [Test]
        public void Defaults_Module43Values()
        {
            Assert.AreEqual(new Vector2(8f, 2.77f), config.PlayButtonSize, "Module 48: 480 x 166 px face");
            Assert.AreEqual(0.33f, config.PlayIconClearance, "20 px");
            Assert.AreEqual(0.3f, config.PlayButtonLip, "Module 48: 14 px of the 128 px face, scaled with it");
            Assert.AreEqual(1.82675f + 0.33f + 0.3f, config.PlayButtonFaceLift, 1e-3f, "above the selected icon, its clearance and the lip");
            Assert.AreEqual(15f, config.PlayButtonFontSize, "Module 48 follow-up: about 90 px letters");
            Assert.AreEqual(0.6f, config.CurrentNodeRestGap, "Module 48 follow-up: one dialog stack gap");
            Assert.AreEqual(config.DialogStackGap, config.CurrentNodeRestGap, "the same as the dialog stack gap");
            Assert.AreEqual(7.25f, config.NodeGlowSize, "Module 48: with the node");
            Assert.AreEqual(new Color(1f, 1f, 1f, 0.75f), config.NodeGlowColor);
            Assert.AreEqual(3.2f, config.TabSelectedHeight, "Module 48: 192 px face");
            Assert.AreEqual((Color)new Color32(0x0E, 0x10, 0x28, 0xFF), config.TabBarFillColor);
            Assert.AreEqual(0.46f, config.TopBarPlusInset, "Module 48: with the plus");
            Assert.AreEqual(2.82f, config.NodeFaceHeight, "Module 48 follow-up: 3.0 x 188/200");
            Assert.AreEqual(1.4f, config.TopBarPillHeight, "84 px face");
            Assert.AreEqual(1.37f, config.TopBarPlusSize, "Module 48: 82 px face");
            Assert.AreEqual(1.4f, config.TopBarSettingsSize, "Module 48: 84 px face, about 96 px drawn");
            Assert.AreEqual(10f, config.TopBarFontSize, "Module 48: 60 px");
            Assert.AreEqual(0.95f, config.SidePillHeight, "Module 48: 57 px plate face");
            Assert.AreEqual(2.83f, config.SidePillMinWidth, "Module 48: 170 px plate face");
            Assert.AreEqual(1.6f, config.NodeLabelDrop, "the plate over the node's lower edge");
            Assert.AreEqual(10.1f, config.NodeNumberFontSize);
            Assert.AreEqual(1.65f, config.NodeCheckSize);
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
            serialized.FindProperty("currentNodeRestGap").floatValue = -1f;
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
            StringAssert.Contains("currentNodeRestGap", errors);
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
            StringAssert.Contains("resting current node", errors);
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

        // Module 48 (D83): the home screen proportions, valid together.
        [Test]
        public void Defaults_Module48Values()
        {
            CollectionAssert.IsEmpty(config.Validate());
            Assert.AreEqual(2f, config.TopBarIconSize, "120 px box");
            Assert.AreEqual(8.7f, config.HeartCountFontSize, "with the heart");
            Assert.AreEqual(6.67f, config.SidePillFontSize, "40 px");
            Assert.AreEqual(2.27f, config.NodeLabelMinWidth, "Module 48 follow-up: scaled with the node");
            Assert.AreEqual(3.46f, config.NodeLabelMaxWidth);
            Assert.AreEqual(5.9f, config.NodeLabelFontSize);
            Assert.AreEqual(0.85f, config.NodeLabelPillHeight);
            Assert.AreEqual(2.25f, config.TabIconLift);
            Assert.AreEqual(9f, config.TabFontSize, "Module 48 follow-up: 54 px");
            Assert.AreEqual(0f, config.TabLabelDrop, "on the bar's centre line, clear of the larger icon");
            Assert.AreEqual(2.1f, config.TabStripHeight, "the strip's drawn 126 px");
            Assert.AreEqual(0.4f, config.TabBottomMargin, "24 px");
            Assert.AreEqual(config.PlayButtonFaceLift - config.PlayButtonLip - config.PlayIconClearance, config.TabSelectedReach, 1e-4f,
                "the selected icon reaches higher than the plate");
        }

        // Module 48: the second side label and the stars are gone.
        [Test]
        public void Module48_SecondSideLabelRemoved()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            Assert.IsNull(serialized.FindProperty("sidePillGap"));
            Assert.IsNull(serialized.FindProperty("mapScrollPadding"), "follow-up: replaced by currentNodeRestGap");
        }

        // The selected tab's reach under its face is the drawn one: toy_tab_selected's lip and room under its face.
        [Test]
        public void TabSelectedLowerReach_MatchesTheToyKit()
        {
            var kit = ScriptableObject.CreateInstance<LoopBlast.EditorTools.Art.UiKitImportConfig>();
            try
            {
                var entry = kit.ToyEntryOf(LoopBlast.EditorTools.Art.UiKitRecipe.Files.ToyTabSelected);

                Assert.AreEqual((entry.Lip + entry.Room) / entry.Face.Rect.height, config.TabSelectedLowerReach, 1e-3f);
            }
            finally
            {
                Object.DestroyImmediate(kit);
            }
        }

        // The panel lip the page rule uses is the drawn one: toy_panel_blue's lip at 60 px per unit.
        [Test]
        public void DialogPanelLip_MatchesTheToyKit()
        {
            var kit = ScriptableObject.CreateInstance<LoopBlast.EditorTools.Art.UiKitImportConfig>();
            try
            {
                var entry = kit.ToyEntryOf(LoopBlast.EditorTools.Art.UiKitRecipe.Files.ToyPanelBlue);

                Assert.AreEqual(entry.Lip / kit.ToyPixelsPerUnit * config.DialogPanelScale, config.DialogPanelLipHeight, 1e-3f);
            }
            finally
            {
                Object.DestroyImmediate(kit);
            }
        }

        // Spec section 4: a plate too close to the bottom edge, a side label reaching the Play button, nodes swinging into
        // the side buttons and a Shop panel too tall for its page are each named.
        [TestCase("tabSelectedHeight", 3.5f, "raised plate reaches")]
        [TestCase("tabBottomMargin", 0.8f, "raised plate reaches")]
        [TestCase("medallionGap", 13f, "lowest label reaches the Play button")]
        [TestCase("nodeLabelMaxWidth", 5f, "past the side buttons")]
        [TestCase("nodeSize", 5f, "past the side buttons")]
        [TestCase("dialogTitleFaceHeight", 3f, "does not fit its page area")]
        [TestCase("currentNodeRestGap", 20f, "past the pick band")]
        public void Validate_MapScreenDoesNotFit_Named(string field, float value, string expected)
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty(field).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            StringAssert.Contains(expected, string.Join("\n", config.Validate()));
        }

        [Test]
        public void Validate_BrokenModule48Values_NamesTheFields()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("nodeLabelMinWidth").floatValue = 0f;
            serialized.FindProperty("tabStripHeight").floatValue = 5f;
            serialized.FindProperty("tabSelectedLowerReach").floatValue = 2f;
            serialized.FindProperty("dialogPanelLip").floatValue = -1f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join("\n", config.Validate());

            StringAssert.Contains("nodeLabelMinWidth", errors);
            StringAssert.Contains("tabStripHeight", errors);
            StringAssert.Contains("tabSelectedLowerReach", errors);
            StringAssert.Contains("dialogPanelLip", errors);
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

        // The current node's tier plate, at its largest pulse, may not reach the node below it (Module 48 follow-up: 3.75 is the least).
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
            // Module 48: a drop a little above the centre line is allowed; one past half the bar's height names the field.
            serialized.FindProperty("tabLabelDrop").floatValue = -2.5f;
            serialized.FindProperty("medallionIconFraction").floatValue = 2f;
            serialized.FindProperty("winCoinFontSize").floatValue = 0f;
            serialized.FindProperty("eventCardCheckSize").floatValue = 20f;
            serialized.FindProperty("lineIconGap").floatValue = -1f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("tabCurrentIconScale", errors);
            StringAssert.Contains("tabLabelDrop", errors);
            StringAssert.Contains("medallionIconFraction", errors);
            StringAssert.Contains("winCoinFontSize", errors);
            StringAssert.Contains("eventCardCheckSize", errors);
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

        // Module 39 follow-up 2: the larger chest numbers (Module 46: on the chest without the pill, at the card text size).
        [Test]
        public void Defaults_Module39FollowUp2Values()
        {
            Assert.AreEqual(6.33f, config.StreakWinsFontSize);
            Assert.GreaterOrEqual(config.StreakWinsFontSize, config.MinCardTextFontSize, "38 px at least");
            Assert.LessOrEqual(RewardIconLayout.GlowCoreFraction * config.RewardGlowSizeFraction, 1f, "the glow's core stays under the coin");
        }

        [Test]
        public void Validate_BrokenModule39FollowUp2Values_NamesTheFields()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("streakWinsFontSize").floatValue = 5f;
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
