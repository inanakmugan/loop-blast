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

        /// <summary>Centre of the Conveyor's outer rect.</summary>
        public static readonly Vector2 ConveyorCenter = new Vector2(0f, 3.5f);

        /// <summary>Side length of the Conveyor's outer rect (it is square).</summary>
        public const float ConveyorOuterSize = 17f;

        /// <summary>Thickness of the Conveyor band; Bots ride its centreline.</summary>
        public const float ConveyorWidth = 1.4f;

        /// <summary>Side length of the square the Board is fitted into, centred on <see cref="ConveyorCenter"/>.</summary>
        public const float BoardInnerSize = 13.6f;

        /// <summary>Cube square size as a fraction of the cell size.</summary>
        public const float CubeCellFraction = 0.9f;

        /// <summary>Board Element fill as a share of its palette color, so it reads a little darker than its Cubes.</summary>
        public const float ElementColorDarken = 0.8f;

        /// <summary>Font size of a Board Element's hit count, per board cell.</summary>
        public const float ElementFontSizePerUnit = 4f;

        /// <summary>Font size of the "?" on a hidden Surprise Cube, per board cell (D39 placeholder).</summary>
        public const float SurpriseMarkFontSizePerUnit = 5f;

        /// <summary>A hidden Surprise Cube's placeholder fill until SurpriseRevealed (D39).</summary>
        public static readonly Color SurpriseHiddenColor = new Color32(0x9A, 0x9A, 0xA2, 0xFF);

        /// <summary>A Wall's placeholder fill: dark grey, never hidden (D39).</summary>
        public static readonly Color WallColor = new Color32(0x3A, 0x3A, 0x40, 0xFF);

        /// <summary>An unbroken Ice Block's fill: opaque light blue, hiding the Cubes under it (D42, placeholder).</summary>
        public static readonly Color IceColor = new Color32(0xBF, 0xE6, 0xF5, 0xFF);

        /// <summary>The colour a breaking Ice Block flashes to before it fades out (IceBroken).</summary>
        public static readonly Color IceShatterColor = Color.white;

        /// <summary>Seconds a broken Ice Block takes to fade out after IceBroken; its Cubes show at once.</summary>
        public const float IceShatterSeconds = 0.25f;

        /// <summary>A Door's housing square as a share of its palette color, darker than its bar (D37).</summary>
        public const float DoorHousingDarken = 0.55f;

        /// <summary>Seconds a Door's bar takes to shrink to its new length after DoorRetracted.</summary>
        public const float DoorRetractSeconds = 0.15f;

        /// <summary>A Snake's nest block as a share of its palette color, darker than its body (D44).</summary>
        public const float SnakeNestDarken = 0.55f;

        /// <summary>Seconds a Snake's head marker takes to move to the new head after SnakeRetracted.</summary>
        public const float SnakeRetractSeconds = 0.1f;

        /// <summary>Size of a Snake's head marker as a share of a board cell.</summary>
        public const float SnakeHeadMarkFraction = 0.4f;

        /// <summary>A Snake's head marker colour, readable on every palette colour (placeholder art).</summary>
        public static readonly Color SnakeHeadMarkColor = new Color32(0x1A, 0x1A, 0x1E, 0xFF);

        /// <summary>A Pipe's border as a share of its palette color, darker than its fill (D38).</summary>
        public const float PipeBorderDarken = 0.55f;

        /// <summary>Thickness of a Pipe's darker border, in board cells.</summary>
        public const float PipeBorderCells = 0.25f;

        /// <summary>Seconds a refilled Cube takes to fly from its Pipe's centre to its Cell after CubeRefilled.</summary>
        public const float PipeRefillFlightSeconds = 0.2f;

        /// <summary>Size of the flying refill Cube as a share of a Cube on the Board.</summary>
        public const float PipeFlightCubeScale = 0.6f;

        /// <summary>Seconds a Pipe takes to fade from the flash colour to its new stage Colour after PipeStageChanged (D47).</summary>
        public const float PipeStageFlashSeconds = 0.2f;

        /// <summary>The colour a Pipe flashes to when it moves to a stage of another Colour (D47).</summary>
        public static readonly Color PipeStageFlashColor = Color.white;

        /// <summary>Destroyed-cube flash size as a fraction of the cell size.</summary>
        public const float FlashCellFraction = 1f;

        /// <summary>Conveyor Bot size in board cells.</summary>
        public const float BotCells = 1.4f;

        /// <summary>Side length of the gate marker at the Conveyor's bottom-left corner.</summary>
        public const float GateMarkerSize = 0.6f;

        /// <summary>Offset of the tray counter text from the gate marker.</summary>
        public static readonly Vector2 TrayCounterOffset = new Vector2(0f, -1.3f);

        /// <summary>Vertical centre of the Slot row.</summary>
        public const float SlotRowY = -7f;

        /// <summary>Side length of one Slot frame.</summary>
        public const float SlotSize = 2f;

        /// <summary>Distance between Slot centres.</summary>
        public const float SlotPitch = 2.5f;

        /// <summary>Vertical centre of the Queue's front row.</summary>
        public const float QueueFrontRowY = -9.9f;

        /// <summary>
        /// Distance between Queue column centres; equal to <see cref="SlotPitch"/>
        /// so a 5-column Queue lines up under the 5 Slots. Six columns of
        /// <see cref="QueueBotSize"/> span 14.3 units, inside the 18-unit width.
        /// </summary>
        public const float QueueColumnPitch = SlotPitch;

        /// <summary>Fixed Queue Bot size, independent of the board's cell size.</summary>
        public const float QueueBotSize = 1.8f;

        /// <summary>Gap between Queue rows as a fraction of <see cref="QueueBotSize"/>.</summary>
        public const float QueueRowGapFraction = 0.15f;

        /// <summary>Thickness of a link bar between linked Queue Bots.</summary>
        public const float LinkBarThickness = 0.25f;

        /// <summary>Position of the "Level N" label.</summary>
        public static readonly Vector2 LevelLabelPosition = new Vector2(0f, 14.6f);

        /// <summary>Position of the phase label ("FINALE").</summary>
        public static readonly Vector2 PhaseLabelPosition = new Vector2(0f, 13.3f);

        /// <summary>Position of the overlay title.</summary>
        public static readonly Vector2 OverlayTitlePosition = new Vector2(0f, 2f);

        /// <summary>Position of the overlay button.</summary>
        public static readonly Vector2 OverlayButtonPosition = new Vector2(0f, -1.5f);

        /// <summary>Size of the overlay button.</summary>
        public static readonly Vector2 OverlayButtonSize = new Vector2(6f, 2f);

        /// <summary>Font size of the level label.</summary>
        public const float LevelLabelFontSize = 10f;

        /// <summary>Font size of the phase label.</summary>
        public const float PhaseLabelFontSize = 8f;

        /// <summary>Font size of the tray counter.</summary>
        public const float TrayCounterFontSize = 6f;

        /// <summary>Font size of a Bot's number, per world unit of Bot size.</summary>
        public const float BotFontSizePerUnit = 5f;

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
        public static readonly Color BackgroundColor = new Color32(0x2B, 0x2F, 0x4A, 0xFF);

        /// <summary>Conveyor band.</summary>
        public static readonly Color ConveyorColor = new Color32(0x8C, 0x93, 0xB0, 0xFF);

        /// <summary>Gate marker.</summary>
        public static readonly Color GateColor = Color.white;

        /// <summary>Destroyed-cube flash.</summary>
        public static readonly Color FlashColor = Color.white;

        /// <summary>Body of a hidden ("?") Bot.</summary>
        public static readonly Color HiddenBotColor = new Color32(0x7A, 0x7A, 0x8A, 0xFF);

        /// <summary>Slot frame.</summary>
        public static readonly Color SlotColor = new Color32(0x3A, 0x3F, 0x5E, 0xFF);

        /// <summary>Slot frame while the Slots-full warning is active.</summary>
        public static readonly Color SlotWarningColor = new Color32(0xFF, 0x4D, 0x4D, 0xFF);

        /// <summary>Link bar between linked Queue Bots.</summary>
        public static readonly Color LinkBarColor = new Color32(0xE0, 0xE0, 0xE8, 0xFF);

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

        /// <summary>Alpha of Queue rows behind the front row.</summary>
        public const float QueueBackRowAlpha = 0.45f;

        /// <summary>
        /// Queue rows whose centre is below this are hidden outside Hand mode, so the
        /// Queue stops above the booster bar (front row and one behind it show).
        /// </summary>
        public const float NormalQueueBottomY = -13f;

        /// <summary>Vertical centre of the booster bar under the Queue.</summary>
        public const float BoosterBarY = -14.4f;

        /// <summary>Side length of one booster button.</summary>
        public const float BoosterButtonSize = 1.8f;

        /// <summary>Distance between booster button centres.</summary>
        public const float BoosterButtonPitch = 3.4f;

        /// <summary>Font size of the letter on a booster button.</summary>
        public const float BoosterLetterFontSize = 8f;

        /// <summary>Font size of the booster name under its button.</summary>
        public const float BoosterNameFontSize = 3.5f;

        /// <summary>Font size of the booster count badge.</summary>
        public const float BoosterCountFontSize = 4.5f;

        /// <summary>Offset of the booster name from its button centre.</summary>
        public static readonly Vector2 BoosterNameOffset = new Vector2(0f, -1.3f);

        /// <summary>Offset of the count badge from its button centre (top-right corner).</summary>
        public static readonly Vector2 BoosterCountOffset = new Vector2(0.8f, 0.8f);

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

        /// <summary>Seconds the Super Shooter sweep takes from the left board edge to the right.</summary>
        public const float SuperSweepSeconds = 2f;

        /// <summary>Seconds a Shooter removed by Super Shooter flashes before it disappears.</summary>
        public const float RemovedFlashSeconds = 0.3f;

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

        /// <summary>Booster button fill.</summary>
        public static readonly Color BoosterButtonColor = new Color32(0x5B, 0x6C, 0xD9, 0xFF);

        /// <summary>Dim behind the grown Queue area in Hand mode.</summary>
        public static readonly Color HandPanelColor = new Color(0.08f, 0.09f, 0.15f, 0.92f);

        /// <summary>Pulsing outline of a pickable entry in Hand mode.</summary>
        public static readonly Color HandOutlineColor = Color.white;

        /// <summary>Close button fill on a mode banner.</summary>
        public static readonly Color CloseButtonColor = new Color32(0xD9, 0x4F, 0x4F, 0xFF);

        /// <summary>The placeholder Super Shooter Bot.</summary>
        public static readonly Color SuperShooterBotColor = new Color32(0xFF, 0xC8, 0x3D, 0xFF);

        /// <summary>A Shooter removed by Super Shooter, during its flash.</summary>
        public static readonly Color RemovedFlashColor = Color.white;

        /// <summary>The placeholder Key on the Board and in flight (Module 12).</summary>
        public static readonly Color KeyColor = new Color32(0xF2, 0xC0, 0x26, 0xFF);

        /// <summary>A Locked Queue Bot: padlock placeholder, Color and Ammo hidden.</summary>
        public static readonly Color LockedBotColor = new Color32(0x8A, 0x6A, 0x3A, 0xFF);

        /// <summary>A Queue Bot whose Lock just opened, during its flash.</summary>
        public static readonly Color LockOpenFlashColor = new Color32(0xFF, 0xE8, 0x80, 0xFF);

        /// <summary>
        /// The sleeve (pocket) a Shooter Tube's Shooters come out of, drawn in front of the shown Bot
        /// (Module 18); clearly lighter than <see cref="BackgroundColor"/>.
        /// </summary>
        public static readonly Color TubeSleeveColor = new Color32(0x5C, 0x66, 0x96, 0xFF);

        /// <summary>The thin lighter line along the sleeve's top edge, the pocket mouth.</summary>
        public static readonly Color TubeSleeveRimColor = new Color32(0xAE, 0xB8, 0xE8, 0xFF);

        /// <summary>
        /// Sleeve height as a fraction of <see cref="QueueBotSize"/>, from the Bot's bottom edge up. At 0.4 its
        /// bottom is the Bot's, so it stays inside the cell and clear of the next row (gap 0.27 units).
        /// </summary>
        public const float TubeSleeveHeightFraction = 0.4f;

        /// <summary>Sleeve width as a fraction of <see cref="QueueBotSize"/>; a little wider than the Bot on both sides.</summary>
        public const float TubeSleeveWidthFraction = 1.12f;

        /// <summary>Height of the rim line at the sleeve's top edge, as a fraction of <see cref="QueueBotSize"/>.</summary>
        public const float TubeSleeveRimFraction = 0.035f;

        /// <summary>Height of the next-colour strip under the rim, as a fraction of <see cref="QueueBotSize"/>.</summary>
        public const float TubeStripFraction = 0.08f;

        /// <summary>Font size of the "x{n}" count on the sleeve, as a fraction of a Bot's Ammo font at the full cell size.</summary>
        public const float TubeCountFontFraction = 0.45f;

        /// <summary>
        /// Upward offset of a Tube Shooter's Ammo label from the Bot centre, as a fraction of
        /// <see cref="QueueBotSize"/>, so the digits sit in the part above the sleeve.
        /// </summary>
        public const float TubeShownLabelOffsetFraction = 0.2f;

        /// <summary>Seconds the next Shooter of a Tube takes to slide up out of the sleeve (TubeAdvanced).</summary>
        public const float TubeSlideSeconds = 0.2f;

        /// <summary>How far below its place the sliding Shooter starts, as a fraction of <see cref="QueueBotSize"/>.</summary>
        public const float TubeSlideStartFraction = 0.5f;

        /// <summary>Seconds the sleeve, count and strip take to fade out once the last Shooter is out.</summary>
        public const float TubeFadeSeconds = 0.15f;

        /// <summary>Seconds of the flash when a Lock opens.</summary>
        public const float LockOpenFlashSeconds = 0.25f;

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

        /// <summary>Label on a Key sprite.</summary>
        public const string KeyLabel = "K";

        /// <summary>Label on a Locked Queue Bot (padlock placeholder).</summary>
        public const string LockedLabel = "L";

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
        public static readonly Vector2 LevelsButtonPosition = new Vector2(-7.2f, 14.6f);

        /// <summary>Size of the "Levels" button.</summary>
        public static readonly Vector2 LevelsButtonSize = new Vector2(2.8f, 1.2f);

        /// <summary>Font size of the "Levels" button label.</summary>
        public const float LevelsButtonFontSize = 4.5f;

        /// <summary>"Levels" button fill.</summary>
        public static readonly Color LevelsButtonColor = new Color32(0x5B, 0x6C, 0xD9, 0xFF);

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
            /// <summary>Conveyor band.</summary>
            public const int Conveyor = 5;

            /// <summary>Gate marker, above the band.</summary>
            public const int Gate = 6;

            /// <summary>Cubes and Board Elements.</summary>
            public const int Board = 10;

            /// <summary>A Door's housing square, above its bar.</summary>
            public const int DoorHousing = 11;

            /// <summary>A Pipe's fill, above its darker border square.</summary>
            public const int PipeFill = 11;

            /// <summary>An Ice Block, above the Cubes it covers and shows again while it fades; shares DoorHousing's order, never on the same Cell as an element.</summary>
            public const int Ice = 11;

            /// <summary>A Snake's nest block, above its body; shares DoorHousing's order, never on the same Cell.</summary>
            public const int SnakeNest = 11;

            /// <summary>A Snake's head marker, above its body; shares ElementText's order, never on the same Cell as a number.</summary>
            public const int SnakeHead = 12;

            /// <summary>Board Element hit counts, above the element and a Door's housing, below the flash.</summary>
            public const int ElementText = 12;

            /// <summary>The "?" on a hidden Surprise Cube; shares ElementText's order, never on the same Cell.</summary>
            public const int SurpriseMark = 12;

            /// <summary>A refilled Cube flying from its Pipe, above Cubes, elements and their numbers.</summary>
            public const int RefillFlight = 13;

            /// <summary>Destroyed-cube flash.</summary>
            public const int Flash = 15;

            /// <summary>Slot frames.</summary>
            public const int Slots = 18;

            /// <summary>Link bars, under the Queue Bots they join.</summary>
            public const int LinkBar = 19;

            /// <summary>Bots on the Conveyor, in Slots and in the Queue.</summary>
            public const int Bots = 20;

            /// <summary>Bot numbers, above the Bot body.</summary>
            public const int BotText = 21;

            /// <summary>Shooter Tube sleeves, in front of the shown Bot and its number (Module 18).</summary>
            public const int TubeSleeve = 22;

            /// <summary>A sleeve's rim line, next-colour strip and count, on the sleeve.</summary>
            public const int TubeSleeveDetail = 23;

            /// <summary>Keys on the Board and in flight, above Bots and Tube sleeves so a landing Key shows over its Lock.</summary>
            public const int Keys = 24;

            /// <summary>The Key label.</summary>
            public const int KeyText = 25;

            /// <summary>HUD text.</summary>
            public const int Hud = 30;

            /// <summary>Booster buttons.</summary>
            public const int BoosterBar = 31;

            /// <summary>Booster letters, names and counts.</summary>
            public const int BoosterBarText = 32;

            /// <summary>The grown Queue area's dim in Hand mode, over the Slots and Conveyor Bots.</summary>
            public const int HandPanel = 40;

            /// <summary>Pulsing outlines and link bars in Hand mode.</summary>
            public const int HandOutline = 41;

            /// <summary>Queue Bots in Hand mode, above the panel.</summary>
            public const int HandBots = 42;

            /// <summary>Queue Bot numbers in Hand mode.</summary>
            public const int HandBotText = 43;

            /// <summary>Shooter Tube sleeves in Hand mode, in front of the shown Bot, its outline and its number.</summary>
            public const int HandTubeSleeve = 44;

            /// <summary>A sleeve's rim line, next-colour strip and count in Hand mode.</summary>
            public const int HandTubeSleeveDetail = 45;

            /// <summary>Mode banners and their close buttons, above the Hand-mode Queue that scrolls under them.</summary>
            public const int Banner = 46;

            /// <summary>Banner and close-button text.</summary>
            public const int BannerText = 47;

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
