using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Every placeholder layout, color, alpha, font size and sorting value of the
    /// MVP view, in world units for the 9:16 reference area (18 x 32). Views read
    /// these instead of literals so the layout can be tuned in one place.
    /// </summary>
    public static class Layout
    {
        /// <summary>Half the reference height; the camera's orthographic size on a 9:16 screen.</summary>
        public const float ReferenceHalfHeight = 16f;

        /// <summary>Half the reference width; must stay visible on every aspect.</summary>
        public const float ReferenceHalfWidth = 9f;

        // The play area's positions before it was raised to let Queue row 2 peek above the booster strip; the
        // Conveyor, Slots and Queue are these plus ConveyorTopShift.
        private const float UnshiftedConveyorCenterY = 3.5f;
        private const float UnshiftedSlotRowY = -6.75f;
        private const float UnshiftedQueueFrontRowY = -9.325f;

        /// <summary>The Queue row that peeks above the booster strip outside Hand mode (rows count from the front, 0).</summary>
        public const int QueuePeekRow = 2;

        /// <summary>How much of a <see cref="QueuePeekRow"/> Bot shows above the strip top (its antennae and screen top), as a fraction of <see cref="QueueBotSize"/>.</summary>
        public const float QueuePeekFraction = 0.4f;

        /// <summary>
        /// How far the Conveyor and everything tied to it (Board, Gate, Slots, Queue) are raised, taken from the
        /// space under the "Level N" label: exactly enough for <see cref="QueuePeekRow"/> to show
        /// <see cref="QueuePeekFraction"/> of a Bot above the strip, which stays where it is.
        /// </summary>
        public const float ConveyorTopShift =
            BoosterBarTopY + (QueuePeekFraction - 0.5f) * QueueBotSize + QueuePeekRow * QueueBotSize * (1f + QueueRowGapFraction)
            - UnshiftedQueueFrontRowY;

        /// <summary>Centre of the Conveyor's outer rect.</summary>
        public static readonly Vector2 ConveyorCenter = new Vector2(0f, UnshiftedConveyorCenterY + ConveyorTopShift);

        /// <summary>Side length of the Conveyor's outer rect (it is square); 0.2 margins on the 18-unit width.</summary>
        public const float ConveyorOuterSize = 17.6f;

        /// <summary>
        /// Thickness of the Conveyor band; Bots ride its centreline. Wide enough that a Conveyor Bot (its body
        /// <see cref="BotOnTrayFraction"/> of a Tray <see cref="TrayOnBeltFraction"/> of this) is about
        /// <see cref="SlotBotSize"/>.
        /// </summary>
        public const float ConveyorWidth = 1.89f;

        /// <summary>Side length of the square the Board is fitted into, centred on <see cref="ConveyorCenter"/>; 0.3 inside the track.</summary>
        public const float BoardInnerSize = 13.2f;

        /// <summary>
        /// Drawn size of the lit, code-generated grid sprites (Cube, Hard Pixel, Pipe) as a fraction of the Cell
        /// (D49 round 6). Each carries the reference's own inset (0.02 of a Cell per side for the Cube and Hard
        /// Pixel), so they fill the Cell and the inset alone makes the gap: a Cube shows at 0.96 of a Cell.
        /// </summary>
        public const float CubeFillFraction = 1f;

        /// <summary>
        /// Visible size of a Cube as a fraction of the Cell, for the sprites still trimmed edge to edge from their
        /// source images (Wall, Snake nest), and the inset a Door bar's far end keeps so it lines up with the Cubes.
        /// </summary>
        public const float TrimmedFillFraction = 0.96f;

        /// <summary>Font size of a Board Element's hit count, per board cell.</summary>
        public const float ElementFontSizePerUnit = 4f;

        /// <summary>Font size of the "?" on a hidden Surprise Cube, per board cell (D39 placeholder).</summary>
        public const float SurpriseMarkFontSizePerUnit = 5f;

        /// <summary>The Cube sprite's tint on a hidden Surprise Cube until SurpriseRevealed (D39); a "?" sits on it.</summary>
        public static readonly Color SurpriseColor = new Color32(0x9A, 0x9A, 0xA2, 0xFF);

        /// <summary>Thickness of a Door's bar across its length, in board cells (D49).</summary>
        public const float DoorBarThickness = 0.7f;

        /// <summary>Size of a Door's housing in board cells; at most one Cell (D49).</summary>
        public const float DoorHousingFraction = 0.96f;

        /// <summary>Thickness of a Snake's body strip, in board cells (D49); the head is scaled so its neck matches it.</summary>
        public const float SnakeBodyThickness = 0.7f;

        /// <summary>
        /// Length, in board cells, over which the head sprite's back edge fades into the body under it, hiding
        /// the seam between the head's scales and the body's. Baked into the sprite by Build Gameplay Sprites.
        /// </summary>
        public const float SnakeHeadBlendCells = 0.3f;

        /// <summary>
        /// Drawn length of a Snake's head in board cells: the neckless head is scaled along its length only
        /// (its back edge stays as thick as the body), so a bend right behind it overhangs only a little.
        /// </summary>
        public const float SnakeHeadLengthCells = 1.25f;

        /// <summary>Straight segments that make up the quarter turn of a Snake's body inside a corner Cell.</summary>
        public const int SnakeArcSteps = 6;

        /// <summary>Seconds a refilled Cube takes to fly from its Pipe's hole to its Cell after CubeRefilled.</summary>
        public const float PipeRefillFlightSeconds = 0.2f;

        /// <summary>Size of the flying refill Cube as a share of a Cube on the Board.</summary>
        public const float PipeFlightCubeScale = 0.6f;

        /// <summary>
        /// Width of a Conveyor Bot's body as a fraction of its Tray, on every board, so the Bot reads as the main
        /// character; 0.92 keeps the share the body had when it was exactly the lane's width on the smaller Tray.
        /// </summary>
        public const float BotOnTrayFraction = 0.92f;

        /// <summary>Size of a Bot parked in a Slot, a little smaller than a Queue Bot and comfortable in the Slot.</summary>
        public const float SlotBotSize = 2f;

        /// <summary>
        /// Side of a Bot's sprite canvas relative to its Bot size. The body fills about 0.8 of the canvas, so at
        /// 1.2 it covers about what the placeholder square did; tap areas do not change.
        /// </summary>
        public const float BotSpriteScale = 1.2f;

        /// <summary>
        /// The screen area of the Bot canvas (x 392-862, y 480-905 of 1254 px, from the top-left), in fractions of
        /// the canvas; a dark rounded rectangle is drawn there and the Ammo number on it.
        /// </summary>
        public static readonly Rect BotScreenRect = new Rect(392f / 1254f, 480f / 1254f, 470f / 1254f, 425f / 1254f);

        /// <summary>
        /// Centre of the Bot's left antenna ball on its canvas (x 384-508, y 148-274 of 1254 px, from the
        /// top-left), in fractions of the canvas; a Conveyor Bot's LED glow sits there (Module 22).
        /// </summary>
        public static readonly Vector2 BotAntennaLeft = new Vector2(446f / 1254f, 211f / 1254f);

        /// <summary>Centre of the Bot's right antenna ball (x 756-884, y 148-274 of 1254 px), like <see cref="BotAntennaLeft"/>.</summary>
        public static readonly Vector2 BotAntennaRight = new Vector2(820f / 1254f, 211f / 1254f);

        /// <summary>
        /// The Bot's front: the middle of the body's top edge between the antennae (x 627, y 330 of 1254 px),
        /// in fractions of the canvas; projectiles and the muzzle flash start there (Module 22).
        /// </summary>
        public static readonly Vector2 BotFront = new Vector2(627f / 1254f, 330f / 1254f);

        /// <summary>
        /// Where the Lock image's shackle meets its body: the shackle is the top 47 of its 128 rows (measured from
        /// lock.png), as a fraction of its height from the top. The lock-open effect cuts the image there (Module 22).
        /// </summary>
        public const float LockShackleCut = 47f / 128f;

        /// <summary>The centre of the shackle's right leg (x 67-88 of 101 px), as a fraction of the Lock's width; it opens about this leg.</summary>
        public const float LockShackleHingeX = 77.5f / 101f;

        /// <summary>Corner radius of the Bot screen, as a fraction of the canvas (about 60 of 1254 px).</summary>
        public const float BotScreenCornerRadius = 60f / 1254f;

        /// <summary>Fill of the Bot screen under the Ammo number.</summary>
        public static readonly Color BotScreenColor = new Color32(0x1C, 0x20, 0x33, 0xFF);

        /// <summary>Side of the Tray under every Conveyor Bot and in the gate stack, as a fraction of <see cref="ConveyorWidth"/>; it may overlap the rims.</summary>
        public const float TrayOnBeltFraction = 1.1f;

        /// <summary>Trays stacked at the gate under the free/total counter.</summary>
        public const int GateTrayStackCount = 3;

        /// <summary>
        /// Tint of every Tray, at the Gate and under Conveyor Bots alike, toward the Slot steel so the Gate stack
        /// does not pull the eye; a Tray keeps its colour when it leaves the Gate.
        /// </summary>
        public static readonly Color TrayTint = new Color32(0xA8, 0xAE, 0xC0, 0xFF);

        /// <summary>Offset from one gate Tray to the next one up the stack.</summary>
        public static readonly Vector2 GateTrayStackStep = new Vector2(0f, 0.12f);

        /// <summary>
        /// Seconds the view-side belt speed takes to reach a new simulation speed (Finale) or to stop (Won or
        /// Lost); MECHANICS 8 default. Bots always keep their simulation positions.
        /// </summary>
        public const float BeltSpeedTweenSeconds = 0.25f;

        /// <summary>Background panel behind the Board, filling the track's inner edge; its corner radius follows the track's.</summary>
        public static readonly Color BoardPanelColor = new Color32(0x3A, 0x3E, 0x68, 0xFF);

        /// <summary>The code-drawn track's thin rims, outside and inside the lane.</summary>
        public static readonly Color TrackColor = new Color32(0x96, 0x9C, 0xCD, 0xFF);

        /// <summary>The track's lane, where Bots ride.</summary>
        public static readonly Color TrackLaneColor = new Color32(0x62, 0x68, 0xA0, 0xFF);

        /// <summary>The chevrons on the lane, pointing the way Bots travel.</summary>
        public static readonly Color ChevronColor = new Color32(0x78, 0x7E, 0xB9, 0xFF);

        /// <summary>
        /// Outer corner radius of the track in world units. The inner edge's radius is this minus
        /// <see cref="ConveyorWidth"/> (0.71), a visible curve that still keeps the Board's corners on the panel.
        /// </summary>
        public const float TrackCornerRadius = 2.6f;

        /// <summary>Thickness of each track rim, in world units.</summary>
        public const float TrackRimWidth = 0.12f;

        /// <summary>Corner radius of the lane's centreline, where Bots and chevrons ride (the visual path).</summary>
        public const float TrackCenterlineRadius = TrackCornerRadius - ConveyorWidth / 2f;

        /// <summary>World units between chevrons along the rounded lane; the count is rounded so they divide the lap evenly.</summary>
        public const float ChevronSpacingWorld = 1.2f;

        /// <summary>Size of a chevron, in world units.</summary>
        public const float ChevronSize = 0.75f;

        /// <summary>
        /// How much closer to the camera a Conveyor Bot is per world unit travelled along the visual path, so of
        /// two overlapping Bots (linked members touch as one unit) the one further along is drawn on top.
        /// </summary>
        public const float BotDepthPerWorldUnit = 0.005f;

        /// <summary>Offset of every drop shadow from its sprite, in world units: a little right and down.</summary>
        public static readonly Vector2 ShadowOffset = new Vector2(0.06f, -0.08f);

        /// <summary>Opacity of the drop shadows under Cubes, elements and Bots.</summary>
        public const float ShadowAlpha = 0.3f;

        /// <summary>Opacity of the Snake body's shadow, softer than the Cubes' so the long strip does not look heavy.</summary>
        public const float SnakeShadowAlpha = 0.2f;

        /// <summary>The dark inside a Snake nest's hole and a Door housing's slot, which the body and bar fade toward as they enter.</summary>
        public static readonly Color OpeningColor = new Color32(0x1A, 0x1C, 0x2E, 0xFF);

        /// <summary>Length, in board cells, over which the Snake body darkens toward <see cref="OpeningColor"/> as it enters its nest.</summary>
        public const float SnakeEnterFadeCells = 0.3f;

        /// <summary>Length, in board cells, over which the Snake body tapers as it goes into the nest's hole.</summary>
        public const float SnakeTaperCells = 0.5f;

        /// <summary>The Snake body's thickness at the hole, as a fraction of its full thickness.</summary>
        public const float SnakeTaperMinFraction = 0.5f;

        /// <summary>Top of the background gradient (over the reference area's top edge and above), slightly lighter than <see cref="BackgroundColor"/>.</summary>
        public static readonly Color BackgroundTopColor = new Color32(0x5A, 0x60, 0x9A, 0xFF);

        /// <summary>Bottom of the background gradient (at the reference area's bottom edge and below), slightly darker.</summary>
        public static readonly Color BackgroundBottomColor = new Color32(0x42, 0x46, 0x6F, 0xFF);

        /// <summary>Width of the background gradient sprite, in world units: wider than any screen.</summary>
        public const float BackgroundGradientWidth = 200f;

        /// <summary>Height of the background gradient sprite, in world units: taller than any screen; the gradient spans the reference height inside it.</summary>
        public const float BackgroundGradientHeight = 100f;

        /// <summary>Opacity of the soft inner shadow along the Board panel's top and left edges.</summary>
        public const float BoardPanelShadowAlpha = 0.25f;

        /// <summary>How far the panel's inner shadow reaches in from its edge, in world units.</summary>
        public const float BoardPanelShadowWidth = 0.35f;

        /// <summary>Length, in board cells, over which the Door bar darkens toward <see cref="OpeningColor"/> as it enters its housing.</summary>
        public const float DoorEnterFadeCells = 0.3f;

        /// <summary>Thickness of the bar joining linked Bots.</summary>
        public const float LinkConnectorThickness = 0.55f;

        /// <summary>Width of the connector's darker rim around its fill.</summary>
        public const float LinkConnectorRimWidth = 0.07f;

        /// <summary>Fill of the connector bar.</summary>
        public static readonly Color LinkConnectorFillColor = new Color32(0xD8, 0xDC, 0xE8, 0xFF);

        /// <summary>Rim of the connector bar.</summary>
        public static readonly Color LinkConnectorRimColor = new Color32(0x9A, 0xA0, 0xB8, 0xFF);

        /// <summary>The bolt circle near each end of the connector, just outside the Bot it holds.</summary>
        public static readonly Color LinkConnectorBoltColor = new Color32(0x7A, 0x80, 0x98, 0xFF);

        /// <summary>Diameter of a connector bolt.</summary>
        public const float LinkConnectorBoltSize = 0.24f;

        /// <summary>Lock sprite size on a Locked Queue cell, as a fraction of <see cref="QueueBotSize"/>.</summary>
        public const float LockSizeFraction = 0.8f;

        /// <summary>Booster icon size inside its disc, as a fraction of <see cref="BoosterButtonSize"/>.</summary>
        public const float BoosterIconFraction = 0.7f;

        /// <summary>The light blue strip across the bottom of the screen behind the booster buttons.</summary>
        public static readonly Color BoosterBarColor = new Color32(0x78, 0xBE, 0xF5, 0xFF);

        /// <summary>The strip's lighter top edge.</summary>
        public static readonly Color BoosterBarEdgeColor = new Color32(0xA0, 0xD7, 0xFA, 0xFF);

        /// <summary>Top of the booster strip; it reaches below the bottom of any screen.</summary>
        public const float BoosterBarTopY = -13.095f;

        /// <summary>Height of the strip's lighter top edge.</summary>
        public const float BoosterBarEdgeHeight = 0.12f;

        /// <summary>
        /// How far below the strip's top it is drawn: past the bottom of the tallest screen, since the camera keeps
        /// the reference area and adds margin below it on tall screens.
        /// </summary>
        public const float BoosterBarDepth = 20f;

        /// <summary>Width of the booster strip: wider than the widest screen (a landscape browser window), so it always spans it.</summary>
        public const float BoosterBarWidth = 120f;

        /// <summary>A booster button's light disc.</summary>
        public static readonly Color BoosterDiscColor = new Color32(0xE1, 0xE8, 0xF8, 0xFF);

        /// <summary>The slightly darker rim around a booster disc.</summary>
        public static readonly Color BoosterRimColor = new Color32(0xB4, 0xBE, 0xDC, 0xFF);

        /// <summary>Rim thickness as a fraction of <see cref="BoosterButtonSize"/>.</summary>
        public const float BoosterRimFraction = 0.08f;

        /// <summary>The circle behind a booster's count.</summary>
        public static readonly Color BoosterBadgeColor = new Color32(0x28, 0x78, 0xE6, 0xFF);

        /// <summary>Diameter of the count badge.</summary>
        public const float BoosterBadgeSize = 0.79f;

        /// <summary>
        /// Offset of the count badge from its button centre: on the rim at the bottom right, a little above the
        /// 45-degree point so its lowest point stays within the bar; it stays clear of the next button.
        /// </summary>
        public static readonly Vector2 BoosterBadgeOffset = new Vector2(0.74f, -0.66f);

        /// <summary>
        /// Least gap between the lowest point of a booster button or badge and the bottom of the safe visible area,
        /// so nothing is cut off at the screen edge or covered by a home indicator.
        /// </summary>
        public const float BoosterBarBottomMargin = 0.4f;

        /// <summary>Offset of the tray counter text from the gate.</summary>
        public static readonly Vector2 TrayCounterOffset = new Vector2(-0.29f, -1.3f);

        /// <summary>Vertical centre of the Slot row: under the Conveyor, raised with it.</summary>
        public const float SlotRowY = UnshiftedSlotRowY + ConveyorTopShift;

        /// <summary>Side length of one Slot frame.</summary>
        public const float SlotSize = 2.5f;

        /// <summary>Distance between Slot centres.</summary>
        public const float SlotPitch = 3.125f;

        /// <summary>
        /// Vertical centre of the Queue's front row, raised with the Conveyor: its top clears the Slots, row 1 clears
        /// the booster strip and <see cref="QueuePeekRow"/> peeks above it.
        /// </summary>
        public const float QueueFrontRowY = UnshiftedQueueFrontRowY + ConveyorTopShift;

        /// <summary>
        /// Distance between Queue column centres; equal to <see cref="SlotPitch"/>
        /// so a 5-column Queue lines up under the 5 Slots. Five columns of
        /// <see cref="QueueBotSize"/> span 14.75 units and six 17.9, inside the 18-unit width.
        /// </summary>
        public const float QueueColumnPitch = SlotPitch;

        /// <summary>Fixed Queue Bot size, independent of the board's cell size.</summary>
        public const float QueueBotSize = 2.25f;

        /// <summary>Gap between Queue rows as a fraction of <see cref="QueueBotSize"/>.</summary>
        public const float QueueRowGapFraction = 0.08f;

        /// <summary>Position of the "Level N" label.</summary>
        public static readonly Vector2 LevelLabelPosition = new Vector2(0f, 14.9f);

        /// <summary>Position of the overlay title.</summary>
        public static readonly Vector2 OverlayTitlePosition = new Vector2(0f, 2f);

        /// <summary>Position of the overlay button.</summary>
        public static readonly Vector2 OverlayButtonPosition = new Vector2(0f, -1.5f);

        /// <summary>Size of the overlay button.</summary>
        public static readonly Vector2 OverlayButtonSize = new Vector2(6f, 2f);

        /// <summary>Font size of the level label, drawn bold so it reads on the background.</summary>
        public const float LevelLabelFontSize = 11f;

        /// <summary>Font size of the gate's free/total Tray counter (bold Fredoka, white with the shared outline).</summary>
        public const float GateCounterFontSize = 6.5f;

        /// <summary>Font size of a Bot's number, per world unit of Bot size; two digits fit the screen.</summary>
        public const float BotFontSizePerUnit = 3.6f;

        /// <summary>Font size of the overlay title.</summary>
        public const float OverlayTitleFontSize = 10f;

        /// <summary>Font size of the overlay button label.</summary>
        public const float OverlayButtonFontSize = 7f;

        /// <summary>Width of a text box; long enough for every MVP string.</summary>
        public const float TextBoxWidth = 16f;

        /// <summary>Height of a text box.</summary>
        public const float TextBoxHeight = 3f;

        /// <summary>Outline width of the shared text outline material, in TMP's 0..1 units.</summary>
        public const float TextOutlineWidth = 0.25f;

        /// <summary>Camera background.</summary>
        public static readonly Color BackgroundColor = new Color32(0x4E, 0x54, 0x82, 0xFF);


        /// <summary>All text.</summary>
        public static readonly Color TextColor = Color.white;

        /// <summary>Text outline.</summary>
        public static readonly Color TextOutlineColor = new Color32(0x10, 0x10, 0x18, 0xFF);

        /// <summary>Full-screen dim behind an overlay (70% black).</summary>
        public static readonly Color OverlayDimColor = new Color(0f, 0f, 0f, 0.7f);

        /// <summary>Overlay button.</summary>
        public static readonly Color OverlayButtonColor = new Color32(0x4F, 0xB0, 0x5A, 0xFF);

        /// <summary>Fallback when a palette hex cannot be parsed; loud on purpose.</summary>
        public static readonly Color InvalidPaletteColor = Color.magenta;

        /// <summary>
        /// How far Queue rows behind the front row are mixed toward <see cref="BackgroundColor"/>, drawn opaque, so a
        /// back-row Bot reads as its own Colour dimmed rather than as that Colour washed over the background.
        /// </summary>
        public const float QueueBackRowDarken = 0.35f;

        /// <summary>
        /// Queue rows whose centre is below this are hidden outside Hand mode: the front row, the one behind it and
        /// the top of <see cref="QueuePeekRow"/> (the strip covers the rest of it) show; the rows behind are not drawn.
        /// </summary>
        public const float NormalQueueBottomY = -14.5f;

        /// <summary>
        /// Vertical centre of the booster buttons: centred in the strip on a 9:16 screen, with
        /// <see cref="BoosterBarBottomMargin"/> both between the strip top and the button tops and between the badges'
        /// lowest point and the bottom of the reference area.
        /// </summary>
        public const float BoosterBarY = -14.545f;

        /// <summary>Diameter of one booster button; as large as fits between the strip's top and the bottom margin.</summary>
        public const float BoosterButtonSize = 2.1f;

        /// <summary>Distance between booster button centres; the four are centred on x = 0 as a group.</summary>
        public const float BoosterButtonPitch = 2.9f;

        /// <summary>Font size of the count in its badge; two digits fit the <see cref="BoosterBadgeSize"/> circle.</summary>
        public const float BoosterCountFontSize = 3.95f;

        /// <summary>Alpha of a booster button that cannot be used now.</summary>
        public const float BoosterDisabledAlpha = 0.35f;

        /// <summary>Top edge of the grown Queue area in Hand mode: over the Slots and the lower board edge.</summary>
        public const float HandPanelTopY = -2.4f;

        /// <summary>Bottom edge of the grown Queue area in Hand mode: the top of the booster bar.</summary>
        public const float HandPanelBottomY = BoosterBarY + BoosterButtonSize / 2f + 0.2f;

        /// <summary>Vertical centre of the "HAND" banner and its close button.</summary>
        public const float HandBannerY = -3.3f;

        /// <summary>Vertical centre of the Queue's front row in Hand mode.</summary>
        public const float HandQueueFrontRowY = -5.3f;

        /// <summary>Lowest Queue row centre shown in Hand mode; rows below scroll into view.</summary>
        public const float HandQueueBottomY = -12.2f;

        /// <summary>Horizontal centre of the close button on a mode banner.</summary>
        public const float BannerCloseX = 7.4f;

        /// <summary>Vertical centre of the "Pick a color" banner: where the hidden booster bar was.</summary>
        public const float PickBannerY = BoosterBarY;

        /// <summary>Side length of a banner's close button.</summary>
        public const float CloseButtonSize = 1.4f;

        /// <summary>Font size of a mode banner.</summary>
        public const float BannerFontSize = 8f;

        /// <summary>Camera orthographic size multiplier while picking a Super Shooter colour (slight pull-back).</summary>
        public const float ColorPickZoom = 1.12f;

        /// <summary>Seconds a shuffled Queue Bot takes to move to its new cell.</summary>
        public const float ShuffleLerpSeconds = 0.5f;


        /// <summary>Seconds of the shake on a refused Hand pick.</summary>
        public const float RejectShakeSeconds = 0.3f;

        /// <summary>Horizontal amplitude of the refusal shake.</summary>
        public const float RejectShakeAmplitude = 0.2f;

        /// <summary>Full left-right cycles in one refusal shake.</summary>
        public const float RejectShakeCycles = 3f;

        /// <summary>Period of the pickable-entry outline pulse in Hand mode.</summary>
        public const float HandPulsePeriodSeconds = 0.8f;

        /// <summary>Outline size relative to the Queue Bot in Hand mode.</summary>
        public const float HandOutlineScale = 1.15f;

        /// <summary>Lowest outline alpha during the pulse; the highest is 1.</summary>
        public const float HandOutlineMinAlpha = 0.25f;

        /// <summary>Pointer travel (world units) after which a Hand-mode press is a scroll, not a tap.</summary>
        public const float HandDragThreshold = 0.3f;

        /// <summary>World units the Hand-mode Queue scrolls per mouse-wheel notch.</summary>
        public const float HandScrollPerWheelNotch = 1f;


        /// <summary>Dim behind the grown Queue area in Hand mode.</summary>
        public static readonly Color HandPanelColor = new Color(0.08f, 0.09f, 0.15f, 0.92f);

        /// <summary>Pulsing outline of a pickable entry in Hand mode.</summary>
        public static readonly Color HandOutlineColor = Color.white;

        /// <summary>Close button fill on a mode banner.</summary>
        public static readonly Color CloseButtonColor = new Color32(0xD9, 0x4F, 0x4F, 0xFF);


        /// <summary>A Shooter Tube's dark pocket behind its shown Bot (as in the reference).</summary>
        public static readonly Color TubePocketColor = new Color32(0x2E, 0x32, 0x56, 0xFF);

        /// <summary>The pocket's lighter rim.</summary>
        public static readonly Color TubePocketRimColor = new Color32(0x8C, 0x92, 0xC4, 0xFF);

        /// <summary>Width of the pocket's rim, in world units.</summary>
        public const float TubePocketRimWidth = 0.08f;

        /// <summary>Width of the pocket as a fraction of <see cref="QueueBotSize"/>, a little wider than the Bot.</summary>
        public const float TubePocketWidthFraction = 1.1f;

        /// <summary>Top of the pocket above the cell centre, as a fraction of <see cref="QueueBotSize"/>.</summary>
        public const float TubePocketTopFraction = 0.15f;

        /// <summary>How far the pocket reaches below the cell's bottom, in world units: its lower lip, which carries the count.</summary>
        public const float TubePocketDrop = 0.45f;

        /// <summary>Corner radius of the pocket, in world units.</summary>
        public const float TubePocketCornerRadius = 0.3f;

        /// <summary>The light pill on a Tube pocket's lower edge that carries the "x{n}" count.</summary>
        public static readonly Color TubeLabelColor = new Color32(0xF2, 0xF4, 0xFF, 0xFF);

        /// <summary>The pill's thin darker rim.</summary>
        public static readonly Color TubeLabelRimColor = new Color32(0x9A, 0xA0, 0xC8, 0xFF);

        /// <summary>Width of the pill's rim, in world units.</summary>
        public const float TubeLabelRimWidth = 0.05f;

        /// <summary>Width of the pill, in world units.</summary>
        public const float TubeLabelWidth = 1.3f;

        /// <summary>Height of the pill, in world units; its ends are fully round.</summary>
        public const float TubeLabelHeight = 0.6f;

        /// <summary>How far above the pocket's lower edge the pill's centre sits, so it stays clear of the next row's Bot.</summary>
        public const float TubeLabelLift = 0.15f;

        /// <summary>Font size of the "x{n}" on the pill (Fredoka).</summary>
        public const float TubeLabelFontSize = 5f;

        /// <summary>Colour of the "x{n}" on the pill: dark, like the pocket.</summary>
        public static readonly Color TubeLabelTextColor = new Color32(0x2E, 0x32, 0x56, 0xFF);


        /// <summary>How far below its place the rising Shooter starts, as a fraction of <see cref="QueueBotSize"/>.</summary>
        public const float TubeSlideStartFraction = 0.5f;

        /// <summary>Seconds the pocket and its count take to fade out once the last Shooter is out.</summary>
        public const float TubeFadeSeconds = 0.15f;


        /// <summary>Key sprite size as a fraction of a board cell.</summary>
        public const float KeyCellFraction = 0.8f;

        /// <summary>Key size in flight and while it waits, as a fraction of <see cref="QueueBotSize"/>.</summary>
        public const float KeyFlightSizeFraction = 0.5f;

        /// <summary>Height of the Key's flight arc above the straight line, in world units.</summary>
        public const float KeyArcHeight = 2f;

        /// <summary>Vertical amplitude of a waiting Key's idle bob, in world units.</summary>
        public const float KeyBobAmplitude = 0.15f;

        /// <summary>Period of a waiting Key's idle bob.</summary>
        public const float KeyBobPeriodSeconds = 1f;

        /// <summary>Seconds a discarded Key takes to fade out.</summary>
        public const float KeyFadeSeconds = 0.4f;

        /// <summary>The Plank's wood (D56, placeholder art): the boards, opaque over the Cubes it hides.</summary>
        public static readonly Color PlankColor = new Color(0.66f, 0.44f, 0.22f);

        /// <summary>The Plank's two seams between its boards.</summary>
        public static readonly Color PlankSeamColor = new Color(0.45f, 0.28f, 0.12f);

        /// <summary>The Plank's darker frame.</summary>
        public static readonly Color PlankFrameColor = new Color(0.36f, 0.21f, 0.08f);

        /// <summary>A Hammer's head (placeholder art).</summary>
        public static readonly Color HammerHeadColor = new Color(0.62f, 0.65f, 0.7f);

        /// <summary>A Hammer's handle (placeholder art).</summary>
        public static readonly Color HammerHandleColor = new Color(0.6f, 0.38f, 0.18f);

        /// <summary>A Hammer's icon in its Queue cell, as a fraction of <see cref="QueueBotSize"/>.</summary>
        public const float HammerIconFraction = 0.75f;

        /// <summary>The Hammer icon's tilt in the Queue, degrees (counter-clockwise), so it reads as a hammer at a glance.</summary>
        public const float HammerIconTiltDegrees = 30f;

        /// <summary>How much a pickable Hammer swells at the top of the Hand-mode pulse, as a fraction of its size.</summary>
        public const float HammerHandPulseScale = 0.08f;

        /// <summary>A Hammer's size when it lands on the Plank, as a fraction of <see cref="QueueBotSize"/>.</summary>
        public const float HammerFlightEndFraction = 0.6f;

        /// <summary>Height of a Hammer's flight arc above the straight line, in world units.</summary>
        public const float HammerArcHeight = 2.5f;

        /// <summary>Position of the development level list's title.</summary>
        public static readonly Vector2 PickerTitlePosition = new Vector2(0f, 14.4f);

        /// <summary>Font size of the level list's title.</summary>
        public const float PickerTitleFontSize = 7f;

        /// <summary>Top edge of the level list's rows; rows above it are hidden.</summary>
        public const float PickerListTopY = 12.8f;

        /// <summary>Bottom edge of the level list's rows; rows below it are hidden.</summary>
        public const float PickerListBottomY = -15.2f;

        /// <summary>Height of one level row.</summary>
        public const float PickerRowHeight = 1.4f;

        /// <summary>Gap between level rows.</summary>
        public const float PickerRowGap = 0.2f;

        /// <summary>Width of one level row.</summary>
        public const float PickerRowWidth = 14f;

        /// <summary>Font size of a level row's name.</summary>
        public const float PickerRowFontSize = 6f;

        /// <summary>Font size of a level row showing its load error.</summary>
        public const float PickerErrorFontSize = 3.5f;

        /// <summary>Width of a row's text box; a longer error line ends in an ellipsis.</summary>
        public const float PickerRowTextWidth = 13.4f;

        /// <summary>Pointer travel (world units) after which a press on the list is a scroll, not a tap.</summary>
        public const float PickerDragThreshold = 0.3f;

        /// <summary>World units the list scrolls per mouse-wheel notch.</summary>
        public const float PickerScrollPerWheelNotch = PickerRowHeight + PickerRowGap;

        /// <summary>Level row fill.</summary>
        public static readonly Color PickerRowColor = new Color32(0x3A, 0x3F, 0x5E, 0xFF);

        /// <summary>Text of a level row whose level failed to load or validate.</summary>
        public static readonly Color PickerErrorColor = new Color32(0xFF, 0x5A, 0x5A, 0xFF);

        /// <summary>Centre of the in-game "Levels" button: top-left, clear of the centred level label.</summary>
        public static readonly Vector2 LevelsButtonPosition = new Vector2(-7.2f, 14.9f);

        /// <summary>Size of the "Levels" button.</summary>
        public static readonly Vector2 LevelsButtonSize = new Vector2(2.8f, 1.2f);

        /// <summary>Font size of the "Levels" button label.</summary>
        public const float LevelsButtonFontSize = 4.5f;

        /// <summary>"Levels" button fill.</summary>
        public static readonly Color LevelsButtonColor = new Color32(0x5B, 0x6C, 0xD9, 0xFF);

        /// <summary>
        /// Centre of the mute button (Module 23): top right, mirroring the "Levels" button, clear of the centred
        /// level label, the Conveyor top (y 13.17) and the reference area's edges (x 9, y 16).
        /// </summary>
        public static readonly Vector2 MuteButtonPosition = new Vector2(7.6f, 14.9f);

        /// <summary>Diameter of the mute button.</summary>
        public const float MuteButtonSize = 1.6f;

        /// <summary>Speaker icon size inside the mute button, as a fraction of <see cref="MuteButtonSize"/>.</summary>
        public const float MuteIconFraction = 0.7f;

        /// <summary>Speaker icon colour on the mute button's light disc.</summary>
        public static readonly Color MuteIconColor = new Color32(0x3C, 0x4A, 0x8C, 0xFF);

        /// <summary>
        /// Centre of the development "Auto" button (Module 24): right of the "Levels" button with a 0.3 gap, left of
        /// the centred level label. Long development level names may reach it; development builds only.
        /// </summary>
        public static readonly Vector2 AutoButtonPosition = new Vector2(-4.4f, 14.9f);

        /// <summary>Size of the "Auto" button.</summary>
        public static readonly Vector2 AutoButtonSize = new Vector2(2.2f, 1.2f);

        /// <summary>"Auto" button fill while autoplay is on; off it uses <see cref="LevelsButtonColor"/>.</summary>
        public static readonly Color AutoButtonOnColor = new Color32(0x3F, 0xA3, 0x4D, 0xFF);

        /// <summary>
        /// Left edge of the development FPS readout (Module 24), lined up with the "Levels" button's left edge.
        /// </summary>
        public const float PerfReadoutLeftX = -8.6f;

        /// <summary>
        /// Vertical centre of the FPS readout: in the strip between the "Levels" button's bottom (y 14.3) and the
        /// Conveyor's outer top (y 13.17).
        /// </summary>
        public const float PerfReadoutY = 13.75f;

        /// <summary>Text box of the FPS readout; the text is left-aligned inside it.</summary>
        public static readonly Vector2 PerfReadoutBoxSize = new Vector2(7f, 0.8f);

        /// <summary>Font size of the FPS readout.</summary>
        public const float PerfReadoutFontSize = 3.5f;

        /// <summary>Seconds of frames averaged into one FPS value; the readout text changes at most once per block.</summary>
        public const float PerfBlockSeconds = 0.5f;

        /// <summary>Completed blocks the worst frame time is taken over: 4 x 0.5 s, the last 2 s.</summary>
        public const int PerfWorstBlocks = 4;

        /// <summary>
        /// Seconds the win or loss overlay stays up before autoplay restarts the level and keeps playing
        /// (Module 24 plan answer).
        /// </summary>
        public const float AutoRestartDelaySeconds = 1f;

        /// <summary>Where the Super Shooter Bot appears: the bottom centre of the Conveyor.</summary>
        public static Vector2 SuperShooterBotPosition => new Vector2(ConveyorCenterline.center.x, ConveyorCenterline.yMin);

        /// <summary>Centre of booster button <paramref name="index"/> of <paramref name="count"/>, centred on x = 0.</summary>
        public static Vector2 BoosterButtonCenter(int index, int count) =>
            new Vector2((index - (count - 1) / 2f) * BoosterButtonPitch, BoosterBarY);

        /// <summary>Distance between Queue row centres.</summary>
        public static float QueueRowPitch => QueueBotSize * (1f + QueueRowGapFraction);

        /// <summary>
        /// Centre of Queue cell (column, row) in Hand mode, scrolled up by
        /// <paramref name="scrollOffset"/> world units.
        /// </summary>
        public static Vector2 HandQueueCellCenter(int column, int row, int columnCount, float scrollOffset) =>
            new Vector2(
                (column - (columnCount - 1) / 2f) * QueueColumnPitch,
                HandQueueFrontRowY - row * QueueRowPitch + scrollOffset);

        /// <summary>Sorting orders; higher draws on top.</summary>
        public static class Sorting
        {
            /// <summary>The background gradient, behind everything.</summary>
            public const int BackgroundGradient = -10;

            /// <summary>The track's outer rim, the bottom layer of the code-drawn track.</summary>
            public const int TrackRim = 1;

            /// <summary>The track's lane, over its outer rim.</summary>
            public const int TrackLane = 2;

            /// <summary>The track's inner rim, over the lane.</summary>
            public const int TrackInnerRim = 3;

            /// <summary>The rounded panel behind the Board, over the inner rim; its edge is the track's inner edge.</summary>
            public const int BoardPanel = 4;

            /// <summary>The moving chevrons on the lane.</summary>
            public const int Chevrons = 5;

            /// <summary>The panel's soft inner shadow along its top and left edges; shares Chevrons' order, which sit on the lane, not the panel.</summary>
            public const int BoardPanelShadow = 5;

            /// <summary>Drop shadows of Cubes, elements and Snakes, under everything on the Board; one batch.</summary>
            public const int BoardShadow = 6;

            /// <summary>The Tray stack at the gate.</summary>
            public const int GateTrays = 7;

            /// <summary>A Snake's nest, under its body, which comes out of the hole.</summary>
            public const int SnakeNest = 8;

            /// <summary>Snake body strips, over their nest and under every other Board sprite so they never split the Cube batch.</summary>
            public const int SnakeBody = 9;

            /// <summary>Cubes and Board Elements.</summary>
            public const int Board = 10;

            /// <summary>A Door's housing, under its bar, which comes out of the slot; shares the Board's order, never on a Cube's Cell.</summary>
            public const int DoorHousing = 10;

            /// <summary>A Door's bar, over its housing.</summary>
            public const int DoorBar = 11;

            /// <summary>An Ice Block, above the Cubes it covers and shows again while it fades; shares DoorBar's order, never on the same Cell as an element.</summary>
            public const int Ice = 11;

            /// <summary>The Plank (D56): an opaque slab over its Cubes, like Ice; never shares a Cell with Ice.</summary>
            public const int Plank = 11;

            /// <summary>Hammer icons in the Queue, at the Bots' order (a Hammer is never linked or in a Tube).</summary>
            public const int QueueHammer = 21;

            /// <summary>Hammer icons in the grown Hand-mode Queue, at the Hand Bots' order.</summary>
            public const int HandQueueHammer = 44;

            /// <summary>Hammers in flight, with the Keys, above Bots and Tube labels.</summary>
            public const int HammerFlight = 27;

            /// <summary>The dark ramp over a Door bar's end inside its slot; shares ElementText's order, never on the housing's number.</summary>
            public const int DoorBarFade = 12;

            /// <summary>A Snake's head, above its body and nest; shares ElementText's order, never on the same Cell as a number.</summary>
            public const int SnakeHead = 12;

            /// <summary>Board Element hit counts, above the element and a Door's housing.</summary>
            public const int ElementText = 12;

            /// <summary>The "?" on a hidden Surprise Cube; shares ElementText's order, never on the same Cell.</summary>
            public const int SurpriseMark = 12;

            /// <summary>
            /// A refilled Cube flying from its Pipe, above Cubes, elements and their numbers; popping Cubes and
            /// debris share it (Module 22), so all three batch as one (same sprite atlas and tinted material).
            /// </summary>
            public const int RefillFlight = 13;

            /// <summary>
            /// A popping Cube (Module 22), just above its debris at <see cref="RefillFlight"/>: the debris start at
            /// the Cell centre and come out from under it instead of drawing as a smaller square inside it.
            /// Same atlas and tinted material, so it stays in the same batch.
            /// </summary>
            public const int PopCube = 14;


            /// <summary>The Tray under each Conveyor Bot, above the belt and the Board.</summary>
            public const int BeltTray = 16;

            /// <summary>Slots (the tinted Tray sprite).</summary>
            public const int Slots = 17;

            /// <summary>A link connector's rim bar, under the Bots it joins.</summary>
            public const int LinkConnectorRim = 18;

            /// <summary>Drop shadows of Queue and parked Bots (and of a launched Bot inside its unit, over its Tray); shares the connector rim's order.</summary>
            public const int BotShadow = 18;

            /// <summary>A Shooter Tube pocket's rim, behind the shown Bot; shares the connector fill's order, a Tube is never linked.</summary>
            public const int TubePocketRim = 19;

            /// <summary>A link connector's fill, on its rim.</summary>
            public const int LinkConnectorFill = 19;

            /// <summary>A link connector's bolts, on its fill.</summary>
            public const int LinkConnectorBolt = 20;

            /// <summary>A Shooter Tube's pocket, inside its rim, behind the shown Bot; shares the bolts' order, a Tube is never linked.</summary>
            public const int TubePocket = 20;

            /// <summary>A Queue Bot's silhouette (the Hand-mode pulse), behind its body.</summary>
            public const int BotOutline = 20;

            /// <summary>Bots on the Conveyor, in Slots and in the Queue.</summary>
            public const int Bots = 21;

            /// <summary>Bot screens, above the Bot body.</summary>
            public const int BotScreen = 22;

            /// <summary>Bot numbers, on the screen.</summary>
            public const int BotText = 23;

            /// <summary>A Tube label pill's rim, on the pocket's lower edge, above Bots.</summary>
            public const int TubeLabelRim = 24;

            /// <summary>A Tube label pill, inside its rim.</summary>
            public const int TubeLabel = 25;

            /// <summary>The "x{n}" on a Tube's label pill.</summary>
            public const int TubeCount = 26;

            /// <summary>Keys on the Board and in flight, above Bots and Tube labels so a landing Key shows over its Lock.</summary>
            public const int Keys = 27;

            /// <summary>
            /// Every glow of Module 22 (projectiles, muzzle flashes, antenna LEDs, vanish puffs): one soft round
            /// sprite at one order, outside the Bots' sorting groups, so they all draw in one batch above the Bots.
            /// </summary>
            public const int EffectGlow = 28;

            /// <summary>The near-white cores of projectiles and antenna LEDs, over their coloured halos.</summary>
            public const int EffectGlowCore = 29;

            /// <summary>
            /// An opening Lock (Module 22), over its Queue Bot; shares the Keys' order and their plain atlas
            /// material, and the Key that opened it has just gone.
            /// </summary>
            public const int LockOpen = 27;

            /// <summary>
            /// Shards of a broken Ice Block, over the Cubes it uncovers; shares the Ice order and the plain atlas
            /// material (the slab itself is gone).
            /// </summary>
            public const int IceShards = 11;

            /// <summary>The Add Tray flight, over the booster bar it leaves and under the Hand panel.</summary>
            public const int TrayFlight = 37;

            /// <summary>HUD text.</summary>
            public const int Hud = 30;

            /// <summary>The booster strip and its lighter top edge.</summary>
            public const int BoosterStrip = 31;

            /// <summary>Booster rim discs, on the strip.</summary>
            public const int BoosterBar = 32;

            /// <summary>Booster light discs, inside their rims.</summary>
            public const int BoosterDisc = 33;

            /// <summary>Booster icons, on their discs.</summary>
            public const int BoosterIcon = 34;

            /// <summary>Booster count badges, over the disc's bottom right.</summary>
            public const int BoosterBadge = 35;

            /// <summary>Booster names and counts.</summary>
            public const int BoosterBarText = 36;

            /// <summary>The grown Queue area's dim in Hand mode, over the Slots and Conveyor Bots.</summary>
            public const int HandPanel = 40;

            /// <summary>Link connector rims in Hand mode, above the panel.</summary>
            public const int HandLinkConnectorRim = 41;

            /// <summary>Link connector fills in Hand mode.</summary>
            public const int HandLinkConnectorFill = 42;

            /// <summary>Link connector bolts in Hand mode.</summary>
            public const int HandLinkConnectorBolt = 43;

            /// <summary>A Tube pocket's rim in Hand mode; shares the connector rim's order, a Tube is never linked.</summary>
            public const int HandTubePocketRim = 41;

            /// <summary>A Tube's pocket in Hand mode, under the shown Bot's outline; shares the connector fill's order.</summary>
            public const int HandTubePocket = 42;

            /// <summary>Pulsing outlines in Hand mode, behind their Bots.</summary>
            public const int HandOutline = 43;

            /// <summary>Queue Bots in Hand mode, above the panel.</summary>
            public const int HandBots = 44;

            /// <summary>Queue Bot screens in Hand mode.</summary>
            public const int HandBotScreen = 45;

            /// <summary>Queue Bot numbers in Hand mode.</summary>
            public const int HandBotText = 46;

            /// <summary>A Tube label pill's rim in Hand mode.</summary>
            public const int HandTubeLabelRim = 47;

            /// <summary>A Tube label pill in Hand mode.</summary>
            public const int HandTubeLabel = 48;

            /// <summary>The "x{n}" on a Tube's label pill in Hand mode.</summary>
            public const int HandTubeCount = 49;

            /// <summary>Mode banners and their close buttons, above the Hand-mode Queue that scrolls under them.</summary>
            public const int Banner = 50;

            /// <summary>Banner and close-button text.</summary>
            public const int BannerText = 51;

            /// <summary>Overlay dim.</summary>
            public const int Overlay = 100;

            /// <summary>Overlay title and button.</summary>
            public const int OverlayContent = 101;

            /// <summary>Overlay button label.</summary>
            public const int OverlayText = 102;

            /// <summary>The development "Levels" button, above the overlay so it works on the win and loss screens.</summary>
            public const int LevelsButton = 103;

            /// <summary>The "Levels" button label.</summary>
            public const int LevelsButtonText = 104;

            /// <summary>The mute button's rim, above the overlay so sound can be switched on the win and loss screens.</summary>
            public const int MuteButton = 103;

            /// <summary>The mute button's disc.</summary>
            public const int MuteButtonDisc = 104;

            /// <summary>The mute button's speaker icon.</summary>
            public const int MuteButtonIcon = 105;

            /// <summary>The development "Auto" button, above the overlay like the "Levels" button.</summary>
            public const int AutoButton = 103;

            /// <summary>The "Auto" button label.</summary>
            public const int AutoButtonText = 104;

            /// <summary>The development FPS readout, above the overlay so it reads on the win and loss screens.</summary>
            public const int PerfReadout = 104;

            /// <summary>Level list rows (no game view exists while the list shows).</summary>
            public const int PickerRow = 30;

            /// <summary>Level list title and row text.</summary>
            public const int PickerText = 31;
        }

        /// <summary>
        /// Orthographic size that keeps the whole 18 x 32 reference area visible
        /// (contain): taller screens get margin above and below, wider screens at
        /// the sides.
        /// </summary>
        public static float OrthographicSize(float aspect) =>
            Mathf.Max(ReferenceHalfHeight, ReferenceHalfWidth / aspect);

        /// <summary>
        /// Camera framing that keeps the whole 18 x 32 reference area inside the device's safe area (contain), so a
        /// notch or home indicator never covers the HUD or the booster bar: the orthographic size, and where the
        /// camera sits so the reference area is centred in the safe rect. <paramref name="safeArea"/> is in screen
        /// pixels (origin bottom left, as Screen.safeArea); a safe area covering the whole screen gives
        /// <see cref="OrthographicSize"/> and a camera at the origin.
        /// </summary>
        public static (float OrthographicSize, Vector2 CameraPosition) CameraFraming(Vector2 screenSize, Rect safeArea)
        {
            if (screenSize.x <= 0f || screenSize.y <= 0f || safeArea.width <= 0f || safeArea.height <= 0f)
            {
                return (ReferenceHalfHeight, Vector2.zero);
            }

            // World units per pixel w: the safe rect must hold the reference area, w * safe >= reference.
            var unitsPerPixel = Mathf.Max(2f * ReferenceHalfHeight / safeArea.height, 2f * ReferenceHalfWidth / safeArea.width);
            var size = unitsPerPixel * screenSize.y / 2f;

            // World origin at the safe rect's centre: the camera sits that far from it, the other way.
            var offset = (screenSize / 2f - safeArea.center) * unitsPerPixel;
            return (size, offset);
        }

        /// <summary>The Conveyor's centreline as a rect; Bots ride its perimeter.</summary>
        public static Rect ConveyorCenterline
        {
            get
            {
                var size = ConveyorOuterSize - ConveyorWidth;
                return new Rect(ConveyorCenter.x - size / 2f, ConveyorCenter.y - size / 2f, size, size);
            }
        }

        /// <summary>
        /// Cell size that fits a <paramref name="width"/> x <paramref name="height"/>
        /// board into <see cref="BoardInnerSize"/>.
        /// </summary>
        public static float CellSize(int width, int height) => BoardInnerSize / Mathf.Max(width, height);

        /// <summary>
        /// Size of a Conveyor Bot on every board: its body, <paramref name="bodyWidthFraction"/> of its
        /// <see cref="BotSpriteScale"/> canvas (measured from the image), is <see cref="BotOnTrayFraction"/> of
        /// its Tray wide.
        /// </summary>
        public static float ConveyorBotSize(float bodyWidthFraction) =>
            TrayOnBeltFraction * ConveyorWidth * BotOnTrayFraction / (BotSpriteScale * Mathf.Max(0.01f, bodyWidthFraction));

        /// <summary>The world rect a board of the given size covers, centred on the Conveyor.</summary>
        public static Rect BoardExtent(int width, int height)
        {
            var cell = CellSize(width, height);
            var w = width * cell;
            var h = height * cell;
            return new Rect(ConveyorCenter.x - w / 2f, ConveyorCenter.y - h / 2f, w, h);
        }

        /// <summary>
        /// Length of the exit stub a Bot follows past lap end while its linked
        /// group finishes the lap: from the bottom centreline straight down to the
        /// top of the Slot row.
        /// </summary>
        public static float ExitStubLength => ConveyorCenterline.yMin - (SlotRowY + SlotSize / 2f);

        /// <summary>World position of the gate marker: the bottom-left corner of the centreline.</summary>
        public static Vector2 GatePosition => ConveyorCenterline.min;

        /// <summary>Centre of Slot <paramref name="index"/> of <paramref name="count"/>, centred on x = 0.</summary>
        public static Vector2 SlotCenter(int index, int count) =>
            new Vector2((index - (count - 1) / 2f) * SlotPitch, SlotRowY);

        /// <summary>Centre of Queue cell (column, row) for a Queue of <paramref name="columnCount"/> columns.</summary>
        public static Vector2 QueueCellCenter(int column, int row, int columnCount) =>
            new Vector2(
                (column - (columnCount - 1) / 2f) * QueueColumnPitch,
                QueueFrontRowY - row * QueueBotSize * (1f + QueueRowGapFraction));
    }
}
