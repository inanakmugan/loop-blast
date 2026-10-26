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

        /// <summary>Sorting orders; higher draws on top.</summary>
        public static class Sorting
        {
            /// <summary>Conveyor band.</summary>
            public const int Conveyor = 5;

            /// <summary>Gate marker, above the band.</summary>
            public const int Gate = 6;

            /// <summary>Cubes.</summary>
            public const int Board = 10;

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

            /// <summary>HUD text.</summary>
            public const int Hud = 30;

            /// <summary>Overlay dim.</summary>
            public const int Overlay = 100;

            /// <summary>Overlay title and button.</summary>
            public const int OverlayContent = 101;

            /// <summary>Overlay button label.</summary>
            public const int OverlayText = 102;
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
