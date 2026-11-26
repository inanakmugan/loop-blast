using System.Collections.Generic;
using LoopBlast.Meta;
using LoopBlast.UI;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>What a frame of input on the daily rewards calendar asked for.</summary>
    public enum DailyAction
    {
        /// <summary>Nothing.</summary>
        None,

        /// <summary>The Claim button.</summary>
        Claim,

        /// <summary>The close button.</summary>
        Close
    }

    /// <summary>
    /// The daily rewards calendar over the map (Module 36, D65, D70): one box per calendar day in rows of
    /// UiConfig.DailyColumns, each with "Day N" and its rewards shown openly (a coin with the amount, the booster's own
    /// icon with "x1", a heart with the unlimited time); claimed days dimmed with a check, today's in the highlight
    /// colour and pulsing; the Claim button, the days-collected line and the close button. Draws a
    /// <see cref="DailyRewardsPresenter"/>; boxes and icons are built once with the map (capacity from UiConfig) and
    /// only re-sprited, recoloured and moved.
    /// </summary>
    public sealed class DailyRewardsDialogView : DialogView
    {
        // Rows as fractions of the dialog height from its centre: the box block's centre, the Claim button, the line.
        private const float BoxesYFraction = 0.085f;
        private const float ClaimYFraction = -0.3f;
        private const float TotalYFraction = -0.41f;

        // Inside a box, as fractions of its height from its centre: the day label, the icon row, the amount row.
        private const float DayLabelYFraction = 0.36f;
        private const float IconYFraction = 0.02f;
        private const float AmountYFraction = -0.3f;

        // Side margin inside a box that icons keep clear of, as a fraction of the box width.
        private const float IconMarginFraction = 0.1f;

        // Font sizes against the box: the day label and the amount line.
        private const float DayFontSize = 4f;
        private const float AmountFontSize = 3.4f;

        // The check over a claimed box, as a fraction of the box width.
        private const float CheckFraction = 0.5f;

        private readonly Box[] boxes;
        private readonly UiButton claimButton;
        private readonly TextMeshPro total;
        private readonly UiButton[] dialogButtons;
        private int todayIndex = -1;
        private float pulseTime;

        /// <summary>Creates the hidden calendar under <paramref name="parent"/>.</summary>
        public DailyRewardsDialogView(Transform parent, SpriteLibrary sprites, UiConfig config)
            : base(parent, "DailyRewards", sprites, config, config.DailyDialogSize, DailyRewardsPresenter.Title, UiLayout.Sorting.Dialog)
        {
            var height = config.DailyDialogSize.y;
            boxes = new Box[config.DailyColumns * config.DailyRows];
            for (var i = 0; i < boxes.Length; i++)
            {
                boxes[i] = new Box(Root, i, sprites, config, BaseOrder);
            }

            // As wide as the dialog allows, so "Come back tomorrow" fits on it.
            var claimSize = new Vector2(config.DailyDialogSize.x - 2f * UiLayout.DialogButtonInset, UiLayout.WideButtonSize.y);
            claimButton = Button("Claim", claimSize, DailyRewardsPresenter.ClaimLabel, false);
            claimButton.SetLocalPosition(new Vector2(0f, height * ClaimYFraction));
            total = Line("Total", height * TotalYFraction, UiLayout.DialogNoteFontSize);
            dialogButtons = new[] { claimButton, CloseButton };
        }

        /// <summary>Test hook: the day boxes shown now.</summary>
        internal int BoxesShown { get; private set; }

        /// <summary>Draws <paramref name="presenter"/>: every day, the Claim button and the line.</summary>
        public void Refresh(DailyRewardsPresenter presenter)
        {
            var days = presenter.Days();
            var columns = Config.DailyColumns;
            var rows = (days.Count + columns - 1) / columns;
            var blockY = Config.DailyDialogSize.y * BoxesYFraction;
            todayIndex = -1;
            BoxesShown = 0;
            for (var i = 0; i < boxes.Length; i++)
            {
                if (i >= days.Count)
                {
                    boxes[i].Hide();
                    continue;
                }

                var row = i / columns;
                var inRow = Mathf.Min(columns, days.Count - row * columns);
                var column = i % columns;
                var x = (column - (inRow - 1) / 2f) * Config.DailyDaySpacing.x;
                var y = blockY + ((rows - 1) / 2f - row) * Config.DailyDaySpacing.y;
                boxes[i].Show(days[i], new Vector2(x, y));
                BoxesShown++;
                if (days[i].State == DailyDayState.Today)
                {
                    todayIndex = i;
                }
            }

            claimButton.SetEnabled(presenter.CanClaim);
            claimButton.SetLabel(presenter.ClaimText);
            total.SetText(presenter.TotalText);
        }

        /// <summary>World centre of day box <paramref name="index"/> (where the claim's coin burst starts).</summary>
        public Vector2 BoxCenter(int index) => boxes[Mathf.Clamp(index, 0, boxes.Length - 1)].WorldCenter;

        /// <summary>Handles one frame of <paramref name="input"/>; nothing while coming in or going out.</summary>
        public DailyAction Poll(in UiPointer input)
        {
            if (IsBusy)
            {
                Press.Cancel();
                return DailyAction.None;
            }

            var tapped = Press.Poll(input, dialogButtons);
            if (tapped == null)
            {
                return DailyAction.None;
            }

            return tapped == claimButton ? DailyAction.Claim : DailyAction.Close;
        }

        /// <summary>Advances the motion, the press squash and today's pulse.</summary>
        public void Animate(float deltaSeconds)
        {
            AnimateDialog(deltaSeconds, dialogButtons);
            if (!IsShown)
            {
                return;
            }

            pulseTime += deltaSeconds;
            for (var i = 0; i < boxes.Length; i++)
            {
                boxes[i].SetScale(i == todayIndex ? UiMotion.Pulse(pulseTime, Config.DailyTodayPulseSeconds, Config.DailyTodayPulseScale) : 1f);
            }
        }

        /// <summary>
        /// The icon of <paramref name="reward"/>: the coin and heart shapes of the top bar, a booster's own icon (Module 37
        /// shares it with the event views; <see cref="SpriteLibrary.Circle"/> is scaled to its side, the others fitted inside).
        /// </summary>
        internal static Sprite IconOf(SpriteLibrary sprites, Reward reward)
        {
            switch (reward.Kind)
            {
                case RewardKind.Booster:
                    switch (reward.Booster)
                    {
                        case BoosterId.AddTray:
                            return sprites.Art.BoosterAddTray;
                        case BoosterId.Hand:
                            return sprites.Art.BoosterHand;
                        case BoosterId.Shuffle:
                            return sprites.Art.BoosterShuffle;
                        default:
                            return sprites.Art.BoosterSuper;
                    }

                case RewardKind.UnlimitedHeartsMinutes:
                    return sprites.HeartIcon;
                default:
                    return sprites.Circle;
            }
        }

        /// <summary>The tint of <paramref name="reward"/>'s icon (Module 37 shares it with the event views).</summary>
        internal static Color ColorOf(UiConfig config, Reward reward)
        {
            switch (reward.Kind)
            {
                case RewardKind.Booster:
                    return Color.white;
                case RewardKind.UnlimitedHeartsMinutes:
                    return config.HeartColor;
                default:
                    return config.CoinColor;
            }
        }

        // One day box: a rounded panel, "Day N", up to DailyMaxRewardsPerDay icons with their amounts, and a check.
        private sealed class Box
        {
            private readonly SpriteLibrary sprites;
            private readonly UiConfig config;
            private readonly Transform root;
            private readonly SpriteRenderer panel;
            private readonly TextMeshPro day;
            private readonly SpriteRenderer[] icons;
            private readonly TextMeshPro[] amounts;
            private readonly SpriteRenderer check;
            private float scale = 1f;

            public Box(Transform parent, int index, SpriteLibrary sprites, UiConfig config, int baseOrder)
            {
                this.sprites = sprites;
                this.config = config;
                root = new GameObject("Day" + index).transform;
                root.SetParent(parent, false);
                var size = config.DailyDayBoxSize;
                panel = sprites.MakeRounded(root, "Box", config.PanelColor, baseOrder + UiLayout.DialogLayer.ButtonShadow);
                SpriteLibrary.SetRoundedRect(panel, size, UiLayout.ButtonCornerRadius);
                day = sprites.MakeUiText(root, "Day", DayFontSize, baseOrder + UiLayout.DialogLayer.Text);
                day.color = config.TextColor;
                day.transform.localPosition = new Vector2(0f, size.y * DayLabelYFraction);
                icons = new SpriteRenderer[config.DailyMaxRewardsPerDay];
                amounts = new TextMeshPro[icons.Length];
                for (var i = 0; i < icons.Length; i++)
                {
                    icons[i] = sprites.MakeSprite(root, "Icon" + i, sprites.Circle, Color.white, baseOrder + UiLayout.DialogLayer.Icon);
                    amounts[i] = sprites.MakeUiText(root, "Amount" + i, AmountFontSize, baseOrder + UiLayout.DialogLayer.Text);
                    amounts[i].color = config.TextColor;
                }

                check = sprites.MakeSprite(root, "Check", sprites.CheckIcon, config.ButtonColor, baseOrder + UiLayout.DialogTopOffset);
                check.transform.localScale = SpriteLibrary.FitInside(check.sprite, size.x * CheckFraction);
                root.gameObject.SetActive(false);
            }

            public Vector2 WorldCenter => root.position;

            public void Hide()
            {
                if (root.gameObject.activeSelf)
                {
                    root.gameObject.SetActive(false);
                }
            }

            public void Show(in DailyDay model, Vector2 position)
            {
                root.gameObject.SetActive(true);
                root.localPosition = position;
                day.SetText(model.DayText);
                var isClaimed = model.State == DailyDayState.Claimed;
                panel.color = model.State == DailyDayState.Today
                    ? config.DailyTodayColor
                    : isClaimed ? Color.Lerp(config.PanelColor, config.PanelInnerColor, config.DailyClaimedDim) : config.PanelColor;
                check.gameObject.SetActive(isClaimed);

                var size = config.DailyDayBoxSize;
                var count = Mathf.Min(model.Rewards.Count, icons.Length);
                var width = size.x * (1f - 2f * IconMarginFraction);
                var slot = count > 0 ? width / count : width;
                var side = Mathf.Min(config.DailyRewardIconSize, slot);
                for (var i = 0; i < icons.Length; i++)
                {
                    var isShown = i < count;
                    icons[i].gameObject.SetActive(isShown);
                    amounts[i].gameObject.SetActive(isShown);
                    if (!isShown)
                    {
                        continue;
                    }

                    var reward = model.Rewards[i];
                    var x = (i - (count - 1) / 2f) * slot;
                    var icon = icons[i];
                    icon.sprite = IconOf(sprites, reward);
                    icon.color = ColorOf(config, reward);
                    icon.transform.localPosition = new Vector2(x, size.y * IconYFraction);
                    icon.transform.localScale = icon.sprite == sprites.Circle ? new Vector3(side, side, 1f) : SpriteLibrary.FitInside(icon.sprite, side);
                    amounts[i].SetText(DailyRewardsPresenter.AmountText(reward));
                    amounts[i].transform.localPosition = new Vector2(x, size.y * AmountYFraction);
                }
            }

            public void SetScale(float value)
            {
                if (value == scale)
                {
                    return;
                }

                scale = value;
                root.localScale = new Vector3(value, value, 1f);
            }
        }
    }
}
