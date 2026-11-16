using System.Collections.Generic;
using LoopBlast.Meta;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Every tunable of the menus and of the tier tint (Module 31, D51, D65):
    /// colour tokens, dialog and press motion, map spacing and scroll, and the
    /// representative ad wait. Read only by views; Meta numbers stay in
    /// MetaConfig. Lives at Assets/Resources/UiConfig.asset, created by
    /// Loop Blast > Setup Menu Scene (or Setup Game Scene) and brought back to
    /// these defaults by Loop Blast > UI > Apply UI Config Defaults.
    /// </summary>
    [CreateAssetMenu(menuName = "Loop Blast/UI Config", fileName = "UiConfig")]
    public sealed class UiConfig : ScriptableObject
    {
        [Header("Tier colours (D65)")]
        [SerializeField] private Color normalTint = new Color32(0x6F, 0x8B, 0xE8, 0xFF);
        [SerializeField] private Color hardTint = new Color32(0xE2, 0x53, 0x6A, 0xFF);
        [SerializeField] private Color veryHardTint = new Color32(0xB3, 0x24, 0x3C, 0xFF);
        [SerializeField] private float tierTintStrength = 0.65f;

        [Header("Panels, buttons, text (D51)")]
        [SerializeField] private Color panelColor = new Color32(0xF3, 0xEE, 0xFF, 0xFF);
        [SerializeField] private Color panelInnerColor = new Color32(0xDC, 0xD3, 0xF5, 0xFF);
        [SerializeField] private Color buttonColor = new Color32(0x7E, 0xD9, 0x57, 0xFF);
        [SerializeField] private Color buttonShadowColor = new Color32(0x4E, 0x9E, 0x35, 0xFF);
        [SerializeField] private Color secondaryButtonColor = new Color32(0x5B, 0x9B, 0xE8, 0xFF);
        [SerializeField] private Color secondaryButtonShadowColor = new Color32(0x3A, 0x6C, 0xB5, 0xFF);
        [SerializeField] private Color buttonDisabledColor = new Color32(0xB9, 0xB4, 0xC9, 0xFF);
        [SerializeField] private Color buttonDisabledShadowColor = new Color32(0x8E, 0x89, 0x9E, 0xFF);
        [SerializeField] private Color textColor = new Color32(0x4A, 0x3F, 0x78, 0xFF);
        [SerializeField] private Color buttonTextColor = Color.white;
        [SerializeField] private Color backdropColor = new Color(0f, 0f, 0f, 0.55f);
        [SerializeField] private Color topBarColor = new Color32(0x3E, 0x44, 0x70, 0xFF);
        [SerializeField] private Color heartColor = new Color32(0xFF, 0x5A, 0x6E, 0xFF);
        [SerializeField] private Color coinColor = new Color32(0xFF, 0xC9, 0x3C, 0xFF);

        [Header("Map nodes")]
        [SerializeField] private Color checkColor = Color.white;
        [SerializeField] private Color connectorColor = new Color(1f, 1f, 1f, 0.6f);
        [SerializeField] private float lockedNodeDim = 0.45f;
        [SerializeField] private float currentNodeScale = 1.25f;
        [SerializeField] private float currentPulseScale = 1.08f;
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
        [SerializeField] private float mapNodeSpacing = 4.4f;
        [SerializeField] private float mapScrollWheelStep = 2f;
        [SerializeField] private float mapScrollDecay = 6f;
        [SerializeField] private float mapDragThreshold = 0.25f;
        [SerializeField] private float markerMoveSeconds = 0.6f;

        [Header("Representative ad")]
        [SerializeField] private float adWaitSeconds = 1.5f;

        [Header("Sliders (Module 32)")]
        [SerializeField] private float sliderStep = 0.05f;
        [SerializeField] private Color sliderTrackColor = new Color32(0xB9, 0xB4, 0xC9, 0xFF);
        [SerializeField] private Color sliderFillColor = new Color32(0x7E, 0xD9, 0x57, 0xFF);
        [SerializeField] private Color sliderKnobColor = Color.white;

        [Header("Shop (Module 32)")]
        [SerializeField] private Color ribbonPopularColor = new Color32(0xFF, 0x8A, 0x3D, 0xFF);
        [SerializeField] private Color ribbonBestColor = new Color32(0xE2, 0x53, 0x6A, 0xFF);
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
        [SerializeField] private Color temporaryRowFrameColor = new Color32(0xFF, 0xE0, 0x8A, 0xFF);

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

        /// <summary>Tint of the temporary row's frames, so they read apart from the normal Slots.</summary>
        public Color TemporaryRowFrameColor => temporaryRowFrameColor;

        /// <summary>Volume slider step: values snap to multiples of it (0.05, Module 32).</summary>
        public float SliderStep => sliderStep;

        /// <summary>The slider's empty track.</summary>
        public Color SliderTrackColor => sliderTrackColor;

        /// <summary>The slider's filled part, left of the knob.</summary>
        public Color SliderFillColor => sliderFillColor;

        /// <summary>The slider's knob.</summary>
        public Color SliderKnobColor => sliderKnobColor;

        /// <summary>The "Popular" ribbon of a shop pack.</summary>
        public Color RibbonPopularColor => ribbonPopularColor;

        /// <summary>The "Best" ribbon of a shop pack.</summary>
        public Color RibbonBestColor => ribbonBestColor;

        /// <summary>Coins in the burst that flies from a bought pack to the top bar counter (pooled at map creation).</summary>
        public int CoinBurstCount => coinBurstCount;

        /// <summary>Flight time of one burst coin.</summary>
        public float CoinBurstSeconds => coinBurstSeconds;

        /// <summary>Delay between two burst coins leaving.</summary>
        public float CoinBurstStagger => coinBurstStagger;

        /// <summary>Normal nodes on the map (in a level, Normal keeps the level UI's own colours).</summary>
        public Color NormalTint => normalTint;

        /// <summary>Hard nodes and the Hard level UI (red family, D65).</summary>
        public Color HardTint => hardTint;

        /// <summary>Very Hard nodes and the Very Hard level UI (deeper red, D65).</summary>
        public Color VeryHardTint => veryHardTint;

        /// <summary>How far a tinted level element moves from its own colour toward the tier colour, 0..1.</summary>
        public float TierTintStrength => tierTintStrength;

        /// <summary>Dialog panel (outer).</summary>
        public Color PanelColor => panelColor;

        /// <summary>Dialog panel (inner, darker).</summary>
        public Color PanelInnerColor => panelInnerColor;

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

        /// <summary>The opaque top and bottom bands of the map.</summary>
        public Color TopBarColor => topBarColor;

        /// <summary>The heart icon.</summary>
        public Color HeartColor => heartColor;

        /// <summary>The coin icon.</summary>
        public Color CoinColor => coinColor;

        /// <summary>The check mark on won nodes.</summary>
        public Color CheckColor => checkColor;

        /// <summary>The dots between nodes.</summary>
        public Color ConnectorColor => connectorColor;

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

        /// <summary>The colour of <paramref name="tier"/>.</summary>
        public Color TintOf(DifficultyTier tier)
        {
            switch (tier)
            {
                case DifficultyTier.Hard:
                    return hardTint;
                case DifficultyTier.VeryHard:
                    return veryHardTint;
                default:
                    return normalTint;
            }
        }

        /// <summary>
        /// A level UI colour on a level of <paramref name="tier"/>: unchanged on Normal levels, else moved by
        /// <see cref="TierTintStrength"/> toward the tier colour; the alpha stays.
        /// </summary>
        public Color Tinted(Color own, DifficultyTier tier)
        {
            if (tier == DifficultyTier.Normal)
            {
                return own;
            }

            var mixed = Color.Lerp(own, TintOf(tier), tierTintStrength);
            mixed.a = own.a;
            return mixed;
        }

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
            Opaque(errors, nameof(normalTint), normalTint);
            Opaque(errors, nameof(hardTint), hardTint);
            Opaque(errors, nameof(veryHardTint), veryHardTint);
            Unit(errors, nameof(tierTintStrength), tierTintStrength);
            Opaque(errors, nameof(panelColor), panelColor);
            Opaque(errors, nameof(panelInnerColor), panelInnerColor);
            Opaque(errors, nameof(buttonColor), buttonColor);
            Opaque(errors, nameof(topBarColor), topBarColor);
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

            Opaque(errors, nameof(sliderTrackColor), sliderTrackColor);
            Opaque(errors, nameof(sliderFillColor), sliderFillColor);
            Opaque(errors, nameof(sliderKnobColor), sliderKnobColor);
            Opaque(errors, nameof(ribbonPopularColor), ribbonPopularColor);
            Opaque(errors, nameof(ribbonBestColor), ribbonBestColor);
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
            return errors;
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
