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
    /// Module 36: the map's bottom tab bar stands on the bottom safe edge, the Play
    /// band on top of it, so the path's viewport shrinks by the bar's height; the
    /// Shop and Leaderboard pages fill <see cref="PageArea"/> between the tab bar
    /// and the top bar. A layout without a tab bar (the level's dialogs) has a
    /// tab bar of height 0.
    /// </summary>
    public readonly struct MenuLayout
    {
        private MenuLayout(Rect visible, Rect safe, float tabBarHeight)
        {
            Visible = visible;
            Safe = safe;
            var width = Mathf.Min(safe.width, 2f * Layout.ReferenceHalfWidth);
            Column = new Rect(safe.center.x - width / 2f, safe.yMin, width, safe.height);
            TopBar = new Rect(Column.xMin, Column.yMax - UiLayout.TopBarHeight, Column.width, UiLayout.TopBarHeight);
            TabBar = new Rect(Column.xMin, Column.yMin, Column.width, Mathf.Max(0f, tabBarHeight));
            BottomBar = new Rect(Column.xMin, TabBar.yMax, Column.width, UiLayout.BottomBarHeight);
            Viewport = Rect.MinMaxRect(Column.xMin, BottomBar.yMax, Column.xMax, TopBar.yMin);
            PageArea = Rect.MinMaxRect(Column.xMin, TabBar.yMax, Column.xMax, TopBar.yMin);
        }

        /// <summary>The map's bottom tab bar (Module 36): on the bottom safe edge, the column's width; height 0 without tabs.</summary>
        public Rect TabBar { get; }

        /// <summary>Where a full-screen tab page (Shop, Leaderboard) lives: between the tab bar and the top bar.</summary>
        public Rect PageArea { get; }

        /// <summary>The opaque band under the tab bar: across the screen, from its bottom up to the bar's top.</summary>
        public Rect TabBand => Rect.MinMaxRect(Visible.xMin, Visible.yMin, Visible.xMax, TabBar.yMax);

        /// <summary>Centre of tab button <paramref name="index"/> of <paramref name="count"/>, evenly across the column.</summary>
        public Vector2 TabButton(int index, int count) =>
            new Vector2(Column.xMin + Column.width * (index + 0.5f) / Mathf.Max(1, count), TabBar.center.y);

        /// <summary>Centre of the map's daily rewards button of <paramref name="size"/>: under the top bar on the right.</summary>
        public Vector2 DailyButton(float size) =>
            new Vector2(Column.xMax - UiLayout.BarPadding - size / 2f, TopBar.yMin - UiLayout.DevButtonGap - size / 2f);

        /// <summary>The whole screen in world units.</summary>
        public Rect Visible { get; }

        /// <summary>The safe area in world units.</summary>
        public Rect Safe { get; }

        /// <summary>The reference column the map's content lives in: 18 wide, centred in the safe rect, as tall as it.</summary>
        public Rect Column { get; }

        /// <summary>The top bar: hearts and coins.</summary>
        public Rect TopBar { get; }

        /// <summary>The band that holds the Play button, on top of the tab bar.</summary>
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

        /// <summary>
        /// Centre of the development button: on the right, under the daily rewards button of
        /// <paramref name="dailySize"/> (Module 37 moved it there, so the event medallions start at the same place in
        /// every build).
        /// </summary>
        public Vector2 DevButton(float dailySize) =>
            new Vector2(Column.xMax - UiLayout.BarPadding - UiLayout.DevButtonSize.x / 2f,
                DailyButton(dailySize).y - dailySize / 2f - UiLayout.DevButtonGap - UiLayout.DevButtonSize.y / 2f);

        /// <summary>
        /// Centre of event medallion <paramref name="slot"/> (0 at the top) of <paramref name="size"/> (Module 37):
        /// a column under the top bar on the left, one medallion and <paramref name="gap"/> per slot.
        /// </summary>
        public Vector2 Medallion(int slot, float size, float gap) =>
            new Vector2(Column.xMin + UiLayout.BarPadding + size / 2f,
                TopBar.yMin - UiLayout.DevButtonGap - size / 2f - slot * (size + gap));

        /// <summary>Centre of every dialog.</summary>
        public Vector2 DialogCenter => Safe.center;

        /// <summary>The top band drawn opaque over the path: across the screen, from its top down to the bar's bottom.</summary>
        public Rect TopBand => Rect.MinMaxRect(Visible.xMin, TopBar.yMin, Visible.xMax, Visible.yMax);

        /// <summary>The bottom band drawn opaque over the path: across the screen, from the bar's top down to its bottom.</summary>
        public Rect BottomBand => Rect.MinMaxRect(Visible.xMin, Visible.yMin, Visible.xMax, BottomBar.yMax);

        /// <summary>The layout for <paramref name="screen"/> without a tab bar (a level's dialogs).</summary>
        public static MenuLayout From(in ScreenLayout screen) => new MenuLayout(screen.VisibleRect, screen.SafeRect, 0f);

        /// <summary>The map's layout for <paramref name="screen"/> with a bottom tab bar <paramref name="tabBarHeight"/> tall (Module 36).</summary>
        public static MenuLayout From(in ScreenLayout screen, float tabBarHeight) =>
            new MenuLayout(screen.VisibleRect, screen.SafeRect, tabBarHeight);
    }
}
