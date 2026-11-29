using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Where the parts of the win screen's reward cards go (Module 33): inside a
    /// card's slot, the icon at the top and the amount under it (Module 39: on a glow, no panel);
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

        /// <summary>Centre x of card <paramref name="index"/> of <paramref name="count"/>, the row scaled by <see cref="RowScale(int)"/>.</summary>
        public static float CardX(int index, int count) => CardX(index, count, RowScale(count));

        /// <summary>
        /// The scale of a row of <paramref name="count"/> cards that are at most <paramref name="maxScale"/> of the coin
        /// card (the tier reward row, Module 39): <paramref name="maxScale"/>, or less so the row still fits.
        /// </summary>
        public static float RowScale(int count, float maxScale) => Mathf.Min(maxScale, RowScale(count));

        /// <summary>Centre x of card <paramref name="index"/> of <paramref name="count"/> in a row of <paramref name="scale"/>.</summary>
        public static float CardX(int index, int count, float scale) => (index - (count - 1) / 2f) * UiLayout.RewardCardSpacing * scale;

        /// <summary>
        /// Centre of an icon of <paramref name="iconSize"/> in an unscaled reward slot (Module 39: no card panel, the
        /// slot keeps the card's size for the row and screen layout): its top on the slot's top edge.
        /// </summary>
        public static Vector2 IconCenter(float iconSize) => new Vector2(0f, UiLayout.RewardCardSize.y / 2f - iconSize / 2f);

        /// <summary>Centre of the amount line of <paramref name="fontSize"/> under that icon, after the gap.</summary>
        public static Vector2 AmountCenter(float iconSize, float fontSize) =>
            new Vector2(0f, IconCenter(iconSize).y - iconSize / 2f - UiLayout.RewardCardTextGap - UiLayout.LineHeight(fontSize) / 2f);

        /// <summary>Whether an icon of <paramref name="iconSize"/> with its amount of <paramref name="fontSize"/> fits the slot.</summary>
        public static bool Fits(float iconSize, float fontSize) =>
            iconSize <= UiLayout.RewardCardSize.x
            && AmountCenter(iconSize, fontSize).y - UiLayout.LineHeight(fontSize) / 2f >= -UiLayout.RewardCardSize.y / 2f;
    }
}
