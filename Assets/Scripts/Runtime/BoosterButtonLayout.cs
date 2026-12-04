using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// A booster button on the kit (Module 42, D76), pure: the badge over the button's top right, what keeps it clear of
    /// the next button and under the bar's top, and the Lock over "Lv N" on a locked button, the two centred together.
    /// </summary>
    public static class BoosterButtonLayout
    {
        /// <summary>Centre of the count or "+" badge of a button centred at <paramref name="buttonCenter"/>.</summary>
        public static Vector2 BadgeCenter(Vector2 buttonCenter, Vector2 offset) => buttonCenter + offset;

        /// <summary>Whether the badge stays clear of the next button <paramref name="pitch"/> to the right.</summary>
        public static bool BadgeClearsNextButton(float pitch, float buttonSize, float badgeSize, float offsetX) =>
            offsetX + badgeSize / 2f < pitch - buttonSize / 2f;

        /// <summary>The badge's top for buttons centred at <paramref name="barY"/>.</summary>
        public static float BadgeTop(float barY, float badgeSize, float offsetY) => barY + offsetY + badgeSize / 2f;

        /// <summary>Height of the Lock with "Lv N" under it.</summary>
        public static float LockStackHeight(float lockSize, float labelHeight, float gap) => lockSize + gap + labelHeight;

        /// <summary>Centre of the Lock from the button's centre: the top of the pair, the pair centred on the button.</summary>
        public static float LockY(float lockSize, float labelHeight, float gap) => LockStackHeight(lockSize, labelHeight, gap) / 2f - lockSize / 2f;

        /// <summary>Centre of "Lv N" from the button's centre: the bottom of the pair.</summary>
        public static float LockLabelY(float lockSize, float labelHeight, float gap) =>
            -LockStackHeight(lockSize, labelHeight, gap) / 2f + labelHeight / 2f;
    }
}
