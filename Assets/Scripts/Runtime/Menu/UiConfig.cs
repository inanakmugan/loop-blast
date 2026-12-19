using System.Collections.Generic;
using LoopBlast.Meta;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Every tunable of the menus (Module 31, D51): colour tokens, dialog and
    /// press motion, map spacing and scroll, and the representative ad wait.
    /// The tier tint colours went with the last tinted element, the booster bar
    /// (Module 42 follow-up); the tier shows in the kit's tier images and the
    /// title and label colours. Read only by views; Meta numbers stay in
    /// MetaConfig. Lives at Assets/Resources/UiConfig.asset, created by
    /// Loop Blast > Setup Menu Scene (or Setup Game Scene) and brought back to
    /// these defaults by Loop Blast > UI > Apply UI Config Defaults.
    /// </summary>
    [CreateAssetMenu(menuName = "Loop Blast/UI Config", fileName = "UiConfig")]
    public sealed class UiConfig : ScriptableObject
    {
        [Header("Panels, buttons, text (D51)")]
        [SerializeField] private Color panelColor = new Color32(0xF3, 0xEE, 0xFF, 0xFF);
        [SerializeField] private Color buttonColor = new Color32(0x7E, 0xD9, 0x57, 0xFF);
        [SerializeField] private Color buttonShadowColor = new Color32(0x4E, 0x9E, 0x35, 0xFF);
        [SerializeField] private Color secondaryButtonColor = new Color32(0x5B, 0x9B, 0xE8, 0xFF);
        [SerializeField] private Color secondaryButtonShadowColor = new Color32(0x3A, 0x6C, 0xB5, 0xFF);
        [SerializeField] private Color buttonDisabledColor = new Color32(0xB9, 0xB4, 0xC9, 0xFF);
        [SerializeField] private Color buttonDisabledShadowColor = new Color32(0x8E, 0x89, 0x9E, 0xFF);
        [SerializeField] private Color textColor = new Color32(0x4A, 0x3F, 0x78, 0xFF);
        [SerializeField] private Color buttonTextColor = Color.white;
        [SerializeField] private Color backdropColor = new Color(0f, 0f, 0f, 0.55f);
        [SerializeField] private Color heartColor = new Color32(0xFF, 0x5A, 0x6E, 0xFF);

        [Header("Map nodes")]
        [SerializeField] private float lockedNodeDim = 0.15f;
        [SerializeField] private float currentNodeScale = 1.1f;
        [SerializeField] private float currentPulseScale = 1.05f;
        [SerializeField] private float currentPulseSeconds = 0.9f;

        [Header("Dialog motion")]
        [SerializeField] private float dialogInSeconds = 0.25f;
        [SerializeField] private float dialogInStartScale = 0.85f;
        [SerializeField] private float dialogOvershoot = 1.4f;
        [SerializeField] private float dialogOutSeconds = 0.15f;
        [SerializeField] private float dialogOutEndScale = 0.9f;

        [Header("Press squash")]
        [SerializeField] private float pressSquashScale = 0.92f;
        [SerializeField] private float pressSquashSeconds = 0.08f;

        [Header("Map scroll")]
        [SerializeField] private float mapNodeSpacing = 5f;
        [SerializeField] private float mapScrollWheelStep = 2f;
        [SerializeField] private float mapScrollDecay = 6f;
        [SerializeField] private float mapDragThreshold = 0.25f;
        [SerializeField] private float markerMoveSeconds = 0.6f;

        [Header("Representative ad")]
        [SerializeField] private float adWaitSeconds = 1.5f;

        [Header("Sliders (Module 32)")]
        [SerializeField] private float sliderStep = 0.05f;
        [SerializeField] private Color sliderFillColor = new Color32(0x7E, 0xD9, 0x57, 0xFF);

        [Header("Shop (Module 32)")]
        [SerializeField] private int coinBurstCount = 8;
        [SerializeField] private float coinBurstSeconds = 0.6f;
        [SerializeField] private float coinBurstStagger = 0.05f;

        [Header("Result flow (Module 33)")]
        [SerializeField] private float winCountUpSeconds = 0.6f;
        [SerializeField] private int rewardCardCapacity = 4;
        [SerializeField] private float heartLeaveSeconds = 0.6f;
        [SerializeField] private float heartLeaveRise = 1.2f;

        [Header("Temporary Slot row (Module 33)")]
        [SerializeField] private float temporaryRowScale = 0.8f;
        [SerializeField] private float temporaryRowYOffset = 2.3f;
        [SerializeField] private Color temporaryRowFrameColor = new Color32(0xFF, 0xC8, 0x6E, 0xFF);

        [Header("Tutorial steps (Module 35)")]
        [SerializeField] private Color tutorialDimColor = new Color(0f, 0f, 0f, 0.6f);
        [SerializeField] private float tutorialHoleMargin = 0.25f;
        [SerializeField] private Color tutorialRingColor = new Color(1f, 1f, 1f, 0.9f);
        [SerializeField] private float tutorialRingWidth = 0.12f;
        [SerializeField] private float tutorialFadeSeconds = 0.2f;
        [SerializeField] private float handSize = 1.4f;
        [SerializeField] private Color handColor = Color.white;
        [SerializeField] private Vector2 handOffset = new Vector2(0.9f, -1.1f);
        [SerializeField] private float handBobDistance = 0.35f;
        [SerializeField] private float handBobSeconds = 0.8f;
        [SerializeField] private float tutorialPanelWidth = 12f;
        [SerializeField] private float tutorialPanelPadding = 0.5f;
        [SerializeField] private float tutorialPanelGap = 0.6f;
        [SerializeField] private float tutorialFontSize = 4.5f;

        [Header("Intro cards (Module 35)")]
        [SerializeField] private Vector2 featureCardSize = new Vector2(13f, 15f);
        [SerializeField] private float featurePictureBox = 5f;
        [SerializeField] private int featurePictureCapacity = 6;
        [SerializeField] private float boosterHintSeconds = 6f;

        [Header("Map tabs (Module 36)")]
        [SerializeField] private float tabBarHeight = 3.83f;
        [SerializeField] private float tabFontSize = 9f;
        [SerializeField] private float tabRaise = 0.67f;
        [SerializeField] private float tabSlideSeconds = 0.2f;
        [SerializeField] private float tabIconSize = 2.55f;
        [SerializeField] private float tabCurrentIconScale = 1.17f;
        [SerializeField] private float tabIconLift = 2.25f;
        [SerializeField] private float tabLabelDrop = 0f;

        [Header("Daily rewards (Module 36)")]
        [SerializeField] private Vector2 dailyDialogSize = new Vector2(16f, 20f);
        [SerializeField] private int dailyColumns = 4;
        [SerializeField] private int dailyRows = 2;
        [SerializeField] private Vector2 dailyDayBoxSize = new Vector2(3.4f, 5.5f);
        [SerializeField] private Vector2 dailyDaySpacing = new Vector2(3.6f, 5.9f);
        [SerializeField] private int dailyMaxRewardsPerDay = 3;
        [SerializeField] private float dailyRewardIconSize = 1.3f;
        [SerializeField] private int dailyRewardsPerRow = 2;
        [SerializeField] private float dailyRewardGap = 0.12f;
        [SerializeField] private float dailyTodayPulseScale = 1.06f;
        [SerializeField] private float dailyTodayPulseSeconds = 0.9f;
        [SerializeField] private float dailyBadgeSize = 0.8f;
        [SerializeField] private float dailyBadgeOffset = 0.38f;

        [Header("Leaderboard (Module 36)")]
        [SerializeField] private float leaderboardFontSize = 6.33f;
        [SerializeField] private int leaderboardMaxRows = 100;

        [Header("Events (Module 37)")]
        [SerializeField] private Color streakColor = new Color32(0xFF, 0x8A, 0x3D, 0xFF);
        [SerializeField] private Color passColor = new Color32(0x9B, 0x6B, 0xE8, 0xFF);
        [SerializeField] private Color passNextColor = new Color32(0xFF, 0xE0, 0x8A, 0xFF);
        [SerializeField] private Color passReachedColor = new Color32(0x7E, 0xD9, 0x57, 0xFF);
        [SerializeField] private float passLockedDim = 0.45f;
        [SerializeField] private float medallionSize = 3.33f;
        [SerializeField] private float medallionGap = 1.37f;
        [SerializeField] private Vector2 eventScreenSize = new Vector2(17f, 26f);
        [SerializeField] private float passRowHeight = 3f;
        [SerializeField] private float passRowWidth = 14.6f;
        [SerializeField] private float passFontSize = 6.33f;
        [SerializeField] private int passMaxTiers = 30;
        [SerializeField] private int passRewardsPerSide = 3;
        [SerializeField] private int streakRewardsPerChest = 4;
        [SerializeField] private Vector2 streakBarSize = new Vector2(14f, 1.1f);
        [SerializeField] private float streakChestSize = 3.4f;
        [SerializeField] private int streakMaxCheckpoints = 6;
        [SerializeField] private Vector2 eventRewardsDialogSize = new Vector2(16f, 13f);
        [SerializeField] private float winScreenEventsHeight = 26f;
        [SerializeField] private Vector2 eventCardSize = new Vector2(13.2f, 4.2f);
        [SerializeField] private float eventCardBarHeight = 0.8f;
        [SerializeField] private float eventCardFillSeconds = 0.5f;
        [SerializeField] private float eventCardDelaySeconds = 0.25f;

        [Header("Visual pass (Module 39)")]
        [SerializeField] private float medallionIconFraction = 0.8f;
        [SerializeField] private float medallionIconLift = 0.04f;
        [SerializeField] private float winCompletedFontSize = 9.33f;
        [SerializeField] private float winCoinFontSize = 8.5f;
        [SerializeField] private float winRewardIconSize = 2.8f;
        [SerializeField] private Color rewardGlowColor = new Color32(0xFF, 0xD8, 0x2E, 0xFF);
        [SerializeField] private float rewardGlowAlpha = 0.9f;
        [SerializeField] private float rewardGlowSizeFraction = 2.1f;
        [SerializeField] private float rewardAmountFontPerSide = 3.6f;
        [SerializeField] private float rewardAmountGapFraction = 0.08f;
        [SerializeField] private float eventCardIconSize = 1.2f;
        [SerializeField] private float eventCardCheckSize = 0.9f;
        [SerializeField] private float eventCardCheckGap = 0.2f;
        [SerializeField] private float eventCardNoteIconSize = 1f;
        [SerializeField] private float streakChestIconFraction = 0.65f;
        [SerializeField] private float streakWinsFontSize = 6.33f;
        [UnityEngine.Serialization.FormerlySerializedAs("lossHeartIconSize")]
        [SerializeField] private float lineIconSize = 1.3f;
        [UnityEngine.Serialization.FormerlySerializedAs("lossHeartIconGap")]
        [SerializeField] private float lineIconGap = 0.3f;

        [Header("Map nodes and path (Modules 40 and 43)")]
        [SerializeField] private float nodeSize = 3f;
        [SerializeField] private float nodeFaceHeight = 2.82f;
        [SerializeField] private float nodeCheckSize = 1.65f;
        [SerializeField] private float nodeNumberFontSize = 10.1f;
        [SerializeField] private float nodeNumberLift = 0f;
        [SerializeField] private float nodeLabelFontSize = 5.9f;
        [SerializeField] private float nodeLabelPillHeight = 0.85f;
        [SerializeField] private float nodeLabelDrop = 1.6f;
        [SerializeField] private float nodeLabelMinWidth = 2.27f;
        [SerializeField] private float nodeLabelMaxWidth = 3.46f;
        [SerializeField] private Color hardLabelColor = new Color32(0xFF, 0xB0, 0x3A, 0xFF);
        [SerializeField] private Color veryHardLabelColor = new Color32(0xFF, 0x6B, 0x6B, 0xFF);
        [SerializeField] private float pathWidth = 0.9f;
        [SerializeField] private int pathPiecesPerGap = 12;
        [SerializeField] private float pathPieceOverlap = 0.1f;
        [SerializeField] private float pillTextPadding = 0.45f;

        [Header("Edge fades of the map (Modules 40 and 43)")]
        [SerializeField] private Color edgeFadeTopColor = new Color32(0x28, 0xCE, 0xEC, 0xFF);
        [SerializeField] private Color edgeFadeBottomColor = new Color32(0x22, 0x6E, 0xE2, 0xFF);
        [SerializeField] private float edgeFadeTopHeight = 1.6f;
        [SerializeField] private float edgeFadeBottomHeight = 5.8f;

        [Header("Top bar (Modules 40 and 43)")]
        [SerializeField] private float topBarMargin = 0.5f;
        [SerializeField] private float topBarGap = 0.6f;
        [SerializeField] private float topBarPillHeight = 1.4f;
        [SerializeField] private float topBarIconSize = 2f;
        [SerializeField] private float topBarIconOverlap = 0.33f;
        [SerializeField] private float topBarPlusSize = 1.37f;
        [SerializeField] private float topBarPlusIconFraction = 0.64f;
        [SerializeField] private float topBarPlusInset = 0.46f;
        [SerializeField] private float topBarSettingsSize = 1.4f;
        [SerializeField] private float topBarSettingsIconFraction = 0.7f;
        [SerializeField] private float topBarTextGap = 0.12f;
        [SerializeField] private float topBarFontSize = 10f;
        [SerializeField] private float topBarMinFontSize = 5f;

        [Header("Top bar avatar (Module 47, D82)")]
        [SerializeField] private float topBarAvatarSize = 2.333f;
        [SerializeField] private float topBarHeartPillMinWidth = 4.9f;
        [SerializeField] private float topBarCoinPillMinWidth = 4.9f;
        [SerializeField] private float heartCountFontSize = 8.7f;

        [Header("Side buttons (Modules 40, 43 and 48)")]
        [SerializeField] private float sidePillHeight = 0.95f;
        [SerializeField] private float sidePillMinWidth = 2.83f;
        [SerializeField] private float sidePillFontSize = 6.67f;
        [SerializeField] private float sidePillDrop = 0f;
        [SerializeField] private float badgeFontSize = 5.7f;
        [SerializeField] private float devButtonDiameter = 1.9f;
        [SerializeField] private float devFontSize = 5f;

        [Header("Tab bar (Modules 40, 43 and 48)")]
        [SerializeField] private float tabSelectedWidth = 5.3f;
        [SerializeField] private float tabSelectedHeight = 3.2f;
        [SerializeField] private Color tabBarFillColor = new Color32(0x0E, 0x10, 0x28, 0xFF);
        [SerializeField] private float tabStripHeight = 2.1f;
        [SerializeField] private float tabSelectedLowerReach = 0.2533f;
        [SerializeField] private float tabBottomMargin = 0.4f;

        [Header("Map Play button and glow (Module 43)")]
        [SerializeField] private Vector2 playButtonSize = new Vector2(8f, 2.77f);
        [SerializeField] private float playIconClearance = 0.33f;
        [SerializeField] private float playButtonLip = 0.3f;
        [SerializeField] private float playButtonFontSize = 15f;
        [SerializeField] private float currentNodeRestGap = 0.6f;
        [SerializeField] private float nodeGlowSize = 7.25f;
        [SerializeField] private Color nodeGlowColor = new Color(1f, 1f, 1f, 0.75f);

        [Header("Kit buttons, cards, bars and rows (Module 41)")]
        [SerializeField] private float kitButtonFontSize = 8.67f;
        [SerializeField] private float kitButtonPadding = 0.55f;
        [SerializeField] private float kitButtonLabelLift = 0f;
        [SerializeField] private float kitButtonIconSize = 1.1f;
        [SerializeField] private float kitButtonIconGap = 0.3f;
        [SerializeField] private float cardMargin = 0.4f;
        [SerializeField] private float cardPadding = 0.3f;
        [SerializeField] private float barFillInsetFraction = 0.12f;
        [SerializeField] private float sliderBarHeight = 0.8f;

        [Header("Dialog follow-up (Module 41)")]
        [SerializeField] private float confirmGap = 0.6f;
        [SerializeField] private float lossRowIconSize = 2.2f;
        [SerializeField] private float lossAmountFontSize = 9f;
        [SerializeField] private float lossCaptionFontSize = 6.33f;
        [SerializeField] private float lossCaptionGap = 0.15f;
        [SerializeField] private float lossRowGap = 0.4f;
        [SerializeField] private float lossPairGap = 0.3f;
        [SerializeField] private Vector2 soundSwitchSize = new Vector2(2.6f, 0.9f);
        [SerializeField] private float eventCardRewardIconSize = 0.9f;
        [SerializeField] private float eventCardRewardFontSize = 6.33f;
        [SerializeField] private float eventCardGainFontSize = 6.33f;
        [SerializeField] private float eventCardRewardGap = 0.3f;
        [SerializeField] private float eventCardRewardIconGap = 0.1f;

        [Header("Dialog review fixes (Module 41)")]
        [SerializeField] private float dialogStackGap = 0.6f;
        [SerializeField] private float introTitleFontSize = 9.33f;
        [SerializeField] private float introArtFill = 0.9f;
        [SerializeField] private float streakRewardFontSize = 6.5f;
        [SerializeField] private float eventCardTitleFontSize = 6.33f;
        [SerializeField] private float eventCardGoalFontSize = 6.33f;
        [SerializeField] private float eventCardGoalWidth = 3.2f;
        [SerializeField] private float eventCardNoteFontSize = 6.33f;
        [SerializeField] private float creditsFontSize = 5.33f;
        [SerializeField] private float creditsPageLabelWidth = 2.6f;
        [SerializeField] private float creditsPageGap = 0.4f;

        [Header("Level screen on the toy kit (Modules 42 and 44)")]
        [SerializeField] private float levelTitleFontSize = 10f;
        [SerializeField] private float boosterCountFontSize = 5.3f;
        [SerializeField] private float boosterPlusIconFraction = 0.6f;
        [SerializeField] private float boosterLockIconSize = 0.6f;
        [SerializeField] private float boosterLockFontSize = 5f;

        [Header("Level top, Slots and booster row (Module 44, D79)")]
        [SerializeField] private float pauseFaceWidth = 1.867f;
        [SerializeField] private Vector2 pauseFaceCenter = new Vector2(-7.2f, 14.3f);
        [SerializeField] private Vector2 titlePlateCenter = new Vector2(0f, 14.3f);
        [SerializeField] private float titlePlateFaceHeight = 1.467f;
        [SerializeField] private float titlePlateMinWidth = 6f;
        [SerializeField] private float titlePlatePadding = 0.5f;
        [SerializeField] private float titleLabelLift = 0f;
        [SerializeField] private float slotWellCornerRadius = 0.5f;
        [SerializeField] private float slotWarnFillAlpha = 0.6f;
        [SerializeField] private float boosterDiscPitch = 4f;
        [SerializeField] private float boosterDiscFaceSize = 2.4f;
        [SerializeField] private Vector2 boosterIconBox = new Vector2(1.867f, 1.667f);
        [SerializeField] private float boosterIconLift = 0.1f;
        [SerializeField] private float boosterBadgeFaceHeight = 0.767f;
        [SerializeField] private float boosterBadgeMinWidth = 0.933f;
        [SerializeField] private float boosterBadgeDigitWidth = 0.4f;
        [SerializeField] private Vector2 boosterBadgeCenterOffset = new Vector2(0.833f, -0.833f);
        [SerializeField] private Vector2 boosterLockOffset = new Vector2(0.7f, 0.767f);
        [SerializeField] private float boosterLockLabelDrop = 1.333f;
        [SerializeField] private Color boosterLockedIconTint = new Color32(0x90, 0x94, 0xB8, 0xFF);
        [SerializeField] private float boosterLockedIconAlpha = 0.5f;
        [SerializeField] private Color boosterDiscOffTint = new Color32(0xB4, 0xB4, 0xC8, 0xFF);
        [SerializeField] private Color boosterBandColor = new Color32(0x16, 0x14, 0x3E, 0xFF);
        [SerializeField] private Color boosterBandEdgeColor = new Color32(0x46, 0x48, 0xAA, 0xFF);
        [SerializeField] private float boosterBandEdgeHeight = 0.083f;
        [SerializeField] private float boosterSafeMargin = 0.1f;

        [Header("Shop and coin-pack card on the kit (Module 42)")]
        [SerializeField] private int shopColumns = 2;
        [SerializeField] private float shopGap = 0.4f;
        [SerializeField] private float shopCardGap = 0.4f;
        [SerializeField] private float shopPartGap = 0.15f;
        [SerializeField] private float shopArtFill = 0.92f;
        [SerializeField] private float shopAmountFontSize = 6.33f;
        [SerializeField] private float shopCoinIconSize = 1f;
        [SerializeField] private float shopCoinIconGap = 0.15f;
        [SerializeField] private float shopPriceButtonHeight = 1.5f;
        [SerializeField] private float shopPriceFontSize = 5.67f;
        [SerializeField] private Vector2 shopTagSize = new Vector2(3.4f, 0.9f);
        [SerializeField] private float shopTagFontSize = 5.67f;
        [SerializeField] private float shopNoteFontSize = 5.67f;
        [SerializeField] private string[] coinPackPrices = { "$0.99", "$4.99", "$9.99", "$19.99", "$39.99", "$79.99" };
        [SerializeField] private float coinCardRowHeight = 3.2f;
        [SerializeField] private float coinCardRowGap = 0.9f;
        [SerializeField] private float coinCardPriceWidth = 3.6f;
        [SerializeField] private float shopRowGap = 0.9f;

        [Header("Leaderboard on the kit (Module 42)")]
        [SerializeField] private float leaderboardMedalHeightFraction = 0.9f;
        [SerializeField] private float medalFaceCenterY = 0.34f;
        [SerializeField] private float medalNumberFontSize = 6.33f;

        [Header("Dialogs on the toy kit (Module 45, D80)")]
        [SerializeField] private float dialogPanelScale = 1f;
        [SerializeField] private Vector2 dialogPadding = new Vector2(0.6f, 0.6f);
        [SerializeField] private Color dialogPanelFaceColor = new Color32(0x56, 0xB0, 0xFF, 0xFF);
        [SerializeField] private float dialogTitleFaceHeight = 1.467f;
        [SerializeField] private float dialogTitleDrop = 0f;
        [SerializeField] private float dialogTitleMinWidth = 6f;
        [SerializeField] private float dialogTitleMaxWidth = 11f;
        [SerializeField] private float dialogTitlePadding = 0.5f;
        [SerializeField] private float dialogTitleSideGap = 0.3f;
        [SerializeField] private float dialogTitleFontSize = 10f;
        [SerializeField] private float dialogTitleLift = 0f;
        [SerializeField] private float closeFaceWidth = 1.467f;
        [SerializeField] private Vector2 closeFaceOffset = new Vector2(-0.3f, -0.25f);
        [SerializeField] private Vector2 dialogButtonSize = new Vector2(5.6f, 2.133f);
        [SerializeField] private Vector2 wideButtonSize = new Vector2(10f, 2.133f);
        [SerializeField] private float cardPartScale = 1f;
        [SerializeField] private Color cardTextColor = new Color32(0x16, 0x1C, 0x3A, 0xFF);
        [SerializeField] private Color cardIconColor = new Color32(0x16, 0x1C, 0x3A, 0xFF);
        [SerializeField] private float rowIconSize = 1f;
        [SerializeField] private float sliderKnobFaceSize = 1.067f;

        [Header("Dialog lips and text sizes (Module 45 follow-up)")]
        [SerializeField] private float dialogTitleLip = 0.167f;
        [SerializeField] private float dialogPanelLip = 0.233f;
        [SerializeField] private float cardLip = 0.1f;
        [SerializeField] private float minHeadlineFontSize = 9.33f;
        [SerializeField] private float minPanelLineFontSize = 6.67f;
        [SerializeField] private float minCardTextFontSize = 6.33f;
        [SerializeField] private float minNoteFontSize = 5.67f;
        [SerializeField] private float panelHeadlineFontSize = 9.33f;
        [SerializeField] private float panelLineFontSize = 6.67f;
        [SerializeField] private float cardTextFontSize = 6.33f;
        [SerializeField] private float dialogNoteFontSize = 5.67f;
        [SerializeField] private float panelTextOutlineWidth = 0.36f;
        [SerializeField] private Color panelTextOutlineColor = new Color32(0x16, 0x1C, 0x3A, 0xFF);
        [SerializeField] private Vector2 panelTextDropOffset = new Vector2(0f, -0.9f);
        [SerializeField] private float panelTextDropDilate = 0.36f;
        [SerializeField] private float panelTextDropSoftness = 0f;
        [SerializeField] private Color panelTextDropColor = new Color32(0x16, 0x1C, 0x3A, 0xFF);

        [Header("Pages on the toy kit (Module 46, D81)")]
        [SerializeField] private float minListRowHeight = 2.5f;
        [SerializeField] private float leaderboardRowFaceHeight = 2.5f;
        [SerializeField] private float leaderboardRowGap = 0.25f;
        [SerializeField] private float leaderboardRowPadding = 0.4f;
        [SerializeField] private float leaderboardRankWidth = 1.6f;
        [SerializeField] private float leaderboardColumnGap = 0.3f;
        [SerializeField] private float leaderboardLevelsWidth = 3.4f;
        [SerializeField] private float avatarDiscFaceSize = 2f;
        [SerializeField] private Vector2 avatarDiscOffset = Vector2.zero;
        [SerializeField] private float dailyClaimedAlpha = 0.45f;
        [SerializeField] private float dailyMinRewardIconSize = 0.75f;
        [SerializeField] private float dailySingleRewardIconSize = 2f;
        [SerializeField] private float streakRewardIconSize = 1.85f;

        [Header("Profile and avatars (Module 47, D82)")]
        [SerializeField] private float avatarPictureMargin = 0.08f;
        [SerializeField] private float profileDialogWidth = 16f;
        [SerializeField] private float profileAvatarSize = 4f;
        [SerializeField] private float profileNameFontSize = 9.33f;
        [SerializeField] private float profileNameGap = 0.6f;
        [SerializeField] private Vector2 profileEditButtonSize = new Vector2(3.6f, 2.133f);
        [SerializeField] private int pickerColumns = 4;
        [SerializeField] private float pickerAvatarSize = 2.4f;
        [SerializeField] private Vector2 pickerGap = new Vector2(0.5f, 0.5f);
        [SerializeField] private float pickerMarkPadding = 0.2f;
        [SerializeField] private float profileStatCardHeight = 3f;
        [SerializeField] private float profileStatValueFontSize = 9.33f;

        [Header("Name dialog (Module 47 third follow-up)")]
        [SerializeField] private float nameDialogWidth = 14f;
        [SerializeField] private float nameFieldHeight = 2.4f;
        [SerializeField] private float nameFieldFontSize = 7.6f;
        [SerializeField] private float nameFieldPadding = 0.4f;
        [SerializeField] private float nameCaretWidth = 0.1f;
        [SerializeField] private float nameCaretHeightFraction = 0.8f;
        [SerializeField] private float nameCaretGap = 0.06f;
        [SerializeField] private float nameCaretBlinkSeconds = 0.5f;
        [SerializeField] private Color nameCaretColor = new Color32(0x16, 0x1C, 0x3A, 0xFF);
        [SerializeField] private float dialogButtonGap = 0.6f;

        [Header("Name dialog over a phone keyboard (Module 50 device fixes)")]
        [SerializeField] private float nameKeyboardTopGap = 1f;
        [SerializeField] private float nameKeyboardFreeShare = 0.5f;

        [Header("Level Select and free play (Module 50)")]
        [SerializeField] private Vector2 levelSelectPanelSize = new Vector2(16f, 21f);
        [SerializeField] private int levelSelectColumns = 5;
        [SerializeField] private float levelSelectNodeScale = 0.6f;
        [SerializeField] private float levelSelectColumnPitch = 2.9f;
        [SerializeField] private float levelSelectRowPitch = 2.9f;
        [SerializeField] private float levelSelectGlowSize = 4.6f;
        [SerializeField] private float levelSelectCheckSize = 1.1f;
        [SerializeField] private Vector2 levelSelectCheckOffset = new Vector2(1.15f, 1.05f);
        [SerializeField] private float freePlayTagFontSize = 5f;
        [SerializeField] private float freePlayTagGap = 0.25f;
        [SerializeField] private float freePlayTagMaxWidth = 3.2f;
        [SerializeField] private float freePlayTagPillHeight = 0.9f;

        /// <summary>The Level Select dialog's size (Module 50): the blue toy panel with its title plate and close.</summary>
        public Vector2 LevelSelectPanelSize => levelSelectPanelSize;

        /// <summary>Columns of the Level Select grid.</summary>
        public int LevelSelectColumns => levelSelectColumns;

        /// <summary>A Level Select node's scale against a map node (<see cref="NodeSize"/> wide at 1).</summary>
        public float LevelSelectNodeScale => levelSelectNodeScale;

        /// <summary>The distance between two Level Select column centres, in the dialog.</summary>
        public float LevelSelectColumnPitch => levelSelectColumnPitch;

        /// <summary>The distance between two Level Select row centres, in the dialog.</summary>
        public float LevelSelectRowPitch => levelSelectRowPitch;

        /// <summary>The glow behind the current Level Select node, in map node units (before <see cref="LevelSelectNodeScale"/>).</summary>
        public float LevelSelectGlowSize => levelSelectGlowSize;

        /// <summary>The longer side of a won node's check, in map node units (it sits beside the number).</summary>
        public float LevelSelectCheckSize => levelSelectCheckSize;

        /// <summary>The check's centre from the node's centre, in map node units (the node's top right).</summary>
        public Vector2 LevelSelectCheckOffset => levelSelectCheckOffset;

        /// <summary>
        /// How far a Level Select row reaches above its node centres, in the dialog: the node's face or the glow, whichever
        /// is taller, scaled.
        /// </summary>
        public float LevelSelectRowAbove => Mathf.Max(nodeFaceHeight, levelSelectGlowSize) / 2f * levelSelectNodeScale;

        /// <summary>How far a Level Select row reaches below its node centres: the tier plate's bottom, the face or the glow, scaled.</summary>
        public float LevelSelectRowBelow =>
            Mathf.Max(Mathf.Max(nodeFaceHeight, levelSelectGlowSize) / 2f, nodeLabelDrop + nodeLabelPillHeight / 2f) * levelSelectNodeScale;

        /// <summary>A Level Select node's widest part (its face or the glow), in the dialog.</summary>
        public float LevelSelectNodeReachWidth => Mathf.Max(nodeSize, levelSelectGlowSize) * levelSelectNodeScale;

        /// <summary>The Level Select list area (Module 50): under the note, inside the panel face's padding, as the Leaderboard's.</summary>
        public Rect LevelSelectListArea => LeaderboardRowLayout.ListArea(levelSelectPanelSize, dialogPadding, DialogTitleStackDrop, dialogTitleFaceHeight,
            dialogStackGap, UiLayout.LineHeight(dialogNoteFontSize));

        /// <summary>The Level Select note's centre (Module 50), as the Leaderboard's "Demo".</summary>
        public float LevelSelectNoteY => LeaderboardRowLayout.DemoCenterY(levelSelectPanelSize, DialogTitleStackDrop, dialogTitleFaceHeight, dialogStackGap,
            UiLayout.LineHeight(dialogNoteFontSize));

        /// <summary>Font size of the level screen's "Free play" tag (Module 50).</summary>
        public float FreePlayTagFontSize => freePlayTagFontSize;

        /// <summary>The gap between the title plate's right edge and the "Free play" tag.</summary>
        public float FreePlayTagGap => freePlayTagGap;

        /// <summary>The widest the "Free play" tag's plate grows (a longer word shrinks), so it stays clear of the Dev button.</summary>
        public float FreePlayTagMaxWidth => freePlayTagMaxWidth;

        /// <summary>Height of the "Free play" tag's navy plate.</summary>
        public float FreePlayTagPillHeight => freePlayTagPillHeight;

        /// <summary>The sizes the "Your name" dialog is laid out with (Module 47 third follow-up; <see cref="NameEditLayout"/>).</summary>
        public NameEditSizes NameEditSizes => new NameEditSizes(nameDialogWidth, dialogPadding, DialogTitleStackDrop, dialogTitleFaceHeight, dialogStackGap,
            nameFieldHeight, cardLip, dialogButtonSize, dialogButtonGap);

        /// <summary>Font size of the name being typed on its cream card (navy cream text).</summary>
        public float NameFieldFontSize => nameFieldFontSize;

        /// <summary>Space inside the name card at its left and right ends; the name and the caret stay inside it.</summary>
        public float NameFieldPadding => nameFieldPadding;

        /// <summary>Width of the caret bar.</summary>
        public float NameCaretWidth => nameCaretWidth;

        /// <summary>The caret's height as a share of the name's line height.</summary>
        public float NameCaretHeightFraction => nameCaretHeightFraction;

        /// <summary>Space between the last character and the caret.</summary>
        public float NameCaretGap => nameCaretGap;

        /// <summary>How long the caret stays on, then off, while nothing is typed.</summary>
        public float NameCaretBlinkSeconds => nameCaretBlinkSeconds;

        /// <summary>The caret's colour (navy, as the text on cream).</summary>
        public Color NameCaretColor => nameCaretColor;

        /// <summary>
        /// Module 50 device fixes: while the phone keyboard is open, the name dialog's panel top sits this far below the
        /// safe top (its title plate and close button reach above the panel into this gap).
        /// </summary>
        public float NameKeyboardTopGap => nameKeyboardTopGap;

        /// <summary>
        /// The share of the 9:16 reference height a phone keyboard leaves free at the top; the gap and the whole name dialog
        /// must fit in it, so the typed name, Save and Cancel stay above the keyboard.
        /// </summary>
        public float NameKeyboardFreeShare => nameKeyboardFreeShare;

        /// <summary>
        /// The share of an avatar disc's face kept clear around the picture on each side (Module 47): every avatar, on the
        /// top bar, the profile, the picker and the Leaderboard, is fitted inside the face less this margin.
        /// </summary>
        public float AvatarPictureMargin => avatarPictureMargin;

        /// <summary>Face side of the top bar's avatar button (Module 47: 128 px; Module 48: 140 px); its face is the tap area.</summary>
        public float TopBarAvatarSize => topBarAvatarSize;

        /// <summary>The narrowest the heart pill may be (Module 47), checked by Validate on the reference column.</summary>
        public float TopBarHeartPillMinWidth => topBarHeartPillMinWidth;

        /// <summary>The narrowest the coin pill may be (Module 47), checked by Validate on the reference column.</summary>
        public float TopBarCoinPillMinWidth => topBarCoinPillMinWidth;

        /// <summary>The sizes the Profile dialog is laid out with (Module 47; <see cref="ProfileLayout"/>).</summary>
        public ProfileSizes ProfileSizes => new ProfileSizes(profileDialogWidth, dialogPadding, DialogTitleStackDrop, dialogTitleFaceHeight, dialogStackGap,
            profileAvatarSize, UiLayout.LineHeight(profileNameFontSize), profileEditButtonSize, profileNameGap, pickerColumns, pickerAvatarSize, pickerGap,
            pickerMarkPadding, cardLip, profileStatCardHeight);

        /// <summary>Font size of the name on the Profile dialog: a white headline on the panel.</summary>
        public float ProfileNameFontSize => profileNameFontSize;

        /// <summary>Font size of a stat's number on its cream card (navy).</summary>
        public float ProfileStatValueFontSize => profileStatValueFontSize;

        /// <summary>The shortest a list row's card face may be (ART-STYLE section 5: 150 px), checked by Validate (Module 46).</summary>
        public float MinListRowHeight => minListRowHeight;

        /// <summary>Height of a Leaderboard row's card face (Module 46, D81): at least <see cref="MinListRowHeight"/>.</summary>
        public float LeaderboardRowFaceHeight => leaderboardRowFaceHeight;

        /// <summary>The visible gap between two Leaderboard cards; each card's lip is reserved above it.</summary>
        public float LeaderboardRowGap => leaderboardRowGap;

        /// <summary>The distance between two Leaderboard row centres: face, lip and gap.</summary>
        public float LeaderboardRowPitch => LeaderboardRowLayout.Pitch(leaderboardRowFaceHeight, cardLip, leaderboardRowGap);

        /// <summary>A Leaderboard row's parts' sizes (Module 46): padding, rank column, gaps, avatar, levels width, line.</summary>
        public LeaderboardRowSizes LeaderboardRowSizes => new LeaderboardRowSizes(leaderboardRowPadding, leaderboardRankWidth, leaderboardColumnGap,
            avatarDiscFaceSize, avatarDiscOffset, leaderboardLevelsWidth, UiLayout.LineHeight(leaderboardFontSize));

        /// <summary>The Leaderboard panel's list area (Module 46): under the "Demo" note, inside the face's padding.</summary>
        public Rect LeaderboardListArea => LeaderboardRowLayout.ListArea(UiLayout.ShopSize, dialogPadding, DialogTitleStackDrop, dialogTitleFaceHeight,
            dialogStackGap, UiLayout.LineHeight(dialogNoteFontSize));

        /// <summary>The "Demo" note's centre on the Leaderboard panel (Module 46).</summary>
        public float LeaderboardDemoY => LeaderboardRowLayout.DemoCenterY(UiLayout.ShopSize, DialogTitleStackDrop, dialogTitleFaceHeight, dialogStackGap,
            UiLayout.LineHeight(dialogNoteFontSize));

        /// <summary>The Leaderboard avatar disc's face side (Module 46; Module 47: 120 px, so the avatar reads at row size).</summary>
        public float AvatarDiscFaceSize => avatarDiscFaceSize;

        /// <summary>The alpha of a claimed Daily day's card and rewards (Module 46; its check stays opaque).</summary>
        public float DailyClaimedAlpha => dailyClaimedAlpha;

        /// <summary>
        /// The icon side on a Daily day with one reward (Module 46 second follow-up, 120 px), above its 38 px amount; days
        /// with more rewards keep <see cref="DailyRewardIconSize"/> as their largest. Validate checks it fits the box.
        /// </summary>
        public float DailySingleRewardIconSize => dailySingleRewardIconSize;

        /// <summary>
        /// The largest icon side on a Daily day with <paramref name="rewardCount"/> rewards: the single-reward size for one,
        /// <see cref="DailyRewardIconSize"/> otherwise (Day 7 keeps its layout).
        /// </summary>
        public float DailyMaxIconSideFor(int rewardCount) => rewardCount == 1 ? dailySingleRewardIconSize : dailyRewardIconSize;

        /// <summary>
        /// A Win Streak chest row's reward icon side (Module 46 second follow-up, 111 px), its amount at
        /// <see cref="StreakRewardFontSize"/> under it; Validate checks both fit the chest card's face.
        /// </summary>
        public float StreakRewardIconSize => streakRewardIconSize;

        /// <summary>
        /// The title plate's lip under its face (10 px as drawn, Module 45 follow-up): content-sized dialogs start their
        /// first part one gap under the lip, as buttons keep one gap under theirs, so every visible gap is the same.
        /// </summary>
        public float DialogTitleLip => dialogTitleLip;

        /// <summary>A cream card's lip under its face (6 px as drawn); a card in a stack reserves it under its face.</summary>
        public float CardLip => cardLip;

        /// <summary>
        /// The title plate's drop as the stacks take it (Module 45 follow-up): its face's drop plus its lip, so the
        /// first part starts one gap under the plate's drawn bottom. The plate itself is placed by
        /// <see cref="DialogTitleDrop"/>.
        /// </summary>
        public float DialogTitleStackDrop => dialogTitleDrop + dialogTitleLip;

        /// <summary>Smallest headline on a dialog panel ("Completed!", "Defeated", intro names, "x3"): 56 px.</summary>
        public float MinHeadlineFontSize => minHeadlineFontSize;

        /// <summary>Smallest line on a dialog panel in the panel text style: 40 px.</summary>
        public float MinPanelLineFontSize => minPanelLineFontSize;

        /// <summary>Smallest caption or value on a cream card: 38 px.</summary>
        public float MinCardTextFontSize => minCardTextFontSize;

        /// <summary>Smallest note ("You have 500", the version line, the page label): 34 px.</summary>
        public float MinNoteFontSize => minNoteFontSize;

        /// <summary>A headline on a dialog panel ("Defeated", "x3"), in the panel text style.</summary>
        public float PanelHeadlineFontSize => panelHeadlineFontSize;

        /// <summary>A line on a dialog panel, in the panel text style; it wraps when it does not fit.</summary>
        public float PanelLineFontSize => panelLineFontSize;

        /// <summary>A caption or value on a cream card (timer label, booster name and line, the continue's reason).</summary>
        public float CardTextFontSize => cardTextFontSize;

        /// <summary>A small note on a dialog panel ("You have 500", the version line, the page label, the demo note).</summary>
        public float DialogNoteFontSize => dialogNoteFontSize;

        /// <summary>The panel text style's outline width (TMP units, thicker than the display font's own).</summary>
        public float PanelTextOutlineWidth => panelTextOutlineWidth;

        /// <summary>The panel text style's outline colour: navy.</summary>
        public Color PanelTextOutlineColor => panelTextOutlineColor;

        /// <summary>The panel text style's drop under the text (TMP underlay offset).</summary>
        public Vector2 PanelTextDropOffset => panelTextDropOffset;

        /// <summary>The drop's dilate (TMP underlay dilate).</summary>
        public float PanelTextDropDilate => panelTextDropDilate;

        /// <summary>The drop's softness (0: a hard toy drop).</summary>
        public float PanelTextDropSoftness => panelTextDropSoftness;

        /// <summary>The drop's colour: navy.</summary>
        public Color PanelTextDropColor => panelTextDropColor;

        /// <summary>
        /// The scale the dialog panels are drawn at (Module 45): 1 keeps their corners, outline, lip and lower tone band at
        /// their drawn pixels at the capture size; only the plain middle stretches both ways.
        /// </summary>
        public float DialogPanelScale => dialogPanelScale;

        /// <summary>
        /// Room between the panel face's edge and a dialog's content (Module 45): at the sides (x) and at the bottom (y).
        /// A dialog's size is the panel's face; cards and stacks are measured inside this padding.
        /// </summary>
        public Vector2 DialogPadding => dialogPadding;

        /// <summary>The blue panel's face colour (toy_panel_blue's upper tone), for the covers of the Pixel Pass list.</summary>
        public Color DialogPanelFaceColor => dialogPanelFaceColor;

        /// <summary>Height of the title plate's face on a dialog (88 px, as drawn).</summary>
        public float DialogTitleFaceHeight => dialogTitleFaceHeight;

        /// <summary>How far the title plate's face centre sits below the panel face's top edge (0: on the edge, as in the draft).</summary>
        public float DialogTitleDrop => dialogTitleDrop;

        /// <summary>The plate's narrowest face (360 px, as drawn); a longer title widens it through its slice.</summary>
        public float DialogTitleMinWidth => dialogTitleMinWidth;

        /// <summary>The widest a title plate's face gets.</summary>
        public float DialogTitleMaxWidth => dialogTitleMaxWidth;

        /// <summary>Room on each side of the title inside the plate's face.</summary>
        public float DialogTitlePadding => dialogTitlePadding;

        /// <summary>Least gap between the title plate's face and the close button's face.</summary>
        public float DialogTitleSideGap => dialogTitleSideGap;

        /// <summary>Font size of a dialog title (60 px), in the display font; a title too long for the widest plate shrinks.</summary>
        public float DialogTitleFontSize => dialogTitleFontSize;

        /// <summary>How far the title sits above the plate face's centre.</summary>
        public float DialogTitleLift => dialogTitleLift;

        /// <summary>Width of the close button's face (88 px); its height follows the drawing.</summary>
        public float CloseFaceWidth => closeFaceWidth;

        /// <summary>The close face's centre from the panel face's top right corner (it straddles the corner).</summary>
        public Vector2 CloseFaceOffset => closeFaceOffset;

        /// <summary>A dialog's main buttons: widths as before, the toy face 128 px high (Module 45).</summary>
        public Vector2 DialogButtonSize => dialogButtonSize;

        /// <summary>A wide button that spans a panel row (Resume, Restart, the continue): the toy face 128 px high.</summary>
        public Vector2 WideButtonSize => wideButtonSize;

        /// <summary>The scale the cream card is drawn at (1: corners and outline as drawn); sliced both ways.</summary>
        public float CardPartScale => cardPartScale;

        /// <summary>Text on a cream card: navy (D80).</summary>
        public Color CardTextColor => cardTextColor;

        /// <summary>The tint of an icon shown on a cream card that is white as drawn (the settings rows): navy (D80).</summary>
        public Color CardIconColor => cardIconColor;

        /// <summary>Side of a settings row's icon on the cream card (60 px).</summary>
        public float RowIconSize => rowIconSize;

        /// <summary>Width of the toy knob's face on a slider and the Sound switch (64 px).</summary>
        public float SliderKnobFaceSize => sliderKnobFaceSize;

        /// <summary>How far the title plate reaches below the panel's top edge: where a dialog's content may start.</summary>
        public float DialogTitleReach => dialogTitleDrop + dialogTitleFaceHeight / 2f;

        /// <summary>Font size of the level screen's "Level N" in the display font (Module 44: 60 px, white on every tier).</summary>
        public float LevelTitleFontSize => levelTitleFontSize;

        /// <summary>Font size of a booster's count on its badge, in the display font.</summary>
        public float BoosterCountFontSize => boosterCountFontSize;

        /// <summary>The "+" icon's side as a fraction of the green badge's face height.</summary>
        public float BoosterPlusIconFraction => boosterPlusIconFraction;

        /// <summary>Width of the toy pause button's face (Module 44: 112 px); its height follows the drawing.</summary>
        public float PauseFaceWidth => pauseFaceWidth;

        /// <summary>Centre of the pause button's face on a 9:16 screen; it moves with the title row (Module 44: the draft's place).</summary>
        public Vector2 PauseFaceCenter => pauseFaceCenter;

        /// <summary>Centre of the title plate's face on a 9:16 screen; it moves with the title row.</summary>
        public Vector2 TitlePlateCenter => titlePlateCenter;

        /// <summary>Height of the title plate's face (88 px); the plate's height is always the drawn one.</summary>
        public float TitlePlateFaceHeight => titlePlateFaceHeight;

        /// <summary>The title plate's narrowest face (360 px); a longer "Level N" widens it through its slice.</summary>
        public float TitlePlateMinWidth => titlePlateMinWidth;

        /// <summary>Room on each side of "Level N" inside the plate's face.</summary>
        public float TitlePlatePadding => titlePlatePadding;

        /// <summary>How far "Level N" sits above the plate face's centre.</summary>
        public float TitleLabelLift => titleLabelLift;

        /// <summary>Corner radius of a Slot well's face (toy_slot: 30 px), for the Slots-full warning drawn over it.</summary>
        public float SlotWellCornerRadius => slotWellCornerRadius;

        /// <summary>Strongest alpha of the Slots-full warning's red over a well, at the top of its pulse.</summary>
        public float SlotWarnFillAlpha => slotWarnFillAlpha;

        /// <summary>
        /// Least margin between the lowest part of the booster row ("Lv N" under a locked disc) and the bottom safe edge
        /// (D61): the discs' top sits on the strip top, so this holds on 9:16 (checked by <see cref="Validate"/>) and grows
        /// on taller screens.
        /// </summary>
        public float BoosterSafeMargin => boosterSafeMargin;

        /// <summary>The tint that greys a locked booster's own icon (D79 as updated; no new art).</summary>
        public Color BoosterLockedIconTint => boosterLockedIconTint;

        /// <summary>The alpha a locked booster's greyed icon is drawn at over its opaque disc, so it reads pale (third follow-up).</summary>
        public float BoosterLockedIconAlpha => boosterLockedIconAlpha;

        /// <summary>
        /// The multiply that darkens a locked or disabled booster's disc (third follow-up): the disc stays opaque, so the
        /// Queue never shows through it.
        /// </summary>
        public Color BoosterDiscOffTint => boosterDiscOffTint;

        /// <summary>The dark band behind the booster row, from the discs' centre line to the screen bottom.</summary>
        public Color BoosterBandColor => boosterBandColor;

        /// <summary>The band's thin light top edge.</summary>
        public Color BoosterBandEdgeColor => boosterBandEdgeColor;

        /// <summary>The booster row's sizes (Module 44, D79 as updated).</summary>
        public BoosterRowSizes BoosterRow => new BoosterRowSizes(boosterDiscPitch, boosterDiscFaceSize, boosterIconBox, boosterIconLift,
            boosterBadgeFaceHeight, boosterBadgeMinWidth, boosterBadgeDigitWidth, boosterBadgeCenterOffset, boosterLockIconSize, boosterLockOffset,
            boosterLockLabelDrop, boosterLockFontSize * BoosterButtonLayout.EmPerFontSize, boosterBandEdgeHeight);

        /// <summary>Side of a locked booster's small Lock at the disc's upper right.</summary>
        public float BoosterLockIconSize => boosterLockIconSize;

        /// <summary>Font size of a locked booster's "Lv N", in the display font.</summary>
        public float BoosterLockFontSize => boosterLockFontSize;

        /// <summary>Columns of the Shop's pack grid.</summary>
        public int ShopColumns => shopColumns;

        /// <summary>Gap between the Shop's ribbon, grid, note line and the frame's bottom.</summary>
        public float ShopGap => shopGap;

        /// <summary>Gap between two pack cards side by side.</summary>
        public float ShopCardGap => shopCardGap;

        /// <summary>
        /// Gap between two rows of pack cards (Module 42 follow-up): more than half a tag's height, so a tag on a card's
        /// top edge keeps clear of the card above.
        /// </summary>
        public float ShopRowGap => shopRowGap;

        /// <summary>Gap between a pack's parts (picture, amount, price) inside its card or row.</summary>
        public float ShopPartGap => shopPartGap;

        /// <summary>How much of its box a pack's picture fills, its aspect kept (0 to 1).</summary>
        public float ShopArtFill => shopArtFill;

        /// <summary>Font size of a pack's amount, in the display font; it shrinks to its room.</summary>
        public float ShopAmountFontSize => shopAmountFontSize;

        /// <summary>Side of the coin before a pack's amount.</summary>
        public float ShopCoinIconSize => shopCoinIconSize;

        /// <summary>Gap between that coin and the amount.</summary>
        public float ShopCoinIconGap => shopCoinIconGap;

        /// <summary>Height of a pack's orange price button.</summary>
        public float ShopPriceButtonHeight => shopPriceButtonHeight;

        /// <summary>Font size of the price on it; it shrinks to its room.</summary>
        public float ShopPriceFontSize => shopPriceFontSize;

        /// <summary>Size of the "Popular" and "Best" tags on a card's top edge.</summary>
        public Vector2 ShopTagSize => shopTagSize;

        /// <summary>Font size of a tag's word, in the display font.</summary>
        public float ShopTagFontSize => shopTagFontSize;

        /// <summary>Font size of the note line ("Prices are for demo only...") in the body font.</summary>
        public float ShopNoteFontSize => shopNoteFontSize;

        /// <summary>Height of a coin-pack card row.</summary>
        public float CoinCardRowHeight => coinCardRowHeight;

        /// <summary>
        /// Gap above each of the coin-pack card's rows, under the missing line and between the rows (Module 42 follow-up):
        /// more than half a tag's height, so a tag on a row's top edge keeps clear of what is above.
        /// </summary>
        public float CoinCardRowGap => coinCardRowGap;

        /// <summary>Where the coin-pack card's missing line, rows and note line sit (Module 42 follow-up).</summary>
        /// <remarks>Module 45 follow-up: the missing line in the panel line size, the demo note in the note size.</remarks>
        public CoinCardPlaces CoinCardStack(int rowCount) => ShopLayout.CoinCardStack(UiLayout.CoinCardSize, dialogPadding, DialogTitleStackDrop,
            dialogTitleFaceHeight, dialogStackGap, UiLayout.LineHeight(panelLineFontSize), coinCardRowHeight, coinCardRowGap, rowCount,
            UiLayout.LineHeight(dialogNoteFontSize), shopGap);

        /// <summary>Width of the price button on a coin-pack card row.</summary>
        public float CoinCardPriceWidth => coinCardPriceWidth;

        /// <summary>A leaderboard medal's height as a share of the row pitch.</summary>
        public float LeaderboardMedalHeightFraction => leaderboardMedalHeightFraction;

        /// <summary>The centre of a medal's round face, as a share of its height up from its bottom (the ribbon is on top).</summary>
        public float MedalFaceCenterY => medalFaceCenterY;

        /// <summary>Font size of the rank drawn on a medal, in the display font.</summary>
        public float MedalNumberFontSize => medalNumberFontSize;

        /// <summary>How many demo prices there are (one per coin pack, in pack order).</summary>
        public int CoinPackPriceCount => coinPackPrices?.Length ?? 0;

        /// <summary>
        /// The made-up store price shown on the coin pack at <paramref name="index"/> (D76): a display string only,
        /// nothing is charged. Empty when there is none (<see cref="ValidateCoinPacks"/> reports it).
        /// </summary>
        public string CoinPackPriceOf(int index) =>
            coinPackPrices != null && index >= 0 && index < coinPackPrices.Length && coinPackPrices[index] != null ? coinPackPrices[index] : string.Empty;

        /// <summary>The sizes a pack card or row is laid out with.</summary>
        public PackSizes PackSizes(float rowPriceWidth) => new PackSizes(cardPadding, shopPartGap, shopTagSize.y, UiLayout.LineHeight(shopAmountFontSize),
            shopPriceButtonHeight, rowPriceWidth);

        /// <summary>
        /// Whether the shop and the coin-pack card can show <paramref name="config"/>'s packs (Module 42): one demo price
        /// per pack and a kit picture for every pack. Every problem, named; empty when they fit.
        /// </summary>
        public IReadOnlyList<string> ValidateCoinPacks(MetaConfig config)
        {
            var errors = new List<string>();
            var packs = config?.CoinPacks.Count ?? 0;
            if (CoinPackPriceCount != packs)
            {
                errors.Add($"{nameof(coinPackPrices)} has {CoinPackPriceCount} prices for {packs} coin packs; give one per pack.");
            }

            for (var i = 0; i < CoinPackPriceCount; i++)
            {
                if (string.IsNullOrWhiteSpace(coinPackPrices[i]))
                {
                    errors.Add($"{nameof(coinPackPrices)}[{i}] is empty.");
                }
            }

            if (packs > UiKitSet.CoinPackArtCount)
            {
                errors.Add($"There are {packs} coin packs; the kit has pictures for {UiKitSet.CoinPackArtCount}.");
            }

            return errors;
        }

        /// <summary>Width of the Credits page label's slot ("1/2") between Back and Next.</summary>
        public float CreditsPageLabelWidth => creditsPageLabelWidth;

        /// <summary>Gap between the page label's slot and Back or Next.</summary>
        public float CreditsPageGap => creditsPageGap;

        /// <summary>The one even gap between the parts of a dialog sized to its content (intro card, settings, Win Streak).</summary>
        public float DialogStackGap => dialogStackGap;

        /// <summary>Font size of an intro card's title, the feature or booster name, in the display font.</summary>
        public float IntroTitleFontSize => introTitleFontSize;

        /// <summary>How much of its box an intro card's art fills, keeping its aspect ratio (0 to 1).</summary>
        public float IntroArtFill => introArtFill;

        /// <summary>Font size of the reward amounts in the Win Streak screen's chest rows.</summary>
        public float StreakRewardFontSize => streakRewardFontSize;

        /// <summary>Font size of an event card's title ("Win Streak").</summary>
        public float EventCardTitleFontSize => eventCardTitleFontSize;

        /// <summary>Font size of an event card's goal at the bar's end ("1/3", "Tier 2").</summary>
        public float EventCardGoalFontSize => eventCardGoalFontSize;

        /// <summary>Width of an event card's goal text box.</summary>
        public float EventCardGoalWidth => eventCardGoalWidth;

        /// <summary>Font size of an event card's note line ("Chest earned!").</summary>
        public float EventCardNoteFontSize => eventCardNoteFontSize;

        /// <summary>Font size of the Credits text (it is shown in pages).</summary>
        public float CreditsFontSize => creditsFontSize;

        /// <summary>The one gap of a confirm card between the ribbon, the card, the buttons and the frame (Module 41 follow-up).</summary>
        public float ConfirmGap => confirmGap;

        /// <summary>Side of a loss row's icon (the heart, the flame).</summary>
        public float LossRowIconSize => lossRowIconSize;

        /// <summary>Font size of a loss row's red loss ("-1").</summary>
        public float LossAmountFontSize => lossAmountFontSize;

        /// <summary>Font size of a loss row's caption ("Hearts left: 4").</summary>
        public float LossCaptionFontSize => lossCaptionFontSize;

        /// <summary>Gap between a loss row's icon and its caption.</summary>
        public float LossCaptionGap => lossCaptionGap;

        /// <summary>Gap between two loss rows.</summary>
        public float LossRowGap => lossRowGap;

        /// <summary>Gap between a loss row's icon and its red loss.</summary>
        public float LossPairGap => lossPairGap;

        /// <summary>Size of the Sound row's on/off switch (track and knob height).</summary>
        public Vector2 SoundSwitchSize => soundSwitchSize;

        /// <summary>Side of a reward's icon on an event card's note line.</summary>
        public float EventCardRewardIconSize => eventCardRewardIconSize;

        /// <summary>Font size of a reward's gain on that line ("+50").</summary>
        public float EventCardRewardFontSize => eventCardRewardFontSize;

        /// <summary>
        /// Font size of an event card's gain badge ("+2") on the cream card (Module 45 second follow-up: 38 px, was the
        /// 31 px EventCardLayout.ValueFontSize constant).
        /// </summary>
        public float EventCardGainFontSize => eventCardGainFontSize;

        /// <summary>Gap between two rewards on that line, and between the note and the first.</summary>
        public float EventCardRewardGap => eventCardRewardGap;

        /// <summary>Gap between a reward's icon and its gain.</summary>
        public float EventCardRewardIconGap => eventCardRewardIconGap;

        /// <summary>The sizes a confirm card (the loss warning) is laid out with.</summary>
        /// <remarks>Module 45: the title plate's reach and the panel's padding stand where the ribbon and the frame were.</remarks>
        public ConfirmSizes ConfirmSizes => new ConfirmSizes(confirmGap, DialogTitleStackDrop, dialogTitleFaceHeight, dialogPadding.y, dialogButtonSize.y,
            cardPadding, lossRowGap, lossRowIconSize, lossCaptionGap, lossCaptionFontSize, cardLip);

        /// <summary>Font size on a kit button; a longer label shrinks to fit.</summary>
        public float KitButtonFontSize => kitButtonFontSize;

        /// <summary>Space between a kit button's ends and its label.</summary>
        public float KitButtonPadding => kitButtonPadding;

        /// <summary>The label's and icon's offset above the button's centre (its image is centred lower, over the old shadow).</summary>
        public float KitButtonLabelLift => kitButtonLabelLift;

        /// <summary>Side of the icon left of a kit button's label.</summary>
        public float KitButtonIconSize => kitButtonIconSize;

        /// <summary>Gap between that icon and the label.</summary>
        public float KitButtonIconGap => kitButtonIconGap;

        /// <summary>Gap between the frame and a card across the dialog.</summary>
        public float CardMargin => cardMargin;

        /// <summary>Margin of a card around the picture on it.</summary>
        public float CardPadding => cardPadding;

        /// <summary>The track's rim on every side of a bar's fill, as a fraction of the bar's height.</summary>
        public float BarFillInsetFraction => barFillInsetFraction;

        /// <summary>Height of a slider's track.</summary>
        public float SliderBarHeight => sliderBarHeight;

        /// <summary>Width of a map node's face, before the current node's scale (Modules 40 and 43).</summary>
        public float NodeSize => nodeSize;

        /// <summary>
        /// Height of a node's face at <see cref="NodeSize"/> (Module 43: the toy node's face is 200 x 188 px), for the
        /// rules that keep tier plates and the Play button clear of nodes; the view takes the real face from the kit.
        /// </summary>
        public float NodeFaceHeight => nodeFaceHeight;

        /// <summary>Longer side of the check on a won node.</summary>
        public float NodeCheckSize => nodeCheckSize;

        /// <summary>Font size of a node's number.</summary>
        public float NodeNumberFontSize => nodeNumberFontSize;

        /// <summary>How far the number and check sit above the node's centre (the block's lower lip is the thicker one).</summary>
        public float NodeNumberLift => nodeNumberLift;

        /// <summary>Font size of the tier label under a node.</summary>
        public float NodeLabelFontSize => nodeLabelFontSize;

        /// <summary>Face height of the tier label's plate (Module 43: the toy plate).</summary>
        public float NodeLabelPillHeight => nodeLabelPillHeight;

        /// <summary>Distance from a node's face centre down to its tier plate's; the plate overlaps the node's lower edge.</summary>
        public float NodeLabelDrop => nodeLabelDrop;

        /// <summary>The "Hard" label on its navy plate.</summary>
        public Color HardLabelColor => hardLabelColor;

        /// <summary>The "Very Hard" label on its navy plate.</summary>
        public Color VeryHardLabelColor => veryHardLabelColor;

        /// <summary>Short path images that follow the curve from one node to the next.</summary>
        public int PathPiecesPerGap => pathPiecesPerGap;

        /// <summary>How much longer a piece is than its part of the curve.</summary>
        public float PathPieceOverlap => pathPieceOverlap;

        /// <summary>Face of the map's Play button (Module 43, D78).</summary>
        public Vector2 PlayButtonSize => playButtonSize;

        /// <summary>
        /// Clear space between the top of the selected tab's icon and the bottom of the Play button's whole drawn shape,
        /// its lip included (Module 43 follow-up).
        /// </summary>
        public float PlayIconClearance => playIconClearance;

        /// <summary>
        /// The lip under the Play button's face at <see cref="PlayButtonSize"/>: toy_kit.py's 14 px under a 128 px face.
        /// The placement and its Validate rule both use it, so they always agree.
        /// </summary>
        public float PlayButtonLip => playButtonLip;

        /// <summary>
        /// How far the Play button's face sits above the tab bar's top: the selected tab's icon top, the clearance and
        /// the lip (<see cref="MenuLayout.PlayFaceLift"/>).
        /// </summary>
        public float PlayButtonFaceLift => MenuLayout.PlayFaceLift(SelectedIconTop, playIconClearance, playButtonLip);

        // How far the selected tab's icon reaches above the tab bar's top.
        private float SelectedIconTop => TabBarLayout.SelectedIconTop(tabBarHeight, tabIconLift, tabIconSize, tabCurrentIconScale);

        /// <summary>Font size of "Play".</summary>
        public float PlayButtonFontSize => playButtonFontSize;

        /// <summary>
        /// Where the current node rests (Module 48 follow-up): its lowest point, the face or its tier plate at the largest
        /// pulse, this far above the Play button's top edge (one dialogStackGap, 36 px, by default). Passed levels go below
        /// it, into the bottom fade behind the button; the coming levels show above it.
        /// </summary>
        public float CurrentNodeRestGap => currentNodeRestGap;

        /// <summary>The largest scale the current node is drawn at: its scale at the peak of its pulse.</summary>
        public float CurrentNodeLargestScale => currentNodeScale * currentPulseScale;

        /// <summary>
        /// How far the current node reaches below its centre at its largest scale (Module 48 follow-up): the face's lower
        /// edge, or the tier plate's when <paramref name="hasTierPlate"/> (Hard and Very Hard levels).
        /// </summary>
        public float CurrentNodeReachBelow(bool hasTierPlate) =>
            MapPath.ReachBelow(nodeFaceHeight, nodeLabelDrop, nodeLabelPillHeight, CurrentNodeLargestScale, hasTierPlate);

        /// <summary>Side of the glow behind the current node, in the node's units (before the current scale).</summary>
        public float NodeGlowSize => nodeGlowSize;

        /// <summary>Tint of the glow; its alpha is the glow's strength.</summary>
        public Color NodeGlowColor => nodeGlowColor;

        /// <summary>Face height of the raised selected tab (Module 43).</summary>
        public float TabSelectedHeight => tabSelectedHeight;

        /// <summary>The solid under the tab bar on a screen with a bottom safe inset, the bar's bottom colour.</summary>
        public Color TabBarFillColor => tabBarFillColor;

        /// <summary>How far the "+" buttons' centres sit inside their pill's right end (Module 43).</summary>
        public float TopBarPlusInset => topBarPlusInset;

        /// <summary>The background's colour behind the top bar, which the map fades into.</summary>
        public Color EdgeFadeTopColor => edgeFadeTopColor;

        /// <summary>The background's colour above the tab bar.</summary>
        public Color EdgeFadeBottomColor => edgeFadeBottomColor;

        /// <summary>How far below the top bar the map is fully visible.</summary>
        public float EdgeFadeTopHeight => edgeFadeTopHeight;

        /// <summary>How far above the tab bar the map is fully visible.</summary>
        public float EdgeFadeBottomHeight => edgeFadeBottomHeight;

        /// <summary>Width of the path.</summary>
        public float PathWidth => pathWidth;

        /// <summary>Space between a small pill's ends and its text.</summary>
        public float PillTextPadding => pillTextPadding;

        /// <summary>Face height of the top bar's pills.</summary>
        public float TopBarPillHeight => topBarPillHeight;

        /// <summary>Side of the top bar's heart and coin.</summary>
        public float TopBarIconSize => topBarIconSize;

        /// <summary>Face side of the top bar's square "+" buttons.</summary>
        public float TopBarPlusSize => topBarPlusSize;

        /// <summary>The "+" mark as a fraction of its button.</summary>
        public float TopBarPlusIconFraction => topBarPlusIconFraction;

        /// <summary>Face diameter of the settings button.</summary>
        public float TopBarSettingsSize => topBarSettingsSize;

        /// <summary>The gear as a fraction of its button.</summary>
        public float TopBarSettingsIconFraction => topBarSettingsIconFraction;

        /// <summary>Font size of the hearts timer and the coin amount.</summary>
        public float TopBarFontSize => topBarFontSize;

        /// <summary>The smallest they shrink to when they do not fit their pill.</summary>
        public float TopBarMinFontSize => topBarMinFontSize;

        /// <summary>Font size of the count on the heart.</summary>
        public float HeartCountFontSize => heartCountFontSize;

        /// <summary>The sizes <see cref="TopBarLayout"/> places.</summary>
        public TopBarSizes TopBarSizes => new TopBarSizes(topBarMargin, topBarGap, topBarPillHeight, topBarIconSize, topBarIconOverlap,
            topBarPlusSize, topBarSettingsSize, topBarTextGap, topBarPlusInset, topBarAvatarSize);

        /// <summary>Height of a side button's small pills.</summary>
        public float SidePillHeight => sidePillHeight;

        /// <summary>Smallest width of a side button's small pill.</summary>
        public float SidePillMinWidth => sidePillMinWidth;

        /// <summary>Font size on a side button's small pills.</summary>
        public float SidePillFontSize => sidePillFontSize;

        /// <summary>How far the number pill's centre sits below the frame's bottom edge.</summary>
        public float SidePillDrop => sidePillDrop;

        /// <summary>
        /// Height of the toy strip at the tab bar's top (Module 48): the strip keeps its drawn 126 px so its light top
        /// edge stays thin, and the bar's solid fills the rest down to the screen's bottom.
        /// </summary>
        public float TabStripHeight => tabStripHeight;

        /// <summary>
        /// How far the selected tab's lip and shadow reach under its face, as a share of the face height (Module 48):
        /// toy_tab_selected's 10 px lip and 28 px room under its 150 px face. A test ties it to the kit.
        /// </summary>
        public float TabSelectedLowerReach => tabSelectedLowerReach;

        /// <summary>Clear space between the selected tab's lowest drawn pixel and the bottom safe edge (Module 48: 24 px).</summary>
        public float TabBottomMargin => tabBottomMargin;

        /// <summary>
        /// How far above the tab bar's top the selected tab reaches (Module 48): its icon or its plate, whichever is
        /// higher. The Shop and Leaderboard pages start above it (<see cref="MenuLayout.PageArea"/>).
        /// </summary>
        public float TabSelectedReach => Mathf.Max(SelectedIconTop, tabRaise);

        /// <summary>Smallest face width of a node's tier plate (Module 48: scaled with the node, apart from the side labels).</summary>
        public float NodeLabelMinWidth => nodeLabelMinWidth;

        /// <summary>
        /// Largest face width of a node's tier plate (Module 48): a longer label shrinks to fit, so the plate never
        /// swings into the side buttons (<see cref="MapScreenFit"/>).
        /// </summary>
        public float NodeLabelMaxWidth => nodeLabelMaxWidth;

        /// <summary>The sizes <see cref="MapScreenFit"/> checks the map screen with (Module 48).</summary>
        public MapFitSizes MapFitSizes => new MapFitSizes(TopBarSizes, medallionSize, medallionGap, sidePillDrop, sidePillHeight, sidePillMinWidth,
            playButtonSize, PlayButtonFaceLift, playButtonLip, SelectedIconTop, playIconClearance, new Vector2(tabSelectedWidth, tabSelectedHeight),
            tabRaise, tabSelectedLowerReach, tabBottomMargin, LoopBlast.UI.MapTabsPresenter.TabCount, UiLayout.PathSwing, nodeSize,
            nodeLabelMaxWidth, CurrentNodeLargestScale, UiLayout.ShopSize, DialogTitleReachAbove, DialogPanelLipHeight, nodeFaceHeight, nodeLabelDrop,
            nodeLabelPillHeight, currentNodeRestGap, edgeFadeTopHeight);

        // How far the title plate's face reaches above a panel's face (its centre sits dialogTitleDrop under the top edge).
        private float DialogTitleReachAbove => dialogTitleFaceHeight / 2f - dialogTitleDrop;

        /// <summary>
        /// The lip under a toy panel's face (Module 48): toy_panel_blue's 14 px at <see cref="DialogPanelScale"/>, for the
        /// rule that a page panel fits between the tab bar and the top bar. A test ties it to the kit.
        /// </summary>
        public float DialogPanelLipHeight => dialogPanelLip * dialogPanelScale;

        /// <summary>Font size of the "!" on the alert badge.</summary>
        public float BadgeFontSize => badgeFontSize;

        /// <summary>Diameter of the map's development button.</summary>
        public float DevButtonDiameter => devButtonDiameter;

        /// <summary>Font size of the development button.</summary>
        public float DevFontSize => devFontSize;

        /// <summary>Face width of the raised selected tab.</summary>
        public float TabSelectedWidth => tabSelectedWidth;

        /// <summary>A side button's icon (flame, star, gift) as a fraction of its disc (Modules 39 and 40).</summary>
        public float MedallionIconFraction => medallionIconFraction;

        /// <summary>How far the icon's centre sits above the disc's, as a fraction of the disc.</summary>
        public float MedallionIconLift => medallionIconLift;

        /// <summary>Font size of the win screen's "Completed" line, drawn bold.</summary>
        public float WinCompletedFontSize => winCompletedFontSize;

        /// <summary>Font size of the coin amount on the win screen's coin card, drawn bold.</summary>
        public float WinCoinFontSize => winCoinFontSize;

        /// <summary>Side of the event icon (flame or star) left of an event card's title.</summary>
        public float EventCardIconSize => eventCardIconSize;

        /// <summary>Side of an event card's check, in its own column at the card's right edge.</summary>
        public float EventCardCheckSize => eventCardCheckSize;

        /// <summary>Gap between an event card's check column and the goal text, and between an icon and its text.</summary>
        public float EventCardCheckGap => eventCardCheckGap;

        /// <summary>Side of the chest left of the "Chest earned!" note.</summary>
        public float EventCardNoteIconSize => eventCardNoteIconSize;

        /// <summary>A Win Streak checkpoint chest as a fraction of the row height.</summary>
        public float StreakChestIconFraction => streakChestIconFraction;

        /// <summary>Font size of a checkpoint's wins on its pill (Module 39 follow-up 2); its line fits the pill.</summary>
        public float StreakWinsFontSize => streakWinsFontSize;

        /// <summary>
        /// Side of an icon left of a centred text line: the heart and flame of the loss warning's lines, the flame of the
        /// Win Streak screen's streak line (Module 39 follow-up).
        /// </summary>
        public float LineIconSize => lineIconSize;

        /// <summary>Gap between that icon and the line's text.</summary>
        public float LineIconGap => lineIconGap;

        /// <summary>Side of the coin (and each tier reward, before the row's scale) on the win screen.</summary>
        public float WinRewardIconSize => winRewardIconSize;

        /// <summary>The warm colour of the glow under a win screen reward (its alpha is <see cref="RewardGlowAlpha"/>).</summary>
        public Color RewardGlowColor => rewardGlowColor;

        /// <summary>Alpha of the glow under a win screen reward.</summary>
        public float RewardGlowAlpha => rewardGlowAlpha;

        /// <summary>The glow's diameter against the reward icon's side.</summary>
        public float RewardGlowSizeFraction => rewardGlowSizeFraction;

        /// <summary>
        /// The one size rule of an amount under a reward icon: its font size per unit of icon side (calendar, Win Streak
        /// chests, Pixel Pass rows, "Pass unlocked").
        /// </summary>
        public float RewardAmountFontPerSide => rewardAmountFontPerSide;

        /// <summary>The gap between a reward icon and its amount, as a fraction of the icon side.</summary>
        public float RewardAmountGapFraction => rewardAmountGapFraction;

        /// <summary>Rewards per row in a calendar box; more rewards wrap to a second row.</summary>
        public int DailyRewardsPerRow => dailyRewardsPerRow;

        /// <summary>Gap between calendar rewards and rows, and their margin inside the box.</summary>
        public float DailyRewardGap => dailyRewardGap;

        /// <summary>Side of a tab's icon on a flat tab (Module 39).</summary>
        public float TabIconSize => tabIconSize;

        /// <summary>Extra scale of the current tab's icon; it grows upward from the same bottom edge.</summary>
        public float TabCurrentIconScale => tabCurrentIconScale;

        /// <summary>The current tab's icon centre above the bar's centre line; the others sit on the line.</summary>
        public float TabIconLift => tabIconLift;

        /// <summary>The current tab's label centre below the bar's centre line.</summary>
        public float TabLabelDrop => tabLabelDrop;

        /// <summary>The Win Streak's colour: its medallion, bar fill and card (Module 37).</summary>
        public Color StreakColor => streakColor;

        /// <summary>The Pixel Pass's colour: its medallion, bar fill and card.</summary>
        public Color PassColor => passColor;

        /// <summary>The highlight of the next Pixel Pass tier.</summary>
        public Color PassNextColor => passNextColor;

        /// <summary>The check and frame of a reached tier or a paid chest.</summary>
        public Color PassReachedColor => passReachedColor;

        /// <summary>Alpha of a locked paid reward, 0 to 1.</summary>
        public float PassLockedDim => passLockedDim;

        /// <summary>Diameter of a side button's frame: the event medallions and the daily rewards button.</summary>
        public float MedallionSize => medallionSize;

        /// <summary>Vertical gap between two side buttons' frames, in both columns; the number pill hangs in it.</summary>
        public float MedallionGap => medallionGap;

        /// <summary>Size of the Win Streak and Pixel Pass screens.</summary>
        public Vector2 EventScreenSize => eventScreenSize;

        /// <summary>
        /// The Pixel Pass list's top below the screen's top edge (Module 46 follow-up): the column labels' line, then one
        /// stack gap (<see cref="PixelPassLayout.ListTopDrop"/>).
        /// </summary>
        public float PixelPassListTopDrop => PixelPassLayout.ListTopDrop(PixelPassLabelsDrop, UiLayout.LineHeight(panelLineFontSize), dialogStackGap);

        /// <summary>
        /// The Pixel Pass "Ends in" and stars line's centre below the top edge (second follow-up): the title plate's face and
        /// lip, then one stack gap, as on Win Streak.
        /// </summary>
        public float PixelPassInfoDrop => PixelPassLayout.InfoDrop(WinStreakLayout.PlateReach(DialogTitleStackDrop, dialogTitleFaceHeight), dialogStackGap,
            UiLayout.LineHeight(panelLineFontSize));

        /// <summary>The Pixel Pass Unlock button's centre below the top edge: one stack gap under the info line.</summary>
        public float PixelPassUnlockDrop => PixelPassLayout.UnlockDrop(PixelPassInfoDrop, UiLayout.LineHeight(panelLineFontSize), dialogStackGap);

        /// <summary>The Pixel Pass "Free" and "Pass" labels' centre below the top edge: one stack gap under Unlock and its shadow.</summary>
        public float PixelPassLabelsDrop => PixelPassLayout.LabelsDrop(PixelPassUnlockDrop, UiLayout.ButtonShadowDrop, dialogStackGap,
            UiLayout.LineHeight(panelLineFontSize));

        /// <summary>
        /// The Pixel Pass screen's size (Module 46 follow-up): <see cref="EventScreenSize"/>'s width, and its height cut to
        /// the labels, one stack gap, whole rows and the padding, so no empty panel is left under the last row.
        /// </summary>
        public Vector2 PixelPassScreenSize => new Vector2(eventScreenSize.x,
            PixelPassLayout.ScreenHeight(eventScreenSize.y, PixelPassListTopDrop, passRowHeight, cardLip, dialogPadding.y));

        /// <summary>Pitch of a Pixel Pass tier row.</summary>
        public float PassRowHeight => passRowHeight;

        /// <summary>Width of a Pixel Pass tier row.</summary>
        public float PassRowWidth => passRowWidth;

        /// <summary>Font size of a tier row's reward lines.</summary>
        public float PassFontSize => passFontSize;

        /// <summary>Tier rows built once with the menu; the event data may not have more tiers.</summary>
        public int PassMaxTiers => passMaxTiers;

        /// <summary>Reward icons per side (free, paid) of a tier row; no tier may have more.</summary>
        public int PassRewardsPerSide => passRewardsPerSide;

        /// <summary>Reward icons per Win Streak chest row; no chest may have more.</summary>
        public int StreakRewardsPerChest => streakRewardsPerChest;

        /// <summary>Size of the Win Streak screen's bar.</summary>
        public Vector2 StreakBarSize => streakBarSize;

        /// <summary>Size of a checkpoint chest on the Win Streak screen.</summary>
        public float StreakChestSize => streakChestSize;

        /// <summary>Chests built once with the menu; the event data may not have more checkpoints.</summary>
        public int StreakMaxCheckpoints => streakMaxCheckpoints;

        /// <summary>Size of the "Pass unlocked" rewards dialog.</summary>
        public Vector2 EventRewardsDialogSize => eventRewardsDialogSize;

        /// <summary>Height of the win screen when it shows event cards (its width stays).</summary>
        public float WinScreenEventsHeight => winScreenEventsHeight;

        /// <summary>Size of an event card on the win screen.</summary>
        public Vector2 EventCardSize => eventCardSize;

        /// <summary>Height of an event card's bar.</summary>
        public float EventCardBarHeight => eventCardBarHeight;

        /// <summary>Seconds an event card's bar takes to fill from before to after.</summary>
        public float EventCardFillSeconds => eventCardFillSeconds;

        /// <summary>Seconds between one step of the win screen sequence and the next.</summary>
        public float EventCardDelaySeconds => eventCardDelaySeconds;


        /// <summary>Height of the map's bottom tab bar, from the bottom safe edge up (Module 36).</summary>
        public float TabBarHeight => tabBarHeight;

        /// <summary>Font size of the current tab's label under its icon.</summary>
        public float TabFontSize => tabFontSize;

        /// <summary>How far the selected tab rises above the bar, in world units.</summary>
        public float TabRaise => tabRaise;

        /// <summary>Seconds a tab switch slides the pages; 0 switches at once.</summary>
        public float TabSlideSeconds => tabSlideSeconds;

        /// <summary>Size of the daily rewards calendar.</summary>
        public Vector2 DailyDialogSize => dailyDialogSize;

        /// <summary>Day boxes per row of the calendar.</summary>
        public int DailyColumns => dailyColumns;

        /// <summary>Rows of day boxes; with <see cref="DailyColumns"/> the most days the calendar view holds.</summary>
        public int DailyRows => dailyRows;

        /// <summary>Size of one day box.</summary>
        public Vector2 DailyDayBoxSize => dailyDayBoxSize;

        /// <summary>Distance between day box centres (across, down).</summary>
        public Vector2 DailyDaySpacing => dailyDaySpacing;

        /// <summary>Reward icons each day box builds once (a calendar day with more is refused at startup).</summary>
        public int DailyMaxRewardsPerDay => dailyMaxRewardsPerDay;

        /// <summary>Side of one reward icon in a day box (several share the box at a smaller size).</summary>
        public float DailyRewardIconSize => dailyRewardIconSize;

        /// <summary>Peak of today's box pulse.</summary>
        public float DailyTodayPulseScale => dailyTodayPulseScale;

        /// <summary>One pulse of today's box, in seconds.</summary>
        public float DailyTodayPulseSeconds => dailyTodayPulseSeconds;

        /// <summary>Side of the dot on the daily button while today's reward waits.</summary>
        public float DailyBadgeSize => dailyBadgeSize;

        /// <summary>How far right of and above the disc's centre the badge sits, as a fraction of the disc.</summary>
        public float DailyBadgeOffset => dailyBadgeOffset;

        /// <summary>Font size of a leaderboard row.</summary>
        public float LeaderboardFontSize => leaderboardFontSize;

        /// <summary>Rows the leaderboard page builds once (a roster with more is refused at startup).</summary>
        public int LeaderboardMaxRows => leaderboardMaxRows;

        /// <summary>The dim around a tutorial step's target (its alpha is the dim's strength).</summary>
        public Color TutorialDimColor => tutorialDimColor;

        /// <summary>World units the hole reaches past the target on every side.</summary>
        public float TutorialHoleMargin => tutorialHoleMargin;

        /// <summary>The ring drawn around the hole.</summary>
        public Color TutorialRingColor => tutorialRingColor;

        /// <summary>Width of the ring, in world units.</summary>
        public float TutorialRingWidth => tutorialRingWidth;

        /// <summary>Seconds a step's dim, panel and hand take to fade in.</summary>
        public float TutorialFadeSeconds => tutorialFadeSeconds;

        /// <summary>Size of the pointing hand, in world units.</summary>
        public float HandSize => handSize;

        /// <summary>The pointing hand's colour.</summary>
        public Color HandColor => handColor;

        /// <summary>Where the hand rests from the target's centre; it points back at the centre.</summary>
        public Vector2 HandOffset => handOffset;

        /// <summary>How far the hand bobs toward the target.</summary>
        public float HandBobDistance => handBobDistance;

        /// <summary>One bob of the hand, in seconds.</summary>
        public float HandBobSeconds => handBobSeconds;

        /// <summary>Width of a step's text panel.</summary>
        public float TutorialPanelWidth => tutorialPanelWidth;

        /// <summary>Space between the panel's edge and its text.</summary>
        public float TutorialPanelPadding => tutorialPanelPadding;

        /// <summary>Space between the hole and the panel.</summary>
        public float TutorialPanelGap => tutorialPanelGap;

        /// <summary>Font size of a step's text.</summary>
        public float TutorialFontSize => tutorialFontSize;

        /// <summary>Size of a New Feature or booster intro card.</summary>
        public Vector2 FeatureCardSize => featureCardSize;

        /// <summary>Side of the square box a card picture is drawn in, in world units.</summary>
        public float FeaturePictureBox => featurePictureBox;

        /// <summary>Picture parts each card view builds once (a card with more is rejected when the data loads).</summary>
        public int FeaturePictureCapacity => featurePictureCapacity;

        /// <summary>Seconds of play the hand rests on a new booster's button after its card.</summary>
        public float BoosterHintSeconds => boosterHintSeconds;

        /// <summary>Seconds the win screen's coin count takes to count up (also after x2).</summary>
        public float WinCountUpSeconds => winCountUpSeconds;

        /// <summary>Reward cards the win screen builds once per Game scene (Module 36 adds event cards).</summary>
        public int RewardCardCapacity => rewardCardCapacity;

        /// <summary>Seconds the Defeated card's heart takes to leave the counter.</summary>
        public float HeartLeaveSeconds => heartLeaveSeconds;

        /// <summary>How far the leaving heart rises while it fades, in world units.</summary>
        public float HeartLeaveRise => heartLeaveRise;

        /// <summary>Size of a temporary Slot row cell (and its Bot) relative to a normal Slot.</summary>
        public float TemporaryRowScale => temporaryRowScale;

        /// <summary>How far above the normal Slot row's centre the temporary row's centre sits (over the bottom track).</summary>
        public float TemporaryRowYOffset => temporaryRowYOffset;

        /// <summary>
        /// Tint of the temporary row's wells (Module 44: toy_slot tinted warm amber), so they read apart from the normal
        /// Slots on the indigo night.
        /// </summary>
        public Color TemporaryRowFrameColor => temporaryRowFrameColor;

        /// <summary>Volume slider step: values snap to multiples of it (0.05, Module 32).</summary>
        public float SliderStep => sliderStep;

        /// <summary>The slider's filled part, left of the knob.</summary>
        public Color SliderFillColor => sliderFillColor;

        /// <summary>Coins in the burst that flies from a bought pack to the top bar counter (pooled at map creation).</summary>
        public int CoinBurstCount => coinBurstCount;

        /// <summary>Flight time of one burst coin.</summary>
        public float CoinBurstSeconds => coinBurstSeconds;

        /// <summary>Delay between two burst coins leaving.</summary>
        public float CoinBurstStagger => coinBurstStagger;

        /// <summary>Dialog panel (outer).</summary>
        public Color PanelColor => panelColor;

        /// <summary>Main button face.</summary>
        public Color ButtonColor => buttonColor;

        /// <summary>Main button shadow.</summary>
        public Color ButtonShadowColor => buttonShadowColor;

        /// <summary>Second button face (Map, +1).</summary>
        public Color SecondaryButtonColor => secondaryButtonColor;

        /// <summary>Second button shadow.</summary>
        public Color SecondaryButtonShadowColor => secondaryButtonShadowColor;

        /// <summary>Disabled button face.</summary>
        public Color ButtonDisabledColor => buttonDisabledColor;

        /// <summary>Disabled button shadow.</summary>
        public Color ButtonDisabledShadowColor => buttonDisabledShadowColor;

        /// <summary>Text on panels.</summary>
        public Color TextColor => textColor;

        /// <summary>Text on buttons and on the dark top bar.</summary>
        public Color ButtonTextColor => buttonTextColor;

        /// <summary>The dim backdrop under the top dialog.</summary>
        public Color BackdropColor => backdropColor;

        /// <summary>The heart icon.</summary>
        public Color HeartColor => heartColor;

        /// <summary>How far a locked node is mixed toward the background, 0..1.</summary>
        public float LockedNodeDim => lockedNodeDim;

        /// <summary>Scale of the current node against the others.</summary>
        public float CurrentNodeScale => currentNodeScale;

        /// <summary>Peak of the current node's pulse, on top of its scale.</summary>
        public float CurrentPulseScale => currentPulseScale;

        /// <summary>One pulse of the current node, in seconds.</summary>
        public float CurrentPulseSeconds => currentPulseSeconds;

        /// <summary>Dialog in.</summary>
        public float DialogInSeconds => dialogInSeconds;

        /// <summary>Dialog scale when it starts coming in.</summary>
        public float DialogInStartScale => dialogInStartScale;

        /// <summary>Overshoot of the dialog in (the back curve's amount; 0 is none).</summary>
        public float DialogOvershoot => dialogOvershoot;

        /// <summary>Dialog out.</summary>
        public float DialogOutSeconds => dialogOutSeconds;

        /// <summary>Dialog scale when it has gone out.</summary>
        public float DialogOutEndScale => dialogOutEndScale;

        /// <summary>Button scale while held.</summary>
        public float PressSquashScale => pressSquashScale;

        /// <summary>Time to squash and to come back.</summary>
        public float PressSquashSeconds => pressSquashSeconds;

        /// <summary>World units between node centres along the path.</summary>
        public float MapNodeSpacing => mapNodeSpacing;

        /// <summary>World units one mouse wheel notch scrolls the map.</summary>
        public float MapScrollWheelStep => mapScrollWheelStep;

        /// <summary>Exponential decay of the scroll inertia per second.</summary>
        public float MapScrollDecay => mapScrollDecay;

        /// <summary>World units a press must move before it scrolls instead of tapping.</summary>
        public float MapDragThreshold => mapDragThreshold;

        /// <summary>The current marker's move to the next node after a win.</summary>
        public float MarkerMoveSeconds => markerMoveSeconds;

        /// <summary>The representative ad of Heart refill's "+1".</summary>
        public float AdWaitSeconds => adWaitSeconds;

        /// <summary>Upper bound of <see cref="CoinBurstCount"/>: the pool is built once, so it must stay small.</summary>
        public const int MaxCoinBurstCount = 32;

        /// <summary>Upper bound of <see cref="RewardCardCapacity"/>: the cards share one row of the win screen.</summary>
        public const int MaxRewardCardCapacity = 6;

        /// <summary>Lower bound of <see cref="TemporaryRowScale"/>: smaller cells could not hold a readable Bot.</summary>
        public const float MinTemporaryRowScale = 0.4f;

        /// <summary>Every invalid value, named; empty when the config is usable.</summary>
        public IReadOnlyList<string> Validate()
        {
            var errors = new List<string>();
            Opaque(errors, nameof(panelColor), panelColor);
            Opaque(errors, nameof(buttonColor), buttonColor);
            Unit(errors, nameof(backdropColor) + ".a", backdropColor.a);
            Unit(errors, nameof(lockedNodeDim), lockedNodeDim);
            Positive(errors, nameof(currentNodeScale), currentNodeScale);
            Positive(errors, nameof(currentPulseScale), currentPulseScale);
            Positive(errors, nameof(currentPulseSeconds), currentPulseSeconds);
            Positive(errors, nameof(dialogInSeconds), dialogInSeconds);
            Positive(errors, nameof(dialogInStartScale), dialogInStartScale);
            NotNegative(errors, nameof(dialogOvershoot), dialogOvershoot);
            Positive(errors, nameof(dialogOutSeconds), dialogOutSeconds);
            Positive(errors, nameof(dialogOutEndScale), dialogOutEndScale);
            Within(errors, nameof(pressSquashScale), pressSquashScale, 0f, 1f);
            Positive(errors, nameof(pressSquashSeconds), pressSquashSeconds);
            Positive(errors, nameof(mapNodeSpacing), mapNodeSpacing);
            Positive(errors, nameof(mapScrollWheelStep), mapScrollWheelStep);
            Positive(errors, nameof(mapScrollDecay), mapScrollDecay);
            Positive(errors, nameof(mapDragThreshold), mapDragThreshold);
            Positive(errors, nameof(markerMoveSeconds), markerMoveSeconds);
            NotNegative(errors, nameof(adWaitSeconds), adWaitSeconds);
            if (!(sliderStep > 0f && sliderStep <= 1f))
            {
                errors.Add($"{nameof(sliderStep)} must be within (0, 1] (is {sliderStep}).");
            }

            Opaque(errors, nameof(sliderFillColor), sliderFillColor);
            if (coinBurstCount < 1 || coinBurstCount > MaxCoinBurstCount)
            {
                errors.Add($"{nameof(coinBurstCount)} must be within 1..{MaxCoinBurstCount} (is {coinBurstCount}).");
            }

            Positive(errors, nameof(coinBurstSeconds), coinBurstSeconds);
            NotNegative(errors, nameof(coinBurstStagger), coinBurstStagger);
            Positive(errors, nameof(winCountUpSeconds), winCountUpSeconds);
            if (rewardCardCapacity < 1 || rewardCardCapacity > MaxRewardCardCapacity)
            {
                errors.Add($"{nameof(rewardCardCapacity)} must be within 1..{MaxRewardCardCapacity} (is {rewardCardCapacity}).");
            }

            Positive(errors, nameof(heartLeaveSeconds), heartLeaveSeconds);
            NotNegative(errors, nameof(heartLeaveRise), heartLeaveRise);
            Within(errors, nameof(temporaryRowScale), temporaryRowScale, MinTemporaryRowScale, 1f);
            NotNegative(errors, nameof(temporaryRowYOffset), temporaryRowYOffset);
            Opaque(errors, nameof(temporaryRowFrameColor), temporaryRowFrameColor);
            Unit(errors, nameof(tutorialDimColor) + ".a", tutorialDimColor.a);
            NotNegative(errors, nameof(tutorialHoleMargin), tutorialHoleMargin);
            Unit(errors, nameof(tutorialRingColor) + ".a", tutorialRingColor.a);
            NotNegative(errors, nameof(tutorialRingWidth), tutorialRingWidth);
            Positive(errors, nameof(tutorialFadeSeconds), tutorialFadeSeconds);
            Positive(errors, nameof(handSize), handSize);
            Unit(errors, nameof(handColor) + ".a", handColor.a);
            NotNegative(errors, nameof(handBobDistance), handBobDistance);
            Positive(errors, nameof(handBobSeconds), handBobSeconds);
            Positive(errors, nameof(tutorialPanelWidth), tutorialPanelWidth);
            NotNegative(errors, nameof(tutorialPanelPadding), tutorialPanelPadding);
            NotNegative(errors, nameof(tutorialPanelGap), tutorialPanelGap);
            Positive(errors, nameof(tutorialFontSize), tutorialFontSize);
            if (!(tutorialPanelWidth > 2f * tutorialPanelPadding))
            {
                errors.Add($"{nameof(tutorialPanelWidth)} must be wider than twice {nameof(tutorialPanelPadding)} (is {tutorialPanelWidth}).");
            }

            Positive(errors, nameof(featureCardSize) + ".x", featureCardSize.x);
            Positive(errors, nameof(featureCardSize) + ".y", featureCardSize.y);
            Positive(errors, nameof(featurePictureBox), featurePictureBox);
            if (featurePictureCapacity < 1 || featurePictureCapacity > LoopBlast.Meta.TutorialScript.MaxPictureParts)
            {
                errors.Add($"{nameof(featurePictureCapacity)} must be within 1..{LoopBlast.Meta.TutorialScript.MaxPictureParts} (is {featurePictureCapacity}).");
            }

            Positive(errors, nameof(boosterHintSeconds), boosterHintSeconds);

            Positive(errors, nameof(tabBarHeight), tabBarHeight);
            Positive(errors, nameof(tabFontSize), tabFontSize);
            NotNegative(errors, nameof(tabRaise), tabRaise);
            NotNegative(errors, nameof(tabSlideSeconds), tabSlideSeconds);

            Positive(errors, nameof(dailyDialogSize) + ".x", dailyDialogSize.x);
            Positive(errors, nameof(dailyDialogSize) + ".y", dailyDialogSize.y);
            AtLeastOne(errors, nameof(dailyColumns), dailyColumns);
            AtLeastOne(errors, nameof(dailyRows), dailyRows);
            Positive(errors, nameof(dailyDayBoxSize) + ".x", dailyDayBoxSize.x);
            Positive(errors, nameof(dailyDayBoxSize) + ".y", dailyDayBoxSize.y);
            Positive(errors, nameof(dailyDaySpacing) + ".x", dailyDaySpacing.x);
            Positive(errors, nameof(dailyDaySpacing) + ".y", dailyDaySpacing.y);
            AtLeastOne(errors, nameof(dailyMaxRewardsPerDay), dailyMaxRewardsPerDay);
            Positive(errors, nameof(dailyRewardIconSize), dailyRewardIconSize);
            Positive(errors, nameof(dailyTodayPulseScale), dailyTodayPulseScale);
            Positive(errors, nameof(dailyTodayPulseSeconds), dailyTodayPulseSeconds);
            Positive(errors, nameof(dailyBadgeSize), dailyBadgeSize);
            Within(errors, nameof(dailyBadgeOffset), dailyBadgeOffset, 0f, 1f);

            Positive(errors, nameof(leaderboardFontSize), leaderboardFontSize);
            AtLeastOne(errors, nameof(leaderboardMaxRows), leaderboardMaxRows);

            Opaque(errors, nameof(streakColor), streakColor);
            Opaque(errors, nameof(passColor), passColor);
            Opaque(errors, nameof(passNextColor), passNextColor);
            Opaque(errors, nameof(passReachedColor), passReachedColor);
            Unit(errors, nameof(passLockedDim), passLockedDim);
            Positive(errors, nameof(medallionSize), medallionSize);
            NotNegative(errors, nameof(medallionGap), medallionGap);
            Positive(errors, nameof(eventScreenSize) + ".x", eventScreenSize.x);
            Positive(errors, nameof(eventScreenSize) + ".y", eventScreenSize.y);
            if (PixelPassLayout.RowsThatFit(eventScreenSize.y - PixelPassListTopDrop - dialogPadding.y, passRowHeight, cardLip) < 1)
            {
                errors.Add($"{nameof(eventScreenSize)}.y {eventScreenSize.y} leaves no room for a Pixel Pass row ({nameof(passRowHeight)} {passRowHeight}) under the header.");
            }

            Positive(errors, nameof(passRowHeight), passRowHeight);
            Positive(errors, nameof(passRowWidth), passRowWidth);
            if (!(passRowWidth < eventScreenSize.x))
            {
                errors.Add($"{nameof(passRowWidth)} must be below {nameof(eventScreenSize)}.x (is {passRowWidth}).");
            }

            Positive(errors, nameof(passFontSize), passFontSize);
            AtLeastOne(errors, nameof(passMaxTiers), passMaxTiers);
            AtLeastOne(errors, nameof(passRewardsPerSide), passRewardsPerSide);
            AtLeastOne(errors, nameof(streakRewardsPerChest), streakRewardsPerChest);
            Positive(errors, nameof(streakBarSize) + ".x", streakBarSize.x);
            Positive(errors, nameof(streakBarSize) + ".y", streakBarSize.y);
            Positive(errors, nameof(streakChestSize), streakChestSize);
            AtLeastOne(errors, nameof(streakMaxCheckpoints), streakMaxCheckpoints);
            Positive(errors, nameof(eventRewardsDialogSize) + ".x", eventRewardsDialogSize.x);
            Positive(errors, nameof(eventRewardsDialogSize) + ".y", eventRewardsDialogSize.y);
            if (!(winScreenEventsHeight >= UiLayout.WinScreenSize.y))
            {
                errors.Add($"{nameof(winScreenEventsHeight)} must be at least the win screen's {UiLayout.WinScreenSize.y} (is {winScreenEventsHeight}).");
            }

            Positive(errors, nameof(eventCardSize) + ".x", eventCardSize.x);
            Positive(errors, nameof(eventCardSize) + ".y", eventCardSize.y);
            Positive(errors, nameof(eventCardBarHeight), eventCardBarHeight);
            Positive(errors, nameof(eventCardFillSeconds), eventCardFillSeconds);
            NotNegative(errors, nameof(eventCardDelaySeconds), eventCardDelaySeconds);

            ValidateVisualPass(errors);
            ValidateKitMap(errors);
            ValidateDialogKit(errors);
            ValidateLevelScreen(errors);
            ValidateShopAndLeaderboard(errors);
            ValidatePages(errors);
            ValidateProfile(errors);
            ValidateNameEdit(errors);
            ValidateLevelSelect(errors);
            return errors;
        }

        // Module 50: the Level Select grid fits its list area across and holds at least two whole rows; the "Free play" tag
        // stays between the narrowest title plate and the Dev button, inside the reference width and height.
        private void ValidateLevelSelect(List<string> errors)
        {
            Positive(errors, nameof(levelSelectPanelSize) + ".x", levelSelectPanelSize.x);
            Positive(errors, nameof(levelSelectPanelSize) + ".y", levelSelectPanelSize.y);
            AtLeastOne(errors, nameof(levelSelectColumns), levelSelectColumns);
            Positive(errors, nameof(levelSelectNodeScale), levelSelectNodeScale);
            Positive(errors, nameof(levelSelectColumnPitch), levelSelectColumnPitch);
            Positive(errors, nameof(levelSelectRowPitch), levelSelectRowPitch);
            Positive(errors, nameof(levelSelectGlowSize), levelSelectGlowSize);
            Positive(errors, nameof(levelSelectCheckSize), levelSelectCheckSize);
            Positive(errors, nameof(freePlayTagFontSize), freePlayTagFontSize);
            MinText(errors, nameof(freePlayTagFontSize), freePlayTagFontSize);
            NotNegative(errors, nameof(freePlayTagGap), freePlayTagGap);
            Positive(errors, nameof(freePlayTagMaxWidth), freePlayTagMaxWidth);
            Positive(errors, nameof(freePlayTagPillHeight), freePlayTagPillHeight);

            var area = LevelSelectListArea;
            if (!LoopBlast.UI.LevelSelectLayout.FitsWidth(levelSelectColumns, levelSelectColumnPitch, LevelSelectNodeReachWidth, area.width))
            {
                errors.Add($"{levelSelectColumns} Level Select columns {levelSelectColumnPitch} apart with nodes {LevelSelectNodeReachWidth} wide do not fit "
                    + $"the list area ({area.width} wide): check {nameof(levelSelectColumnPitch)}, {nameof(levelSelectNodeScale)} and {nameof(levelSelectGlowSize)}.");
            }

            var above = LevelSelectRowAbove;
            var below = LevelSelectRowBelow;
            if (levelSelectRowPitch < above + below - 1e-4f)
            {
                errors.Add($"{nameof(levelSelectRowPitch)} {levelSelectRowPitch} is below a row's reach ({above + below}): rows would overlap.");
            }

            if (levelSelectRowPitch > 0f && LoopBlast.UI.LevelSelectLayout.WholeRowsShown(levelSelectRowPitch, above, below, area.height) < 2)
            {
                errors.Add($"The Level Select list area ({area.height} tall) holds fewer than two whole rows of {nameof(levelSelectRowPitch)} {levelSelectRowPitch}.");
            }

            var checkReach = Mathf.Max(Mathf.Abs(levelSelectCheckOffset.x), Mathf.Abs(levelSelectCheckOffset.y)) + levelSelectCheckSize / 2f;
            if (checkReach * levelSelectNodeScale > Mathf.Max(above, below) + 1e-4f)
            {
                errors.Add($"{nameof(levelSelectCheckOffset)} {levelSelectCheckOffset} with {nameof(levelSelectCheckSize)} {levelSelectCheckSize} puts the check outside its row.");
            }

            var tagLeft = titlePlateMinWidth / 2f + freePlayTagGap;
            var devLeft = Layout.DevButtonPosition.x - Layout.DevButtonSize.x / 2f;
            if (!(tagLeft + freePlayTagMaxWidth <= devLeft && tagLeft + freePlayTagMaxWidth <= Layout.ReferenceHalfWidth))
            {
                errors.Add($"{nameof(freePlayTagGap)} {freePlayTagGap} and {nameof(freePlayTagMaxWidth)} {freePlayTagMaxWidth} beside a {nameof(titlePlateMinWidth)} "
                    + $"{titlePlateMinWidth} plate reach the Dev button or the reference edge.");
            }

            if (titlePlateCenter.y + freePlayTagPillHeight / 2f > Layout.ReferenceHalfHeight || freePlayTagPillHeight > titlePlateFaceHeight)
            {
                errors.Add($"{nameof(freePlayTagPillHeight)} {freePlayTagPillHeight} is taller than the title plate or leaves the reference area.");
            }
        }

        // Module 47 third follow-up: the "Your name" dialog: its card and button row inside the face, the typed name at least
        // the card text minimum, the caret inside the card, a blink above 0.
        private void ValidateNameEdit(List<string> errors)
        {
            Positive(errors, nameof(nameDialogWidth), nameDialogWidth);
            Positive(errors, nameof(nameFieldHeight), nameFieldHeight);
            NotNegative(errors, nameof(nameFieldPadding), nameFieldPadding);
            Positive(errors, nameof(nameCaretWidth), nameCaretWidth);
            Within(errors, nameof(nameCaretHeightFraction), nameCaretHeightFraction, 0f, 1f);
            NotNegative(errors, nameof(nameCaretGap), nameCaretGap);
            Positive(errors, nameof(nameCaretBlinkSeconds), nameCaretBlinkSeconds);
            Opaque(errors, nameof(nameCaretColor), nameCaretColor);
            NotNegative(errors, nameof(dialogButtonGap), dialogButtonGap);
            AtLeast(errors, nameof(nameFieldFontSize), nameFieldFontSize, nameof(minCardTextFontSize), minCardTextFontSize);
            if (nameDialogWidth > 2f * Layout.ReferenceHalfWidth)
            {
                errors.Add($"{nameof(nameDialogWidth)} {nameDialogWidth} is wider than the reference column.");
            }

            var layout = NameEditLayout.From(NameEditSizes);
            if (!layout.FitsWidth)
            {
                errors.Add($"The name dialog's buttons ({nameof(dialogButtonSize)} {dialogButtonSize}, {nameof(dialogButtonGap)} {dialogButtonGap}) or its card "
                    + $"({nameof(nameFieldPadding)} {nameFieldPadding}) do not fit a {nameof(nameDialogWidth)} {nameDialogWidth} face.");
            }

            // Fourth follow-up: the text is never drawn below the card minimum, so the card must hold a line, and the caret on
            // it, at the larger of the name's size and that minimum (a broken font size cannot hide a card that is too short).
            var drawnFontSize = Mathf.Max(nameFieldFontSize, minCardTextFontSize);
            var line = UiLayout.LineHeight(drawnFontSize);
            if (line > nameFieldHeight || line * Mathf.Clamp01(nameCaretHeightFraction) > nameFieldHeight)
            {
                errors.Add($"{nameof(nameFieldHeight)} {nameFieldHeight} is too short for the name at font size {drawnFontSize} "
                    + $"(the larger of {nameof(nameFieldFontSize)} {nameFieldFontSize} and {nameof(minCardTextFontSize)} {minCardTextFontSize}).");
            }

            if (layout.FieldRect.width <= 2f * nameFieldPadding + nameCaretGap + nameCaretWidth)
            {
                errors.Add($"{nameof(nameFieldPadding)} {nameFieldPadding} leaves no room for the name and the caret in the name card.");
            }

            // Module 50 device fixes: over a phone keyboard the dialog moves up. The gap holds what reaches above the panel
            // (the title plate's face, the close face, taken as square), and the gap plus the dialog fit the free share.
            Within(errors, nameof(nameKeyboardFreeShare), nameKeyboardFreeShare, 0f, 1f);
            var reachAbove = Mathf.Max(dialogTitleFaceHeight / 2f - dialogTitleDrop, closeFaceWidth / 2f + closeFaceOffset.y);
            if (!(nameKeyboardTopGap >= reachAbove))
            {
                errors.Add($"{nameof(nameKeyboardTopGap)} {nameKeyboardTopGap} is less than the title plate or close button's reach above the panel ({reachAbove}).");
            }

            if (!NameEditPlacement.FitsAboveKeyboard(layout.Height, nameKeyboardTopGap, 2f * Layout.ReferenceHalfHeight, nameKeyboardFreeShare))
            {
                errors.Add($"The name dialog ({layout.Height} high) under a {nameof(nameKeyboardTopGap)} of {nameKeyboardTopGap} does not fit the top "
                    + $"{nameof(nameKeyboardFreeShare)} {nameKeyboardFreeShare} of the reference height a phone keyboard leaves free.");
            }
        }

        // Module 47 (D82): the avatar margin, the Leaderboard disc with its lip inside the row card, and the Profile
        // dialog: its parts inside the face, the picker's marks clear of their neighbours, the text at its minimums and
        // the dialog inside the 9:16 reference height.
        private void ValidateProfile(List<string> errors)
        {
            Within(errors, nameof(avatarPictureMargin), avatarPictureMargin, 0f, ProfileLayout.MaxPictureMargin);
            if (!LeaderboardRowLayout.AvatarClearsCard(avatarDiscFaceSize, avatarDiscOffset.y, AvatarDiscLipFraction, leaderboardRowFaceHeight))
            {
                errors.Add($"{nameof(avatarDiscFaceSize)} {avatarDiscFaceSize} with its lip ({nameof(avatarDiscOffset)} {avatarDiscOffset}) reaches the "
                    + $"edge of a {nameof(leaderboardRowFaceHeight)} {leaderboardRowFaceHeight} row card.");
            }

            Positive(errors, nameof(profileDialogWidth), profileDialogWidth);
            Positive(errors, nameof(profileAvatarSize), profileAvatarSize);
            Positive(errors, nameof(profileEditButtonSize) + ".x", profileEditButtonSize.x);
            Positive(errors, nameof(profileEditButtonSize) + ".y", profileEditButtonSize.y);
            NotNegative(errors, nameof(profileNameGap), profileNameGap);
            AtLeastOne(errors, nameof(pickerColumns), pickerColumns);
            Positive(errors, nameof(pickerAvatarSize), pickerAvatarSize);
            NotNegative(errors, nameof(pickerGap) + ".x", pickerGap.x);
            NotNegative(errors, nameof(pickerGap) + ".y", pickerGap.y);
            NotNegative(errors, nameof(pickerMarkPadding), pickerMarkPadding);
            Positive(errors, nameof(profileStatCardHeight), profileStatCardHeight);
            AtLeast(errors, nameof(profileNameFontSize), profileNameFontSize, nameof(minHeadlineFontSize), minHeadlineFontSize);
            AtLeast(errors, nameof(profileStatValueFontSize), profileStatValueFontSize, nameof(minCardTextFontSize), minCardTextFontSize);
            if (profileDialogWidth > 2f * Layout.ReferenceHalfWidth)
            {
                errors.Add($"{nameof(profileDialogWidth)} {profileDialogWidth} is wider than the reference column.");
            }

            if (pickerColumns < 1 || !(pickerAvatarSize > 0f))
            {
                return;
            }

            var sizes = ProfileSizes;
            var layout = ProfileLayout.From(sizes, UiKitSet.AvatarCount);
            if (!ProfileLayout.MarkClearsNeighbours(sizes))
            {
                errors.Add($"{nameof(pickerMarkPadding)} {pickerMarkPadding} with its lip lets the picker's mark reach a neighbour's disc ({nameof(pickerGap)} {pickerGap}).");
            }

            if (!layout.FitsWidth)
            {
                errors.Add($"The Profile dialog's picker ({nameof(pickerColumns)} {pickerColumns}, {nameof(pickerAvatarSize)} {pickerAvatarSize}, {nameof(pickerGap)} "
                    + $"{pickerGap}), name row ({nameof(profileEditButtonSize)} {profileEditButtonSize}) or stat cards do not fit its face "
                    + $"({nameof(profileDialogWidth)} {profileDialogWidth}).");
            }

            if (layout.Height > 2f * Layout.ReferenceHalfHeight)
            {
                errors.Add($"The Profile dialog is {layout.Height} tall, more than the 9:16 reference height; check {nameof(profileAvatarSize)}, "
                    + $"{nameof(pickerAvatarSize)} and {nameof(profileStatCardHeight)}.");
            }

            if (UiLayout.LineHeight(cardTextFontSize) + UiLayout.LineHeight(profileStatValueFontSize) > profileStatCardHeight)
            {
                errors.Add($"{nameof(profileStatCardHeight)} {profileStatCardHeight} is too short for a label at {nameof(cardTextFontSize)} {cardTextFontSize} "
                    + $"over a number at {nameof(profileStatValueFontSize)} {profileStatValueFontSize}.");
            }
        }

        /// <summary>
        /// The avatar disc's lip under its face as a share of the face, as Tools/ToyKit/toy_kit.py draws toy_avatar_disc
        /// (Module 46: face 84 px, lip 5 px). Tied to the kit config's entry by a test.
        /// </summary>
        public const float AvatarDiscLipFraction = 5f / 84f;

        // Module 46 (D81): the pages on the toy kit: the Leaderboard rows and avatar colours, the Daily cards' fade and fit,
        // the Pixel Pass rows, and every page label at least its kind's minimum.
        private void ValidatePages(List<string> errors)
        {
            Positive(errors, nameof(minListRowHeight), minListRowHeight);
            AtLeast(errors, nameof(leaderboardRowFaceHeight), leaderboardRowFaceHeight, nameof(minListRowHeight), minListRowHeight);
            NotNegative(errors, nameof(leaderboardRowGap), leaderboardRowGap);
            NotNegative(errors, nameof(leaderboardRowPadding), leaderboardRowPadding);
            Positive(errors, nameof(leaderboardRankWidth), leaderboardRankWidth);
            NotNegative(errors, nameof(leaderboardColumnGap), leaderboardColumnGap);
            Positive(errors, nameof(leaderboardLevelsWidth), leaderboardLevelsWidth);
            Positive(errors, nameof(avatarDiscFaceSize), avatarDiscFaceSize);
            var area = LeaderboardListArea;
            if (!LeaderboardRowLayout.Parts(area.width, leaderboardRowFaceHeight, LeaderboardRowSizes).Fits)
            {
                errors.Add($"A Leaderboard row's parts do not fit its card ({area.width} wide, {nameof(leaderboardRowFaceHeight)} {leaderboardRowFaceHeight}): check "
                    + $"{nameof(leaderboardRowPadding)}, {nameof(leaderboardRankWidth)}, {nameof(leaderboardColumnGap)}, {nameof(avatarDiscFaceSize)}, "
                    + $"{nameof(avatarDiscOffset)} and {nameof(leaderboardLevelsWidth)}.");
            }

            if (!(area.height >= leaderboardRowFaceHeight + cardLip))
            {
                errors.Add($"The Leaderboard panel's list area ({area.height} tall) holds no whole row ({nameof(leaderboardRowFaceHeight)} {leaderboardRowFaceHeight}).");
            }

            Unit(errors, nameof(dailyClaimedAlpha), dailyClaimedAlpha);
            Positive(errors, nameof(dailyMinRewardIconSize), dailyMinRewardIconSize);
            var content = DailyBoxLayout.ContentRect(dailyDayBoxSize, dailyDayBoxSize.y * DailyBoxLayout.DayLabelYFraction, cardTextFontSize, dailyRewardGap);
            var side = DailyBoxLayout.IconSide(dailyMaxRewardsPerDay, dailyRewardsPerRow, content, dailyRewardIconSize, dailyRewardGap, cardTextFontSize,
                rewardAmountGapFraction);
            if (side < dailyMinRewardIconSize)
            {
                errors.Add($"{nameof(dailyDayBoxSize)} {dailyDayBoxSize} leaves {side} for a day's {dailyMaxRewardsPerDay} reward icons with their amounts "
                    + $"at {nameof(cardTextFontSize)} {cardTextFontSize}; at least {nameof(dailyMinRewardIconSize)} {dailyMinRewardIconSize}.");
            }

            // Second follow-up: a one-reward day's icon at its own size, above its amount, inside the box.
            Positive(errors, nameof(dailySingleRewardIconSize), dailySingleRewardIconSize);
            var single = DailyBoxLayout.IconSide(1, dailyRewardsPerRow, content, dailySingleRewardIconSize, dailyRewardGap, cardTextFontSize,
                rewardAmountGapFraction);
            if (single < dailySingleRewardIconSize - PixelPassLayout.FitTolerance)
            {
                errors.Add($"{nameof(dailySingleRewardIconSize)} {dailySingleRewardIconSize} with its amount at {nameof(cardTextFontSize)} {cardTextFontSize} does not fit "
                    + $"a day box ({nameof(dailyDayBoxSize)} {dailyDayBoxSize}); at most {single}.");
            }

            // Second follow-up: a Win Streak reward icon and its amount fit the chest card's face.
            Positive(errors, nameof(streakRewardIconSize), streakRewardIconSize);
            if (DailyBoxLayout.StackHeight(streakRewardIconSize, streakRewardFontSize, rewardAmountGapFraction) > streakChestSize)
            {
                errors.Add($"{nameof(streakRewardIconSize)} {streakRewardIconSize} with its amount at {nameof(streakRewardFontSize)} {streakRewardFontSize} does not fit "
                    + $"a chest card ({nameof(streakChestSize)} {streakChestSize}).");
            }

            var plateBottom = dailyDialogSize.y / 2f - DialogTitleStackDrop - dialogTitleFaceHeight / 2f;
            if (!DailyBoxLayout.BlockFits(dailyDialogSize.y, dailyRows, dailyDayBoxSize, dailyDaySpacing.y, cardLip, dailyTodayPulseScale, plateBottom,
                    dialogButtonSize.y, dialogStackGap))
            {
                errors.Add($"The calendar's day boxes ({nameof(dailyDayBoxSize)} {dailyDayBoxSize}, {nameof(dailyDaySpacing)} {dailyDaySpacing}) reach the title plate "
                    + $"or the Claim button on a {nameof(dailyDialogSize)} {dailyDialogSize} dialog.");
            }

            if (!PixelPassLayout.RowFits(passRowHeight, cardTextFontSize, rewardAmountGapFraction))
            {
                errors.Add($"{nameof(passRowHeight)} {passRowHeight} is too short for a reward icon and its amount at {nameof(cardTextFontSize)} {cardTextFontSize}.");
            }

            AtLeast(errors, nameof(leaderboardFontSize), leaderboardFontSize, nameof(minCardTextFontSize), minCardTextFontSize);
            AtLeast(errors, nameof(medalNumberFontSize), medalNumberFontSize, nameof(minCardTextFontSize), minCardTextFontSize);
            AtLeast(errors, nameof(passFontSize), passFontSize, nameof(minCardTextFontSize), minCardTextFontSize);
            AtLeast(errors, nameof(streakWinsFontSize), streakWinsFontSize, nameof(minCardTextFontSize), minCardTextFontSize);
            AtLeast(errors, nameof(streakRewardFontSize), streakRewardFontSize, nameof(minCardTextFontSize), minCardTextFontSize);
            AtLeast(errors, nameof(shopAmountFontSize), shopAmountFontSize, nameof(minCardTextFontSize), minCardTextFontSize);
            AtLeast(errors, nameof(shopTagFontSize), shopTagFontSize, nameof(minNoteFontSize), minNoteFontSize);
            AtLeast(errors, nameof(shopPriceFontSize), shopPriceFontSize, nameof(minNoteFontSize), minNoteFontSize);
            AtLeast(errors, nameof(shopNoteFontSize), shopNoteFontSize, nameof(minNoteFontSize), minNoteFontSize);
        }

        /// <summary>The widest count the badge check of <see cref="Validate"/> allows for: two digits (counts up to 99).</summary>
        public const int BoosterBadgeCheckedDigits = 2;

        // Module 44 (D79 as updated): the pause, title plate, Slot wells and the booster row; the discs fit the reference
        // width without overlapping, a badge stays clear of the next disc, the icon fits the disc, "Lv N" stays above the
        // 9:16 safe bottom with the safe margin, the band's colours are opaque, and the plate fits between the pause and
        // Dev buttons.
        private void ValidateLevelScreen(List<string> errors)
        {
            Positive(errors, nameof(levelTitleFontSize), levelTitleFontSize);
            MinText(errors, nameof(levelTitleFontSize), levelTitleFontSize);
            Positive(errors, nameof(boosterCountFontSize), boosterCountFontSize);
            MinText(errors, nameof(boosterCountFontSize), boosterCountFontSize);
            Within(errors, nameof(boosterPlusIconFraction), boosterPlusIconFraction, 0f, 1f);
            Positive(errors, nameof(boosterPlusIconFraction), boosterPlusIconFraction);
            Positive(errors, nameof(boosterLockIconSize), boosterLockIconSize);
            Positive(errors, nameof(boosterLockFontSize), boosterLockFontSize);
            MinText(errors, nameof(boosterLockFontSize), boosterLockFontSize);

            Positive(errors, nameof(pauseFaceWidth), pauseFaceWidth);
            Positive(errors, nameof(titlePlateFaceHeight), titlePlateFaceHeight);
            Positive(errors, nameof(titlePlateMinWidth), titlePlateMinWidth);
            NotNegative(errors, nameof(titlePlatePadding), titlePlatePadding);
            NotNegative(errors, nameof(slotWellCornerRadius), slotWellCornerRadius);
            if (!(slotWellCornerRadius <= Layout.SlotSize / 2f))
            {
                errors.Add($"{nameof(slotWellCornerRadius)} {slotWellCornerRadius} is more than half the Slot ({Layout.SlotSize}).");
            }

            Unit(errors, nameof(slotWarnFillAlpha), slotWarnFillAlpha);
            Positive(errors, nameof(slotWarnFillAlpha), slotWarnFillAlpha);
            Positive(errors, nameof(boosterDiscPitch), boosterDiscPitch);
            Positive(errors, nameof(boosterDiscFaceSize), boosterDiscFaceSize);
            Positive(errors, nameof(boosterIconBox) + ".x", boosterIconBox.x);
            Positive(errors, nameof(boosterIconBox) + ".y", boosterIconBox.y);
            Positive(errors, nameof(boosterBadgeFaceHeight), boosterBadgeFaceHeight);
            Positive(errors, nameof(boosterBadgeMinWidth), boosterBadgeMinWidth);
            NotNegative(errors, nameof(boosterBadgeDigitWidth), boosterBadgeDigitWidth);
            NotNegative(errors, nameof(boosterLockLabelDrop), boosterLockLabelDrop);
            NotNegative(errors, nameof(boosterBandEdgeHeight), boosterBandEdgeHeight);
            Opaque(errors, nameof(boosterLockedIconTint), boosterLockedIconTint);
            Unit(errors, nameof(boosterLockedIconAlpha), boosterLockedIconAlpha);
            Positive(errors, nameof(boosterLockedIconAlpha), boosterLockedIconAlpha);
            Opaque(errors, nameof(boosterDiscOffTint), boosterDiscOffTint);
            Opaque(errors, nameof(boosterBandColor), boosterBandColor);
            Opaque(errors, nameof(boosterBandEdgeColor), boosterBandEdgeColor);
            NotNegative(errors, nameof(boosterSafeMargin), boosterSafeMargin);

            var row = BoosterRow;
            if (BoosterButtonLayout.RowWidth(BoosterKinds.Count, row) > 2f * Layout.ReferenceHalfWidth)
            {
                errors.Add($"{nameof(boosterDiscPitch)} {boosterDiscPitch} with {nameof(boosterDiscFaceSize)} {boosterDiscFaceSize} makes the booster row wider than the reference width.");
            }

            if (!(boosterDiscPitch > boosterDiscFaceSize))
            {
                errors.Add($"{nameof(boosterDiscPitch)} {boosterDiscPitch} lets the discs ({nameof(boosterDiscFaceSize)} {boosterDiscFaceSize}) overlap.");
            }

            var badgeWidth = BoosterButtonLayout.BadgeFaceWidth(BoosterBadgeCheckedDigits, row);
            if (!BoosterButtonLayout.BadgeClearsNextDisc(row, badgeWidth))
            {
                errors.Add($"{nameof(boosterBadgeCenterOffset)}.x {boosterBadgeCenterOffset.x} with a two-digit badge {badgeWidth} wide reaches the next booster disc.");
            }

            // The icon box inside the disc's square, lifted, so it never pokes past the face.
            if (!(boosterIconBox.x <= boosterDiscFaceSize && boosterIconBox.y / 2f + Mathf.Abs(boosterIconLift) <= boosterDiscFaceSize / 2f))
            {
                errors.Add($"{nameof(boosterIconBox)} {boosterIconBox} with {nameof(boosterIconLift)} {boosterIconLift} puts the icon outside the disc.");
            }

            // On 9:16 the strip is the reference strip: "Lv N" under a locked disc must keep the safe margin above the safe
            // bottom, and the count badge's face must stay above it. Taller screens only add room.
            var center = BoosterButtonLayout.DiscCenter(0, BoosterKinds.Count, Layout.BoosterBarTopY, row);
            if (BoosterButtonLayout.MarginUnderLabel(Layout.BoosterBarTopY, -Layout.ReferenceHalfHeight, row) < boosterSafeMargin - 1e-4f)
            {
                errors.Add($"{nameof(boosterLockLabelDrop)} {boosterLockLabelDrop} with {nameof(boosterLockFontSize)} {boosterLockFontSize} puts \"Lv N\" closer to the 9:16 safe bottom than {nameof(boosterSafeMargin)} {boosterSafeMargin}.");
            }

            var badgeBottom = BoosterButtonLayout.BadgeCenter(center, row).y - boosterBadgeFaceHeight / 2f;
            if (badgeBottom < -Layout.ReferenceHalfHeight)
            {
                errors.Add($"{nameof(boosterBadgeCenterOffset)}.y {boosterBadgeCenterOffset.y} puts the count badge below the 9:16 safe bottom.");
            }

            // The plate at its narrowest stays clear of the pause face and of the Dev button on the title row.
            var plateHalf = titlePlateMinWidth / 2f;
            var pauseRight = pauseFaceCenter.x + pauseFaceWidth / 2f;
            var devLeft = Layout.DevButtonPosition.x - Layout.DevButtonSize.x / 2f;
            if (!(titlePlateCenter.x - plateHalf > pauseRight && titlePlateCenter.x + plateHalf < devLeft))
            {
                errors.Add($"{nameof(titlePlateMinWidth)} {titlePlateMinWidth} at {nameof(titlePlateCenter)} {titlePlateCenter} reaches the pause or Dev button.");
            }

            if (!(Mathf.Abs(pauseFaceCenter.x) + pauseFaceWidth / 2f <= Layout.ReferenceHalfWidth
                  && titlePlateCenter.y + titlePlateFaceHeight / 2f <= Layout.ReferenceHalfHeight))
            {
                errors.Add($"{nameof(pauseFaceCenter)} {pauseFaceCenter} or {nameof(titlePlateCenter)} {titlePlateCenter} puts a face outside the reference area.");
            }
        }

        // Module 42: the shop grid and its cards, the coin-pack card rows, the leaderboard medal and header.
        private void ValidateShopAndLeaderboard(List<string> errors)
        {
            AtLeastOne(errors, nameof(shopColumns), shopColumns);
            NotNegative(errors, nameof(shopGap), shopGap);
            NotNegative(errors, nameof(shopCardGap), shopCardGap);
            NotNegative(errors, nameof(shopPartGap), shopPartGap);
            Within(errors, nameof(shopArtFill), shopArtFill, 0f, 1f);
            Positive(errors, nameof(shopArtFill), shopArtFill);
            Positive(errors, nameof(shopAmountFontSize), shopAmountFontSize);
            Positive(errors, nameof(shopCoinIconSize), shopCoinIconSize);
            NotNegative(errors, nameof(shopCoinIconGap), shopCoinIconGap);
            Positive(errors, nameof(shopPriceButtonHeight), shopPriceButtonHeight);
            Positive(errors, nameof(shopPriceFontSize), shopPriceFontSize);
            Positive(errors, nameof(shopTagSize) + ".x", shopTagSize.x);
            Positive(errors, nameof(shopTagSize) + ".y", shopTagSize.y);
            Positive(errors, nameof(shopTagFontSize), shopTagFontSize);
            Positive(errors, nameof(shopNoteFontSize), shopNoteFontSize);
            Positive(errors, nameof(coinCardRowHeight), coinCardRowHeight);
            NotNegative(errors, nameof(coinCardRowGap), coinCardRowGap);
            Positive(errors, nameof(coinCardPriceWidth), coinCardPriceWidth);
            NotNegative(errors, nameof(shopRowGap), shopRowGap);
            if (!ShopLayout.TagClears(shopRowGap, shopTagSize.y))
            {
                errors.Add($"{nameof(shopRowGap)} {shopRowGap} must be more than half of {nameof(shopTagSize)}.y {shopTagSize.y}, so a tag keeps clear of the card above.");
            }

            if (!ShopLayout.TagClears(coinCardRowGap, shopTagSize.y))
            {
                errors.Add($"{nameof(coinCardRowGap)} {coinCardRowGap} must be more than half of {nameof(shopTagSize)}.y {shopTagSize.y}, so a tag keeps clear of the row or line above.");
            }

            if (!CoinCardStack(LoopBlast.UI.CoinPackCardPresenter.MaxOffers).Fits)
            {
                errors.Add($"The coin-pack card's rows reach its note line ({nameof(coinCardRowHeight)} {coinCardRowHeight}, {nameof(coinCardRowGap)} {coinCardRowGap}, {nameof(dialogStackGap)} {dialogStackGap}, {nameof(shopGap)} {shopGap}).");
            }

            if (shopColumns >= 1 && !ShopCardFits())
            {
                errors.Add($"The shop cards leave no room for a pack's picture, amount or price ({nameof(shopColumns)} {shopColumns}, {nameof(shopCardGap)} {shopCardGap}, {nameof(shopRowGap)} {shopRowGap}, {nameof(shopPriceButtonHeight)} {shopPriceButtonHeight}, {nameof(shopAmountFontSize)} {shopAmountFontSize}).");
            }

            var rowWidth = DialogLayout.FaceRect(UiLayout.CoinCardSize, dialogPadding).width - 2f * cardMargin;
            if (!ShopLayout.RowParts(new Vector2(rowWidth, coinCardRowHeight), PackSizes(coinCardPriceWidth)).Fits)
            {
                errors.Add($"A coin-pack card row leaves no room for a pack's picture or amount ({nameof(coinCardRowHeight)} {coinCardRowHeight}, {nameof(coinCardPriceWidth)} {coinCardPriceWidth}).");
            }

            Positive(errors, nameof(leaderboardMedalHeightFraction), leaderboardMedalHeightFraction);
            if (leaderboardMedalHeightFraction > 1f)
            {
                errors.Add($"{nameof(leaderboardMedalHeightFraction)} {leaderboardMedalHeightFraction} makes a medal taller than its row's card.");
            }

            Unit(errors, nameof(medalFaceCenterY), medalFaceCenterY);
            Positive(errors, nameof(medalNumberFontSize), medalNumberFontSize);
        }

        // The tallest grid the kit can need: a card for every pack picture.
        private bool ShopCardFits()
        {
            var area = ShopGridArea;
            var rows = ShopLayout.RowsFor(UiKitSet.CoinPackArtCount, shopColumns);
            var cell = ShopLayout.Cell(area, 0, shopColumns, rows, shopCardGap, shopRowGap);
            return cell.width > 0f && cell.height > 0f && ShopLayout.CardParts(cell.size, PackSizes(coinCardPriceWidth)).Fits;
        }

        /// <summary>The area of the Shop page (<see cref="UiLayout.ShopSize"/>) the pack cards share.</summary>
        public Rect ShopGridArea => ShopLayout.GridArea(UiLayout.ShopSize, dialogPadding, DialogTitleStackDrop, dialogTitleFaceHeight, UiLayout.LineHeight(shopNoteFontSize),
            shopGap, cardMargin);

        // Module 41: the dialog kit's sizes, and what must fit: the ribbon beside the close button on the narrowest
        // dialog with room for its title, an icon with its label on a button, a fill inside its bar, day boxes and event
        // cards inside the frame.
        private void ValidateDialogKit(List<string> errors)
        {
            Positive(errors, nameof(kitButtonFontSize), kitButtonFontSize);
            NotNegative(errors, nameof(kitButtonPadding), kitButtonPadding);
            Positive(errors, nameof(kitButtonIconSize), kitButtonIconSize);
            NotNegative(errors, nameof(kitButtonIconGap), kitButtonIconGap);
            NotNegative(errors, nameof(cardMargin), cardMargin);
            NotNegative(errors, nameof(cardPadding), cardPadding);
            Positive(errors, nameof(sliderBarHeight), sliderBarHeight);
            if (!(barFillInsetFraction >= 0f && barFillInsetFraction < 0.5f))
            {
                errors.Add($"{nameof(barFillInsetFraction)} must be within [0, 0.5) so a fill is left (is {barFillInsetFraction}).");
            }

            if (!(DialogLayout.LabelWidth(dialogButtonSize.x, kitButtonPadding, kitButtonIconSize, kitButtonIconGap) > 0f))
            {
                errors.Add($"{nameof(kitButtonPadding)} {kitButtonPadding} and {nameof(kitButtonIconSize)} {kitButtonIconSize} leave a button no room for its label.");
            }

            if (eventCardSize.x > DialogLayout.FaceRect(UiLayout.WinScreenSize, dialogPadding).width)
            {
                errors.Add($"{nameof(eventCardSize)}.x {eventCardSize.x} does not fit the win screen's panel ({nameof(dialogPadding)} {dialogPadding}).");
            }

            if ((dailyColumns - 1) * dailyDaySpacing.x + dailyDayBoxSize.x > DialogLayout.FaceRect(dailyDialogSize, dialogPadding).width)
            {
                errors.Add($"{nameof(dailyDaySpacing)}.x {dailyDaySpacing.x} and {nameof(dailyDayBoxSize)}.x {dailyDayBoxSize.x} do not fit the calendar's panel ({nameof(dialogPadding)} {dialogPadding}).");
            }

            if (passRowWidth > DialogLayout.FaceRect(eventScreenSize, dialogPadding).width)
            {
                errors.Add($"{nameof(passRowWidth)} {passRowWidth} does not fit the event screens' panel ({nameof(dialogPadding)} {dialogPadding}).");
            }

            ValidateToyDialogs(errors);
            ValidateDialogText(errors);
            ValidateDialogFollowUp(errors);
        }

        // Module 45 follow-up: every dialog text at least its kind's minimum, the panel text style in TMP's ranges, and
        // every text box of the fixed-size dialogs inside its dialog and card, clear of its neighbours, at these sizes.
        private void ValidateDialogText(List<string> errors)
        {
            NotNegative(errors, nameof(dialogTitleLip), dialogTitleLip);
            NotNegative(errors, nameof(cardLip), cardLip);
            Positive(errors, nameof(minHeadlineFontSize), minHeadlineFontSize);
            Positive(errors, nameof(minPanelLineFontSize), minPanelLineFontSize);
            Positive(errors, nameof(minCardTextFontSize), minCardTextFontSize);
            Positive(errors, nameof(minNoteFontSize), minNoteFontSize);
            AtLeast(errors, nameof(panelHeadlineFontSize), panelHeadlineFontSize, nameof(minHeadlineFontSize), minHeadlineFontSize);
            AtLeast(errors, nameof(winCompletedFontSize), winCompletedFontSize, nameof(minHeadlineFontSize), minHeadlineFontSize);
            AtLeast(errors, nameof(introTitleFontSize), introTitleFontSize, nameof(minHeadlineFontSize), minHeadlineFontSize);
            AtLeast(errors, nameof(panelLineFontSize), panelLineFontSize, nameof(minPanelLineFontSize), minPanelLineFontSize);
            AtLeast(errors, nameof(cardTextFontSize), cardTextFontSize, nameof(minCardTextFontSize), minCardTextFontSize);
            AtLeast(errors, nameof(lossCaptionFontSize), lossCaptionFontSize, nameof(minCardTextFontSize), minCardTextFontSize);
            AtLeast(errors, nameof(eventCardTitleFontSize), eventCardTitleFontSize, nameof(minCardTextFontSize), minCardTextFontSize);
            AtLeast(errors, nameof(eventCardGoalFontSize), eventCardGoalFontSize, nameof(minCardTextFontSize), minCardTextFontSize);
            AtLeast(errors, nameof(eventCardNoteFontSize), eventCardNoteFontSize, nameof(minCardTextFontSize), minCardTextFontSize);
            AtLeast(errors, nameof(eventCardRewardFontSize), eventCardRewardFontSize, nameof(minCardTextFontSize), minCardTextFontSize);
            AtLeast(errors, nameof(eventCardGainFontSize), eventCardGainFontSize, nameof(minCardTextFontSize), minCardTextFontSize);
            AtLeast(errors, nameof(dialogNoteFontSize), dialogNoteFontSize, nameof(minNoteFontSize), minNoteFontSize);
            Within(errors, nameof(panelTextOutlineWidth), panelTextOutlineWidth, 0f, 1f);
            Within(errors, nameof(panelTextDropOffset) + ".x", panelTextDropOffset.x, -1f, 1f);
            Within(errors, nameof(panelTextDropOffset) + ".y", panelTextDropOffset.y, -1f, 1f);
            Within(errors, nameof(panelTextDropDilate), panelTextDropDilate, -1f, 1f);
            Within(errors, nameof(panelTextDropSoftness), panelTextDropSoftness, 0f, 1f);
            Opaque(errors, nameof(panelTextOutlineColor), panelTextOutlineColor);
            Opaque(errors, nameof(panelTextDropColor), panelTextDropColor);

            var column = new List<DialogSpan>();
            var card = new List<DialogSpan>();
            FixedDialogRows.HeartRefillColumn(this, column, card, out var heartCard);
            Fits(errors, FixedDialogRows.Problem("Heart refill", UiLayout.HeartRefillSize, this, column, card, heartCard));
            column.Clear();
            card.Clear();
            FixedDialogRows.PurchaseColumn(this, column, card, out var boosterCard);
            Fits(errors, FixedDialogRows.Problem("Booster purchase", UiLayout.PurchaseSize, this, column, card, boosterCard));
            column.Clear();
            card.Clear();
            FixedDialogRows.ContinueColumn(this, column, card, out var reasonCard);
            Fits(errors, FixedDialogRows.Problem("The continue offer", UiLayout.ContinueOfferSize, this, column, card, reasonCard));
            column.Clear();
            card.Clear();
            FixedDialogRows.DefeatedColumn(this, column, card, out var defeatedCard);
            Fits(errors, FixedDialogRows.Problem("The Defeated card", UiLayout.DefeatedSize, this, column, card, defeatedCard));
            column.Clear();
            card.Clear();
            FixedDialogRows.FreePlayResultColumn(this, column, card, out var freePlayCard);
            Fits(errors, FixedDialogRows.Problem("The free play result card", UiLayout.DefeatedSize, this, column, card, freePlayCard));
            column.Clear();
            FixedDialogRows.NoticeColumn(this, column);
            Fits(errors, FixedDialogRows.Problem("The notice", UiLayout.NoticeSize, this, column, null, default));

            // The win screen's "Completed!" between the title plate and the coin row.
            var win = UiLayout.WinScreenSize;
            var completedTop = EventCardLayout.SubtitleY(win.y) + UiLayout.LineHeight(winCompletedFontSize) / 2f;
            var completedBottom = EventCardLayout.SubtitleY(win.y) - UiLayout.LineHeight(winCompletedFontSize) / 2f;
            if (completedTop > win.y / 2f - DialogTitleStackDrop - dialogTitleFaceHeight / 2f
                || completedBottom < EventCardLayout.CoinCardsY(win.y) + UiLayout.RewardCardSize.y / 2f)
            {
                errors.Add($"The win screen: \"Completed!\" at {nameof(winCompletedFontSize)} {winCompletedFontSize} does not fit between the title plate and the coin.");
            }
        }

        private static void AtLeast(List<string> errors, string name, float value, string minimumName, float minimum)
        {
            if (value < minimum)
            {
                errors.Add($"{name} {value} is below {minimumName} {minimum}.");
            }
        }

        private static void Fits(List<string> errors, string problem)
        {
            if (problem != null)
            {
                errors.Add(problem + " Move the row or raise the dialog's size.");
            }
        }

        // Module 45 (D80): the toy dialog pieces, and what must fit: the title plate beside the close button on the
        // narrowest dialog, the close inside the screen on the widest dialog that shows one, a row icon clear of its label.
        private void ValidateToyDialogs(List<string> errors)
        {
            Positive(errors, nameof(dialogPanelScale), dialogPanelScale);
            NotNegative(errors, nameof(dialogPadding) + ".x", dialogPadding.x);
            NotNegative(errors, nameof(dialogPadding) + ".y", dialogPadding.y);
            Opaque(errors, nameof(dialogPanelFaceColor), dialogPanelFaceColor);
            Positive(errors, nameof(dialogTitleFaceHeight), dialogTitleFaceHeight);
            Positive(errors, nameof(dialogTitleMinWidth), dialogTitleMinWidth);
            NotNegative(errors, nameof(dialogTitlePadding), dialogTitlePadding);
            NotNegative(errors, nameof(dialogTitleSideGap), dialogTitleSideGap);
            Positive(errors, nameof(dialogTitleFontSize), dialogTitleFontSize);
            Positive(errors, nameof(closeFaceWidth), closeFaceWidth);
            Positive(errors, nameof(dialogButtonSize) + ".x", dialogButtonSize.x);
            Positive(errors, nameof(dialogButtonSize) + ".y", dialogButtonSize.y);
            Positive(errors, nameof(wideButtonSize) + ".x", wideButtonSize.x);
            Positive(errors, nameof(wideButtonSize) + ".y", wideButtonSize.y);
            Positive(errors, nameof(cardPartScale), cardPartScale);
            Opaque(errors, nameof(cardTextColor), cardTextColor);
            Opaque(errors, nameof(cardIconColor), cardIconColor);
            Positive(errors, nameof(rowIconSize), rowIconSize);
            Positive(errors, nameof(sliderKnobFaceSize), sliderKnobFaceSize);
            if (dialogTitleMaxWidth < dialogTitleMinWidth)
            {
                errors.Add($"{nameof(dialogTitleMaxWidth)} {dialogTitleMaxWidth} is below {nameof(dialogTitleMinWidth)} {dialogTitleMinWidth}.");
            }

            var narrowest = new Vector2(Mathf.Min(featureCardSize.x, UiLayout.CoinCardSize.x), UiLayout.CoinCardSize.y);
            var plate = DialogLayout.TitlePlateMaxWidth(narrowest, closeFaceWidth, closeFaceOffset, dialogTitleSideGap, dialogTitleMaxWidth);
            if (plate < dialogTitleMinWidth)
            {
                errors.Add($"{nameof(closeFaceWidth)} {closeFaceWidth}, {nameof(closeFaceOffset)} {closeFaceOffset} and {nameof(dialogTitleSideGap)} {dialogTitleSideGap} leave the title plate ({plate}) narrower than {nameof(dialogTitleMinWidth)} {dialogTitleMinWidth} on a dialog {narrowest.x} wide.");
            }

            var widest = Mathf.Max(Mathf.Max(UiLayout.CreditsSize.x, eventScreenSize.x), dailyDialogSize.x);
            if (DialogLayout.CloseRight(widest, closeFaceWidth, closeFaceOffset) > Layout.ReferenceHalfWidth)
            {
                errors.Add($"{nameof(closeFaceOffset)} {closeFaceOffset} and {nameof(closeFaceWidth)} {closeFaceWidth} put the close button past the screen's edge on a dialog {widest} wide.");
            }

            if (rowIconSize / 2f > UiLayout.RowLabelLeft - UiLayout.RowIconX)
            {
                errors.Add($"{nameof(rowIconSize)} {rowIconSize} reaches the row's label.");
            }
        }

        // Module 41 follow-up: the confirm card, the loss rows, the settings rows and switch, an event card's rewards.
        private void ValidateDialogFollowUp(List<string> errors)
        {
            Positive(errors, nameof(confirmGap), confirmGap);
            Positive(errors, nameof(lossRowIconSize), lossRowIconSize);
            Positive(errors, nameof(lossAmountFontSize), lossAmountFontSize);
            Positive(errors, nameof(lossCaptionFontSize), lossCaptionFontSize);
            NotNegative(errors, nameof(lossCaptionGap), lossCaptionGap);
            NotNegative(errors, nameof(lossRowGap), lossRowGap);
            NotNegative(errors, nameof(lossPairGap), lossPairGap);
            Positive(errors, nameof(soundSwitchSize) + ".y", soundSwitchSize.y);
            if (!(soundSwitchSize.x > soundSwitchSize.y && soundSwitchSize.x <= UiLayout.SliderWidth))
            {
                errors.Add($"{nameof(soundSwitchSize)}.x {soundSwitchSize.x} must be longer than the switch is tall and at most the slider's {UiLayout.SliderWidth}.");
            }

            Positive(errors, nameof(eventCardRewardIconSize), eventCardRewardIconSize);
            Positive(errors, nameof(eventCardRewardFontSize), eventCardRewardFontSize);
            NotNegative(errors, nameof(eventCardRewardGap), eventCardRewardGap);
            NotNegative(errors, nameof(eventCardRewardIconGap), eventCardRewardIconGap);
            if (eventCardRewardIconSize > eventCardSize.y / 2f)
            {
                errors.Add($"{nameof(eventCardRewardIconSize)} {eventCardRewardIconSize} is too tall for an event card's note line ({nameof(eventCardSize)}.y {eventCardSize.y}).");
            }

            // Module 41 review fixes: the content-sized dialogs, the intro card's art and the larger texts.
            NotNegative(errors, nameof(dialogStackGap), dialogStackGap);
            Positive(errors, nameof(introTitleFontSize), introTitleFontSize);
            Within(errors, nameof(introArtFill), introArtFill, 0f, 1f);
            Positive(errors, nameof(introArtFill), introArtFill);
            Positive(errors, nameof(streakRewardFontSize), streakRewardFontSize);
            Positive(errors, nameof(eventCardTitleFontSize), eventCardTitleFontSize);
            Positive(errors, nameof(eventCardGoalFontSize), eventCardGoalFontSize);
            Positive(errors, nameof(eventCardGoalWidth), eventCardGoalWidth);
            Positive(errors, nameof(eventCardNoteFontSize), eventCardNoteFontSize);
            Positive(errors, nameof(creditsFontSize), creditsFontSize);
            Positive(errors, nameof(creditsPageLabelWidth), creditsPageLabelWidth);
            NotNegative(errors, nameof(creditsPageGap), creditsPageGap);
            var pageRow = DialogLayout.PageRowWidth(dialogButtonSize.x, creditsPageLabelWidth, creditsPageGap);
            if (pageRow > DialogLayout.FaceRect(UiLayout.CreditsSize, dialogPadding).width)
            {
                errors.Add($"{nameof(creditsPageLabelWidth)} {creditsPageLabelWidth} and {nameof(creditsPageGap)} {creditsPageGap} make the Credits page row " +
                           $"({pageRow}) wider than the page.");
            }
            if (UiLayout.LineHeight(eventCardTitleFontSize) + UiLayout.LineHeight(eventCardNoteFontSize) + eventCardBarHeight > eventCardSize.y)
            {
                errors.Add($"{nameof(eventCardSize)}.y {eventCardSize.y} is too short for the title, the bar and the note line.");
            }

            // The tallest warning (every line) still fits the reference screen.
            if (DialogLayout.ConfirmHeight(UiLayout.MaxLossLines, ConfirmSizes) > 2f * Layout.ReferenceHalfHeight)
            {
                errors.Add($"{nameof(confirmGap)} {confirmGap} and the loss row sizes make a warning of {UiLayout.MaxLossLines} rows taller than the screen.");
            }
        }

        // Module 39: icon sizes, the tab icon and label, the win screen text and cards, node states.
        private void ValidateVisualPass(List<string> errors)
        {
            Positive(errors, nameof(tabIconSize), tabIconSize);
            Within(errors, nameof(tabCurrentIconScale), tabCurrentIconScale, 1f, TabBarLayout.MaxCurrentIconScale);
            // Module 48: the label may sit a little above the bar's centre line on the taller bar; it stays inside the bar.
            Within(errors, nameof(tabLabelDrop), tabLabelDrop, -tabBarHeight / 2f, tabBarHeight / 2f);
            if (!TabBarLayout.LabelClearsIcon(tabIconSize, tabCurrentIconScale, tabIconLift, tabLabelDrop, tabFontSize))
            {
                errors.Add($"{nameof(tabIconLift)} and {nameof(tabLabelDrop)} leave the tab label under the icon (icon {tabIconSize}, label font {tabFontSize}).");
            }

            Positive(errors, nameof(medallionIconFraction), medallionIconFraction);
            Within(errors, nameof(medallionIconLift), medallionIconLift, 0f, 1f);
            Positive(errors, nameof(winCompletedFontSize), winCompletedFontSize);
            Positive(errors, nameof(winCoinFontSize), winCoinFontSize);

            Positive(errors, nameof(eventCardIconSize), eventCardIconSize);
            Positive(errors, nameof(eventCardCheckSize), eventCardCheckSize);
            NotNegative(errors, nameof(eventCardCheckGap), eventCardCheckGap);
            Positive(errors, nameof(eventCardNoteIconSize), eventCardNoteIconSize);
            if (!(EventCardLayout.BarWidth(eventCardSize, eventCardCheckSize, eventCardCheckGap, eventCardGoalWidth) > 0f))
            {
                errors.Add($"{nameof(eventCardCheckSize)} and {nameof(eventCardCheckGap)} leave no room for an event card's bar (card {eventCardSize.x} wide).");
            }

            Within(errors, nameof(streakChestIconFraction), streakChestIconFraction, 0f, 1f);
            Positive(errors, nameof(streakChestIconFraction), streakChestIconFraction);
            Positive(errors, nameof(lineIconSize), lineIconSize);
            NotNegative(errors, nameof(lineIconGap), lineIconGap);

            // Module 39 follow-up: the win screen rewards on a glow, the shared amount size, the calendar rows.
            Positive(errors, nameof(winRewardIconSize), winRewardIconSize);
            if (!RewardCardLayout.Fits(winRewardIconSize, winCoinFontSize))
            {
                errors.Add($"{nameof(winRewardIconSize)} {winRewardIconSize} with {nameof(winCoinFontSize)} {winCoinFontSize} does not fit a reward slot.");
            }

            Opaque(errors, nameof(rewardGlowColor), rewardGlowColor);
            Unit(errors, nameof(rewardGlowAlpha), rewardGlowAlpha);
            Positive(errors, nameof(rewardGlowSizeFraction), rewardGlowSizeFraction);
            if (!(RewardIconLayout.GlowCoreFraction * rewardGlowSizeFraction <= 1f))
            {
                errors.Add($"{nameof(rewardGlowSizeFraction)} {rewardGlowSizeFraction} makes the glow's solid core wider than the reward icon.");
            }
            Positive(errors, nameof(rewardAmountFontPerSide), rewardAmountFontPerSide);
            NotNegative(errors, nameof(rewardAmountGapFraction), rewardAmountGapFraction);
            AtLeastOne(errors, nameof(dailyRewardsPerRow), dailyRewardsPerRow);
            NotNegative(errors, nameof(dailyRewardGap), dailyRewardGap);

            // Module 46: the chest step number on the chest (the pill is gone), at least card text size.
            Positive(errors, nameof(streakWinsFontSize), streakWinsFontSize);
        }

        // Module 40: the kit map's sizes, and what must fit: pills and nodes clear of each other, the bars in the column.
        private void ValidateKitMap(List<string> errors)
        {
            const float ColumnWidth = 2f * Layout.ReferenceHalfWidth;
            Positive(errors, nameof(nodeSize), nodeSize);
            Positive(errors, nameof(nodeCheckSize), nodeCheckSize);
            Positive(errors, nameof(nodeNumberFontSize), nodeNumberFontSize);
            Positive(errors, nameof(nodeLabelFontSize), nodeLabelFontSize);
            Positive(errors, nameof(nodeLabelPillHeight), nodeLabelPillHeight);
            Positive(errors, nameof(nodeLabelDrop), nodeLabelDrop);
            Opaque(errors, nameof(hardLabelColor), hardLabelColor);
            Opaque(errors, nameof(veryHardLabelColor), veryHardLabelColor);
            Positive(errors, nameof(pathWidth), pathWidth);
            NotNegative(errors, nameof(pillTextPadding), pillTextPadding);
            AtLeastOne(errors, nameof(pathPiecesPerGap), pathPiecesPerGap);
            NotNegative(errors, nameof(pathPieceOverlap), pathPieceOverlap);
            Opaque(errors, nameof(edgeFadeTopColor), edgeFadeTopColor);
            Opaque(errors, nameof(edgeFadeBottomColor), edgeFadeBottomColor);
            Positive(errors, nameof(edgeFadeTopHeight), edgeFadeTopHeight);
            Positive(errors, nameof(edgeFadeBottomHeight), edgeFadeBottomHeight);
            if (devButtonDiameter > medallionSize)
            {
                errors.Add($"{nameof(devButtonDiameter)} {devButtonDiameter} must not exceed its slot ({nameof(medallionSize)} {medallionSize}).");
            }

            // Module 43: the tier plate of the current node, at its largest pulse, stays clear of the node below.
            if (!MapPath.LabelClearsNodeBelow(mapNodeSpacing, nodeFaceHeight, nodeLabelDrop, nodeLabelPillHeight, currentNodeScale * currentPulseScale))
            {
                errors.Add($"{nameof(mapNodeSpacing)} {mapNodeSpacing} lets the current node's tier plate ({nameof(nodeLabelDrop)} {nodeLabelDrop}) reach the node below ({nameof(nodeFaceHeight)} {nodeFaceHeight}).");
            }

            ValidateToyMap(errors);

            NotNegative(errors, nameof(topBarMargin), topBarMargin);
            NotNegative(errors, nameof(topBarGap), topBarGap);
            Positive(errors, nameof(topBarPillHeight), topBarPillHeight);
            Positive(errors, nameof(topBarIconSize), topBarIconSize);
            NotNegative(errors, nameof(topBarIconOverlap), topBarIconOverlap);
            Positive(errors, nameof(topBarPlusSize), topBarPlusSize);
            Within(errors, nameof(topBarPlusIconFraction), topBarPlusIconFraction, 0f, 1f);
            Positive(errors, nameof(topBarSettingsSize), topBarSettingsSize);
            Within(errors, nameof(topBarSettingsIconFraction), topBarSettingsIconFraction, 0f, 1f);
            NotNegative(errors, nameof(topBarTextGap), topBarTextGap);
            Positive(errors, nameof(topBarMinFontSize), topBarMinFontSize);
            Positive(errors, nameof(heartCountFontSize), heartCountFontSize);
            if (!(topBarMinFontSize <= topBarFontSize))
            {
                errors.Add($"{nameof(topBarMinFontSize)} must not exceed {nameof(topBarFontSize)} (is {topBarMinFontSize}).");
            }

            var parts = TopBarLayout.From(new Rect(0f, 0f, ColumnWidth, UiLayout.TopBarHeight), TopBarSizes);
            if (!(parts.HeartText.width > 0f))
            {
                errors.Add($"{nameof(topBarIconSize)}, {nameof(topBarPlusSize)} and {nameof(topBarGap)} leave no room for the text in the top bar's pills.");
            }

            // Module 47 (D82): the avatar button at the left; the pills keep their minimum widths and nothing overlaps.
            // The menu column is the 18-unit reference width on every D61 aspect, so this one check covers them all.
            Positive(errors, nameof(topBarAvatarSize), topBarAvatarSize);
            Positive(errors, nameof(topBarHeartPillMinWidth), topBarHeartPillMinWidth);
            Positive(errors, nameof(topBarCoinPillMinWidth), topBarCoinPillMinWidth);
            if (parts.HeartPill.width < topBarHeartPillMinWidth - TopBarLayout.FitTolerance)
            {
                errors.Add($"The heart pill is {parts.HeartPill.width} wide, less than {nameof(topBarHeartPillMinWidth)} {topBarHeartPillMinWidth}; check "
                    + $"{nameof(topBarMargin)}, {nameof(topBarGap)}, {nameof(topBarAvatarSize)} and {nameof(topBarSettingsSize)}.");
            }

            if (parts.CoinPill.width < topBarCoinPillMinWidth - TopBarLayout.FitTolerance)
            {
                errors.Add($"The coin pill is {parts.CoinPill.width} wide, less than {nameof(topBarCoinPillMinWidth)} {topBarCoinPillMinWidth}; check "
                    + $"{nameof(topBarMargin)}, {nameof(topBarGap)}, {nameof(topBarAvatarSize)} and {nameof(topBarSettingsSize)}.");
            }

            if (!parts.IsClear(TopBarSizes))
            {
                errors.Add($"The top bar's parts overlap or leave the bar: check {nameof(topBarAvatarSize)}, {nameof(topBarGap)} and {nameof(topBarMargin)}.");
            }

            Positive(errors, nameof(sidePillHeight), sidePillHeight);
            Positive(errors, nameof(sidePillMinWidth), sidePillMinWidth);
            Positive(errors, nameof(sidePillFontSize), sidePillFontSize);
            Positive(errors, nameof(badgeFontSize), badgeFontSize);
            Positive(errors, nameof(devButtonDiameter), devButtonDiameter);
            Positive(errors, nameof(devFontSize), devFontSize);
            var iconOverflow = Mathf.Max(0f, SideButtonLayout.IconOverflow(medallionSize, medallionIconFraction, medallionIconLift));
            if (SideButtonLayout.Reach(medallionSize, sidePillDrop, sidePillHeight) + iconOverflow > medallionSize / 2f + medallionGap)
            {
                errors.Add($"{nameof(medallionGap)} {medallionGap} is too small for the number pill ({nameof(sidePillDrop)} {sidePillDrop}, {nameof(sidePillHeight)} {sidePillHeight}) over the next icon ({nameof(medallionIconFraction)} {medallionIconFraction}, {nameof(medallionIconLift)} {medallionIconLift}).");
            }

            if (iconOverflow > UiLayout.SideButtonTopGap + (UiLayout.TopBarHeight - topBarIconSize) / 2f)
            {
                errors.Add($"{nameof(medallionIconFraction)} {medallionIconFraction} with {nameof(medallionIconLift)} {medallionIconLift} reaches the top bar's icons.");
            }

            Positive(errors, nameof(tabSelectedWidth), tabSelectedWidth);
            if (tabSelectedWidth * LoopBlast.UI.MapTabsPresenter.TabCount > ColumnWidth)
            {
                errors.Add($"{nameof(tabSelectedWidth)} is too wide for {LoopBlast.UI.MapTabsPresenter.TabCount} tabs in the reference column (is {tabSelectedWidth}).");
            }

            ValidateMapFit(errors);
        }

        // Module 48 (D83): the larger parts, and nothing on the map screen off the screen or overlapping. The 9:16
        // reference is the tightest D61 aspect (the menu column is 18 x 32 or taller on every one), and MapScreenFitTests
        // runs the same check on each aspect with its safe areas.
        private void ValidateMapFit(List<string> errors)
        {
            Positive(errors, nameof(nodeLabelMinWidth), nodeLabelMinWidth);
            if (!(nodeLabelMaxWidth >= nodeLabelMinWidth))
            {
                errors.Add($"{nameof(nodeLabelMaxWidth)} {nodeLabelMaxWidth} must not be below {nameof(nodeLabelMinWidth)} {nodeLabelMinWidth}.");
            }

            Positive(errors, nameof(tabStripHeight), tabStripHeight);
            if (tabStripHeight > tabBarHeight)
            {
                errors.Add($"{nameof(tabStripHeight)} {tabStripHeight} must not exceed {nameof(tabBarHeight)} {tabBarHeight}.");
            }

            Unit(errors, nameof(tabSelectedLowerReach), tabSelectedLowerReach);
            NotNegative(errors, nameof(tabBottomMargin), tabBottomMargin);
            NotNegative(errors, nameof(dialogPanelLip), dialogPanelLip);
            var reference = ScreenLayout.Compute(new Vector2(ReferenceScreenWidth, ReferenceScreenHeight),
                new Rect(0f, 0f, ReferenceScreenWidth, ReferenceScreenHeight));
            var layout = MenuLayout.From(reference, tabBarHeight, tabStripHeight, TabSelectedReach);
            errors.AddRange(MapScreenFit.Problems(layout, MapFitSizes));
        }

        // The 1080 x 1920 capture size the map's sizes are written for (9:16).
        private const float ReferenceScreenWidth = 1080f;
        private const float ReferenceScreenHeight = 1920f;

        /// <summary>The smallest font size the map accepts (Module 43): 30 px at 1080 x 1920 (ART-STYLE section 5), at 6 px per font size unit.</summary>
        public const float MinTextFontSize = 5f;

        // Module 43: the Play button, the glow, the raised tab and the map's text no smaller than 30 px.
        private void ValidateToyMap(List<string> errors)
        {
            Positive(errors, nameof(nodeFaceHeight), nodeFaceHeight);
            Positive(errors, nameof(playButtonSize) + ".x", playButtonSize.x);
            Positive(errors, nameof(playButtonSize) + ".y", playButtonSize.y);
            Positive(errors, nameof(playButtonFontSize), playButtonFontSize);
            NotNegative(errors, nameof(playIconClearance), playIconClearance);
            NotNegative(errors, nameof(playButtonLip), playButtonLip);
            NotNegative(errors, nameof(currentNodeRestGap), currentNodeRestGap);
            Positive(errors, nameof(nodeGlowSize), nodeGlowSize);
            Unit(errors, nameof(nodeGlowColor) + ".a", nodeGlowColor.a);
            Positive(errors, nameof(tabSelectedHeight), tabSelectedHeight);
            Opaque(errors, nameof(tabBarFillColor), tabBarFillColor);
            NotNegative(errors, nameof(topBarPlusInset), topBarPlusInset);
            // Module 43 follow-up: the Play button's lip clears the selected tab's icon (it overflows the plate), not only the plate.
            if (!MenuLayout.PlayClearsSelectedIcon(PlayButtonFaceLift, playButtonLip, SelectedIconTop, playIconClearance)
                || !(PlayButtonFaceLift - playButtonLip > tabRaise))
            {
                errors.Add($"{nameof(playIconClearance)} {playIconClearance} and {nameof(playButtonLip)} {playButtonLip} let the Play button reach the selected tab's icon ({nameof(tabIconLift)} {tabIconLift}, {nameof(tabIconSize)} {tabIconSize}, {nameof(tabCurrentIconScale)} {tabCurrentIconScale}).");
            }

            // The bottom fade reaches up behind the whole button.
            if (!(edgeFadeBottomHeight >= PlayButtonFaceLift + playButtonSize.y))
            {
                errors.Add($"{nameof(edgeFadeBottomHeight)} {edgeFadeBottomHeight} stops below the Play button's top ({PlayButtonFaceLift + playButtonSize.y} above the tab bar).");
            }

            if (!(tabSelectedHeight > tabRaise))
            {
                errors.Add($"{nameof(tabSelectedHeight)} {tabSelectedHeight} must exceed {nameof(tabRaise)} {tabRaise}.");
            }

            if (!TabBarLayout.LabelOnPlate(tabBarHeight, tabLabelDrop, tabRaise, tabSelectedHeight))
            {
                errors.Add($"{nameof(tabLabelDrop)} {tabLabelDrop} puts the selected tab's label below its plate ({nameof(tabSelectedHeight)} {tabSelectedHeight}).");
            }

            if (playButtonSize.x > 2f * Layout.ReferenceHalfWidth)
            {
                errors.Add($"{nameof(playButtonSize)}.x {playButtonSize.x} is wider than the reference column.");
            }

            // Module 48 follow-up: the resting current node, clear of the Play button and inside the pick band, is checked by
            // MapScreenFit (ValidateMapFit) with the other map parts.

            MinText(errors, nameof(nodeNumberFontSize), nodeNumberFontSize);
            MinText(errors, nameof(nodeLabelFontSize), nodeLabelFontSize);
            MinText(errors, nameof(topBarFontSize), topBarFontSize);
            MinText(errors, nameof(topBarMinFontSize), topBarMinFontSize);
            MinText(errors, nameof(heartCountFontSize), heartCountFontSize);
            MinText(errors, nameof(sidePillFontSize), sidePillFontSize);
            MinText(errors, nameof(badgeFontSize), badgeFontSize);
            MinText(errors, nameof(devFontSize), devFontSize);
            MinText(errors, nameof(tabFontSize), tabFontSize);
            MinText(errors, nameof(playButtonFontSize), playButtonFontSize);
        }

        private static void MinText(List<string> errors, string name, float fontSize)
        {
            if (!(fontSize >= MinTextFontSize))
            {
                errors.Add($"{name} {fontSize} is below the smallest text size {MinTextFontSize} (30 px).");
            }
        }

        /// <summary>
        /// Whether the event views can draw <paramref name="settings"/> (Module 37): no more Pixel Pass tiers than
        /// <see cref="PassMaxTiers"/> rows and no more Win Streak checkpoints than <see cref="StreakMaxCheckpoints"/>
        /// chests. Every problem, named; empty when it fits.
        /// </summary>
        public IReadOnlyList<string> ValidateEvents(EventSettings settings)
        {
            var errors = new List<string>();
            if (settings == null)
            {
                errors.Add("There are no event settings.");
                return errors;
            }

            if (settings.PassTiers.Count > passMaxTiers)
            {
                errors.Add($"The Pixel Pass has {settings.PassTiers.Count} tiers; the screen holds {passMaxTiers} ({nameof(passMaxTiers)}).");
            }

            if (settings.Checkpoints.Count > streakMaxCheckpoints)
            {
                errors.Add($"The Win Streak has {settings.Checkpoints.Count} checkpoints; the screen holds {streakMaxCheckpoints} ({nameof(streakMaxCheckpoints)}).");
            }

            for (var i = 0; i < settings.PassTiers.Count; i++)
            {
                var tier = settings.PassTiers[i];
                if (tier != null && (tier.Free.Count > passRewardsPerSide || tier.Paid.Count > passRewardsPerSide))
                {
                    errors.Add($"Pixel Pass tier {i + 1} has more than {passRewardsPerSide} rewards on one side ({nameof(passRewardsPerSide)}).");
                }
            }

            for (var i = 0; i < settings.Checkpoints.Count; i++)
            {
                var checkpoint = settings.Checkpoints[i];
                if (checkpoint != null && checkpoint.Free.Count > streakRewardsPerChest)
                {
                    errors.Add($"Win Streak checkpoint {i + 1} has {checkpoint.Free.Count} rewards; a chest row holds {streakRewardsPerChest} ({nameof(streakRewardsPerChest)}).");
                }
            }

            return errors;
        }

        /// <summary>
        /// Whether the calendar view can draw <paramref name="config"/>'s calendar: no more days than its
        /// <see cref="DailyColumns"/> x <see cref="DailyRows"/> boxes, no day with more than
        /// <see cref="DailyMaxRewardsPerDay"/> rewards. Every problem, named; empty when it fits.
        /// </summary>
        public IReadOnlyList<string> ValidateCalendar(MetaConfig config)
        {
            var errors = new List<string>();
            var boxes = dailyColumns * dailyRows;
            if (config.DailyCalendar.Count > boxes)
            {
                errors.Add($"The calendar has {config.DailyCalendar.Count} days; the view holds {boxes} ({nameof(dailyColumns)} x {nameof(dailyRows)}).");
            }

            for (var i = 0; i < config.DailyCalendar.Count; i++)
            {
                if (config.DailyCalendar[i].Count > dailyMaxRewardsPerDay)
                {
                    errors.Add($"Calendar day {i + 1} has {config.DailyCalendar[i].Count} rewards; a box holds {dailyMaxRewardsPerDay}.");
                }
            }

            return errors;
        }

        private static void AtLeastOne(List<string> errors, string name, int value)
        {
            if (value < 1)
            {
                errors.Add($"{name} must be at least 1 (is {value}).");
            }
        }

        private static void Positive(List<string> errors, string name, float value)
        {
            if (!(value > 0f))
            {
                errors.Add($"{name} must be above 0 (is {value}).");
            }
        }

        private static void NotNegative(List<string> errors, string name, float value)
        {
            if (!(value >= 0f))
            {
                errors.Add($"{name} cannot be negative (is {value}).");
            }
        }

        private static void Unit(List<string> errors, string name, float value) => Within(errors, name, value, 0f, 1f);

        private static void Within(List<string> errors, string name, float value, float min, float max)
        {
            if (!(value >= min && value <= max))
            {
                errors.Add($"{name} must be within {min}..{max} (is {value}).");
            }
        }

        private static void Opaque(List<string> errors, string name, Color value)
        {
            if (value.a < 1f)
            {
                errors.Add($"{name} must be opaque (alpha is {value.a}).");
            }
        }
    }
}
