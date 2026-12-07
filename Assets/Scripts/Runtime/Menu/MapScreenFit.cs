using System.Collections.Generic;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>The sizes <see cref="MapScreenFit"/> checks (Module 48); UiConfig values, built by <see cref="UiConfig.MapFitSizes"/>.</summary>
    public readonly struct MapFitSizes
    {
        /// <summary>Creates the sizes.</summary>
        public MapFitSizes(in TopBarSizes topBar, float sideSize, float sideGap, float sideLabelDrop, float sideLabelHeight, float sideLabelMinWidth,
            Vector2 playSize, float playFaceLift, float playLip, float selectedIconTop, float playIconClearance, Vector2 tabSelectedSize, float tabRaise,
            float tabSelectedLowerReach, float tabBottomMargin, int tabCount, float pathSwing, float nodeWidth, float nodeLabelMaxWidth,
            float nodeLargestScale, Vector2 pageSize, float pageTitleReach, float pageLip, float nodeFaceHeight, float nodeLabelDrop,
            float nodeLabelHeight, float restGap, float topFadeHeight)
        {
            NodeFaceHeight = nodeFaceHeight;
            NodeLabelDrop = nodeLabelDrop;
            NodeLabelHeight = nodeLabelHeight;
            RestGap = restGap;
            TopFadeHeight = topFadeHeight;
            TopBar = topBar;
            SideSize = sideSize;
            SideGap = sideGap;
            SideLabelDrop = sideLabelDrop;
            SideLabelHeight = sideLabelHeight;
            SideLabelMinWidth = sideLabelMinWidth;
            PlaySize = playSize;
            PlayFaceLift = playFaceLift;
            PlayLip = playLip;
            SelectedIconTop = selectedIconTop;
            PlayIconClearance = playIconClearance;
            TabSelectedSize = tabSelectedSize;
            TabRaise = tabRaise;
            TabSelectedLowerReach = tabSelectedLowerReach;
            TabBottomMargin = tabBottomMargin;
            TabCount = tabCount;
            PathSwing = pathSwing;
            NodeWidth = nodeWidth;
            NodeLabelMaxWidth = nodeLabelMaxWidth;
            NodeLargestScale = nodeLargestScale;
            PageSize = pageSize;
            PageTitleReach = pageTitleReach;
            PageLip = pageLip;
        }

        /// <summary>The top bar's sizes.</summary>
        public TopBarSizes TopBar { get; }

        /// <summary>A side button's disc face diameter.</summary>
        public float SideSize { get; }

        /// <summary>Vertical gap between two side buttons' discs.</summary>
        public float SideGap { get; }

        /// <summary>How far a side label's centre sits below its disc's bottom edge.</summary>
        public float SideLabelDrop { get; }

        /// <summary>Face height of a side label chip.</summary>
        public float SideLabelHeight { get; }

        /// <summary>Smallest face width of a side label chip.</summary>
        public float SideLabelMinWidth { get; }

        /// <summary>The Play button's face.</summary>
        public Vector2 PlaySize { get; }

        /// <summary>How far the Play button's face sits above the tab bar's top.</summary>
        public float PlayFaceLift { get; }

        /// <summary>The lip under the Play button's face.</summary>
        public float PlayLip { get; }

        /// <summary>How far the selected tab's icon reaches above the tab bar's top.</summary>
        public float SelectedIconTop { get; }

        /// <summary>Clear space between the selected tab's icon and the Play button's lip.</summary>
        public float PlayIconClearance { get; }

        /// <summary>The selected tab's face.</summary>
        public Vector2 TabSelectedSize { get; }

        /// <summary>How far the selected tab's face rises above the bar.</summary>
        public float TabRaise { get; }

        /// <summary>The selected tab's lip and shadow under its face, as a share of the face height.</summary>
        public float TabSelectedLowerReach { get; }

        /// <summary>Clear space between the selected tab's lowest drawn point and the bottom safe edge.</summary>
        public float TabBottomMargin { get; }

        /// <summary>Tabs on the bar.</summary>
        public int TabCount { get; }

        /// <summary>How far the path swings nodes left and right of the column's centre.</summary>
        public float PathSwing { get; }

        /// <summary>A node's face width at scale 1.</summary>
        public float NodeWidth { get; }

        /// <summary>The widest a node's tier plate is at scale 1.</summary>
        public float NodeLabelMaxWidth { get; }

        /// <summary>The largest scale a node is drawn at (the current node at its pulse's peak).</summary>
        public float NodeLargestScale { get; }

        /// <summary>The Shop and Leaderboard panel's face.</summary>
        public Vector2 PageSize { get; }

        /// <summary>How far a panel's title plate reaches above its face.</summary>
        public float PageTitleReach { get; }

        /// <summary>The lip under a panel's face.</summary>
        public float PageLip { get; }

        /// <summary>A node's face height at scale 1.</summary>
        public float NodeFaceHeight { get; }

        /// <summary>How far a node's tier plate centre sits under the node's centre, at scale 1.</summary>
        public float NodeLabelDrop { get; }

        /// <summary>A tier plate's face height at scale 1.</summary>
        public float NodeLabelHeight { get; }

        /// <summary>The gap between the resting current node's lowest point and the Play button's top.</summary>
        public float RestGap { get; }

        /// <summary>How far below the top bar the map is fully visible (the pick band's top).</summary>
        public float TopFadeHeight { get; }
    }

    /// <summary>
    /// Whether the map screen's parts stay on the screen and clear of each other (Module 48, D83, spec section 4): the top
    /// bar's items; both side columns with their labels, under the top bar and above the Play button; the Play button in
    /// the column and clear of the selected tab's icon; the resting current node clear of the Play button and inside the
    /// pick band (Module 48 follow-up); every tab's raised plate with its lip and shadow above the bottom
    /// safe edge by the margin; the swinging nodes and tier plates inside the column and clear of the side buttons; and
    /// the Shop and Leaderboard panel inside its page area. UiConfig.Validate runs it on the 9:16 reference and
    /// MapScreenFitTests on every D61 aspect. Pure functions of value types.
    /// </summary>
    public static class MapScreenFit
    {
        /// <summary>Side buttons per column: Win Streak and Pixel Pass on the left, Daily and Dev on the right.</summary>
        public const int SlotsPerColumn = 2;

        // Float slack for placements derived exactly at a limit.
        private const float Tolerance = 1e-4f;

        /// <summary>Every problem of <paramref name="sizes"/> on <paramref name="layout"/>, named; empty when everything fits.</summary>
        public static IReadOnlyList<string> Problems(in MenuLayout layout, in MapFitSizes sizes)
        {
            var problems = new List<string>();
            var bar = TopBarLayout.From(layout.TopBar, sizes.TopBar);
            if (!bar.IsClear(sizes.TopBar) || layout.TopBar.xMin < layout.Visible.xMin - Tolerance || layout.TopBar.xMax > layout.Visible.xMax + Tolerance)
            {
                problems.Add("The top bar's items overlap or leave the screen.");
            }

            var play = layout.PlayButton(sizes.PlaySize, sizes.PlayFaceLift);
            CheckSideColumn(problems, layout, sizes, play, false);
            CheckSideColumn(problems, layout, sizes, play, true);

            if (play.xMin < layout.Column.xMin - Tolerance || play.xMax > layout.Column.xMax + Tolerance)
            {
                problems.Add($"The Play button ({sizes.PlaySize.x} wide) leaves the column.");
            }

            if (!MenuLayout.PlayClearsSelectedIcon(sizes.PlayFaceLift, sizes.PlayLip, sizes.SelectedIconTop, sizes.PlayIconClearance))
            {
                problems.Add("The Play button reaches the selected tab's icon.");
            }

            CheckRestingNode(problems, layout, sizes, play, false);
            CheckRestingNode(problems, layout, sizes, play, true);

            for (var i = 0; i < sizes.TabCount; i++)
            {
                var face = TabBarLayout.SelectedFace(layout.TabBar, layout.TabButton(i, sizes.TabCount).x, sizes.TabSelectedSize, sizes.TabRaise);
                if (face.xMin < layout.Visible.xMin - Tolerance || face.xMax > layout.Visible.xMax + Tolerance)
                {
                    problems.Add($"Tab {i}'s raised plate leaves the screen.");
                }

                var bottom = TabBarLayout.SelectedShapeBottom(face, sizes.TabSelectedLowerReach);
                if (bottom < layout.Safe.yMin + sizes.TabBottomMargin - Tolerance)
                {
                    problems.Add($"Tab {i}'s raised plate reaches {bottom - layout.Safe.yMin} above the bottom safe edge, less than the margin {sizes.TabBottomMargin}.");
                }
            }

            var reach = PathReach(sizes);
            var limit = PathLimit(layout, sizes);
            if (reach > limit + Tolerance)
            {
                problems.Add($"The path's nodes and tier plates reach {reach} from the column's centre, past the side buttons at {limit}.");
            }

            var page = layout.PageArea;
            var pageHeight = sizes.PageSize.y + 2f * Mathf.Max(sizes.PageTitleReach, sizes.PageLip);
            if (page.height < pageHeight - Tolerance || page.width < sizes.PageSize.x - Tolerance)
            {
                problems.Add($"The Shop and Leaderboard panel ({sizes.PageSize.x} x {sizes.PageSize.y} with its title plate) does not fit its page area ({page.width} x {page.height}).");
            }

            return problems;
        }

        /// <summary>
        /// How far a node or its tier plate reaches from the column's centre: the path's swing and the wider of the
        /// node's face and its largest tier plate, at the node's largest scale.
        /// </summary>
        public static float PathReach(in MapFitSizes sizes) =>
            sizes.PathSwing + Mathf.Max(sizes.NodeWidth, sizes.NodeLabelMaxWidth) * sizes.NodeLargestScale / 2f;

        /// <summary>
        /// How far from the column's centre the path may reach: up to the side discs' inner edge, or their label chips'
        /// when those are wider, and never past the column.
        /// </summary>
        public static float PathLimit(in MenuLayout layout, in MapFitSizes sizes)
        {
            var half = layout.Column.width / 2f;
            var disc = half - UiLayout.BarPadding - sizes.SideSize;
            var label = half - UiLayout.BarPadding - sizes.SideSize / 2f - sizes.SideLabelMinWidth / 2f;
            return Mathf.Min(half, Mathf.Min(disc, label));
        }

        /// <summary>
        /// The resting current node's centre on <paramref name="layout"/> (Module 48 follow-up): its lowest point, at its
        /// largest pulse, the rest gap above the Play button's top.
        /// </summary>
        public static float RestingCenterY(in MenuLayout layout, in MapFitSizes sizes, bool hasTierPlate) =>
            MenuLayout.RestFocusY(layout.PlayButton(sizes.PlaySize, sizes.PlayFaceLift).yMax, sizes.RestGap, ReachBelow(sizes, hasTierPlate));

        // The current node's reach under its centre at its largest scale: its face, or its tier plate.
        private static float ReachBelow(in MapFitSizes sizes, bool hasTierPlate) =>
            MapPath.ReachBelow(sizes.NodeFaceHeight, sizes.NodeLabelDrop, sizes.NodeLabelHeight, sizes.NodeLargestScale, hasTierPlate);

        // Module 48 follow-up: the resting current node, with or without a tier plate, clear of the Play button by the gap
        // and inside the pick band up to the top fade's lower edge.
        private static void CheckRestingNode(List<string> problems, in MenuLayout layout, in MapFitSizes sizes, Rect play, bool hasTierPlate)
        {
            var kind = hasTierPlate ? "with its tier plate" : "without a tier plate";
            var center = RestingCenterY(layout, sizes, hasTierPlate);
            if (center - ReachBelow(sizes, hasTierPlate) < play.yMax - Tolerance)
            {
                problems.Add($"The resting current node {kind} reaches the Play button.");
            }

            var top = center + sizes.NodeFaceHeight * sizes.NodeLargestScale / 2f;
            var bandTop = layout.PickBand(true, play.yMax, 0f, sizes.TopFadeHeight).yMax;
            if (top > bandTop + Tolerance)
            {
                problems.Add($"The resting current node {kind} reaches {top - bandTop} past the pick band into the top fade.");
            }
        }

        // A column's buttons inside the column, and its lowest label above the Play button's top.
        private static void CheckSideColumn(List<string> problems, in MenuLayout layout, in MapFitSizes sizes, Rect play, bool isRight)
        {
            var side = isRight ? "right" : "left";
            var top = layout.SideButton(isRight, 0, sizes.SideSize, sizes.SideGap);
            var halfWidth = Mathf.Max(sizes.SideSize, sizes.SideLabelMinWidth) / 2f;
            if (top.x - halfWidth < layout.Column.xMin - Tolerance || top.x + halfWidth > layout.Column.xMax + Tolerance)
            {
                problems.Add($"The {side} side buttons leave the column.");
            }

            if (top.y + sizes.SideSize / 2f > layout.TopBar.yMin + Tolerance)
            {
                problems.Add($"The {side} side buttons reach into the top bar.");
            }

            var lowest = layout.SideButton(isRight, SlotsPerColumn - 1, sizes.SideSize, sizes.SideGap);
            var labelBottom = lowest.y - SideButtonLayout.Reach(sizes.SideSize, sizes.SideLabelDrop, sizes.SideLabelHeight);
            if (labelBottom < play.yMax - Tolerance)
            {
                problems.Add($"The {side} side column's lowest label reaches the Play button.");
            }
        }
    }
}
