using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The tab bar's parts (Module 40, D74): the bar across the screen, the selected tab raised above it and reaching
    /// the screen's bottom, and where a tab's icon and label sit relative to the bar's centre line. The selected tab
    /// shows a larger icon over its label; the others only their icon, centred. Pure functions of value types.
    /// </summary>
    public static class TabBarLayout
    {
        /// <summary>Largest extra scale of the current tab's icon that UiConfig accepts.</summary>
        public const float MaxCurrentIconScale = 2f;

        /// <summary>Side of a tab's icon: <paramref name="iconSize"/>, times <paramref name="currentScale"/> on the current tab.</summary>
        public static float IconSide(float iconSize, float currentScale, bool isCurrent) => isCurrent ? iconSize * currentScale : iconSize;

        /// <summary>The icon's centre above the bar's centre line: <paramref name="iconLift"/> on the current tab, on the line otherwise.</summary>
        public static Vector2 IconCenter(float iconLift, bool isCurrent) => new Vector2(0f, isCurrent ? iconLift : 0f);

        /// <summary>The current tab's label centre.</summary>
        public static Vector2 LabelCenter(float labelDrop) => new Vector2(0f, -labelDrop);

        /// <summary>The label's top edge for a label of <paramref name="fontSize"/>.</summary>
        public static float LabelTop(float labelDrop, float fontSize) => -labelDrop + UiLayout.LineHeight(fontSize) / 2f;

        /// <summary>Whether the current tab's label sits fully under its icon.</summary>
        public static bool LabelClearsIcon(float iconSize, float currentScale, float iconLift, float labelDrop, float fontSize) =>
            LabelTop(labelDrop, fontSize) <= iconLift - iconSize * currentScale / 2f;

        /// <summary>Width of one tab's touch area: an even share of the bar.</summary>
        public static float TabWidth(Rect tabBar, int count) => tabBar.width / Mathf.Max(1, count);

        /// <summary>
        /// The selected tab: <paramref name="width"/> wide around <paramref name="centerX"/>, from
        /// <paramref name="overrun"/> below the band's bottom (its lower rim stays off screen) to
        /// <paramref name="raise"/> above the band's top.
        /// </summary>
        public static Rect SelectedFace(Rect band, float centerX, float width, float raise, float overrun) =>
            Rect.MinMaxRect(centerX - width / 2f, band.yMin - overrun, centerX + width / 2f, band.yMax + raise);
    }
}
