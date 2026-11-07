using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Where the gameplay screen goes for one screen size and safe area (Module 27), in world units. Pure: views
    /// are placed from it and taps are hit-tested against it, so the layout can be checked at any aspect in Edit
    /// Mode tests, and computed again whenever the screen or safe area changes without touching the simulation.
    /// The board block (Board, Conveyor, Gate, Tray stack) keeps its world position at every aspect and the camera
    /// moves instead, so the Conveyor path, lap mapping and firing never change. On a screen taller than 9:16
    /// what grows is a proportion of the safe height, not a leftover, so every tall aspect looks the same in
    /// proportion. With E the safe height above the reference 32: the booster strip is
    /// <see cref="Layout.StripSafeHeightFraction"/> of the safe height, against the bottom safe edge;
    /// <see cref="Layout.TopGapShareOfExtra"/> of E opens above the board block, under the title row, which stays
    /// on the top safe edge (it moves up in world space by the top gap); <see cref="Layout.SlotGapShareOfExtra"/>
    /// of E opens between the Conveyor and the Slot row and <see cref="Layout.QueueGapShareOfExtra"/> of E between
    /// the Slot row and the Queue's front row; the Queue area down to the strip shows whole rows plus a peek row
    /// that absorbs the rounding, from <see cref="Layout.QueuePeekFraction"/> of a Bot up to the whole Bot; only
    /// what the peek row cannot take is split evenly onto the Slot and Queue gaps. A screen that is 9:16 or wider
    /// fits the reference height and gets side bands; it gives exactly the 9:16 layout.
    /// </summary>
    public readonly struct ScreenLayout
    {
        // Row counts are whole numbers of a float division; this keeps an exact fit (9:16) from rounding down.
        private const float RowTolerance = 0.0001f;

        /// <summary>The camera's orthographic size, before the colour-pick pull-back.</summary>
        public float OrthographicSize { get; }

        /// <summary>The camera's x and y.</summary>
        public Vector2 CameraPosition { get; }

        /// <summary>The whole screen in world units, safe area or not (the background fills it).</summary>
        public Rect VisibleRect { get; }

        /// <summary>The safe area in world units: its top is the reference top raised by <see cref="TopGap"/>, its height at least 32.</summary>
        public Rect SafeRect { get; }

        /// <summary>Safe height above the reference 32 units: 0 on 9:16 and wider screens, positive on taller ones.</summary>
        public float ExtraHeight { get; }

        /// <summary>
        /// Extra room between the title row and the board block compared with 9:16: <see cref="Layout.TopGapShareOfExtra"/>
        /// of <see cref="ExtraHeight"/>. The board block shows this much lower on screen; in world space the title
        /// row is this much higher.
        /// </summary>
        public float TopGap { get; }

        /// <summary>
        /// Extra room between the Conveyor and the Slot row compared with 9:16: <see cref="Layout.SlotGapShareOfExtra"/>
        /// of <see cref="ExtraHeight"/> plus half of what the peek row cannot take of the Queue area's leftover. The
        /// Slot row and the Queue move down by it in world space.
        /// </summary>
        public float SlotGap { get; }

        /// <summary>
        /// Extra room between the Slot row and the Queue's front row compared with 9:16: <see cref="Layout.QueueGapShareOfExtra"/>
        /// of <see cref="ExtraHeight"/> plus the same extra as <see cref="SlotGap"/>. The Queue moves down by it on
        /// top of <see cref="SlotGap"/>.
        /// </summary>
        public float QueueGap { get; }

        /// <summary>How far the title row views (level label, mute, Dev, FPS readout) sit above their 9:16 world positions.</summary>
        public Vector2 TitleRowOffset => new Vector2(0f, TopGap);

        /// <summary>Height of the title row ("Level N", mute, Dev): the same distance below the top safe edge at every aspect.</summary>
        public float TopRowY => Layout.LevelLabelPosition.y + TopGap;

        /// <summary>The board block: the Conveyor's outer rect (Board, Conveyor, Gate, Tray stack). The same at every aspect.</summary>
        public Rect BoardBlock { get; }

        /// <summary>Vertical centre of the Slot row: the 9:16 row moved down by <see cref="SlotGap"/>.</summary>
        public float SlotRowY => Layout.SlotRowY - SlotGap;

        /// <summary>Top edge of the Slot frames.</summary>
        public float SlotRowTopY => SlotRowY + Layout.SlotSize / 2f;

        /// <summary>The Slot row's rect, the full Conveyor width wide (the Slots are centred under it).</summary>
        public Rect SlotRowRect =>
            new Rect(BoardBlock.xMin, SlotRowY - Layout.SlotSize / 2f, BoardBlock.width, Layout.SlotSize);

        /// <summary>Vertical centre of the Queue's front row outside Hand mode: the 9:16 row moved down by both gaps.</summary>
        public float QueueFrontRowY => Layout.QueueFrontRowY - SlotGap - QueueGap;

        /// <summary>
        /// How far the exit stub runs down from the Conveyor's lap end to the top of the Slot row: the 9:16 stub
        /// plus <see cref="SlotGap"/>. View only; the simulation never sees it.
        /// </summary>
        public float ExitStubLength => Layout.ExitStubLength + SlotGap;

        /// <summary>Height of the booster strip above the bottom safe edge: <see cref="Layout.StripSafeHeightFraction"/> of the safe height.</summary>
        public float BoosterStripHeight { get; }

        /// <summary>Top of the booster strip: <see cref="BoosterStripHeight"/> above the bottom safe edge.</summary>
        public float BoosterStripTopY { get; }

        /// <summary>
        /// Vertical centre of the booster buttons: the group from a button's top to its badge's lowest point is
        /// centred between the strip top and the bottom safe edge (on 9:16 that is <see cref="Layout.BoosterBarY"/>).
        /// </summary>
        public float BoosterBarY { get; }

        /// <summary>Vertical centre of the "Pick a color" banner: where the hidden booster bar is.</summary>
        public float PickBannerY => BoosterBarY;

        /// <summary>Queue rows whose centre is below this are not drawn outside Hand mode (the strip covers them).</summary>
        public float NormalQueueBottomY { get; }

        /// <summary>Full Queue rows outside Hand mode; the next row peeks above the strip.</summary>
        public int NormalFullRows { get; }

        /// <summary>Queue rows drawn outside Hand mode: the full rows and the peek row.</summary>
        public int NormalShownRows => NormalFullRows + 1;

        /// <summary>
        /// How much of the peek row (row <see cref="NormalFullRows"/>) shows above the strip, in world units: at
        /// least <see cref="Layout.QueuePeekFraction"/> of a Bot, at most the whole Bot, so nothing of the row
        /// after it ever shows.
        /// </summary>
        public float PeekVisibleHeight { get; }

        /// <summary><see cref="PeekVisibleHeight"/> as a fraction of <see cref="Layout.QueueBotSize"/>: 0.4 on 9:16, up to 1.</summary>
        public float PeekVisibleFraction => PeekVisibleHeight / Layout.QueueBotSize;

        /// <summary>
        /// Lowest top of the Hand panel: the top of the moved Slot row, the least that keeps the Slots covered
        /// (they cannot be tapped in Hand mode).
        /// </summary>
        public float HandPanelMinTopY => SlotRowTopY;

        /// <summary>Top of the grown Hand-mode Queue area (its dim panel).</summary>
        public float HandPanelTopY { get; }

        /// <summary>Bottom of the Hand panel: the strip top, which covers the Hand-mode peek row.</summary>
        public float HandPanelBottomY => BoosterStripTopY;

        /// <summary>Vertical centre of the "HAND" banner and its close button.</summary>
        public float HandBannerY { get; }

        /// <summary>Vertical centre of the Hand-mode front row, before scrolling.</summary>
        public float HandFrontRowY { get; }

        /// <summary>Full Queue rows Hand mode shows; the next row peeks above the strip.</summary>
        public int HandFullRows { get; }

        /// <summary>Centre of the last full Hand-mode row; scrolling brings the deepest row up to here.</summary>
        public float HandBottomRowY => HandFrontRowY - (HandFullRows - 1) * Layout.QueueRowPitch;

        /// <summary>Lowest row centre drawn in Hand mode: the peek row, mostly under the strip.</summary>
        public float HandPeekRowY => HandBottomRowY - Layout.QueueRowPitch;

        /// <summary>Hand-mode taps below this land on the strip, not on the rows it covers.</summary>
        public float HandVisibleBottomY => BoosterStripTopY;

        private ScreenLayout(
            float orthographicSize,
            Vector2 cameraPosition,
            Rect visibleRect,
            Rect safeRect,
            float extraHeight,
            float topGap,
            float slotGap,
            float queueGap,
            float boosterStripHeight,
            float boosterStripTopY,
            float boosterBarY,
            float normalQueueBottomY,
            int normalFullRows,
            float peekVisibleHeight,
            float handPanelTopY,
            float handFrontRowY,
            int handFullRows)
        {
            OrthographicSize = orthographicSize;
            CameraPosition = cameraPosition;
            VisibleRect = visibleRect;
            SafeRect = safeRect;
            ExtraHeight = extraHeight;
            TopGap = topGap;
            SlotGap = slotGap;
            QueueGap = queueGap;
            BoardBlock = BoardBlockRect;
            BoosterStripHeight = boosterStripHeight;
            BoosterStripTopY = boosterStripTopY;
            BoosterBarY = boosterBarY;
            NormalQueueBottomY = normalQueueBottomY;
            NormalFullRows = normalFullRows;
            PeekVisibleHeight = peekVisibleHeight;
            HandPanelTopY = handPanelTopY;
            HandBannerY = handPanelTopY - Layout.HandBannerBelowPanelTop;
            HandFrontRowY = handFrontRowY;
            HandFullRows = handFullRows;
        }

        /// <summary>The 9:16 layout with no inset: today's reference positions.</summary>
        public static ScreenLayout Reference =>
            Compute(new Vector2(2f * Layout.ReferenceHalfWidth, 2f * Layout.ReferenceHalfHeight), new Rect(0f, 0f, 2f * Layout.ReferenceHalfWidth, 2f * Layout.ReferenceHalfHeight));

        /// <summary>The board block's rect, the Conveyor's outer rect, which no aspect changes.</summary>
        public static Rect BoardBlockRect
        {
            get
            {
                var half = Layout.ConveyorOuterSize / 2f;
                return new Rect(Layout.ConveyorCenter.x - half, Layout.ConveyorCenter.y - half, Layout.ConveyorOuterSize, Layout.ConveyorOuterSize);
            }
        }

        /// <summary>
        /// The layout for a screen of <paramref name="screenSize"/> pixels whose safe area is
        /// <paramref name="safeArea"/> (pixels, origin bottom left, as Screen.safeArea). An empty screen or safe
        /// area gives <see cref="Reference"/>.
        /// </summary>
        public static ScreenLayout Compute(Vector2 screenSize, Rect safeArea)
        {
            if (!(screenSize.x > 0f && screenSize.y > 0f && safeArea.width > 0f && safeArea.height > 0f))
            {
                return Reference;
            }

            // World units per pixel: the safe rect holds the 18 x 32 reference area (contain).
            var unitsPerPixel = Mathf.Max(2f * Layout.ReferenceHalfHeight / safeArea.height, 2f * Layout.ReferenceHalfWidth / safeArea.width);
            var halfHeight = unitsPerPixel * screenSize.y / 2f;
            var halfWidth = unitsPerPixel * screenSize.x / 2f;
            var safeHeight = safeArea.height * unitsPerPixel;

            // What grows on a tall screen is a share of the safe height: the strip, a gap above the board block and
            // a gap between the Conveyor and the Slots.
            var extraHeight = Mathf.Max(0f, safeHeight - 2f * Layout.ReferenceHalfHeight);
            var stripHeight = Layout.StripSafeHeightFraction * safeHeight;
            var topGap = Layout.TopGapShareOfExtra * extraHeight;
            var slotGapFromExtra = Layout.SlotGapShareOfExtra * extraHeight;
            var queueGapFromExtra = Layout.QueueGapShareOfExtra * extraHeight;

            // The strip against the bottom safe edge (the safe top is at the reference top raised by the top gap).
            var stripTop = Layout.ReferenceHalfHeight + topGap - safeHeight + stripHeight;

            // Normal mode: whole rows from the front row (under both gaps' shares) down to the strip, then the peek
            // row, which shows at least QueuePeekFraction of a Bot. The peek row takes what is left below whole rows,
            // up to the whole Bot; only what it cannot take is split between the Slot gap and the Queue gap.
            var minimumPeek = Layout.QueuePeekFraction * Layout.QueueBotSize;
            var pitch = Layout.QueueRowPitch;
            var frontRowTopBeforeExtra = Layout.QueueFrontRowY + Layout.QueueBotSize / 2f - slotGapFromExtra - queueGapFromExtra;
            var queueSpace = frontRowTopBeforeExtra - stripTop - minimumPeek;
            var normalFullRows = Mathf.Max(0, Mathf.FloorToInt(queueSpace / pitch + RowTolerance));
            var leftover = Mathf.Max(0f, queueSpace - normalFullRows * pitch);
            var peekTakes = Mathf.Min(leftover, Layout.QueueBotSize - minimumPeek);
            var gapExtra = (leftover - peekTakes) / 2f;
            var slotGap = slotGapFromExtra + gapExtra;
            var queueGap = queueGapFromExtra + gapExtra;
            var peekVisible = minimumPeek + peekTakes;
            var frontRowY = Layout.QueueFrontRowY - slotGap - queueGap;
            var peekRowY = frontRowY - normalFullRows * pitch;
            var normalBottom = peekRowY - pitch / 2f;

            // The safe rect's top at the reference top raised by the top gap, its centre at x = 0.
            var cameraX = (screenSize.x / 2f - safeArea.center.x) * unitsPerPixel;
            var cameraY = Layout.ReferenceHalfHeight + topGap + halfHeight - safeArea.yMax * unitsPerPixel;
            var visible = new Rect(cameraX - halfWidth, cameraY - halfHeight, 2f * halfWidth, 2f * halfHeight);
            var safe = new Rect(
                visible.xMin + safeArea.xMin * unitsPerPixel,
                visible.yMin + safeArea.yMin * unitsPerPixel,
                safeArea.width * unitsPerPixel,
                safeHeight);

            // The button-and-badge group centred between the strip top and the bottom safe edge.
            var groupTop = Layout.BoosterButtonSize / 2f;
            var groupBottom = Mathf.Min(Layout.BoosterBadgeOffset.y - Layout.BoosterBadgeSize / 2f, -Layout.BoosterButtonSize / 2f);
            var barY = (stripTop + safe.yMin) / 2f - (groupTop + groupBottom) / 2f;

            // Hand mode: rows placed up from the strip, the last one peeking; the panel tall enough for HandFullRows,
            // never below the top of the moved Slot row (it covers the Slots) and never above the 9:16 need.
            var slotRowTop = Layout.SlotRowY - slotGap + Layout.SlotSize / 2f;
            var handPeekRowY = stripTop + minimumPeek - Layout.QueueBotSize / 2f;
            var neededTop = handPeekRowY + Layout.HandFullRows * pitch + Layout.HandFrontRowBelowPanelTop;
            var panelTop = Mathf.Clamp(neededTop, slotRowTop, Layout.HandPanelMaxTopY);
            var handFullRows = Mathf.Max(1, Mathf.FloorToInt((panelTop - Layout.HandFrontRowBelowPanelTop - handPeekRowY) / pitch + RowTolerance));
            var handFrontRowY = handPeekRowY + handFullRows * pitch;

            return new ScreenLayout(
                halfHeight,
                new Vector2(cameraX, cameraY),
                visible,
                safe,
                extraHeight,
                topGap,
                slotGap,
                queueGap,
                stripHeight,
                stripTop,
                barY,
                normalBottom,
                normalFullRows,
                peekVisible,
                panelTop,
                handFrontRowY,
                handFullRows);
        }

        /// <summary>Centre of booster button <paramref name="index"/> of <paramref name="count"/>, centred on x = 0.</summary>
        public Vector2 BoosterButtonCenter(int index, int count) =>
            new Vector2((index - (count - 1) / 2f) * Layout.BoosterButtonPitch, BoosterBarY);

        /// <summary>Centre of Slot <paramref name="index"/> of <paramref name="count"/> in the moved Slot row, centred on x = 0.</summary>
        public Vector2 SlotCenter(int index, int count) =>
            new Vector2(Layout.SlotCenter(index, count).x, SlotRowY);

        /// <summary>Centre of Queue cell (column, row) outside Hand mode, in the moved Queue.</summary>
        public Vector2 QueueCellCenter(int column, int row, int columnCount) =>
            new Vector2(Layout.QueueColumnX(column, columnCount), QueueFrontRowY - row * Layout.QueueRowPitch);

        /// <summary>Centre of Queue cell (column, row) in Hand mode, scrolled up by <paramref name="scrollOffset"/> world units.</summary>
        public Vector2 HandCellCenter(int column, int row, int columnCount, float scrollOffset) =>
            new Vector2(Layout.QueueColumnX(column, columnCount), HandFrontRowY - row * Layout.QueueRowPitch + scrollOffset);
    }
}
