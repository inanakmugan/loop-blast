using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>The sizes a coin pack's parts are laid out with (Module 42), from <see cref="UiConfig"/>.</summary>
    public readonly struct PackSizes
    {
        /// <summary>Creates the sizes.</summary>
        public PackSizes(float padding, float gap, float tagHeight, float amountHeight, float priceHeight, float rowPriceWidth)
        {
            Padding = padding;
            Gap = gap;
            TagHeight = tagHeight;
            AmountHeight = amountHeight;
            PriceHeight = priceHeight;
            RowPriceWidth = rowPriceWidth;
        }

        /// <summary>Margin inside the card around its parts.</summary>
        public float Padding { get; }

        /// <summary>Gap between two parts.</summary>
        public float Gap { get; }

        /// <summary>Height of the "Popular" or "Best" tag; half of it reaches into a shop card from its top edge.</summary>
        public float TagHeight { get; }

        /// <summary>Height of the amount line.</summary>
        public float AmountHeight { get; }

        /// <summary>Height of the price button's face (its image reaches <see cref="UiLayout.ButtonShadowDrop"/> lower).</summary>
        public float PriceHeight { get; }

        /// <summary>Width of the price button on a coin-pack card row.</summary>
        public float RowPriceWidth { get; }
    }

    /// <summary>Where a coin pack's parts sit in its card, from the card's centre (Module 42).</summary>
    public readonly struct PackParts
    {
        /// <summary>Creates the parts.</summary>
        public PackParts(Rect art, Vector2 amountCenter, float amountWidth, Rect price)
        {
            Art = art;
            AmountCenter = amountCenter;
            AmountWidth = amountWidth;
            Price = price;
        }

        /// <summary>The box the pack's picture is fitted into, its aspect kept.</summary>
        public Rect Art { get; }

        /// <summary>Centre of the coin and amount pair.</summary>
        public Vector2 AmountCenter { get; }

        /// <summary>The room the coin and amount pair has across.</summary>
        public float AmountWidth { get; }

        /// <summary>The price button's face.</summary>
        public Rect Price { get; }

        /// <summary>Whether every part has room.</summary>
        public bool Fits => Art.width > 0f && Art.height > 0f && AmountWidth > 0f && Price.width > 0f;
    }

    /// <summary>Where the coin-pack card's lines and rows sit, from the card's centre (Module 42 follow-up).</summary>
    public readonly struct CoinCardPlaces
    {
        /// <summary>Creates the places.</summary>
        public CoinCardPlaces(float missingY, float firstRowY, float rowPitch, float noteY, bool fits)
        {
            MissingY = missingY;
            FirstRowY = firstRowY;
            RowPitch = rowPitch;
            NoteY = noteY;
            Fits = fits;
        }

        /// <summary>Centre of the "You need N more" line.</summary>
        public float MissingY { get; }

        /// <summary>Centre of the first pack row.</summary>
        public float FirstRowY { get; }

        /// <summary>From one row's centre to the next one's, downward.</summary>
        public float RowPitch { get; }

        /// <summary>Centre of the note line.</summary>
        public float NoteY { get; }

        /// <summary>Whether the rows end above the note line with its gap.</summary>
        public bool Fits { get; }

        /// <summary>Centre of pack row <paramref name="index"/>.</summary>
        public float RowY(int index) => FirstRowY - index * RowPitch;
    }

    /// <summary>
    /// The Shop page and the coin-pack card on the kit (Module 42, D76), pure: the grid of pack cards inside the
    /// frame's face between the title plate and the note line, each card's parts top to bottom (picture, amount, price
    /// button, the tag on its top edge), and a coin-pack card row's parts left to right (picture, amount, price).
    /// </summary>
    public static class ShopLayout
    {
        /// <summary>
        /// The area the pack cards share on a page of <paramref name="pageSize"/>: across the face less
        /// <paramref name="margin"/> on both sides, from <paramref name="gap"/> under the title plate down to
        /// <paramref name="gap"/> above the note line, which sits <paramref name="gap"/> above the face's bottom.
        /// </summary>
        public static Rect GridArea(Vector2 pageSize, Vector2 frameInset, float titlePlateDrop, float titlePlateHeight, float noteHeight, float gap,
            float margin)
        {
            var face = DialogLayout.FaceRect(pageSize, frameInset);
            var top = DialogLayout.TitlePlateCenter(pageSize, titlePlateDrop).y - titlePlateHeight / 2f - gap;
            var bottom = face.yMin + gap + noteHeight + gap;
            return Rect.MinMaxRect(face.xMin + margin, bottom, face.xMax - margin, top);
        }

        /// <summary>Centre of the note line under the grid (see <see cref="GridArea"/>).</summary>
        public static Vector2 NoteCenter(Vector2 pageSize, Vector2 frameInset, float noteHeight, float gap) =>
            new Vector2(0f, DialogLayout.FaceRect(pageSize, frameInset).yMin + gap + noteHeight / 2f);

        /// <summary>Rows the grid needs for <paramref name="count"/> cards in <paramref name="columns"/> columns.</summary>
        public static int RowsFor(int count, int columns) => columns < 1 ? 0 : (count + columns - 1) / columns;

        /// <summary>
        /// Cell <paramref name="index"/> of <paramref name="area"/> split into <paramref name="columns"/> x
        /// <paramref name="rows"/> equal cells, <paramref name="columnGap"/> apart across and <paramref name="rowGap"/>
        /// apart down (the row gap leaves room for a tag on a card's top edge), filled left to right, top row first.
        /// </summary>
        public static Rect Cell(Rect area, int index, int columns, int rows, float columnGap, float rowGap)
        {
            var width = (area.width - (columns - 1) * columnGap) / columns;
            var height = (area.height - (rows - 1) * rowGap) / rows;
            var column = index % columns;
            var row = index / columns;
            return new Rect(area.xMin + column * (width + columnGap), area.yMax - height - row * (height + rowGap), width, height);
        }

        /// <summary>
        /// Whether a tag of <paramref name="tagHeight"/> centred on a card's top edge stays clear of whatever is
        /// <paramref name="gap"/> above that edge: its upper half must be shorter than the gap.
        /// </summary>
        public static bool TagClears(float gap, float tagHeight) => gap > tagHeight / 2f;

        /// <summary>
        /// The coin-pack card's stack (Module 42 follow-up), top to bottom: the missing line <paramref name="stackGap"/>
        /// under the title plate, then <paramref name="rowCount"/> rows of <paramref name="rowHeight"/> with
        /// <paramref name="rowGap"/> above each (room for a tag on a row's top edge), and the note line placed as on the
        /// Shop page (<see cref="NoteCenter"/>). Fits when the last row ends at least <paramref name="noteGap"/> above
        /// the note line.
        /// </summary>
        public static CoinCardPlaces CoinCardStack(Vector2 cardSize, Vector2 frameInset, float titlePlateDrop, float titlePlateHeight, float stackGap,
            float missingHeight, float rowHeight, float rowGap, int rowCount, float noteHeight, float noteGap)
        {
            var plateBottom = DialogLayout.TitlePlateCenter(cardSize, titlePlateDrop).y - titlePlateHeight / 2f;
            var missingY = plateBottom - stackGap - missingHeight / 2f;
            var firstRowY = missingY - missingHeight / 2f - rowGap - rowHeight / 2f;
            var rowPitch = rowHeight + rowGap;
            var noteY = NoteCenter(cardSize, frameInset, noteHeight, noteGap).y;
            var lastRowBottom = firstRowY - (rowCount - 1) * rowPitch - rowHeight / 2f;
            var fits = lastRowBottom >= noteY + noteHeight / 2f + noteGap;
            return new CoinCardPlaces(missingY, firstRowY, rowPitch, noteY, fits);
        }

        /// <summary>
        /// A shop card's parts top to bottom: the picture, the amount, the price button on the bottom padding. The top
        /// keeps clear of the tag's lower half.
        /// </summary>
        public static PackParts CardParts(Vector2 cardSize, in PackSizes sizes)
        {
            var left = -cardSize.x / 2f + sizes.Padding;
            var width = cardSize.x - 2f * sizes.Padding;
            var top = cardSize.y / 2f - Mathf.Max(sizes.Padding, sizes.TagHeight / 2f);
            var bottom = -cardSize.y / 2f + sizes.Padding;
            var pricePart = DialogLayout.ButtonPart(sizes.PriceHeight);
            var priceCenter = DialogLayout.ButtonInStack(bottom + pricePart / 2f);
            var price = new Rect(left, priceCenter - sizes.PriceHeight / 2f, width, sizes.PriceHeight);
            var amountY = bottom + pricePart + sizes.Gap + sizes.AmountHeight / 2f;
            var artBottom = amountY + sizes.AmountHeight / 2f + sizes.Gap;
            var art = Rect.MinMaxRect(left, artBottom, left + width, Mathf.Max(artBottom, top));
            return new PackParts(art, new Vector2(0f, amountY), width, price);
        }

        /// <summary>
        /// A coin-pack card row's parts left to right: a square picture box as tall as the row's inside, the amount, and
        /// the price button at the right, its image (face and shadow) centred on the row.
        /// </summary>
        public static PackParts RowParts(Vector2 rowSize, in PackSizes sizes)
        {
            var left = -rowSize.x / 2f + sizes.Padding;
            var right = rowSize.x / 2f - sizes.Padding;
            var side = rowSize.y - 2f * sizes.Padding;
            var art = new Rect(left, -side / 2f, side, side);
            var priceCenter = DialogLayout.ButtonInStack(0f);
            var price = new Rect(right - sizes.RowPriceWidth, priceCenter - sizes.PriceHeight / 2f, sizes.RowPriceWidth, sizes.PriceHeight);
            var amountLeft = art.xMax + sizes.Gap;
            var amountRight = price.xMin - sizes.Gap;
            return new PackParts(art, new Vector2((amountLeft + amountRight) / 2f, 0f), amountRight - amountLeft, price);
        }

        /// <summary>Centre of a shop card's tag: on the middle of its top edge.</summary>
        public static Vector2 TagCenter(Vector2 cardSize) => new Vector2(0f, cardSize.y / 2f);

        /// <summary>The uniform scale that fits a picture of <paramref name="natural"/> size into <paramref name="box"/> at <paramref name="fill"/>.</summary>
        public static float ArtScale(Vector2 natural, Vector2 box, float fill) => fill * Mathf.Min(box.x / natural.x, box.y / natural.y);
    }
}
