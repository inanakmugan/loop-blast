using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>The sizes the "Your name" dialog is laid out with (UiConfig, Module 47 third follow-up).</summary>
    public readonly struct NameEditSizes
    {
        /// <summary>Creates the sizes.</summary>
        public NameEditSizes(float width, Vector2 padding, float titlePlateDrop, float titlePlateHeight, float gap, float fieldHeight, float cardLip,
            Vector2 buttonSize, float buttonGap)
        {
            Width = width;
            Padding = padding;
            TitlePlateDrop = titlePlateDrop;
            TitlePlateHeight = titlePlateHeight;
            Gap = gap;
            FieldHeight = fieldHeight;
            CardLip = cardLip;
            ButtonSize = buttonSize;
            ButtonGap = buttonGap;
        }

        /// <summary>The dialog's (panel face's) width.</summary>
        public float Width { get; }

        /// <summary>The panel face's padding around the content.</summary>
        public Vector2 Padding { get; }

        /// <summary>The title plate face's centre below the top edge, plus its lip.</summary>
        public float TitlePlateDrop { get; }

        /// <summary>The title plate's face height.</summary>
        public float TitlePlateHeight { get; }

        /// <summary>The one stack gap.</summary>
        public float Gap { get; }

        /// <summary>Face height of the name card.</summary>
        public float FieldHeight { get; }

        /// <summary>The card's lip under its face.</summary>
        public float CardLip { get; }

        /// <summary>Face size of Save and Cancel.</summary>
        public Vector2 ButtonSize { get; }

        /// <summary>Gap between Cancel and Save.</summary>
        public float ButtonGap { get; }

        /// <summary>The width inside the panel's padding.</summary>
        public float ContentWidth => Width - 2f * Padding.x;
    }

    /// <summary>
    /// Where the "Your name" dialog's parts go (Module 47 third follow-up), in dialog-local units around its centre: one
    /// Module 45 stack under the title plate of the name card (across the content, its lip reserved) and the button row
    /// (its drop reserved), with the one stack gap between them and above the bottom padding. Cancel sits left, Save right,
    /// one gap apart, centred together, as the other two-button dialogs. Pure.
    /// </summary>
    public readonly struct NameEditLayout
    {
        private const int PartCount = 2;

        private NameEditLayout(in NameEditSizes sizes)
        {
            Sizes = sizes;
            var heights = new[] { DialogLayout.CardPart(sizes.FieldHeight, sizes.CardLip), DialogLayout.ButtonPart(sizes.ButtonSize.y) };
            var centers = new float[PartCount];
            Height = DialogLayout.Stack(heights, PartCount, sizes.Gap, sizes.TitlePlateDrop, sizes.TitlePlateHeight, sizes.Padding.y, centers);
            var fieldY = DialogLayout.CardInStack(centers[0], sizes.CardLip);
            FieldRect = new Rect(-sizes.ContentWidth / 2f, fieldY - sizes.FieldHeight / 2f, sizes.ContentWidth, sizes.FieldHeight);
            ButtonsY = DialogLayout.ButtonInStack(centers[1]);
            var half = (sizes.ButtonSize.x + sizes.ButtonGap) / 2f;
            CancelX = -half;
            SaveX = half;
            FitsWidth = 2f * sizes.ButtonSize.x + sizes.ButtonGap <= sizes.ContentWidth && sizes.ContentWidth > 0f;
        }

        /// <summary>The sizes laid out.</summary>
        public NameEditSizes Sizes { get; }

        /// <summary>The dialog's height.</summary>
        public float Height { get; }

        /// <summary>The dialog's size.</summary>
        public Vector2 Size => new Vector2(Sizes.Width, Height);

        /// <summary>The name card's face.</summary>
        public Rect FieldRect { get; }

        /// <summary>Centre line of the buttons' faces.</summary>
        public float ButtonsY { get; }

        /// <summary>Centre x of Cancel.</summary>
        public float CancelX { get; }

        /// <summary>Centre x of Save.</summary>
        public float SaveX { get; }

        /// <summary>Whether both buttons and their gap fit the content width.</summary>
        public bool FitsWidth { get; }

        /// <summary>The layout of <paramref name="sizes"/>.</summary>
        public static NameEditLayout From(in NameEditSizes sizes) => new NameEditLayout(sizes);

        /// <summary>
        /// Centre x of the caret after a name <paramref name="textWidth"/> wide, centred on the card: half the name, the
        /// <paramref name="gap"/> and half the caret right of the card's centre, kept inside the card's
        /// <paramref name="padding"/>.
        /// </summary>
        public float CaretX(float textWidth, float gap, float caretWidth, float padding) =>
            Mathf.Min(FieldRect.center.x + textWidth / 2f + gap + caretWidth / 2f, FieldRect.xMax - padding - caretWidth / 2f);

        /// <summary>The widest the name may be drawn: the card less its padding on both sides, the gap and the caret.</summary>
        public float TextMaxWidth(float gap, float caretWidth, float padding) => Mathf.Max(0f, FieldRect.width - 2f * padding - 2f * (gap + caretWidth));
    }
}
