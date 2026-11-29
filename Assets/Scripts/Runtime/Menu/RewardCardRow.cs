using System;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// A row of win screen rewards (Module 39, D73): each an icon on a soft warm glow (<see cref="SpriteLibrary.RewardGlow"/>,
    /// a code-drawn radial gradient built once with the library) with its amount, bold, under it; no card panel, so
    /// the gold reads as a reward. The coin row and the tier reward row each use one; the tier row is the same at a
    /// smaller scale. Built once for a capacity; <see cref="Layout"/> places a count of slots (the size of the Module 33
    /// card, so the row and screen layout keep their rules) centred on the root and scaled to fit
    /// (<see cref="RewardCardLayout"/>), <see cref="Reveal"/> shows the first ones.
    /// </summary>
    public sealed class RewardCardRow
    {
        private readonly Transform[] roots;
        private readonly SpriteRenderer[] glows;
        private readonly SpriteRenderer[] icons;
        private readonly TextMeshPro[] amounts;
        private readonly float iconSize;

        /// <summary>
        /// Creates <paramref name="capacity"/> hidden slots under <paramref name="parent"/>, sorted from
        /// <paramref name="baseOrder"/>; icon, amount and glow sizes and colour from <paramref name="config"/>.
        /// </summary>
        public RewardCardRow(Transform parent, string name, SpriteLibrary sprites, UiConfig config, int capacity, int baseOrder)
        {
            if (capacity < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "A reward row holds at least one reward.");
            }

            if (sprites == null)
            {
                throw new ArgumentNullException(nameof(sprites));
            }

            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            iconSize = config.WinRewardIconSize;
            var fontSize = config.WinCoinFontSize;
            var glowSide = iconSize * config.RewardGlowSizeFraction;
            var glowColor = config.RewardGlowColor;
            glowColor.a = config.RewardGlowAlpha;
            Root = new GameObject(name).transform;
            Root.SetParent(parent, false);
            roots = new Transform[capacity];
            glows = new SpriteRenderer[capacity];
            icons = new SpriteRenderer[capacity];
            amounts = new TextMeshPro[capacity];
            for (var i = 0; i < capacity; i++)
            {
                roots[i] = new GameObject("Reward" + i).transform;
                roots[i].SetParent(Root, false);
                var iconCenter = RewardCardLayout.IconCenter(iconSize);
                glows[i] = sprites.MakeSprite(roots[i], "Glow", sprites.RewardGlow, glowColor, baseOrder + UiLayout.DialogLayer.ButtonFace);
                glows[i].transform.localScale = new Vector3(glowSide, glowSide, 1f);
                glows[i].transform.localPosition = iconCenter;
                icons[i] = sprites.MakeSprite(roots[i], "Icon", sprites.Icons.Coin, Color.white, baseOrder + UiLayout.DialogLayer.Icon);
                icons[i].transform.localPosition = iconCenter;
                amounts[i] = sprites.MakeUiText(roots[i], "Amount", fontSize, baseOrder + UiLayout.DialogLayer.Text);
                amounts[i].color = config.TextColor;
                amounts[i].fontStyle = FontStyles.Bold;
                amounts[i].transform.localPosition = RewardCardLayout.AmountCenter(iconSize, fontSize);
                roots[i].gameObject.SetActive(false);
            }
        }

        /// <summary>The row's root; move it to place the row's centre.</summary>
        public Transform Root { get; }

        /// <summary>Slots built.</summary>
        public int Capacity => roots.Length;

        /// <summary>Slots laid out by the last <see cref="Layout"/>.</summary>
        public int Count { get; private set; }

        /// <summary>Slots shown now.</summary>
        public int Shown { get; private set; }

        /// <summary>The scale of the laid-out slots.</summary>
        public float Scale { get; private set; } = 1f;

        /// <summary>
        /// Lays out the first <paramref name="count"/> slots (at most <see cref="Capacity"/>) centred on the root, at
        /// most at <paramref name="maxScale"/> and smaller when the row would not fit; shows none of them yet.
        /// </summary>
        public void Layout(int count, float maxScale)
        {
            Count = Math.Max(0, Math.Min(count, roots.Length));
            Scale = RewardCardLayout.RowScale(Count, maxScale);
            for (var i = 0; i < Count; i++)
            {
                roots[i].localPosition = new Vector2(RewardCardLayout.CardX(i, Count, Scale), 0f);
                roots[i].localScale = new Vector3(Scale, Scale, 1f);
            }

            Reveal(0);
        }

        /// <summary>Sets slot <paramref name="index"/>: its icon (null hides the icon and its glow) and its amount.</summary>
        public void SetCard(int index, Sprite icon, string amount)
        {
            var renderer = icons[index];
            var hasIcon = icon != null;
            SetActive(renderer.gameObject, hasIcon);
            SetActive(glows[index].gameObject, hasIcon);
            if (hasIcon)
            {
                renderer.sprite = icon;
                renderer.transform.localScale = SpriteLibrary.FitInside(icon, iconSize);
            }

            if (amounts[index].text != amount)
            {
                amounts[index].SetText(amount);
            }
        }

        /// <summary>Writes slot <paramref name="index"/>'s amount from <paramref name="format"/> and <paramref name="value"/> without allocating (the count-up).</summary>
        public void SetAmount(int index, string format, int value) => amounts[index].SetText(format, value);

        /// <summary>Shows the first <paramref name="shown"/> of the laid-out slots and hides the rest.</summary>
        public void Reveal(int shown)
        {
            Shown = Math.Max(0, Math.Min(shown, Count));
            for (var i = 0; i < roots.Length; i++)
            {
                SetActive(roots[i].gameObject, i < Shown);
            }
        }

        /// <summary>Test hook: slot <paramref name="index"/>'s icon renderer.</summary>
        internal SpriteRenderer IconAt(int index) => icons[index];

        /// <summary>Test hook (Module 39 follow-up): slot <paramref name="index"/>'s glow renderer.</summary>
        internal SpriteRenderer GlowAt(int index) => glows[index];

        private static void SetActive(GameObject go, bool isActive)
        {
            if (go.activeSelf != isActive)
            {
                go.SetActive(isActive);
            }
        }
    }
}
