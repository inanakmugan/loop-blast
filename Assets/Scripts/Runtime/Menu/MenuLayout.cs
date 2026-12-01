using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Where the map's parts sit on a screen (Module 31), from the game's
    /// <see cref="ScreenLayout"/>: the camera frames the 18 x 32 reference area
    /// inside the safe area exactly as in a level. The map's content lives in the
    /// reference column, 18 units wide and centred in the safe rect, as tall as
    /// the safe rect; wider screens show side bands of background beside it. The
    /// top bar hangs from the top safe edge in a fixed-height band. On a screen
    /// taller than 9:16 only the path's viewport grows (more of the path shows,
    /// nothing jumps), which is the D61 rule of growing by share rather than by
    /// leftover. Dialogs are centred in the safe rect. Module 36: the map's bottom
    /// tab bar stands on the bottom safe edge; the Shop and Leaderboard pages fill
    /// <see cref="PageArea"/> between the tab bar and the top bar. A layout without
    /// a tab bar (the level's dialogs) has a tab bar of height 0. Module 40 (D74):
    /// there is no Play button, so the path's viewport takes everything between
    /// the tab bar and the top bar; the top bar has no band behind it, so the path
    /// shows up to the screen's edges while taps still count only in
    /// <see cref="Viewport"/>; the top bar's parts are <see cref="TopBarLayout"/>'s.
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
            Viewport = Rect.MinMaxRect(Column.xMin, TabBar.yMax, Column.xMax, TopBar.yMin);
            PageArea = Rect.MinMaxRect(Column.xMin, TabBar.yMax, Column.xMax, TopBar.yMin);
        }

        /// <summary>The map's bottom tab bar (Module 36): on the bottom safe edge, the column's width; height 0 without tabs.</summary>
        public Rect TabBar { get; }

        /// <summary>Where a full-screen tab page (Shop, Leaderboard) lives: between the tab bar and the top bar.</summary>
        public Rect PageArea { get; }

        /// <summary>What the tab bar's image covers: across the screen, from its bottom up to the bar's top.</summary>
        public Rect TabBand => Rect.MinMaxRect(Visible.xMin, Visible.yMin, Visible.xMax, TabBar.yMax);

        /// <summary>Centre of tab button <paramref name="index"/> of <paramref name="count"/>, evenly across the column.</summary>
        public Vector2 TabButton(int index, int count) =>
            new Vector2(Column.xMin + Column.width * (index + 0.5f) / Mathf.Max(1, count), TabBar.center.y);

        /// <summary>
        /// The map's fade at the top (Module 40): opaque at the top bar's centre line, clear <paramref name="height"/>
        /// below the bar, across the screen.
        /// </summary>
        public Rect TopFade(float height) => Rect.MinMaxRect(Visible.xMin, TopBar.yMin - height, Visible.xMax, TopBar.center.y);

        /// <summary>The opaque part above <see cref="TopFade"/>, up to the screen's top.</summary>
        public Rect TopFadeSolid => Rect.MinMaxRect(Visible.xMin, TopBar.center.y, Visible.xMax, Visible.yMax);

        /// <summary>The map's fade at the bottom: opaque on the tab bar's top edge, clear <paramref name="height"/> above it.</summary>
        public Rect BottomFade(float height) => Rect.MinMaxRect(Visible.xMin, TabBar.yMax, Visible.xMax, TabBar.yMax + height);

        /// <summary>The opaque part under <see cref="BottomFade"/>, behind the tab bar's round corners.</summary>
        public Rect BottomFadeSolid => TabBand;

        /// <summary>The whole screen in world units.</summary>
        public Rect Visible { get; }

        /// <summary>The safe area in world units.</summary>
        public Rect Safe { get; }

        /// <summary>The reference column the map's content lives in: 18 wide, centred in the safe rect, as tall as it.</summary>
        public Rect Column { get; }

        /// <summary>The top bar: hearts and coins.</summary>
        public Rect TopBar { get; }

        /// <summary>The path's viewport: between the tab bar and the top bar.</summary>
        public Rect Viewport { get; }

        /// <summary>
        /// Centre of side button <paramref name="slot"/> (0 at the top) for frames of <paramref name="size"/> (Modules 37
        /// and 40): a column under the top bar on the left (the event medallions) or on the right (daily rewards, then
        /// the development button, centred on its slot), both on one top line with one frame and <paramref name="gap"/>
        /// per slot.
        /// </summary>
        public Vector2 SideButton(bool isRight, int slot, float size, float gap)
        {
            var inset = UiLayout.BarPadding + size / 2f;
            return new Vector2(isRight ? Column.xMax - inset : Column.xMin + inset,
                TopBar.yMin - UiLayout.SideButtonTopGap - size / 2f - slot * (size + gap));
        }

        /// <summary>Centre of every dialog.</summary>
        public Vector2 DialogCenter => Safe.center;

        /// <summary>The layout for <paramref name="screen"/> without a tab bar (a level's dialogs).</summary>
        public static MenuLayout From(in ScreenLayout screen) => new MenuLayout(screen.VisibleRect, screen.SafeRect, 0f);

        /// <summary>The map's layout for <paramref name="screen"/> with a bottom tab bar <paramref name="tabBarHeight"/> tall (Module 36).</summary>
        public static MenuLayout From(in ScreenLayout screen, float tabBarHeight) =>
            new MenuLayout(screen.VisibleRect, screen.SafeRect, tabBarHeight);
    }
}
