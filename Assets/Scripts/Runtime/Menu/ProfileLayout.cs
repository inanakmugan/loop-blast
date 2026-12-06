using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>The sizes the Profile dialog is laid out with (UiConfig, Module 47).</summary>
    public readonly struct ProfileSizes
    {
        /// <summary>Creates the sizes.</summary>
        public ProfileSizes(float width, Vector2 padding, float titlePlateDrop, float titlePlateHeight, float gap, float avatarSize, float nameLineHeight,
            Vector2 editButtonSize, float nameGap, int pickerColumns, float pickerAvatarSize, Vector2 pickerGap, float markPadding, float cardLip,
            float statCardHeight)
        {
            Width = width;
            Padding = padding;
            TitlePlateDrop = titlePlateDrop;
            TitlePlateHeight = titlePlateHeight;
            Gap = gap;
            AvatarSize = avatarSize;
            NameLineHeight = nameLineHeight;
            EditButtonSize = editButtonSize;
            NameGap = nameGap;
            PickerColumns = pickerColumns;
            PickerAvatarSize = pickerAvatarSize;
            PickerGap = pickerGap;
            MarkPadding = markPadding;
            CardLip = cardLip;
            StatCardHeight = statCardHeight;
        }

        /// <summary>The dialog's (panel face's) width.</summary>
        public float Width { get; }

        /// <summary>The panel face's padding around the content.</summary>
        public Vector2 Padding { get; }

        /// <summary>The title plate face's centre below the top edge, plus its lip.</summary>
        public float TitlePlateDrop { get; }

        /// <summary>The title plate's face height.</summary>
        public float TitlePlateHeight { get; }

        /// <summary>The one gap between the plate, the parts and the panel's bottom padding (the Module 45 stack gap).</summary>
        public float Gap { get; }

        /// <summary>Face side of the large avatar disc.</summary>
        public float AvatarSize { get; }

        /// <summary>Height of the name's line (its headline size).</summary>
        public float NameLineHeight { get; }

        /// <summary>Face size of the Edit button.</summary>
        public Vector2 EditButtonSize { get; }

        /// <summary>Gap between the name and the Edit button.</summary>
        public float NameGap { get; }

        /// <summary>Avatars per picker row.</summary>
        public int PickerColumns { get; }

        /// <summary>Face side of a picker disc.</summary>
        public float PickerAvatarSize { get; }

        /// <summary>Gaps between picker discs' faces (x across, y down).</summary>
        public Vector2 PickerGap { get; }

        /// <summary>How far the yellow card behind the current avatar reaches beyond its disc's face.</summary>
        public float MarkPadding { get; }

        /// <summary>A card's lip under its face (the stat cards and the yellow mark).</summary>
        public float CardLip { get; }

        /// <summary>Face height of the stat cards.</summary>
        public float StatCardHeight { get; }

        /// <summary>The width inside the panel's padding.</summary>
        public float ContentWidth => Width - 2f * Padding.x;
    }

    /// <summary>
    /// Where the Profile dialog's parts go (Module 47, D82), in dialog-local units around its centre: one Module 45 stack
    /// under the title plate of the large avatar disc (its lip reserved), the name row (the name beside the Edit button,
    /// centred together; the button's drop reserved), the picker grid with room for the yellow mark around any disc, and
    /// the two stat cards side by side (their lip reserved), with the one stack gap between all of them. Pure.
    /// </summary>
    public readonly struct ProfileLayout
    {
        /// <summary>The widest share of a disc face an avatar's margin may take on each side: the picture keeps at least half the face.</summary>
        public const float MaxPictureMargin = 0.25f;

        /// <summary>The parts of the stack, top to bottom.</summary>
        public const int PartCount = 4;

        private const int AvatarPart = 0;
        private const int NamePart = 1;
        private const int PickerPart = 2;
        private const int StatsPart = 3;

        private readonly ProfileSizes sizes;
        private readonly float pickerTop;

        private ProfileLayout(in ProfileSizes sizes, int avatarCount, float discLipFraction)
        {
            this.sizes = sizes;
            var columns = Mathf.Max(1, sizes.PickerColumns);
            Rows = Mathf.Max(1, (avatarCount + columns - 1) / columns);
            var heights = new float[PartCount];
            heights[AvatarPart] = sizes.AvatarSize * (1f + discLipFraction);
            heights[NamePart] = Mathf.Max(sizes.NameLineHeight, DialogLayout.ButtonPart(sizes.EditButtonSize.y));
            heights[PickerPart] = PickerHeight(sizes, Rows);
            heights[StatsPart] = DialogLayout.CardPart(sizes.StatCardHeight, sizes.CardLip);
            var centers = new float[PartCount];
            Height = DialogLayout.Stack(heights, PartCount, sizes.Gap, sizes.TitlePlateDrop, sizes.TitlePlateHeight, sizes.Padding.y, centers);
            AvatarCenter = new Vector2(0f, centers[AvatarPart] + heights[AvatarPart] / 2f - sizes.AvatarSize / 2f);
            NameRowY = DialogLayout.ButtonInStack(centers[NamePart]);
            pickerTop = centers[PickerPart] + heights[PickerPart] / 2f;
            StatCardY = DialogLayout.CardInStack(centers[StatsPart], sizes.CardLip);
            StatCardWidth = (sizes.ContentWidth - sizes.Gap) / 2f;
            var pickerWidth = columns * sizes.PickerAvatarSize + (columns - 1) * sizes.PickerGap.x + 2f * sizes.MarkPadding;
            FitsWidth = pickerWidth <= sizes.ContentWidth && sizes.EditButtonSize.x + sizes.NameGap < sizes.ContentWidth && StatCardWidth > 0f;
        }

        /// <summary>The dialog's height: the plate, every part, the gaps and the bottom padding.</summary>
        public float Height { get; }

        /// <summary>The dialog's size.</summary>
        public Vector2 Size => new Vector2(sizes.Width, Height);

        /// <summary>Picker rows.</summary>
        public int Rows { get; }

        /// <summary>Centre of the large avatar disc's face.</summary>
        public Vector2 AvatarCenter { get; }

        /// <summary>The name row's centre line (the Edit button's face centre).</summary>
        public float NameRowY { get; }

        /// <summary>Centre line of the stat cards' faces.</summary>
        public float StatCardY { get; }

        /// <summary>Width of each stat card's face.</summary>
        public float StatCardWidth { get; }

        /// <summary>Whether the picker with its mark, the name row and the stat cards fit the content width.</summary>
        public bool FitsWidth { get; }

        /// <summary>The most the name may be wide: the content less the Edit button and its gap.</summary>
        public float NameMaxWidth => Mathf.Max(0f, sizes.ContentWidth - sizes.EditButtonSize.x - sizes.NameGap);

        /// <summary>The layout of <paramref name="sizes"/> for <paramref name="avatarCount"/> avatars, the disc's lip at the kit's share.</summary>
        public static ProfileLayout From(in ProfileSizes sizes, int avatarCount) => new ProfileLayout(sizes, avatarCount, UiConfig.AvatarDiscLipFraction);

        /// <summary>
        /// Whether the yellow mark, reaching <see cref="ProfileSizes.MarkPadding"/> beyond a disc's face (and its card lip
        /// below), stays off every neighbour's disc face, the tap area.
        /// </summary>
        public static bool MarkClearsNeighbours(in ProfileSizes sizes) =>
            sizes.MarkPadding < sizes.PickerGap.x && sizes.MarkPadding + sizes.CardLip < sizes.PickerGap.y;

        /// <summary>
        /// The name's centre x and the Edit button's centre x for a name <paramref name="nameWidth"/> wide (at most
        /// <see cref="NameMaxWidth"/>): the name, the gap and the button centred together.
        /// </summary>
        public void NameRow(float nameWidth, out float nameX, out float editX)
        {
            var width = Mathf.Clamp(nameWidth, 0f, NameMaxWidth);
            var total = width + sizes.NameGap + sizes.EditButtonSize.x;
            nameX = -total / 2f + width / 2f;
            editX = total / 2f - sizes.EditButtonSize.x / 2f;
        }

        /// <summary>Centre of picker disc <paramref name="index"/>'s face: row by row, left to right, the grid centred.</summary>
        public Vector2 PickerCenter(int index)
        {
            var columns = Mathf.Max(1, sizes.PickerColumns);
            var column = index % columns;
            var row = index / columns;
            var gridWidth = columns * sizes.PickerAvatarSize + (columns - 1) * sizes.PickerGap.x;
            var x = -gridWidth / 2f + sizes.PickerAvatarSize / 2f + column * (sizes.PickerAvatarSize + sizes.PickerGap.x);
            var y = pickerTop - sizes.MarkPadding - sizes.PickerAvatarSize / 2f - row * (sizes.PickerAvatarSize + sizes.PickerGap.y);
            return new Vector2(x, y);
        }

        /// <summary>The yellow mark's face behind picker disc <paramref name="index"/>: its face and the mark padding around it.</summary>
        public Rect MarkRect(int index)
        {
            var center = PickerCenter(index);
            var side = sizes.PickerAvatarSize + 2f * sizes.MarkPadding;
            return new Rect(center.x - side / 2f, center.y - side / 2f, side, side);
        }

        /// <summary>Centre of stat card <paramref name="index"/> (0 left, 1 right).</summary>
        public Vector2 StatCardCenter(int index) => new Vector2((index == 0 ? -1f : 1f) * (StatCardWidth + sizes.Gap) / 2f, StatCardY);

        /// <summary>
        /// The label's and the number's centre y on a stat card: the two lines, <paramref name="labelLine"/> over
        /// <paramref name="valueLine"/>, centred together on the card's face.
        /// </summary>
        public void StatLines(float labelLine, float valueLine, out float labelY, out float valueY)
        {
            var total = labelLine + valueLine;
            labelY = StatCardY + total / 2f - labelLine / 2f;
            valueY = StatCardY - total / 2f + valueLine / 2f;
        }

        // The picker's part: its rows of discs and gaps, the mark's padding above and below, and the mark's lip.
        private static float PickerHeight(in ProfileSizes sizes, int rows) =>
            rows * sizes.PickerAvatarSize + (rows - 1) * sizes.PickerGap.y + 2f * sizes.MarkPadding + sizes.CardLip;
    }
}
