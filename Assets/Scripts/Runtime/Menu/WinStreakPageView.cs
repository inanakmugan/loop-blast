using LoopBlast.UI;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The Win Streak screen over the Map tab (Module 37, D71): the title, "Streak N", a bar from 0 to the top
    /// checkpoint filled to the streak with a tick and the wins at each checkpoint, then one row per checkpoint (built
    /// once for UiConfig streakMaxCheckpoints) with a chest badge, its rewards and a check once paid in this run, and
    /// one line of rules (a loss or leaving a level resets the streak). Closes with Back or the close button. Draws a
    /// <see cref="WinStreakScreenPresenter"/>.
    /// </summary>
    public sealed class WinStreakPageView : DialogView
    {
        // Module 46 follow-up: the rows' places come from WinStreakLayout, by the stack gap rule (plate, gap, streak line,
        // gap, tick labels on the bar, gap, chest cards a gap apart, gap, rules, gap, padding).

        // A tick's width in the bar. Module 46: the tick labels are panel text at the panel line size, standing on the bar.
        private const float TickWidth = 0.15f;

        // A chest row: the badge and check x as fractions of the row width from its centre, the icons against the chest size.
        private const float BadgeXFraction = -0.4f;
        private const float CheckXFraction = 0.44f;
        private const float StripXFraction = 0.04f;
        private const float IconSpacingFraction = 0.9f;
        private const float MarkFraction = 0.5f;

        private readonly TextMeshPro streakText;
        private readonly SpriteRenderer streakIcon;
        private readonly UiProgressBar bar;
        private readonly TextMeshPro rules;
        private readonly SpriteRenderer[] ticks;
        private readonly TextMeshPro[] tickLabels;
        private readonly Chest[] chests;
        private readonly UiButton[] dialogButtons;

        /// <summary>Creates the hidden screen under <paramref name="parent"/>, sorted from <paramref name="baseOrder"/>.</summary>
        public WinStreakPageView(Transform parent, SpriteLibrary sprites, UiConfig config, int baseOrder)
            : base(parent, "WinStreak", sprites, config, config.EventScreenSize, WinStreakScreenPresenter.Title, baseOrder)
        {
            // Places are measured from the top edge and set on Refresh, once the screen is sized to its chests.
            // Module 46 (D81): "Streak N" is panel text in white.
            streakText = Line("Streak", 0f, config.PanelLineFontSize);

            // Module 39 follow-up (D73): the flame left of "Streak N", laid out like the loss warning's line icons.
            streakIcon = sprites.MakeSprite(Root, "StreakIcon", sprites.Icons.Streak, Color.white, baseOrder + UiLayout.DialogLayer.Icon);
            streakIcon.transform.localScale = SpriteLibrary.FitInside(streakIcon.sprite, config.LineIconSize);
            var barSize = config.StreakBarSize;
            bar = new UiProgressBar(Root, "Bar", sprites, config, barSize, config.StreakColor, baseOrder);

            // The ticks stand in the track's hollow (Module 41).
            var tickHeight = barSize.y * (1f - 2f * config.BarFillInsetFraction);
            var capacity = config.StreakMaxCheckpoints;
            ticks = new SpriteRenderer[capacity];
            tickLabels = new TextMeshPro[capacity];
            chests = new Chest[capacity];
            for (var i = 0; i < capacity; i++)
            {
                ticks[i] = sprites.MakeSquare(Root, "Tick" + i, Color.white, new Vector2(TickWidth, tickHeight), baseOrder + UiLayout.DialogLayer.Icon);
                tickLabels[i] = sprites.MakePanelText(Root, "TickLabel" + i, config.PanelLineFontSize, baseOrder + UiLayout.DialogLayer.Text, config);
                chests[i] = new Chest(Root, i, sprites, config, baseOrder);
            }

            rules = Line("Rules", 0f, config.DialogNoteFontSize);
            rules.SetText(WinStreakScreenPresenter.RulesText);
            dialogButtons = new[] { CloseButton };
        }

        /// <summary>Test hook (Module 41 review fixes): the screen's height now.</summary>
        internal float Height => Size.y;

        /// <summary>Test hook: the rules line's centre.</summary>
        internal float RulesY => rules.transform.localPosition.y;

        /// <summary>Test hook: the reward amounts' font size in the chest rows.</summary>
        internal float RewardFontSize => chests[0].RewardFontSize;

        /// <summary>
        /// The screen's height for <paramref name="chestCount"/> chest rows (Module 41 review fixes; Module 46 follow-up: by
        /// the stack gap rule, <see cref="WinStreakLayout"/>).
        /// </summary>
        public static float HeightFor(UiConfig config, int chestCount) =>
            WinStreakLayout.Height(FirstChestDrop(config), chestCount, config.StreakChestSize, config.CardLip, config.DialogStackGap,
                UiLayout.LineHeight(config.DialogNoteFontSize), config.DialogPadding.y);

        /// <summary>The "Streak N" line's centre below the top edge: one stack gap under the title plate.</summary>
        public static float StreakDrop(UiConfig config) =>
            WinStreakLayout.StreakDrop(WinStreakLayout.PlateReach(config.DialogTitleStackDrop, config.DialogTitleFaceHeight), config.DialogStackGap,
                UiLayout.LineHeight(config.PanelLineFontSize));

        /// <summary>The bar's centre below the top edge: one stack gap under the streak line, the tick labels standing on it.</summary>
        public static float BarDrop(UiConfig config)
        {
            var line = UiLayout.LineHeight(config.PanelLineFontSize);
            return WinStreakLayout.BarDrop(StreakDrop(config), line, config.DialogStackGap, line, config.StreakBarSize.y);
        }

        /// <summary>The first chest card's face centre below the top edge: one stack gap under the bar.</summary>
        public static float FirstChestDrop(UiConfig config) =>
            WinStreakLayout.FirstChestDrop(BarDrop(config), config.StreakBarSize.y, config.DialogStackGap, config.StreakChestSize);

        /// <summary>Test hook: chest rows drawn.</summary>
        internal int ChestsShown { get; private set; }

        /// <summary>Test hook: the streak line as drawn.</summary>
        internal string StreakShown => streakText.text;

        /// <summary>Test hook (Module 39 follow-up): the flame left of the streak line.</summary>
        internal SpriteRenderer StreakIcon => streakIcon;

        /// <summary>Draws <paramref name="presenter"/>.</summary>
        public void Refresh(WinStreakScreenPresenter presenter)
        {
            var model = presenter.Checkpoints;
            ChestsShown = Mathf.Min(model.Count, chests.Length);

            // Module 41 review fixes: sized to its chests, no empty area under them. Module 46 follow-up: every gap is the stack gap.
            var rulesHeight = UiLayout.LineHeight(Config.DialogNoteFontSize);
            var height = HeightFor(Config, ChestsShown);
            Resize(new Vector2(Config.EventScreenSize.x, height));
            var top = height / 2f;
            rules.transform.localPosition = new Vector2(0f, -top + WinStreakLayout.RulesRise(Config.DialogPadding.y, Config.DialogStackGap, rulesHeight));
            streakText.transform.localPosition = new Vector2(0f, top - StreakDrop(Config));
            var barCenter = new Vector2(0f, top - BarDrop(Config));
            bar.Root.localPosition = barCenter;

            streakText.SetText(presenter.StreakText);
            var streakWidth = streakText.GetPreferredValues(presenter.StreakText).x;
            streakIcon.transform.localPosition = new Vector2(
                RewardIconLayout.LineIconX(streakWidth, Config.LineIconSize, Config.LineIconGap), streakText.transform.localPosition.y);

            var barSize = Config.StreakBarSize;
            var tickLabelLift = WinStreakLayout.TickLabelLift(barSize.y, UiLayout.LineHeight(Config.PanelLineFontSize));
            // Second follow-up: the fill and the ticks share the fill's inner range, so a full bar meets the last label.
            var inset = Config.BarFillInsetFraction;
            bar.SetFraction(DialogLayout.InnerFraction(barSize, presenter.BarFraction, inset));
            var pitch = WinStreakLayout.ChestPitch(Config.StreakChestSize, Config.CardLip, Config.DialogStackGap);
            var firstChest = FirstChestDrop(Config);
            for (var i = 0; i < chests.Length; i++)
            {
                var isShown = i < ChestsShown;
                ticks[i].gameObject.SetActive(isShown && WinStreakLayout.HasTick(i, ChestsShown));
                tickLabels[i].gameObject.SetActive(isShown);
                if (!isShown)
                {
                    chests[i].Hide();
                    continue;
                }

                var x = barCenter.x + DialogLayout.BarInnerX(barSize, presenter.CheckpointFraction(i), inset);
                ticks[i].transform.localPosition = new Vector2(x, barCenter.y);
                ticks[i].color = model[i].IsPaid ? Config.PassReachedColor : Config.ButtonTextColor;
                tickLabels[i].transform.localPosition = new Vector2(x, barCenter.y + tickLabelLift);
                tickLabels[i].SetText(model[i].WinsText);
                chests[i].Show(model[i], new Vector2(0f, top - firstChest - i * pitch));
            }
        }

        /// <summary>The close button was tapped.</summary>
        public bool Poll(in UiPointer input)
        {
            if (IsBusy)
            {
                Press.Cancel();
                return false;
            }

            return Press.Poll(input, dialogButtons) != null;
        }

        /// <summary>Advances the motion and the press squash.</summary>
        public void Animate(float deltaSeconds) => AnimateDialog(deltaSeconds, dialogButtons);

        // One checkpoint row: a cream card (Module 41), the chest image with its step number on its lower part (Module 46: white
        // with the panel outline, no pill), the chest's rewards and a check once paid.
        private sealed class Chest
        {
            private readonly UiConfig config;
            private readonly Transform root;
            private readonly TextMeshPro wins;
            private readonly RewardStrip rewards;
            private readonly SpriteRenderer check;

            public Chest(Transform parent, int index, SpriteLibrary sprites, UiConfig config, int baseOrder)
            {
                this.config = config;
                root = new GameObject("Chest" + index).transform;
                root.SetParent(parent, false);
                var size = config.StreakChestSize;
                var width = config.PassRowWidth;
                new UiCard(root, "Card", sprites, config, new Vector2(width, size), baseOrder + UiLayout.DialogLayer.Inner);
                var chestSide = size * config.StreakChestIconFraction;
                var chestX = width * BadgeXFraction;
                var chest = sprites.MakeSprite(root, "Chest", sprites.Icons.Chest, Color.white, baseOrder + UiLayout.DialogLayer.ButtonFace);
                chest.transform.localScale = SpriteLibrary.FitInside(chest.sprite, chestSide);
                chest.transform.localPosition = new Vector2(chestX, 0f);
                var winsCenter = new Vector2(chestX, -chestSide / 2f + UiLayout.LineHeight(config.StreakWinsFontSize) / 2f);
                wins = sprites.MakePanelText(root, "Wins", config.StreakWinsFontSize, baseOrder + UiLayout.DialogLayer.Text, config);
                wins.transform.localPosition = winsCenter;
                rewards = new RewardStrip(root, "Rewards", sprites, config, config.StreakRewardsPerChest, baseOrder);
                rewards.Root.localPosition = new Vector2(width * StripXFraction, 0f);
                check = sprites.MakeSprite(root, "Check", sprites.Kit.IconCheck, config.PassReachedColor, baseOrder + UiLayout.DialogLayer.Text);
                check.transform.localScale = SpriteLibrary.FitInside(check.sprite, size * MarkFraction);
                check.transform.localPosition = new Vector2(width * CheckXFraction, 0f);
                root.gameObject.SetActive(false);
            }

            public void Show(in StreakCheckpoint model, Vector2 position)
            {
                root.gameObject.SetActive(true);
                root.localPosition = position;
                var size = config.StreakChestSize;
                wins.SetText(model.WinsText);
                // Second follow-up: the reward icon's own size (UiConfig streakRewardIconSize), its 38 px amount under it.
                var side = config.StreakRewardIconSize;
                var fontSize = config.StreakRewardFontSize;
                rewards.Show(model.Rewards, side, size * IconSpacingFraction, 1f, -1, fontSize);

                // Module 41 review fixes: the larger amounts; the icon and its amount centred on the row together.
                var lift = (rewards.StackHeight(side, fontSize) - side) / 2f;
                rewards.Root.localPosition = new Vector2(rewards.Root.localPosition.x, lift);
                check.gameObject.SetActive(model.IsPaid);
            }

            public float RewardFontSize => rewards.FirstAmountFontSize;

            public void Hide() => root.gameObject.SetActive(false);
        }
    }
}
