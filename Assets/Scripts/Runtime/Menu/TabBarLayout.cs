using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The tab bar's parts (Module 40, D74): the bar across the screen, the selected tab raised above it (Module 43: by
    /// its toy face), and where a tab's icon and label sit relative to the bar's centre line. The selected tab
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

        /// <summary>
        /// How far the selected tab's icon reaches above the bar's top (Module 43 follow-up): its centre
        /// <paramref name="iconLift"/> above the bar's centre line, its side <paramref name="iconSize"/> times
        /// <paramref name="currentScale"/>. The Play button keeps clear of this, not just of the plate.
        /// </summary>
        public static float SelectedIconTop(float tabBarHeight, float iconLift, float iconSize, float currentScale) =>
            -tabBarHeight / 2f + IconCenter(iconLift, true).y + IconSide(iconSize, currentScale, true) / 2f;

        /// <summary>Width of one tab's touch area: an even share of the bar.</summary>
        public static float TabWidth(Rect tabBar, int count) => tabBar.width / Mathf.Max(1, count);

        /// <summary>
        /// The selected tab's face (Module 43): <paramref name="faceSize"/> around <paramref name="centerX"/>, its top
        /// <paramref name="raise"/> above the bar's top.
        /// </summary>
        public static Rect SelectedFace(Rect tabBar, float centerX, Vector2 faceSize, float raise) =>
            new Rect(centerX - faceSize.x / 2f, tabBar.yMax + raise - faceSize.y, faceSize.x, faceSize.y);

        /// <summary>
        /// The lowest drawn point of the selected tab (Module 48): under its <paramref name="face"/>, the lip and shadow reach
        /// <paramref name="lowerReach"/> times the face height further down.
        /// </summary>
        public static float SelectedShapeBottom(Rect face, float lowerReach) => face.yMin - face.height * lowerReach;

        /// <summary>
        /// Whether the selected tab's label centre (<paramref name="labelDrop"/> below the centre of a bar
        /// <paramref name="tabBarHeight"/> tall) is on its plate, which is <paramref name="faceHeight"/> tall and raised by
        /// <paramref name="raise"/>.
        /// </summary>
        public static bool LabelOnPlate(float tabBarHeight, float labelDrop, float raise, float faceHeight) =>
            -tabBarHeight / 2f - labelDrop >= raise - faceHeight;
    }
}
