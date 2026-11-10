using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Where the map's parts sit on a screen (Module 31), from the game's
    /// <see cref="ScreenLayout"/>: the camera frames the 18 x 32 reference area
    /// inside the safe area exactly as in a level. The map's content lives in the
    /// reference column, 18 units wide and centred in the safe rect, as tall as
    /// the safe rect; wider screens show side bands of background beside it. The
    /// top bar hangs from the top safe edge and Play stands on the bottom safe
    /// edge, each in a fixed-height band; the scrolling path takes everything
    /// between them. On a screen taller than 9:16 only the path's viewport grows
    /// (more of the path shows, nothing jumps), which is the D61 rule of growing
    /// by share rather than by leftover. Dialogs are centred in the safe rect.
    /// </summary>
    public readonly struct MenuLayout
    {
        private MenuLayout(Rect visible, Rect safe)
        {
            Visible = visible;
            Safe = safe;
            var width = Mathf.Min(safe.width, 2f * Layout.ReferenceHalfWidth);
            Column = new Rect(safe.center.x - width / 2f, safe.yMin, width, safe.height);
            TopBar = new Rect(Column.xMin, Column.yMax - UiLayout.TopBarHeight, Column.width, UiLayout.TopBarHeight);
            BottomBar = new Rect(Column.xMin, Column.yMin, Column.width, UiLayout.BottomBarHeight);
            Viewport = Rect.MinMaxRect(Column.xMin, BottomBar.yMax, Column.xMax, TopBar.yMin);
        }

        /// <summary>The whole screen in world units.</summary>
        public Rect Visible { get; }

        /// <summary>The safe area in world units.</summary>
        public Rect Safe { get; }

        /// <summary>The reference column the map's content lives in: 18 wide, centred in the safe rect, as tall as it.</summary>
        public Rect Column { get; }

        /// <summary>The top bar: hearts and coins.</summary>
        public Rect TopBar { get; }

        /// <summary>The bottom band: the Play button.</summary>
        public Rect BottomBar { get; }

        /// <summary>The path's viewport between the two bars.</summary>
        public Rect Viewport { get; }

        /// <summary>Centre of the hearts icon.</summary>
        public Vector2 HeartsIcon => new Vector2(Column.xMin + UiLayout.TopBarSideInset, TopBar.center.y);

        /// <summary>Left edge of the hearts text ("MAX" or the countdown), just right of the heart icon.</summary>
        public float HeartTextLeft => HeartsIcon.x + UiLayout.TopBarIconSize / 2f + UiLayout.TopBarTextGap;

        /// <summary>
        /// Centre x of the "+" badge for hearts text starting at <paramref name="textLeft"/> and drawn
        /// <paramref name="textWidth"/> wide: right after the text, so it moves with "MAX", "4" or "13:59".
        /// </summary>
        public static float HeartPlusCenterX(float textLeft, float textWidth) =>
            textLeft + Mathf.Max(0f, textWidth) + UiLayout.PlusBadgeGap + UiLayout.PlusBadgeSize / 2f;

        /// <summary>Centre of the coin icon.</summary>
        public Vector2 CoinsIcon => new Vector2(Column.center.x + UiLayout.TopBarSideInset, TopBar.center.y);

        /// <summary>Left edge of the coin count, just right of the coin icon; its "+" follows the drawn text (Module 32).</summary>
        public float CoinTextLeft => CoinsIcon.x + UiLayout.TopBarIconSize / 2f + UiLayout.TopBarTextGap;

        /// <summary>Centre of the settings gear (Module 32, D66): at the right of the top bar, right of the coins.</summary>
        public Vector2 SettingsButton =>
            new Vector2(Column.xMax - UiLayout.BarPadding - UiLayout.PlusButtonSize / 2f, TopBar.center.y);

        /// <summary>Centre of the Play button.</summary>
        public Vector2 PlayButton => new Vector2(Column.center.x, BottomBar.center.y);

        /// <summary>Centre of the development button, under the top bar on the left.</summary>
        public Vector2 DevButton =>
            new Vector2(Column.xMin + UiLayout.DevButtonSize.x / 2f + UiLayout.BarPadding,
                TopBar.yMin - UiLayout.DevButtonGap - UiLayout.DevButtonSize.y / 2f);

        /// <summary>Centre of every dialog.</summary>
        public Vector2 DialogCenter => Safe.center;

        /// <summary>The top band drawn opaque over the path: across the screen, from its top down to the bar's bottom.</summary>
        public Rect TopBand => Rect.MinMaxRect(Visible.xMin, TopBar.yMin, Visible.xMax, Visible.yMax);

        /// <summary>The bottom band drawn opaque over the path: across the screen, from the bar's top down to its bottom.</summary>
        public Rect BottomBand => Rect.MinMaxRect(Visible.xMin, Visible.yMin, Visible.xMax, BottomBar.yMax);

        /// <summary>The layout for <paramref name="screen"/>.</summary>
        public static MenuLayout From(in ScreenLayout screen) => new MenuLayout(screen.VisibleRect, screen.SafeRect);
    }
}
