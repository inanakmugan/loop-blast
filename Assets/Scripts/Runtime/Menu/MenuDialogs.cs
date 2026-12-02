using System;
using LoopBlast.UI;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// What every menu dialog shares (Module 31): a frame centred in the safe
    /// rect, a title, a close button, and the in and out motion. Built hidden;
    /// <see cref="Open"/> shows it coming in, <see cref="Close"/> sends it out and
    /// hides it when done. Module 41 (D75): the kit's frame, ribbon and red close
    /// button, the kit buttons and the white cards; only the Shop page still draws
    /// the D51 panel.
    /// </summary>
    public class DialogView
    {
        private readonly DialogMotion motion;
        private readonly TextMeshPro drawnTitle;
        private readonly UiPanel drawnPanel;
        private readonly UiDialogFrame frame;
        private Vector2 size;

        /// <summary>Creates the hidden dialog under <paramref name="parent"/>, sorted from the menu's dialog order.</summary>
        protected DialogView(Transform parent, string name, SpriteLibrary sprites, UiConfig config, Vector2 size, string titleText)
            : this(parent, name, sprites, config, size, titleText, UiLayout.Sorting.Dialog)
        {
        }

        /// <summary>
        /// Creates the hidden dialog under <paramref name="parent"/>, its parts sorted from <paramref name="baseOrder"/>
        /// (Module 32: a stacked dialog, or a dialog of the level drawn over the level's own sprites). With
        /// <paramref name="isDrawn"/> it keeps the code-drawn panel (the Shop page, until Module 42).
        /// </summary>
        protected DialogView(Transform parent, string name, SpriteLibrary sprites, UiConfig config, Vector2 size, string titleText, int baseOrder,
            bool isDrawn = false)
        {
            Sprites = sprites ?? throw new ArgumentNullException(nameof(sprites));
            Config = config != null ? config : throw new ArgumentNullException(nameof(config));
            this.size = size;
            BaseOrder = baseOrder;
            motion = new DialogMotion(config);
            Root = new GameObject(name).transform;
            Root.SetParent(parent, false);
            if (isDrawn)
            {
                drawnPanel = new UiPanel(Root, sprites, config, size, baseOrder);
                drawnTitle = sprites.MakeUiText(Root, "Title", UiLayout.DialogTitleFontSize, baseOrder + UiLayout.DialogLayer.Text);
                drawnTitle.color = config.TextColor;
                drawnTitle.transform.localPosition = new Vector2(0f, size.y / 2f - UiLayout.DialogTitleInset);
            }
            else
            {
                frame = new UiDialogFrame(Root, sprites, config, size, baseOrder);
            }

            SetTitle(titleText);
            CloseButton = UiButton.MakeImage(Root, "Close", sprites, config, sprites.Kit.ButtonRoundRed,
                new Vector2(config.CloseButtonSize, config.CloseButtonSize), 0f, baseOrder);
            CloseButton.SetIcon(sprites.Kit.IconClose, config.CloseButtonSize * config.CloseIconFraction);
            CloseButton.SetLocalPosition(DialogLayout.CloseCenter(size));
            Root.gameObject.SetActive(false);
        }

        /// <summary>The dialog's root, centred on the safe rect.</summary>
        public Transform Root { get; }

        /// <summary>Whether it is open (also while coming in or going out, and while hidden under another dialog).</summary>
        public bool IsShown => Root.gameObject.activeSelf || IsCovered;

        /// <summary>
        /// Whether another dialog is open on top of it (Module 41 follow-up): it is hidden, not drawn under the other one,
        /// and comes back when that one closes.
        /// </summary>
        public bool IsCovered { get; private set; }

        /// <summary>Whether in or out is running: input waits.</summary>
        public bool IsBusy => motion.IsBusy;

        /// <summary>Opacity for the backdrop: 1 while shown, falling while going out; 0 while covered (the top dialog dims).</summary>
        public float Alpha => !IsCovered && Root.gameObject.activeSelf ? motion.Alpha : 0f;

        /// <summary>
        /// Hides the open dialog while another one is on top (true) or brings it back, coming in again (false). Nothing
        /// happens to a dialog that is not open.
        /// </summary>
        public void SetCovered(bool isCovered)
        {
            if (isCovered == IsCovered || !IsShown)
            {
                return;
            }

            if (isCovered)
            {
                Press.Cancel();
                IsCovered = true;
                motion.Finish();
                Root.localScale = Vector3.one;
                Root.gameObject.SetActive(false);
                return;
            }

            Open();
        }

        /// <summary>The close button at the top right.</summary>
        protected UiButton CloseButton { get; }

        /// <summary>The sorting order the dialog's parts are drawn from.</summary>
        protected int BaseOrder { get; }

        /// <summary>Replaces the title (the pause panel and the settings panel share one view).</summary>
        protected void SetTitle(string text)
        {
            if (frame != null)
            {
                frame.SetTitle(text);
            }
            else if (drawnTitle.text != text)
            {
                drawnTitle.SetText(text);
            }
        }

        /// <summary>
        /// The level's tier (D65, the rule in <see cref="DialogTint"/>): the frame and the ribbon take the tier's images,
        /// cards, text and buttons never change. Normal restores the normal look.
        /// </summary>
        public void ApplyTier(LoopBlast.Meta.DifficultyTier tier) => frame?.SetTier(tier);

        /// <summary>Test hook (Module 41): the close button's face.</summary>
        internal Sprite CloseSprite => CloseButton.FaceSprite;

        /// <summary>Test hook (Module 41): the frame's sprite; null on a drawn page.</summary>
        internal Sprite FrameSprite => frame?.PanelSprite;

        /// <summary>Test hook (Module 41): the ribbon's sprite; null on a drawn page.</summary>
        internal Sprite RibbonSprite => frame?.RibbonSprite;

        /// <summary>
        /// Resizes the dialog (Module 37: the win screen grows for its event cards): the frame, and the ribbon and the
        /// close button to the new top edge. A tier already applied stays.
        /// </summary>
        protected void Resize(Vector2 newSize)
        {
            if (newSize == size)
            {
                return;
            }

            size = newSize;
            frame?.SetSize(size);
            drawnPanel?.SetSize(size);
            CloseButton.SetLocalPosition(DialogLayout.CloseCenter(size));
        }

        /// <summary>The dialog's size now.</summary>
        protected Vector2 Size => size;

        /// <summary>Whether the close button counts taps (dialogs closed only by their own buttons hide it).</summary>
        protected void SetCloseVisible(bool isVisible) => CloseButton.SetVisible(isVisible);

        /// <summary>A kit button of this dialog, sorted with it, with an optional icon left of its label.</summary>
        protected UiButton Button(string name, Vector2 buttonSize, string label, UiButtonKind kind, Sprite icon = null)
        {
            var button = UiButton.MakeKit(Root, name, Sprites, Config, kind, buttonSize, BaseOrder, icon);
            button.SetLabel(label);
            return button;
        }

        /// <summary>A white card covering <paramref name="rect"/> of the dialog, under its icons and text.</summary>
        protected UiCard Card(string name, Rect rect)
        {
            var card = new UiCard(Root, name, Sprites, Config, rect.size, BaseOrder + UiLayout.DialogLayer.Inner);
            card.SetLocalPosition(rect.center);
            return card;
        }

        /// <summary>A card as wide as <paramref name="width"/> and <paramref name="height"/> tall around <paramref name="y"/>.</summary>
        protected UiCard Card(string name, float y, float width, float height) =>
            Card(name, new Rect(-width / 2f, y - height / 2f, width, height));

        /// <summary>The width of a card across the face, <see cref="UiConfig.CardMargin"/> from the frame on both sides.</summary>
        protected float CardWidth => DialogLayout.FaceRect(size, Config.DialogFrameInset).width - 2f * Config.CardMargin;

        /// <summary>A number or title in the display font (Module 41), white with its outline, at <paramref name="position"/>.</summary>
        protected TextMeshPro Display(string name, Vector2 position, float fontSize)
        {
            var text = Sprites.MakeDisplayText(Root, name, fontSize, BaseOrder + UiLayout.DialogLayer.Text);
            text.color = Config.ButtonTextColor;
            text.transform.localPosition = position;
            return text;
        }

        /// <summary>Shared drawing resources.</summary>
        protected SpriteLibrary Sprites { get; }

        /// <summary>Colours and motion.</summary>
        protected UiConfig Config { get; }

        /// <summary>Half the dialog's size.</summary>
        protected Vector2 HalfSize => size / 2f;

        /// <summary>Press tracking for the dialog's buttons.</summary>
        protected UiPress Press { get; } = new UiPress();

        /// <summary>Centres the dialog on <paramref name="layout"/>'s safe rect.</summary>
        public void ApplyLayout(in MenuLayout layout) => Root.localPosition = layout.DialogCenter;

        /// <summary>Shows it coming in.</summary>
        public void Open()
        {
            Press.Cancel();
            IsCovered = false;
            Root.gameObject.SetActive(true);
            motion.Open();
            Root.localScale = new Vector3(motion.Scale, motion.Scale, 1f);
        }

        /// <summary>Sends it out; it hides when the motion ends.</summary>
        public void Close()
        {
            if (IsCovered)
            {
                // Hidden under the dialog that closed with it: gone at once, nothing to animate.
                IsCovered = false;
                return;
            }

            if (!IsShown || motion.IsClosing)
            {
                return;
            }

            Press.Cancel();
            motion.Close();
        }

        /// <summary>Advances the motion and the press squash of <paramref name="dialogButtons"/>.</summary>
        protected void AnimateDialog(float deltaSeconds, UiButton[] dialogButtons)
        {
            for (var i = 0; i < dialogButtons.Length; i++)
            {
                dialogButtons[i].Animate(deltaSeconds);
            }

            if (!motion.IsBusy)
            {
                return;
            }

            var isGone = motion.Advance(deltaSeconds);
            Root.localScale = new Vector3(motion.Scale, motion.Scale, 1f);
            if (isGone)
            {
                Root.gameObject.SetActive(false);
                Root.localScale = Vector3.one;
            }
        }

        /// <summary>A body line at <paramref name="y"/> in the dialog.</summary>
        protected TextMeshPro Line(string name, float y, float fontSize)
        {
            var line = Sprites.MakeUiText(Root, name, fontSize, BaseOrder + UiLayout.DialogLayer.Text);
            line.color = Config.TextColor;
            line.transform.localPosition = new Vector2(0f, y);
            return line;
        }
    }

    /// <summary>What a frame of input on Heart refill asked for.</summary>
    public enum HeartRefillAction
    {
        /// <summary>Nothing.</summary>
        None,

        /// <summary>"+1": the representative ad.</summary>
        Ad,

        /// <summary>Refill for coins.</summary>
        Refill,

        /// <summary>The close button.</summary>
        Close
    }

    /// <summary>
    /// The Heart refill dialog (Module 31): the heart count, "MAX" or the
    /// countdown to the next heart, "+1" with a representative ad wait, and
    /// Refill at the MetaConfig price, and the coin balance; with too few coins
    /// Refill opens the coin-pack card (Module 32). Draws
    /// <see cref="HeartRefillModel"/>; the presenter decides.
    /// </summary>
    public sealed class HeartRefillDialogView : DialogView
    {
        // Rows inside the dialog, from its centre.
        private const float HeartRowY = 1.9f;
        private const float HeartIconX = -3.6f;
        private const float TimerX = 1.6f;
        private const float TimerLabelOffsetY = 0.9f;
        private const float TimerValueOffsetY = -0.5f;
        private const float ButtonRowY = -2.4f;
        private const float NoteY = -4.6f;
        private const float HeartIconSize = 3f;
        private const float HeartCardHeight = 4f;

        private readonly TextMeshPro count;
        private readonly TextMeshPro timerLabel;
        private readonly TextMeshPro timerValue;
        private readonly TextMeshPro note;
        private readonly UiButton adButton;
        private readonly UiButton refillButton;
        private readonly UiButton[] dialogButtons;
        private HeartRefillModel? shown;

        /// <summary>Creates the hidden dialog under <paramref name="parent"/>.</summary>
        public HeartRefillDialogView(Transform parent, SpriteLibrary sprites, UiConfig config)
            : base(parent, "HeartRefill", sprites, config, UiLayout.HeartRefillSize, HeartRefillPresenter.Title)
        {
            // Module 41 (D75): the heart and its timer on a card, the numbers in the display font.
            Card("HeartCard", HeartRowY, CardWidth, HeartCardHeight);
            var heart = sprites.MakeSprite(Root, "Heart", sprites.Icons.Heart, Color.white, UiLayout.Sorting.Dialog + UiLayout.DialogLayer.Icon);
            heart.transform.localPosition = new Vector2(HeartIconX, HeartRowY);
            heart.transform.localScale = SpriteLibrary.FitInside(heart.sprite, HeartIconSize);
            count = Display("Count", new Vector2(HeartIconX, HeartRowY), UiLayout.DialogTitleFontSize);

            timerLabel = Line("TimerLabel", HeartRowY + TimerLabelOffsetY, UiLayout.DialogNoteFontSize);
            timerLabel.transform.localPosition = new Vector2(TimerX, HeartRowY + TimerLabelOffsetY);
            timerValue = Display("TimerValue", new Vector2(TimerX, HeartRowY + TimerValueOffsetY), UiLayout.DialogTitleFontSize);
            note = Line("Note", NoteY, UiLayout.DialogNoteFontSize);

            adButton = Button("Ad", UiLayout.DialogButtonSize, HeartRefillPresenter.AdText, UiButtonKind.Second);
            adButton.SetLocalPosition(new Vector2(-UiLayout.DialogButtonSpacing / 2f, ButtonRowY));
            refillButton = Button("Refill", UiLayout.DialogButtonSize, string.Empty, UiButtonKind.Special);
            refillButton.SetLocalPosition(new Vector2(UiLayout.DialogButtonSpacing / 2f, ButtonRowY));
            dialogButtons = new[] { adButton, refillButton, CloseButton };
        }

        /// <summary>Draws <paramref name="model"/>; rewrites only when it changed.</summary>
        public void Refresh(in HeartRefillModel model)
        {
            if (shown.HasValue && Same(shown.Value, model))
            {
                return;
            }

            shown = model;
            count.SetText(model.Hearts.CountText);
            var isCounting = model.Hearts.IsUnlimited || !model.Hearts.IsFull;
            timerLabel.SetText(isCounting && !model.Hearts.IsUnlimited ? HeartRefillPresenter.NextHeartLabel : string.Empty);
            timerValue.SetText(model.Hearts.TimerText);
            adButton.SetEnabled(model.IsAdEnabled);
            adButton.SetLabel(model.IsAdBusy ? HeartRefillPresenter.AdBusyText : HeartRefillPresenter.AdText);
            refillButton.SetEnabled(model.IsRefillEnabled);
            refillButton.SetLabel(model.RefillText);
            note.SetText(model.CoinsText);
        }

        /// <summary>Handles one frame of <paramref name="input"/>; nothing while coming in or going out.</summary>
        public HeartRefillAction Poll(in UiPointer input)
        {
            if (IsBusy)
            {
                Press.Cancel();
                return HeartRefillAction.None;
            }

            var tapped = Press.Poll(input, dialogButtons);
            if (tapped == null)
            {
                return HeartRefillAction.None;
            }

            return tapped == adButton ? HeartRefillAction.Ad : tapped == refillButton ? HeartRefillAction.Refill : HeartRefillAction.Close;
        }

        /// <summary>Advances the motion and the press squash.</summary>
        public void Animate(float deltaSeconds) => AnimateDialog(deltaSeconds, dialogButtons);

        private static bool Same(HeartRefillModel a, HeartRefillModel b) =>
            a.Hearts.Equals(b.Hearts) && a.IsAdEnabled == b.IsAdEnabled && a.IsAdBusy == b.IsAdBusy && a.IsRefillEnabled == b.IsRefillEnabled
            && a.RefillPrice == b.RefillPrice && a.Coins == b.Coins;
    }

    /// <summary>What a frame of input on the map's Dev panel asked for.</summary>
    public enum DevPanelAction
    {
        /// <summary>Nothing.</summary>
        None,

        /// <summary>The development level list (picker runs never touch the save).</summary>
        Levels,

        /// <summary>Delete the saved progress and start fresh.</summary>
        ClearSavedData,

        /// <summary>The close button.</summary>
        Close,

        /// <summary>Toggle the D34 development booster counts for campaign levels (Module 32).</summary>
        DevBoosters,

        /// <summary>The chosen level for "Set current level" down by ten (Module 33).</summary>
        LevelMinusTen,

        /// <summary>The chosen level down by one.</summary>
        LevelMinus,

        /// <summary>The chosen level up by one.</summary>
        LevelPlus,

        /// <summary>The chosen level up by ten.</summary>
        LevelPlusTen,

        /// <summary>Make the chosen level the current one (development tool, Module 33).</summary>
        SetCurrentLevel,

        /// <summary>Clear every tutorial and intro card flag, so they all show again (Module 35).</summary>
        ResetTutorials,

        /// <summary>Start the daily rewards record over: today's claim and the calendar's auto-open come back (Module 36).</summary>
        ResetDaily,

        /// <summary>One Win Streak win through the event rule (Module 37).</summary>
        AddStreakWin,

        /// <summary>One Pixel Pass star in the current season (Module 37).</summary>
        AddStar,

        /// <summary>Move the Dev clock to the next Pixel Pass season (Module 37).</summary>
        NextSeason,

        /// <summary>Remove every event's progress (Module 37).</summary>
        ResetEvents
    }

    /// <summary>
    /// The map's development panel (Module 31, development builds only): Levels, Clear Saved Data and, since
    /// Module 32, the "Dev boosters" toggle (off by default, kept for the run only). Module 33: "Set current
    /// level N" with -10, -1, +1 and +10 steppers, which makes N the current level (earlier levels won, no rewards).
    /// Module 35: "Reset tutorials" clears the tutorial and intro card flags.
    /// Module 36: "Reset daily" starts the daily rewards record over.
    /// Module 37: "Add streak win", "Add star", "Next season" and "Reset events"; the two resets and the four event
    /// items sit two to a row in half-width buttons.
    /// </summary>
    public sealed class DevPanelView : DialogView
    {
        /// <summary>The Win Streak item (Module 37).</summary>
        public const string AddStreakWinLabel = "Add streak win";

        /// <summary>The Pixel Pass star item (Module 37).</summary>
        public const string AddStarLabel = "Add star";

        /// <summary>The next season item (Module 37).</summary>
        public const string NextSeasonLabel = "Next season";

        /// <summary>The event reset item (Module 37).</summary>
        public const string ResetEventsLabel = "Reset events";

        private const float StreakRowY = -3.3f;
        private const float SeasonRowY = -5.9f;
        private const float HalfButtonWidth = 6.3f;
        private const float HalfButtonX = 3.3f;
        private const float HalfButtonFontSize = 5f;

        /// <summary>The set-level button; {0} is the chosen level.</summary>
        public const string SetLevelFormat = "Set current level {0}";

        /// <summary>Step of the large stepper buttons.</summary>
        public const int LargeLevelStep = 10;

        /// <summary>The tutorial reset item (Module 35).</summary>
        public const string ResetTutorialsLabel = "Reset tutorials";

        /// <summary>The daily rewards reset item (Module 36).</summary>
        public const string ResetDailyLabel = "Reset daily";

        private const float ResetRowY = -0.7f;
        private const float StepperY = -8.5f;
        private const float SetLevelY = -11.1f;
        private const float StepperButtonWidth = 2.2f;
        private const float StepperSpacing = 2.45f;

        /// <summary>Title.</summary>
        public const string TitleText = "Dev";

        /// <summary>The level list item.</summary>
        public const string LevelsLabel = "Levels";

        /// <summary>The save reset item.</summary>
        public const string ClearLabel = "Clear Saved Data";

        /// <summary>The development booster toggle while off.</summary>
        public const string DevBoostersOffLabel = "Dev boosters: Off";

        /// <summary>The development booster toggle while on.</summary>
        public const string DevBoostersOnLabel = "Dev boosters: On";

        private const float LevelsY = 7.1f;
        private const float BoostersY = 4.5f;
        private const float ClearY = 1.9f;
        private const float WideButtonWidth = 9.5f;
        private const float PanelHeight = 28.4f;

        private readonly UiButton levelsButton;
        private readonly UiButton boostersButton;
        private readonly UiButton clearButton;
        private readonly UiButton resetTutorialsButton;
        private readonly UiButton resetDailyButton;
        private readonly UiButton addStreakWinButton;
        private readonly UiButton addStarButton;
        private readonly UiButton nextSeasonButton;
        private readonly UiButton resetEventsButton;
        private readonly UiButton[] steppers = new UiButton[4];
        private readonly UiButton setLevelButton;
        private readonly UiButton[] dialogButtons;
        private int shownLevel = int.MinValue;

        /// <summary>Creates the hidden panel under <paramref name="parent"/>.</summary>
        public DevPanelView(Transform parent, SpriteLibrary sprites, UiConfig config)
            : base(parent, "DevPanel", sprites, config, new Vector2(UiLayout.ResultPanelSize.x, PanelHeight), TitleText)
        {
            var buttonSize = new Vector2(WideButtonWidth, UiLayout.DialogButtonSize.y);
            levelsButton = new UiButton(Root, "Levels", sprites, config, buttonSize, UiLayout.ButtonFontSize, UiLayout.Sorting.Dialog, false);
            levelsButton.SetLabel(LevelsLabel);
            levelsButton.SetLocalPosition(new Vector2(0f, LevelsY));
            boostersButton = new UiButton(Root, "DevBoosters", sprites, config, buttonSize, UiLayout.ButtonFontSize, UiLayout.Sorting.Dialog, true);
            boostersButton.SetLabel(DevBoostersOffLabel);
            boostersButton.SetLocalPosition(new Vector2(0f, BoostersY));
            clearButton = new UiButton(Root, "Clear", sprites, config, buttonSize, UiLayout.ButtonFontSize, UiLayout.Sorting.Dialog, true);
            clearButton.SetLabel(ClearLabel);
            clearButton.SetLocalPosition(new Vector2(0f, ClearY));
            resetTutorialsButton = HalfButton(sprites, config, "ResetTutorials", ResetTutorialsLabel, -HalfButtonX, ResetRowY);
            resetDailyButton = HalfButton(sprites, config, "ResetDaily", ResetDailyLabel, HalfButtonX, ResetRowY);
            addStreakWinButton = HalfButton(sprites, config, "AddStreakWin", AddStreakWinLabel, -HalfButtonX, StreakRowY);
            addStarButton = HalfButton(sprites, config, "AddStar", AddStarLabel, HalfButtonX, StreakRowY);
            nextSeasonButton = HalfButton(sprites, config, "NextSeason", NextSeasonLabel, -HalfButtonX, SeasonRowY);
            resetEventsButton = HalfButton(sprites, config, "ResetEvents", ResetEventsLabel, HalfButtonX, SeasonRowY);
            var stepperSize = new Vector2(StepperButtonWidth, UiLayout.DialogButtonSize.y);
            for (var i = 0; i < steppers.Length; i++)
            {
                steppers[i] = new UiButton(Root, "Step" + i, sprites, config, stepperSize, UiLayout.ButtonFontSize, UiLayout.Sorting.Dialog, true);
                var step = StepOf(DevPanelAction.LevelMinusTen + i);
                steppers[i].SetLabel(step > 0 ? "+" + step.ToString(System.Globalization.CultureInfo.InvariantCulture)
                    : step.ToString(System.Globalization.CultureInfo.InvariantCulture));
                steppers[i].SetLocalPosition(new Vector2((i - (steppers.Length - 1) / 2f) * StepperSpacing, StepperY));
            }

            setLevelButton = new UiButton(Root, "SetLevel", sprites, config, buttonSize, UiLayout.ButtonFontSize, UiLayout.Sorting.Dialog, false);
            setLevelButton.SetLocalPosition(new Vector2(0f, SetLevelY));
            dialogButtons = new[]
            {
                levelsButton, boostersButton, clearButton, resetTutorialsButton, resetDailyButton, addStreakWinButton, addStarButton,
                nextSeasonButton, resetEventsButton, steppers[0], steppers[1], steppers[2], steppers[3], setLevelButton, CloseButton
            };
        }

        private UiButton HalfButton(SpriteLibrary sprites, UiConfig config, string name, string label, float x, float y)
        {
            var button = new UiButton(Root, name, sprites, config, new Vector2(HalfButtonWidth, UiLayout.DialogButtonSize.y), HalfButtonFontSize,
                UiLayout.Sorting.Dialog, true);
            button.SetLabel(label);
            button.SetLocalPosition(new Vector2(x, y));
            return button;
        }

        /// <summary>Shows the toggle's state.</summary>
        public void SetDevBoosters(bool isOn) => boostersButton.SetLabel(isOn ? DevBoostersOnLabel : DevBoostersOffLabel);

        /// <summary>Shows the level "Set current level" would set.</summary>
        public void SetPendingLevel(int level)
        {
            if (level == shownLevel)
            {
                return;
            }

            shownLevel = level;
            setLevelButton.SetLabel(string.Format(System.Globalization.CultureInfo.InvariantCulture, SetLevelFormat, level));
        }

        /// <summary>The change a stepper action makes to the chosen level (0 for any other action).</summary>
        public static int StepOf(DevPanelAction action)
        {
            switch (action)
            {
                case DevPanelAction.LevelMinusTen:
                    return -LargeLevelStep;
                case DevPanelAction.LevelMinus:
                    return -1;
                case DevPanelAction.LevelPlus:
                    return 1;
                case DevPanelAction.LevelPlusTen:
                    return LargeLevelStep;
                default:
                    return 0;
            }
        }

        /// <summary>Handles one frame of <paramref name="input"/>; nothing while coming in or going out.</summary>
        public DevPanelAction Poll(in UiPointer input)
        {
            if (IsBusy)
            {
                Press.Cancel();
                return DevPanelAction.None;
            }

            var tapped = Press.Poll(input, dialogButtons);
            if (tapped == null)
            {
                return DevPanelAction.None;
            }

            if (tapped == boostersButton)
            {
                return DevPanelAction.DevBoosters;
            }

            if (tapped == setLevelButton)
            {
                return DevPanelAction.SetCurrentLevel;
            }

            if (tapped == resetTutorialsButton)
            {
                return DevPanelAction.ResetTutorials;
            }

            if (tapped == resetDailyButton)
            {
                return DevPanelAction.ResetDaily;
            }

            if (tapped == addStreakWinButton)
            {
                return DevPanelAction.AddStreakWin;
            }

            if (tapped == addStarButton)
            {
                return DevPanelAction.AddStar;
            }

            if (tapped == nextSeasonButton)
            {
                return DevPanelAction.NextSeason;
            }

            if (tapped == resetEventsButton)
            {
                return DevPanelAction.ResetEvents;
            }

            for (var i = 0; i < steppers.Length; i++)
            {
                if (tapped == steppers[i])
                {
                    return DevPanelAction.LevelMinusTen + i;
                }
            }

            return tapped == levelsButton ? DevPanelAction.Levels : tapped == clearButton ? DevPanelAction.ClearSavedData : DevPanelAction.Close;
        }

        /// <summary>Advances the motion and the press squash.</summary>
        public void Animate(float deltaSeconds) => AnimateDialog(deltaSeconds, dialogButtons);
    }
}
