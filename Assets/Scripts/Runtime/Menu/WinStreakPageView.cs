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
        // Rows as distances from the dialog's top edge: the streak line, the bar, the first chest row.
        private const float StreakDrop = 4.4f;
        private const float BarDrop = 8.8f;
        private const float ChestsDrop = 11.6f;

        // The tick label above the bar and the rules line above the bottom edge.
        private const float TickLabelLift = 0.9f;
        private const float TickWidth = 0.15f;
        private const float TickFontSize = 3.6f;
        private const float RulesLift = 1.6f;

        // A chest row: the gap after it as a fraction of the chest, the badge and check x as fractions of the row
        // width from its centre, the icons against the chest size.
        private const float ChestGapFraction = 0.2f;
        private const float BadgeXFraction = -0.4f;
        private const float CheckXFraction = 0.44f;
        private const float StripXFraction = 0.04f;
        private const float IconFraction = 0.45f;
        private const float IconSpacingFraction = 0.9f;
        private const float StripLiftFraction = 0.12f;
        private const float MarkFraction = 0.5f;
        private const float BadgeWidthFraction = 1f;
        private const float BadgeHeightFraction = 0.8f;

        private readonly TextMeshPro streakText;
        private readonly SpriteRenderer barFill;
        private readonly Vector2 barCenter;
        private readonly SpriteRenderer[] ticks;
        private readonly TextMeshPro[] tickLabels;
        private readonly Chest[] chests;
        private readonly UiButton[] dialogButtons;

        /// <summary>Creates the hidden screen under <paramref name="parent"/>, sorted from <paramref name="baseOrder"/>.</summary>
        public WinStreakPageView(Transform parent, SpriteLibrary sprites, UiConfig config, int baseOrder)
            : base(parent, "WinStreak", sprites, config, config.EventScreenSize, WinStreakScreenPresenter.Title, baseOrder)
        {
            var top = config.EventScreenSize.y / 2f;
            streakText = Line("Streak", top - StreakDrop, UiLayout.DialogBodyFontSize);
            barCenter = new Vector2(0f, top - BarDrop);
            var barSize = config.StreakBarSize;
            var track = sprites.MakeRounded(Root, "BarTrack", config.ButtonDisabledColor, baseOrder + UiLayout.DialogLayer.ButtonShadow);
            SpriteLibrary.SetRoundedRect(track, barSize, barSize.y / 2f);
            track.transform.localPosition = barCenter;
            barFill = sprites.MakeRounded(Root, "BarFill", config.StreakColor, baseOrder + UiLayout.DialogLayer.ButtonFace);
            var capacity = config.StreakMaxCheckpoints;
            ticks = new SpriteRenderer[capacity];
            tickLabels = new TextMeshPro[capacity];
            chests = new Chest[capacity];
            for (var i = 0; i < capacity; i++)
            {
                ticks[i] = sprites.MakeSquare(Root, "Tick" + i, config.TextColor, new Vector2(TickWidth, barSize.y), baseOrder + UiLayout.DialogLayer.Icon);
                tickLabels[i] = sprites.MakeUiText(Root, "TickLabel" + i, TickFontSize, baseOrder + UiLayout.DialogLayer.Text);
                tickLabels[i].color = config.TextColor;
                chests[i] = new Chest(Root, i, sprites, config, baseOrder);
            }

            var rules = Line("Rules", -top + RulesLift, UiLayout.DialogNoteFontSize);
            rules.SetText(WinStreakScreenPresenter.RulesText);
            dialogButtons = new[] { CloseButton };
        }

        /// <summary>Test hook: chest rows drawn.</summary>
        internal int ChestsShown { get; private set; }

        /// <summary>Test hook: the streak line as drawn.</summary>
        internal string StreakShown => streakText.text;

        /// <summary>Draws <paramref name="presenter"/>.</summary>
        public void Refresh(WinStreakScreenPresenter presenter)
        {
            streakText.SetText(presenter.StreakText);

            var barSize = Config.StreakBarSize;
            var fillWidth = barSize.x * presenter.BarFraction;
            var isFilled = fillWidth >= barSize.y;
            barFill.gameObject.SetActive(isFilled);
            if (isFilled)
            {
                SpriteLibrary.SetRoundedRect(barFill, new Vector2(fillWidth, barSize.y), barSize.y / 2f);
                barFill.transform.localPosition = new Vector2(barCenter.x - barSize.x / 2f + fillWidth / 2f, barCenter.y);
            }

            var model = presenter.Checkpoints;
            ChestsShown = Mathf.Min(model.Count, chests.Length);
            var top = Config.EventScreenSize.y / 2f;
            var available = top - ChestsDrop - (-top + RulesLift + Config.StreakChestSize / 2f);
            var pitch = ChestsShown <= 1
                ? Config.StreakChestSize
                : Mathf.Min(Config.StreakChestSize * (1f + ChestGapFraction), available / (ChestsShown - 1));
            for (var i = 0; i < chests.Length; i++)
            {
                var isShown = i < ChestsShown;
                ticks[i].gameObject.SetActive(isShown);
                tickLabels[i].gameObject.SetActive(isShown);
                if (!isShown)
                {
                    chests[i].Hide();
                    continue;
                }

                var x = barCenter.x - barSize.x / 2f + barSize.x * presenter.CheckpointFraction(i);
                ticks[i].transform.localPosition = new Vector2(x, barCenter.y);
                ticks[i].color = model[i].IsPaid ? Config.PassReachedColor : Config.TextColor;
                tickLabels[i].transform.localPosition = new Vector2(x, barCenter.y + TickLabelLift);
                tickLabels[i].SetText(model[i].WinsText);
                chests[i].Show(model[i], new Vector2(0f, top - ChestsDrop - i * pitch));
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

        // One checkpoint row: a panel, a chest badge with the wins, the chest's rewards and a check once paid.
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
                var panel = sprites.MakeRounded(root, "Panel", config.PanelColor, baseOrder + UiLayout.DialogLayer.Inner);
                SpriteLibrary.SetRoundedRect(panel, new Vector2(width, size), UiLayout.PanelInnerCornerRadius);
                var badge = sprites.MakeRounded(root, "Badge", config.StreakColor, baseOrder + UiLayout.DialogLayer.ButtonFace);
                SpriteLibrary.SetRoundedRect(badge, new Vector2(size * BadgeWidthFraction, size * BadgeHeightFraction), UiLayout.ButtonCornerRadius);
                badge.transform.localPosition = new Vector2(width * BadgeXFraction, 0f);
                wins = sprites.MakeUiText(root, "Wins", config.PassFontSize, baseOrder + UiLayout.DialogLayer.Text);
                wins.color = config.ButtonTextColor;
                wins.transform.localPosition = badge.transform.localPosition;
                rewards = new RewardStrip(root, "Rewards", sprites, config, config.StreakRewardsPerChest, baseOrder);
                rewards.Root.localPosition = new Vector2(width * StripXFraction, size * StripLiftFraction);
                check = sprites.MakeSprite(root, "Check", sprites.CheckIcon, config.PassReachedColor, baseOrder + UiLayout.DialogLayer.Text);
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
                rewards.Show(model.Rewards, size * IconFraction, size * IconSpacingFraction, 1f);
                check.gameObject.SetActive(model.IsPaid);
            }

            public void Hide() => root.gameObject.SetActive(false);
        }
    }
}
