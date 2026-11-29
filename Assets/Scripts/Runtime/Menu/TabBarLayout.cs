using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Where a tab's icon and label sit on its D51 button (Module 39, D73), in the button's local units: the icon on
    /// the upper part (it may overhang the button's top edge), the small label under it. The current tab's icon is
    /// larger and grows upward from the same bottom edge, so it never covers the label; the raise and the button
    /// scale of the current tab stay on the holder (<see cref="TabBarView"/>). Pure functions of UiConfig values.
    /// </summary>
    public static class TabBarLayout
    {
        /// <summary>Largest extra scale of the current tab's icon that UiConfig accepts.</summary>
        public const float MaxCurrentIconScale = 2f;

        /// <summary>Side of a tab's icon: <paramref name="iconSize"/>, times <paramref name="currentScale"/> on the current tab.</summary>
        public static float IconSide(float iconSize, float currentScale, bool isCurrent) => isCurrent ? iconSize * currentScale : iconSize;

        /// <summary>The icon's bottom edge, the same on every tab.</summary>
        public static float IconBottom(float iconSize, float iconLift) => iconLift - iconSize / 2f;

        /// <summary>The icon's centre: its bottom edge fixed, so a larger icon grows upward.</summary>
        public static Vector2 IconCenter(float iconSize, float currentScale, float iconLift, bool isCurrent) =>
            new Vector2(0f, IconBottom(iconSize, iconLift) + IconSide(iconSize, currentScale, isCurrent) / 2f);

        /// <summary>The label's centre under the icon.</summary>
        public static Vector2 LabelCenter(float labelDrop) => new Vector2(0f, -labelDrop);

        /// <summary>The label's top edge for a label of <paramref name="fontSize"/>.</summary>
        public static float LabelTop(float labelDrop, float fontSize) => -labelDrop + UiLayout.LineHeight(fontSize) / 2f;

        /// <summary>Whether the label sits fully under the icon's bottom edge.</summary>
        public static bool LabelClearsIcon(float iconSize, float iconLift, float labelDrop, float fontSize) =>
            LabelTop(labelDrop, fontSize) <= IconBottom(iconSize, iconLift);
    }
}
