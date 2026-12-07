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
    /// <see cref="Viewport"/>; the top bar's parts are <see cref="TopBarLayout"/>'s. Module 43 (D78): the Play button
    /// returns, floating over the path above the tab bar (<see cref="PlayButton"/>); Module 48 follow-up: the current node
    /// rests just above it (<see cref="RestFocusY"/>) while taps still count in the whole viewport. Module 48 (D83): the tab bar's toy strip keeps
    /// its drawn height at the bar's top with the solid below it, and the pages start above the selected tab.
    /// </summary>
    public readonly struct MenuLayout
    {
        private MenuLayout(Rect visible, Rect safe, float tabBarHeight, float stripHeight, float pageLift)
        {
            Visible = visible;
            Safe = safe;
            var width = Mathf.Min(safe.width, 2f * Layout.ReferenceHalfWidth);
            Column = new Rect(safe.center.x - width / 2f, safe.yMin, width, safe.height);
            TopBar = new Rect(Column.xMin, Column.yMax - UiLayout.TopBarHeight, Column.width, UiLayout.TopBarHeight);
            TabBar = new Rect(Column.xMin, Column.yMin, Column.width, Mathf.Max(0f, tabBarHeight));
            Viewport = Rect.MinMaxRect(Column.xMin, TabBar.yMax, Column.xMax, TopBar.yMin);
            PageArea = Rect.MinMaxRect(Column.xMin, Mathf.Min(TabBar.yMax + Mathf.Max(0f, pageLift), TopBar.yMin), Column.xMax, TopBar.yMin);
            TabStrip = Rect.MinMaxRect(Visible.xMin, TabBar.yMax - Mathf.Clamp(stripHeight, 0f, TabBar.height), Visible.xMax, TabBar.yMax);
        }

        /// <summary>The map's bottom tab bar (Module 36): on the bottom safe edge, the column's width; height 0 without tabs.</summary>
        public Rect TabBar { get; }

        /// <summary>
        /// Where a full-screen tab page (Shop, Leaderboard) lives: between the tab bar and the top bar. Module 48: it starts
        /// above the selected tab's reach (its icon over the raised plate), so a page never covers the selected tab.
        /// </summary>
        public Rect PageArea { get; }

        /// <summary>What the tab bar covers: across the screen, from its bottom up to the bar's top.</summary>
        public Rect TabBand => Rect.MinMaxRect(Visible.xMin, Visible.yMin, Visible.xMax, TabBar.yMax);

        /// <summary>
        /// The toy tab bar's strip (Module 43): across the screen at the bar's top. Module 48: at the strip's own drawn
        /// height, so its light top edge keeps its thickness on the taller bar.
        /// </summary>
        public Rect TabStrip { get; }

        /// <summary>The solid under the strip, down to the screen's bottom (the rest of the bar and any bottom safe inset).</summary>
        public Rect TabFill => Rect.MinMaxRect(Visible.xMin, Visible.yMin, Visible.xMax, TabStrip.yMin);

        /// <summary>
        /// The map's Play button face (Module 43, D78): <paramref name="faceSize"/>, centred on the column, its bottom
        /// <paramref name="faceLift"/> above the tab bar's top (<see cref="PlayFaceLift"/>).
        /// </summary>
        public Rect PlayButton(Vector2 faceSize, float faceLift) =>
            new Rect(Column.center.x - faceSize.x / 2f, TabBar.yMax + faceLift, faceSize.x, faceSize.y);

        /// <summary>
        /// How far the Play button's face sits above the tab bar's top (Module 43 follow-up): its whole drawn shape,
        /// face and <paramref name="lip"/>, starts <paramref name="clearance"/> above the selected tab's icon, which
        /// reaches <paramref name="selectedIconTop"/> above the bar (<see cref="TabBarLayout.SelectedIconTop"/>). One
        /// rule, the same on every screen, since both are measured from the bar.
        /// </summary>
        public static float PlayFaceLift(float selectedIconTop, float clearance, float lip) => selectedIconTop + clearance + lip;

        /// <summary>
        /// Whether a Play button whose face sits <paramref name="faceLift"/> above the bar, with its
        /// <paramref name="lip"/> under it, stays at least <paramref name="clearance"/> above the selected tab's icon.
        /// </summary>
        public static bool PlayClearsSelectedIcon(float faceLift, float lip, float selectedIconTop, float clearance) =>
            faceLift - lip >= selectedIconTop + clearance - ClearanceTolerance;

        // Float slack for a placement derived by PlayFaceLift.
        private const float ClearanceTolerance = 1e-4f;

        /// <summary>
        /// Where the current node's centre rests (Module 48 follow-up, replacing Module 43's centred focus): its lowest point,
        /// <paramref name="reachBelow"/> under its centre, <paramref name="gap"/> above the Play button's top
        /// <paramref name="playTop"/>. Passed levels go below it, behind the button; the coming levels show above it.
        /// </summary>
        public static float RestFocusY(float playTop, float gap, float reachBelow) => playTop + gap + reachBelow;

        /// <summary>
        /// Where a tap may pick a map node (Module 43 second follow-up): across the column, from the Play button's top
        /// <paramref name="playTop"/> (or, with the button hidden, the bottom fade's top, <paramref name="bottomFadeHeight"/>
        /// above the tab bar) up to the top fade's lower edge, <paramref name="topFadeHeight"/> under the top bar. Nodes in
        /// the faded edges still show but cannot be picked; dragging still starts anywhere in <see cref="Viewport"/>.
        /// </summary>
        public Rect PickBand(bool isPlayShown, float playTop, float bottomFadeHeight, float topFadeHeight) =>
            Rect.MinMaxRect(Column.xMin, isPlayShown ? playTop : BottomFade(bottomFadeHeight).yMax, Column.xMax, TopFade(topFadeHeight).yMin);

        /// <summary>
        /// The height of the band between the Play button's top and the top bar on a column <paramref name="height"/>
        /// tall, with the Play button reaching <paramref name="playReach"/> (gap and face) above a tab bar
        /// <paramref name="tabBarHeight"/> tall (Module 48 follow-up: no padding, the band the path's nodes show in).
        /// </summary>
        public static float BandAbovePlay(float height, float tabBarHeight, float playReach) =>
            height - UiLayout.TopBarHeight - tabBarHeight - playReach;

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
        public static MenuLayout From(in ScreenLayout screen) => new MenuLayout(screen.VisibleRect, screen.SafeRect, 0f, 0f, 0f);

        /// <summary>
        /// The map's layout for <paramref name="screen"/> with a bottom tab bar <paramref name="tabBarHeight"/> tall (Module 36),
        /// its toy strip <paramref name="stripHeight"/> tall at its top, and the pages starting <paramref name="pageLift"/>
        /// above it, clear of the selected tab (Module 48).
        /// </summary>
        public static MenuLayout From(in ScreenLayout screen, float tabBarHeight, float stripHeight, float pageLift) =>
            new MenuLayout(screen.VisibleRect, screen.SafeRect, tabBarHeight, stripHeight, pageLift);
    }
}
