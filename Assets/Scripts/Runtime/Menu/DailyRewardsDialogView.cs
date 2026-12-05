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
    /// only re-sprited, recoloured and moved. Module 46 (D81): today's day on the yellow card, claimed days on the cream
    /// card faded with the check (<see cref="DailyCardStyle"/>), "Day N" and the amounts in the cream text style at the
    /// card text size, the Claim button at the standard button height and the note a panel note. The rows' places are
    /// <see cref="DailyBoxLayout"/>'s.
    /// </summary>
    public sealed class DailyRewardsDialogView : DialogView
    {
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

            // As wide as the dialog allows, so "Come back tomorrow" fits on it; Module 46: the standard 128 px button face.
            var claimSize = new Vector2(config.DailyDialogSize.x - 2f * UiLayout.DialogButtonInset, config.DialogButtonSize.y);
            claimButton = Button("Claim", claimSize, DailyRewardsPresenter.ClaimLabel, UiButtonKind.Main);
            claimButton.SetLocalPosition(new Vector2(0f, height * DailyBoxLayout.ClaimYFraction));
            total = Line("Total", height * DailyBoxLayout.TotalYFraction, config.DialogNoteFontSize);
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
            var blockY = Config.DailyDialogSize.y * DailyBoxLayout.BoxesYFraction;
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

        /// <summary>Test hook (Module 46): the card day box <paramref name="index"/> shows.</summary>
        internal ToyCardImage CardOf(int index) => boxes[index].Card;

        /// <summary>Test hook (Module 46): the card's sprite of day box <paramref name="index"/>.</summary>
        internal Sprite CardSpriteOf(int index) => boxes[index].CardSprite;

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
        /// The icon of <paramref name="reward"/>: the coin and heart images of the top bar (Module 39), a booster's own
        /// icon (Module 37 shares it with the event views; every icon is fitted inside its side).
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
                    return sprites.Icons.Heart;
                default:
                    return sprites.Icons.Coin;
            }
        }

        /// <summary>
        /// The tint of <paramref name="reward"/>'s icon (Module 37 shares it with the event views): white, since every
        /// reward icon is a full-colour image since Module 39.
        /// </summary>
        internal static Color ColorOf(UiConfig config, Reward reward) => Color.white;

        // One day box: a cream or yellow card (Module 46), "Day N", up to DailyMaxRewardsPerDay icons with their amounts, and a check.
        private sealed class Box
        {
            private readonly SpriteLibrary sprites;
            private readonly UiConfig config;
            private readonly Transform root;
            private readonly UiCard card;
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
                card = new UiCard(root, "Box", sprites, config, size, baseOrder + UiLayout.DialogLayer.Inner);

                // Module 46 (D81): on the cream or yellow card, in the cream text style at the card text size.
                var fontSize = config.CardTextFontSize;
                day = sprites.MakeCardText(root, "Day", fontSize, baseOrder + UiLayout.DialogLayer.Text, config.CardTextColor);
                day.transform.localPosition = new Vector2(0f, size.y * DailyBoxLayout.DayLabelYFraction);
                icons = new SpriteRenderer[config.DailyMaxRewardsPerDay];
                amounts = new TextMeshPro[icons.Length];
                for (var i = 0; i < icons.Length; i++)
                {
                    icons[i] = sprites.MakeSprite(root, "Icon" + i, sprites.Circle, Color.white, baseOrder + UiLayout.DialogLayer.Icon);
                    amounts[i] = sprites.MakeCardText(root, "Amount" + i, fontSize, baseOrder + UiLayout.DialogLayer.Text, config.CardTextColor);
                }

                check = sprites.MakeSprite(root, "Check", sprites.Kit.IconCheck, config.PassReachedColor, baseOrder + UiLayout.DialogTopOffset);
                check.transform.localScale = SpriteLibrary.FitInside(check.sprite, size.x * DailyBoxLayout.CheckFraction);
                root.gameObject.SetActive(false);
            }

            public Vector2 WorldCenter => root.position;

            public ToyCardImage Card => card.Image;

            public Sprite CardSprite => card.Sprite;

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
                // Module 46 (D81): the card and the fade of the day's state; the check stays opaque.
                card.SetImage(DailyCardStyle.ImageOf(model.State));
                var alpha = DailyCardStyle.AlphaOf(model.State, config.DailyClaimedAlpha);
                card.SetTint(new Color(1f, 1f, 1f, alpha));
                day.alpha = alpha;
                check.gameObject.SetActive(DailyCardStyle.HasCheck(model.State));

                // Module 39 follow-up: rows of at most DailyRewardsPerRow, each reward owning its share of the row, so
                // day 7's three rewards never overlap. Module 46: the amounts at one fixed size.
                var size = config.DailyDayBoxSize;
                var count = Mathf.Min(model.Rewards.Count, icons.Length);
                var perRow = config.DailyRewardsPerRow;
                var gap = config.DailyRewardGap;
                var fontSize = config.CardTextFontSize;
                var gapFraction = config.RewardAmountGapFraction;
                var content = DailyBoxLayout.ContentRect(size, size.y * DailyBoxLayout.DayLabelYFraction, fontSize, gap);
                // Second follow-up: a one-reward day takes the larger single-reward icon; Day 7 keeps its sizes.
                var side = DailyBoxLayout.IconSide(count, perRow, content, config.DailyMaxIconSideFor(count), gap, fontSize, gapFraction);
                var amountDrop = DailyBoxLayout.AmountDrop(side, fontSize, gapFraction);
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
                    var center = DailyBoxLayout.IconCenter(i, count, perRow, content, side, gap, fontSize, gapFraction);
                    var icon = icons[i];
                    icon.sprite = IconOf(sprites, reward);
                    var color = ColorOf(config, reward);
                    color.a *= alpha;
                    icon.color = color;
                    icon.transform.localPosition = center;
                    icon.transform.localScale = SpriteLibrary.FitInside(icon.sprite, side);
                    amounts[i].fontSize = fontSize;
                    amounts[i].alpha = alpha;
                    amounts[i].SetText(DailyRewardsPresenter.AmountText(reward));
                    amounts[i].transform.localPosition = new Vector2(center.x, center.y - amountDrop);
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
