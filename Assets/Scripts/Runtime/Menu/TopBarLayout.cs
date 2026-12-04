using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>The sizes <see cref="TopBarLayout"/> places (Module 40); UiConfig values.</summary>
    public readonly struct TopBarSizes
    {
        /// <summary>Creates the sizes.</summary>
        public TopBarSizes(float margin, float gap, float pillHeight, float iconSize, float iconOverlap, float plusSize, float settingsSize, float textGap,
            float plusInset)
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
    }

    /// <summary>
    /// The top bar's parts on one centre line (Module 40, D74): the heart pill, the coin pill and the settings button
    /// across the bar with one even gap, the pills sharing the width that is left. An icon overhangs its pill's left
    /// end; the "+" sits on its right end, its centre <see cref="TopBarSizes.PlusInset"/> inside it (Module 43). Pure
    /// functions of value types.
    /// </summary>
    public readonly struct TopBarLayout
    {
        private TopBarLayout(Rect bar, in TopBarSizes sizes)
        {
            var y = bar.center.y;
            var overhang = Mathf.Max(0f, sizes.IconSize / 2f - sizes.IconOverlap);
            var pillWidth = (bar.width - 2f * sizes.Margin - sizes.SettingsSize - 2f * sizes.Gap - 2f * overhang) / 2f;
            var bottom = y - sizes.PillHeight / 2f;
            HeartPill = new Rect(bar.xMin + sizes.Margin + overhang, bottom, pillWidth, sizes.PillHeight);
            CoinPill = new Rect(HeartPill.xMax + sizes.Gap + overhang, bottom, pillWidth, sizes.PillHeight);
            Settings = new Vector2(bar.xMax - sizes.Margin - sizes.SettingsSize / 2f, y);
            HeartIcon = new Vector2(HeartPill.xMin + sizes.IconOverlap, y);
            CoinIcon = new Vector2(CoinPill.xMin + sizes.IconOverlap, y);
            HeartPlus = new Vector2(HeartPill.xMax - sizes.PlusInset, y);
            CoinPlus = new Vector2(CoinPill.xMax - sizes.PlusInset, y);
            HeartText = TextRect(HeartPill, HeartIcon, HeartPlus, sizes);
            CoinText = TextRect(CoinPill, CoinIcon, CoinPlus, sizes);
        }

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

        private static Rect TextRect(Rect pill, Vector2 icon, Vector2 plus, in TopBarSizes sizes) =>
            Rect.MinMaxRect(icon.x + sizes.IconSize / 2f + sizes.TextGap, pill.yMin, plus.x - sizes.PlusSize / 2f - sizes.TextGap, pill.yMax);
    }
}
