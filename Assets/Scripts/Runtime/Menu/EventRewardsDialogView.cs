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
    /// Pass rows, the Win Streak chests, the win screen's tier reward row and the "Pass unlocked" dialog.
    /// </summary>
    public sealed class RewardStrip
    {
        // The amount line's centre under its icon, as a fraction of the icon side.
        private const float AmountDropFraction = 0.85f;

        // The amount's font size against the icon side.
        private const float AmountFontPerSide = 2.6f;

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
                amounts[i] = sprites.MakeUiText(Root, "Amount" + i, UiLayout.DialogNoteFontSize, baseOrder + UiLayout.DialogLayer.Text);
                amounts[i].color = config.TextColor;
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
        /// </summary>
        public void Show(IReadOnlyList<Reward> rewards, float side, float spacing, float alpha, int count = -1)
        {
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
                icon.transform.localScale = icon.sprite == sprites.Circle ? new Vector3(side, side, 1f) : SpriteLibrary.FitInside(icon.sprite, side);
                icon.transform.localPosition = new Vector2(x, 0f);
                var amount = amounts[i];
                amount.fontSize = side * AmountFontPerSide;
                amount.alpha = alpha;
                amount.transform.localPosition = new Vector2(x, -side * AmountDropFraction);
                var text = EventRewardsPresenter.AmountText(reward);
                if (amount.text != text)
                {
                    amount.SetText(text);
                }
            }
        }

        /// <summary>Hides every reward.</summary>
        public void Hide() => Show(null, 1f, 1f, 1f);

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
        private const float LineYFraction = 0.17f;
        private const float RewardsYFraction = -0.04f;
        private const float ButtonYFraction = -0.33f;

        // The largest icon side, the margin the row keeps from each side, and the icon's share of its slot.
        private const float IconSide = 1.6f;
        private const float SideMargin = 1f;
        private const float IconSlotFraction = 0.7f;
        private const float MaxSpacing = 3.2f;

        private readonly RewardStrip strip;
        private readonly UiButton collectButton;
        private readonly UiButton[] dialogButtons;

        /// <summary>Creates the hidden dialog under <paramref name="parent"/>, sorted from <paramref name="baseOrder"/>.</summary>
        public EventRewardsDialogView(Transform parent, SpriteLibrary sprites, UiConfig config, int baseOrder)
            : base(parent, "EventRewards", sprites, config, config.EventRewardsDialogSize, EventRewardsPresenter.UnlockTitle, baseOrder)
        {
            SetCloseVisible(false);
            var size = config.EventRewardsDialogSize;
            var line = Line("Line", size.y * LineYFraction, UiLayout.DialogNoteFontSize);
            line.SetText(EventRewardsPresenter.UnlockLine);
            strip = new RewardStrip(Root, "Rewards", sprites, config, EventRewardsPresenter.MaxCards, baseOrder);
            strip.Root.localPosition = new Vector2(0f, size.y * RewardsYFraction);
            collectButton = Button("Collect", UiLayout.DialogButtonSize, EventRewardsPresenter.CollectLabel, false);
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
            strip.Show(rewards, Math.Min(IconSide, spacing * IconSlotFraction), spacing, 1f);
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
