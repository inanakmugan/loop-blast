using System;
using System.Collections.Generic;
using LoopBlast.Meta;
using LoopBlast.UI;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// A row of reward icons with their amounts under them (Module 37): the calendar's icons (a coin, a booster's own
    /// icon, a heart) built once for a capacity, then re-sprited, placed and shown for each list. Used by the Pixel
    /// Pass rows, the Win Streak chests and the "Pass unlocked" dialog (the win screen's tier rewards became cards in
    /// Module 39, <see cref="RewardCardRow"/>).
    /// </summary>
    public sealed class RewardStrip
    {
        private readonly SpriteLibrary sprites;
        private readonly UiConfig config;
        private readonly SpriteRenderer[] icons;
        private readonly TextMeshPro[] amounts;

        /// <summary>Creates <paramref name="capacity"/> hidden icons under <paramref name="parent"/>, sorted from <paramref name="baseOrder"/>.</summary>
        public RewardStrip(Transform parent, string name, SpriteLibrary sprites, UiConfig config, int capacity, int baseOrder)
        {
            if (capacity < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "A reward strip holds at least one reward.");
            }

            this.sprites = sprites ?? throw new ArgumentNullException(nameof(sprites));
            this.config = config != null ? config : throw new ArgumentNullException(nameof(config));
            Root = new GameObject(name).transform;
            Root.SetParent(parent, false);
            icons = new SpriteRenderer[capacity];
            amounts = new TextMeshPro[capacity];
            for (var i = 0; i < capacity; i++)
            {
                icons[i] = sprites.MakeSprite(Root, "Icon" + i, sprites.Circle, Color.white, baseOrder + UiLayout.DialogLayer.Icon);
                // Module 45 (D80): every strip sits on a cream card, so its amounts are in the cream card style (second
                // follow-up: Fredoka Bold in navy, no outline or drop).
                // Module 46: built at the card text size; Show sets each amount's size.
                amounts[i] = sprites.MakeCardText(Root, "Amount" + i, config.CardTextFontSize, baseOrder + UiLayout.DialogLayer.Text,
                    config.CardTextColor);
                icons[i].gameObject.SetActive(false);
                amounts[i].gameObject.SetActive(false);
            }
        }

        /// <summary>The strip's root; move it to place the strip's centre.</summary>
        public Transform Root { get; }

        /// <summary>The rewards it can show at once.</summary>
        public int Capacity => icons.Length;

        /// <summary>Rewards shown now.</summary>
        public int Shown { get; private set; }

        /// <summary>
        /// Shows the first <paramref name="count"/> of <paramref name="rewards"/> (all when negative) centred on the
        /// strip, icons of <paramref name="side"/> spaced <paramref name="spacing"/> apart, at <paramref name="alpha"/>.
        /// The amounts follow the shared size rule (UiConfig rewardAmountFontPerSide), or are
        /// <paramref name="amountFontSize"/> when it is above 0 (Module 41 review fixes: the Win Streak chest rows).
        /// </summary>
        public void Show(IReadOnlyList<Reward> rewards, float side, float spacing, float alpha, int count = -1, float amountFontSize = 0f)
        {
            var fontPerSide = AmountFontPerSide(side, amountFontSize);
            var total = rewards == null ? 0 : Math.Min(rewards.Count, icons.Length);
            Shown = count < 0 ? total : Math.Min(count, total);
            for (var i = 0; i < icons.Length; i++)
            {
                var isShown = i < Shown;
                SetActive(icons[i].gameObject, isShown);
                SetActive(amounts[i].gameObject, isShown);
                if (!isShown)
                {
                    continue;
                }

                var reward = rewards[i];
                var x = (i - (total - 1) / 2f) * spacing;
                var icon = icons[i];
                icon.sprite = DailyRewardsDialogView.IconOf(sprites, reward);
                var color = DailyRewardsDialogView.ColorOf(config, reward);
                color.a *= alpha;
                icon.color = color;
                icon.transform.localScale = SpriteLibrary.FitInside(icon.sprite, side);
                icon.transform.localPosition = new Vector2(x, 0f);
                var amount = amounts[i];
                // Module 39 follow-up: the shared amount size rule (RewardIconLayout), as in the calendar.
                amount.fontSize = RewardIconLayout.AmountFontSize(side, fontPerSide);
                amount.alpha = alpha;
                amount.transform.localPosition = new Vector2(x, -RewardIconLayout.AmountDrop(side, fontPerSide, config.RewardAmountGapFraction));
                var text = EventRewardsPresenter.AmountText(reward);
                if (amount.text != text)
                {
                    amount.SetText(text);
                }
            }
        }

        /// <summary>Hides every reward.</summary>
        public void Hide() => Show(null, 1f, 1f, 1f);

        /// <summary>
        /// The height one icon of <paramref name="side"/> and its amount take (<paramref name="amountFontSize"/> as in
        /// <see cref="Show"/>), so a row can centre the strip.
        /// </summary>
        public float StackHeight(float side, float amountFontSize = 0f) =>
            RewardIconLayout.StackHeight(side, AmountFontPerSide(side, amountFontSize), config.RewardAmountGapFraction);

        /// <summary>Test hook (Module 45): the first amount's colour (navy on the card).</summary>
        internal Color FirstAmountColor => amounts[0].color;

        /// <summary>Test hook (Module 41 review fixes): the first amount's font size as drawn.</summary>
        internal float FirstAmountFontSize => amounts[0].fontSize;

        private float AmountFontPerSide(float side, float amountFontSize) =>
            amountFontSize > 0f && side > 0f ? amountFontSize / side : config.RewardAmountFontPerSide;

        private static void SetActive(GameObject go, bool isActive)
        {
            if (go.activeSelf != isActive)
            {
                go.SetActive(isActive);
            }
        }
    }

    /// <summary>
    /// The "Pass unlocked" dialog over the Pixel Pass screen (Module 37): the paid rewards the unlock paid, merged
    /// (<see cref="EventRewardsPresenter"/>), and Collect. Built once with the menu; sorted over the screen it covers.
    /// </summary>
    public sealed class EventRewardsDialogView : DialogView
    {
        // Rows as fractions of the dialog height from its centre: the line, the rewards, the button.
        private const float LineYFraction = 0.19f;
        private const float RewardsYFraction = -0.01f;
        private const float ButtonYFraction = -0.315f;

        // The largest icon side, the margin the row keeps from each side, and the icon's share of its slot.
        private const float IconSide = 1.6f;
        private const float SideMargin = 1f;
        private const float IconSlotFraction = 0.7f;
        private const float MaxSpacing = 3.2f;

        // The card under the row (Module 41): its centre as a fraction of the dialog height, and its height.
        private const float CardYFraction = -0.055f;
        private const float CardHeight = 3.5f;

        private readonly RewardStrip strip;
        private readonly UiButton collectButton;
        private readonly UiButton[] dialogButtons;

        /// <summary>Creates the hidden dialog under <paramref name="parent"/>, sorted from <paramref name="baseOrder"/>.</summary>
        public EventRewardsDialogView(Transform parent, SpriteLibrary sprites, UiConfig config, int baseOrder)
            : base(parent, "EventRewards", sprites, config, config.EventRewardsDialogSize, EventRewardsPresenter.UnlockTitle, baseOrder)
        {
            SetCloseVisible(false);
            var size = config.EventRewardsDialogSize;
            var line = Line("Line", size.y * LineYFraction, config.PanelLineFontSize);
            line.SetText(EventRewardsPresenter.UnlockLine);
            Card("RewardsCard", size.y * CardYFraction, CardWidth, CardHeight);
            strip = new RewardStrip(Root, "Rewards", sprites, config, EventRewardsPresenter.MaxCards, baseOrder);
            strip.Root.localPosition = new Vector2(0f, size.y * RewardsYFraction);
            collectButton = Button("Collect", config.DialogButtonSize, EventRewardsPresenter.CollectLabel, UiButtonKind.Main);
            collectButton.SetLocalPosition(new Vector2(0f, size.y * ButtonYFraction));
            dialogButtons = new[] { collectButton };
        }

        /// <summary>Test hook: rewards shown now.</summary>
        internal int RewardsShown => strip.Shown;

        /// <summary>Shows <paramref name="rewards"/> (merged) in one row that fits the dialog.</summary>
        public void Configure(IReadOnlyList<Reward> rewards)
        {
            var count = Math.Max(1, rewards?.Count ?? 0);
            var spacing = Math.Min(MaxSpacing,(Config.EventRewardsDialogSize.x - 2f * SideMargin) / count);
            // Module 45 follow-up: the amounts on the cream card in the card text size.
            strip.Show(rewards, Math.Min(IconSide, spacing * IconSlotFraction), spacing, 1f, -1, Config.CardTextFontSize);
        }

        /// <summary>Collect was tapped (Back closes it too).</summary>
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
    }
}
