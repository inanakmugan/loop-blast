using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Where the parts of the win screen's reward cards go (Module 33): inside a
    /// card, the icon at the top inside the padding and the amount under it;
    /// along the row, the cards centred and the whole row scaled down
    /// uniformly when it would be wider than the win screen, so a full row at
    /// UiConfig's rewardCardCapacity fits like a single card. Card-local
    /// positions are for an unscaled card root; the row scale goes on the root.
    /// Pure functions of UiLayout's sizes.
    /// </summary>
    public static class RewardCardLayout
    {
        /// <summary>Width the row may take: the win screen less a margin on each side.</summary>
        public static float AvailableWidth => UiLayout.WinScreenSize.x - 2f * UiLayout.RewardRowSideMargin;

        /// <summary>Width of a row of <paramref name="count"/> cards at scale 1 (0 for none).</summary>
        public static float RowWidth(int count) =>
            count <= 0 ? 0f : (count - 1) * UiLayout.RewardCardSpacing + UiLayout.RewardCardSize.x;

        /// <summary>The uniform scale of a row of <paramref name="count"/> cards: 1, or less so the row fits <see cref="AvailableWidth"/>.</summary>
        public static float RowScale(int count)
        {
            var width = RowWidth(count);
            return width <= AvailableWidth ? 1f : AvailableWidth / width;
        }

        /// <summary>Centre x of card <paramref name="index"/> of <paramref name="count"/>, the row scaled by <see cref="RowScale"/>.</summary>
        public static float CardX(int index, int count) => (index - (count - 1) / 2f) * UiLayout.RewardCardSpacing * RowScale(count);

        /// <summary>Centre of the icon in an unscaled card: at the top, inside the padding.</summary>
        public static Vector2 IconCenter => new Vector2(0f, UiLayout.RewardCardSize.y / 2f - UiLayout.RewardCardPadding - UiLayout.RewardCardIconSize / 2f);

        /// <summary>Centre of the amount line in an unscaled card: under the icon, after the gap.</summary>
        public static Vector2 AmountCenter =>
            new Vector2(0f, IconCenter.y - UiLayout.RewardCardIconSize / 2f - UiLayout.RewardCardTextGap - UiLayout.RewardCardTextHeight / 2f);
    }
}
