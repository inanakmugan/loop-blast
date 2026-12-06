using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>The sizes <see cref="TopBarLayout"/> places (Module 40); UiConfig values.</summary>
    public readonly struct TopBarSizes
    {
        /// <summary>Creates the sizes; <paramref name="avatarSize"/> 0 draws no avatar button (the layout before Module 47).</summary>
        public TopBarSizes(float margin, float gap, float pillHeight, float iconSize, float iconOverlap, float plusSize, float settingsSize, float textGap,
            float plusInset, float avatarSize = 0f)
        {
            PlusInset = plusInset;
            Margin = margin;
            Gap = gap;
            PillHeight = pillHeight;
            IconSize = iconSize;
            IconOverlap = iconOverlap;
            PlusSize = plusSize;
            SettingsSize = settingsSize;
            TextGap = textGap;
            AvatarSize = avatarSize;
        }

        /// <summary>Space between the bar's sides and what is drawn.</summary>
        public float Margin { get; }

        /// <summary>The one gap between neighbouring parts, measured between what is drawn.</summary>
        public float Gap { get; }

        /// <summary>Height of both pills.</summary>
        public float PillHeight { get; }

        /// <summary>Side of the heart and coin icons.</summary>
        public float IconSize { get; }

        /// <summary>How far an icon's centre sits inside its pill's left end; the rest of it overhangs.</summary>
        public float IconOverlap { get; }

        /// <summary>Diameter of the "+" buttons.</summary>
        public float PlusSize { get; }

        /// <summary>Diameter of the settings button.</summary>
        public float SettingsSize { get; }

        /// <summary>Space between a pill's text and its icon and "+".</summary>
        public float TextGap { get; }

        /// <summary>How far a "+" button's centre sits inside its pill's right end (Module 43).</summary>
        public float PlusInset { get; }

        /// <summary>Face side of the avatar button at the bar's left (Module 47); 0 for none.</summary>
        public float AvatarSize { get; }
    }

    /// <summary>
    /// The top bar's parts on one centre line (Module 40, D74): the heart pill, the coin pill and the settings button
    /// across the bar with one even gap, the pills sharing the width that is left. An icon overhangs its pill's left
    /// end; the "+" sits on its right end, its centre <see cref="TopBarSizes.PlusInset"/> inside it (Module 43). Module 47
    /// (D82): the player's avatar button comes first at the bar's left, one gap before the heart, and the pills share
    /// what is left after it. Pure functions of value types.
    /// </summary>
    public readonly struct TopBarLayout
    {
        /// <summary>Float slack allowed where two parts are placed exactly one gap apart.</summary>
        public const float FitTolerance = 1e-4f;

        private TopBarLayout(Rect bar, in TopBarSizes sizes)
        {
            Bar = bar;
            var y = bar.center.y;
            var overhang = Mathf.Max(0f, sizes.IconSize / 2f - sizes.IconOverlap);
            var avatarReach = sizes.AvatarSize > 0f ? sizes.AvatarSize + sizes.Gap : 0f;
            var pillWidth = (bar.width - 2f * sizes.Margin - avatarReach - sizes.SettingsSize - 2f * sizes.Gap - 2f * overhang) / 2f;
            var bottom = y - sizes.PillHeight / 2f;
            Avatar = new Vector2(bar.xMin + sizes.Margin + sizes.AvatarSize / 2f, y);
            HeartPill = new Rect(bar.xMin + sizes.Margin + avatarReach + overhang, bottom, pillWidth, sizes.PillHeight);
            CoinPill = new Rect(HeartPill.xMax + sizes.Gap + overhang, bottom, pillWidth, sizes.PillHeight);
            Settings = new Vector2(bar.xMax - sizes.Margin - sizes.SettingsSize / 2f, y);
            HeartIcon = new Vector2(HeartPill.xMin + sizes.IconOverlap, y);
            CoinIcon = new Vector2(CoinPill.xMin + sizes.IconOverlap, y);
            HeartPlus = new Vector2(HeartPill.xMax - sizes.PlusInset, y);
            CoinPlus = new Vector2(CoinPill.xMax - sizes.PlusInset, y);
            HeartText = TextRect(HeartPill, HeartIcon, HeartPlus, sizes);
            CoinText = TextRect(CoinPill, CoinIcon, CoinPlus, sizes);
        }

        /// <summary>The bar the parts are placed in.</summary>
        public Rect Bar { get; }

        /// <summary>Centre of the avatar button's face (Module 47).</summary>
        public Vector2 Avatar { get; }

        /// <summary>The heart pill.</summary>
        public Rect HeartPill { get; }

        /// <summary>The coin pill.</summary>
        public Rect CoinPill { get; }

        /// <summary>Centre of the heart (its count sits on it).</summary>
        public Vector2 HeartIcon { get; }

        /// <summary>Centre of the coin.</summary>
        public Vector2 CoinIcon { get; }

        /// <summary>Centre of the hearts "+".</summary>
        public Vector2 HeartPlus { get; }

        /// <summary>Centre of the coins "+".</summary>
        public Vector2 CoinPlus { get; }

        /// <summary>Where the hearts timer fits: between the heart and the "+".</summary>
        public Rect HeartText { get; }

        /// <summary>Where the coin amount fits: between the coin and the "+".</summary>
        public Rect CoinText { get; }

        /// <summary>Centre of the settings button.</summary>
        public Vector2 Settings { get; }

        /// <summary>The layout of <paramref name="sizes"/> in <paramref name="bar"/>.</summary>
        public static TopBarLayout From(Rect bar, in TopBarSizes sizes) => new TopBarLayout(bar, sizes);

        /// <summary>
        /// Whether every part lies inside the bar and left to right without overlapping (Module 47): the avatar, the
        /// heart, the hearts "+", the coin, the coins "+" and the settings button, each part's drawn extent before the next.
        /// </summary>
        public bool IsClear(in TopBarSizes sizes)
        {
            var avatarHalf = sizes.AvatarSize / 2f;
            var iconHalf = sizes.IconSize / 2f;
            var plusHalf = sizes.PlusSize / 2f;
            var settingsHalf = sizes.SettingsSize / 2f;
            var tallest = Mathf.Max(Mathf.Max(sizes.AvatarSize, sizes.IconSize), Mathf.Max(sizes.PillHeight, sizes.SettingsSize));
            return Avatar.x - avatarHalf >= Bar.xMin - FitTolerance
                   && Avatar.x + avatarHalf <= HeartIcon.x - iconHalf + FitTolerance
                   && HeartPlus.x + plusHalf <= CoinIcon.x - iconHalf + FitTolerance
                   && CoinPlus.x + plusHalf <= Settings.x - settingsHalf + FitTolerance
                   && Settings.x + settingsHalf <= Bar.xMax + FitTolerance
                   && HeartText.width > 0f && CoinText.width > 0f
                   && tallest <= Bar.height + FitTolerance;
        }

        private static Rect TextRect(Rect pill, Vector2 icon, Vector2 plus, in TopBarSizes sizes) =>
            Rect.MinMaxRect(icon.x + sizes.IconSize / 2f + sizes.TextGap, pill.yMin, plus.x - sizes.PlusSize / 2f - sizes.TextGap, pill.yMax);
    }
}
