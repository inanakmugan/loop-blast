using System.Collections.Generic;
using LoopBlast.Meta;
using LoopBlast.UI;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The intro card of a level start (Module 35, D69): a New Feature card ("New
    /// feature", the name, a small picture built from the game's own sprites and
    /// one line) or a booster intro card ("New booster", the booster's icon, its
    /// name, one line and "1 free" when an entry was taken). One tap anywhere
    /// closes it. The picture's parts are pooled (UiConfig featurePictureCapacity)
    /// and built with the card, once per Game scene; a card only re-sprites,
    /// re-tints and moves them.
    /// Pieces the game draws from code are drawn by the game's own code, not by a
    /// look-alike sprite: a LinkBar part is a <see cref="LinkConnectorView"/> as in
    /// the Queue, a TubePocket part is the Queue's Tube pocket and label
    /// (<see cref="QueueView.PlaceTubeSleeve"/>), both in Queue units under a root
    /// scaled to the card's Bots; a Snake part is a <see cref="SnakeView"/> as on
    /// the Board. Every other part is a game sprite (<see cref="SpriteOf"/>).
    /// Module 41 review fixes: the card sizes itself to its content (title, art card, line, "1 free", "Got it") with
    /// one even gap (<see cref="DialogLayout.Stack"/>); the title is larger, in the display font; a green "Got it"
    /// button replaces "Tap to continue" (a press anywhere still closes the card); the art is scaled as one picture to
    /// fill its box up to UiConfig introArtFill, keeping its aspect ratio (<see cref="DialogLayout.ArtFit"/>).
    /// </summary>
    public sealed class IntroCardView : DialogView
    {
        // The stack's parts, top to bottom.
        private const int TitleIndex = 0;
        private const int PictureIndex = 1;
        private const int LineIndex = 2;
        private const int PartCount = 5;

        // A part's text against its size: the number font size per world unit of part.
        private const float PartFontPerUnit = 2.4f;

        // The picture's stacking over the card's inner panel (offsets from the dialog's base order, below
        // LevelBackdropOver), in the play order: link and Tube pocket and Snake shadow and nest under the Bots,
        // the Tube label over them.
        private const int UnderRimLayer = 2;
        private const int UnderFillLayer = 3;
        private const int UnderTopLayer = 4;
        private const int PartLayer = 5;
        private const int PartTextLayer = 6;
        private const int LabelFillLayer = 7;
        private const int LabelTextLayer = 8;

        // The Door's housing lies under its bar, as on the Board (Module 54). Links, Tubes and Snakes use this layer on
        // other cards only.
        private const int DoorHousingLayer = UnderTopLayer;

        // Snake parts use the Board's look: shadow, nest, body strip, head.
        private const int SnakeShadowLayer = UnderRimLayer;
        private const int SnakeNestLayer = UnderFillLayer;
        private const int SnakeBodyLayer = UnderTopLayer;
        private const int SnakeHeadLayer = PartLayer;

        private readonly TextMeshPro cardName;
        private readonly TextMeshPro line;
        private readonly TextMeshPro free;
        private readonly UiButton gotIt;
        private readonly UiCard pictureCard;
        private readonly Transform picture;
        private readonly float[] partHeights = new float[PartCount];
        private readonly float[] partCenters = new float[PartCount];
        private readonly float lineWidth;
        private readonly SpriteRenderer icon;
        private readonly SpriteRenderer[] parts;
        private readonly TextMeshPro[] partTexts;
        private readonly Transform[] queueRoots;
        private readonly LinkConnectorView[] links;
        private readonly TubeSleeve[] sleeves;
        private readonly SnakeView snake;
        private readonly List<Vector2> snakePath = new List<Vector2>();
        private readonly UiButton[] dialogButtons;
        private Rect artBounds;
        private bool hasArtBounds;

        /// <summary>Creates the hidden card under <paramref name="parent"/>, sorted from <paramref name="baseOrder"/>.</summary>
        public IntroCardView(Transform parent, SpriteLibrary sprites, UiConfig config, EffectsConfig effects, int baseOrder)
            : base(parent, "IntroCard", sprites, config, config.FeatureCardSize, string.Empty, baseOrder)
        {
            if (effects == null)
            {
                throw new System.ArgumentNullException(nameof(effects));
            }

            SetCloseVisible(false);

            // Module 41 (D75): the picture on a card, the name and "1 free" in the display font. Places are set on
            // Configure, when the card knows its content.
            cardName = Headline("Name", Vector2.zero, config.IntroTitleFontSize);
            pictureCard = Card("PictureCard", 0f, CardWidth, config.FeaturePictureBox + 2f * config.CardPadding);
            line = Line("Line", 0f, config.PanelLineFontSize);
            line.textWrappingMode = TextWrappingModes.Normal;
            lineWidth = config.FeatureCardSize.x - 2f * UiLayout.DialogButtonInset;
            line.rectTransform.sizeDelta = new Vector2(lineWidth, Layout.TextBoxHeight);
            // Module 45 (D80): the line and "1 free" white on the panel (green read poorly on the blue panel).
            free = Line("Free", 0f, config.PanelLineFontSize);
            gotIt = Button("GotIt", config.DialogButtonSize, IntroCard.GotItLabel, UiButtonKind.Main);
            dialogButtons = new[] { gotIt };

            // Every part of the art under one root, scaled and centred as one picture.
            picture = new GameObject("Picture").transform;
            picture.SetParent(Root, false);
            icon = sprites.MakeSprite(picture, "BoosterIcon", sprites.Art.BoosterAddTray, Color.white, baseOrder + PartLayer);
            icon.gameObject.SetActive(false);

            var capacity = config.FeaturePictureCapacity;
            parts = new SpriteRenderer[capacity];
            partTexts = new TextMeshPro[capacity];
            queueRoots = new Transform[capacity];
            links = new LinkConnectorView[capacity];
            sleeves = new TubeSleeve[capacity];
            for (var i = 0; i < capacity; i++)
            {
                parts[i] = sprites.MakeSprite(picture, "Part" + i, sprites.Square, Color.white, baseOrder + PartLayer);
                parts[i].gameObject.SetActive(false);
                partTexts[i] = sprites.MakeNumberText(picture, "PartText" + i, UiLayout.DialogBodyFontSize, baseOrder + PartTextLayer);
                partTexts[i].gameObject.SetActive(false);
                queueRoots[i] = new GameObject("QueueUnits" + i).transform;
                queueRoots[i].SetParent(picture, false);
                links[i] = new LinkConnectorView(queueRoots[i], "Link" + i, sprites, effects);
                sleeves[i] = new TubeSleeve(queueRoots[i], i, sprites, baseOrder);
            }

            snake = new SnakeView(picture, effects, this, sprites);
            snake.SetSortingOrders(baseOrder + SnakeShadowLayer, baseOrder + SnakeNestLayer, baseOrder + SnakeBodyLayer, baseOrder + SnakeHeadLayer);
        }

        /// <summary>Test hook: picture parts drawn now (sprites, links, Tube pockets and Snakes).</summary>
        internal int PartsShown { get; private set; }

        /// <summary>
        /// Shows <paramref name="card"/>; a booster card draws <paramref name="boosterIcon"/>. Throws when a picture has
        /// more parts than the pool or more than one Snake (the loader rejects such data first).
        /// </summary>
        public void Configure(IntroCard card, Sprite boosterIcon)
        {
            SetTitle(card.Heading);
            cardName.SetText(card.Title);
            line.SetText(card.Line);
            free.SetText(card.FreeText);
            var picture = card.IsBooster ? (IReadOnlyList<PicturePart>)new PicturePart[0] : card.Feature.Picture;
            if (picture.Count > parts.Length)
            {
                throw new System.InvalidOperationException($"Card '{card.Title}' has {picture.Count} picture parts; the view holds {parts.Length}.");
            }

            icon.gameObject.SetActive(card.IsBooster);
            if (card.IsBooster && boosterIcon != null)
            {
                icon.sprite = boosterIcon;
                icon.transform.localScale = SpriteLibrary.FitInside(boosterIcon, Config.FeaturePictureBox * Config.IntroArtFill);
                icon.transform.localPosition = Vector3.zero;
            }

            hasArtBounds = false;
            snake.Hide();
            var isSnakeShown = false;
            PartsShown = 0;
            for (var i = 0; i < parts.Length; i++)
            {
                parts[i].gameObject.SetActive(false);
                partTexts[i].gameObject.SetActive(false);
                links[i].Hide();
                sleeves[i].Hide();
                if (i >= picture.Count)
                {
                    continue;
                }

                var part = picture[i];
                PartsShown++;
                switch (part.Sprite)
                {
                    case PictureSprite.LinkBar:
                        DrawLink(i, picture[i + 1], picture[i + 2]);
                        break;
                    case PictureSprite.TubePocket:
                        DrawTube(i, part);
                        break;
                    case PictureSprite.Snake:
                        if (isSnakeShown)
                        {
                            throw new System.InvalidOperationException($"Card '{card.Title}' has more than one Snake part; the view holds one.");
                        }

                        isSnakeShown = true;
                        DrawSnake(part);
                        break;
                    default:
                        Draw(i, part);
                        break;
                }
            }

            FitArt(card.IsBooster);
            LayOut(card.HasFreeGift);
        }

        /// <summary>
        /// The room the art fills (Module 41 review fixes): the inside of the art card, as wide as the card less its
        /// padding and <see cref="UiConfig.FeaturePictureBox"/> tall.
        /// </summary>
        public Vector2 ArtBox => new Vector2(CardWidth - 2f * Config.CardPadding, Config.FeaturePictureBox);

        /// <summary>
        /// Where the art is drawn on the card after the fit, in the card's units: the visible extent of every part
        /// (a Bot by its opaque width, GameplaySprites botBodyWidthFraction), so a test can check the fill.
        /// </summary>
        public Rect ArtBoundsOnCard
        {
            get
            {
                var scale = picture.localScale.x;
                var origin = (Vector2)picture.localPosition;
                return new Rect(origin + artBounds.position * scale, artBounds.size * scale);
            }
        }

        /// <summary>Test hook: the card's height now.</summary>
        internal float Height => Size.y;

        /// <summary>Test hook: the title's and the line's font sizes.</summary>
        internal float TitleFontSize => cardName.fontSize;

        /// <summary>Test hook: the line's font size.</summary>
        internal float LineFontSize => line.fontSize;

        /// <summary>Test hook (Module 45): the "1 free" line's colour (white on the panel).</summary>
        internal Color FreeColor => free.color;

        /// <summary>Test hook: the "Got it" button (shown on every card).</summary>
        internal UiButton GotIt => gotIt;

        // The art as one picture: a feature card's parts scaled so their bounds fill the box up to introArtFill.
        private void FitArt(bool isBooster)
        {
            var scale = 1f;
            var offset = Vector2.zero;
            if (!isBooster && hasArtBounds)
            {
                DialogLayout.ArtFit(artBounds, ArtBox, Config.IntroArtFill, out scale, out offset);
            }
            else if (isBooster && icon.sprite != null)
            {
                var size = Vector2.Scale(icon.sprite.bounds.size, icon.transform.localScale);
                artBounds = new Rect(-size / 2f, size);
                hasArtBounds = true;
            }

            picture.localScale = new Vector3(scale, scale, 1f);
            picture.localPosition = offset;
        }

        // The card to its content: title, art card, line, "1 free" when there is one, and "Got it", one gap apart.
        private void LayOut(bool hasFree)
        {
            var count = 0;
            // Module 45 follow-up: the picture card's part holds its lip, the stack starts under the plate's lip, so every
            // visible gap is the stack's one gap; the line in the panel line size wraps and the card grows with it.
            var cardFace = Config.FeaturePictureBox + 2f * Config.CardPadding;
            partHeights[count++] = UiLayout.LineHeight(Config.IntroTitleFontSize);
            partHeights[count++] = DialogLayout.CardPart(cardFace, Config.CardLip);
            var lineHeight = line.GetPreferredValues(line.text, lineWidth, float.PositiveInfinity).y;
            partHeights[count++] = Mathf.Max(lineHeight, UiLayout.LineHeight(Config.PanelLineFontSize));
            var freePart = -1;
            if (hasFree)
            {
                freePart = count;
                partHeights[count++] = UiLayout.LineHeight(Config.PanelLineFontSize);
            }

            var buttonPart = count;
            partHeights[count++] = DialogLayout.ButtonPart(Config.DialogButtonSize.y);
            var height = DialogLayout.Stack(partHeights, count, Config.DialogStackGap, Config.DialogTitleStackDrop, Config.DialogTitleFaceHeight,
                Config.DialogPadding.y, partCenters);
            Resize(new Vector2(Config.FeatureCardSize.x, height));

            cardName.transform.localPosition = new Vector2(0f, partCenters[TitleIndex]);
            var pictureY = DialogLayout.CardInStack(partCenters[PictureIndex], Config.CardLip);
            pictureCard.SetLocalPosition(new Vector2(0f, pictureY));
            picture.localPosition += new Vector3(0f, pictureY, 0f);
            line.rectTransform.sizeDelta = new Vector2(lineWidth, partHeights[LineIndex]);
            line.transform.localPosition = new Vector2(0f, partCenters[LineIndex]);
            free.gameObject.SetActive(hasFree);
            if (hasFree)
            {
                free.transform.localPosition = new Vector2(0f, partCenters[freePart]);
            }

            gotIt.SetLocalPosition(new Vector2(0f, DialogLayout.ButtonInStack(partCenters[buttonPart])));
        }

        // Grows the art's bounds by a drawn rectangle (in the picture's own units).
        private void Include(Vector2 center, Vector2 size)
        {
            var rect = new Rect(center - size / 2f, size);
            if (!hasArtBounds)
            {
                artBounds = rect;
                hasArtBounds = true;
                return;
            }

            artBounds = Rect.MinMaxRect(Mathf.Min(artBounds.xMin, rect.xMin), Mathf.Min(artBounds.yMin, rect.yMin),
                Mathf.Max(artBounds.xMax, rect.xMax), Mathf.Max(artBounds.yMax, rect.yMax));
        }

        /// <summary>Whether this frame's input closes the card: a press anywhere once it has come in.</summary>
        public bool Poll(in UiPointer input)
        {
            if (IsBusy)
            {
                return false;
            }

            return input.WasPressed;
        }

        /// <summary>Advances the motion.</summary>
        public void Animate(float deltaSeconds) => AnimateDialog(deltaSeconds, dialogButtons);

        // A part's place in the picture's own units, around the box's centre.
        private Vector2 PositionOf(PicturePart part) => new Vector2(part.X, part.Y) * Config.FeaturePictureBox;

        // Card units per Queue unit for a Bot part: the card draws the Bot sprite part.Size * box wide, the Queue
        // draws it QueueBotSize * BotSpriteScale wide (BotView).
        private float QueueScaleOf(PicturePart bot) => bot.Size * Config.FeaturePictureBox / (Layout.QueueBotSize * Layout.BotSpriteScale);

        private void PlaceQueueRoot(int index, float scale)
        {
            queueRoots[index].localPosition = Vector3.zero;
            queueRoots[index].localScale = new Vector3(scale, scale, 1f);
        }

        // The Queue's link between the two Bot parts after the LinkBar, under them, at the card's scale.
        private void DrawLink(int index, PicturePart from, PicturePart to)
        {
            var scale = QueueScaleOf(from);
            PlaceQueueRoot(index, scale);
            var bodyHalf = LinkConnectorView.BodyHalf(Layout.QueueBotSize, Sprites.Art.BotBodyWidthFraction);
            links[index].Show(PositionOf(from) / scale, PositionOf(to) / scale, bodyHalf, 0f,
                BaseOrder + UnderRimLayer, BaseOrder + UnderFillLayer, BaseOrder + UnderTopLayer);
        }

        // The Queue's Tube pocket behind the Bot at the part, and its label pill with the part's text over it.
        private void DrawTube(int index, PicturePart part)
        {
            var scale = QueueScaleOf(part);
            PlaceQueueRoot(index, scale);
            sleeves[index].Show(PositionOf(part) / scale, part.Text);
            var side = part.Size * Config.FeaturePictureBox;
            Include(PositionOf(part), new Vector2(side, side));
        }

        // A straight Board Snake: part.Cells cells of part.Size * box, head on the right, nest on the left.
        private void DrawSnake(PicturePart part)
        {
            var cellSize = part.Size * Config.FeaturePictureBox;
            var center = PositionOf(part);
            snakePath.Clear();
            for (var i = 0; i < part.Cells; i++)
            {
                snakePath.Add(center + new Vector2(((part.Cells - 1) / 2f - i) * cellSize, 0f));
                Include(snakePath[i], new Vector2(cellSize, cellSize));
            }

            snake.Show(snakePath, part.Cells, cellSize, ColorOf(part));
        }

        private void Draw(int index, PicturePart part)
        {
            var renderer = parts[index];
            renderer.gameObject.SetActive(true);
            var sprite = SpriteOf(Sprites, part.Sprite, out var isTinted);
            renderer.sprite = sprite;
            renderer.sharedMaterial = isTinted ? Sprites.TintedMaterial : Sprites.SpriteMaterial;
            renderer.color = ColorOf(part);
            renderer.sortingOrder = BaseOrder + (part.Sprite == PictureSprite.DoorHousing ? DoorHousingLayer : PartLayer);
            var box = Config.FeaturePictureBox;
            var position = PositionOf(part);
            renderer.transform.localPosition = position;
            var scale = SpriteLibrary.FitInside(sprite, part.Size * box);
            renderer.transform.localScale = scale;
            // A Bot sprite keeps a transparent margin around the Bot; its measured opaque width is what shows.
            var visible = PicturePart.IsBot(part.Sprite) ? Sprites.Art.BotBodyWidthFraction : 1f;
            Include(position, Vector2.Scale(sprite.bounds.size, scale) * visible);
            if (part.Text.Length > 0)
            {
                var text = partTexts[index];
                text.gameObject.SetActive(true);
                text.SetText(part.Text);
                text.fontSize = part.Size * box * PartFontPerUnit;
                text.transform.localPosition = position;
            }
        }

        private static Color ColorOf(PicturePart part) =>
            TutorialScript.TryParseHex(part.ColorHex, out var r, out var g, out var b) ? new Color32(r, g, b, 0xFF) : (Color)Color.white;

        /// <summary>
        /// The sprite of <paramref name="id"/>; <paramref name="isTinted"/> when it is drawn with the shade-map material.
        /// LinkBar, TubePocket and Snake are drawn by their game views, not by one sprite; they map to the square.
        /// </summary>
        public static Sprite SpriteOf(SpriteLibrary sprites, PictureSprite id, out bool isTinted)
        {
            var art = sprites.Art;
            isTinted = true;
            switch (id)
            {
                case PictureSprite.BotBody:
                    return art.BotBody;
                case PictureSprite.Cube:
                    return art.Cube;
                case PictureSprite.HardPixel:
                    return art.HardPixel;
                case PictureSprite.Pipe:
                    return art.Pipe;
                case PictureSprite.DoorBar:
                    return art.DoorBar;
                case PictureSprite.DoorHousing:
                    return art.DoorHousing;
                case PictureSprite.SnakeHead:
                    return art.SnakeHead;
                case PictureSprite.SnakeNest:
                    return art.SnakeNest;
            }

            isTinted = false;
            switch (id)
            {
                case PictureSprite.BotHidden:
                    return art.BotHidden;
                case PictureSprite.Wall:
                    return art.Wall;
                case PictureSprite.Ice:
                    return art.Ice;
                case PictureSprite.Plank:
                    return art.Plank;
                case PictureSprite.Hammer:
                    return art.Hammer;
                case PictureSprite.Key:
                    return art.Key;
                case PictureSprite.Lock:
                    return art.Lock;
                case PictureSprite.Circle:
                    return sprites.Circle;
                case PictureSprite.Chevron:
                    return sprites.Chevron;
                case PictureSprite.Star:
                    return sprites.Icons.Star;
                case PictureSprite.Coin:
                    return sprites.Icons.Coin;
                case PictureSprite.Streak:
                    return sprites.Icons.Streak;
                case PictureSprite.Chest:
                    return sprites.Icons.Chest;
                case PictureSprite.Gift:
                    return sprites.Icons.Gift;
                default:
                    return sprites.Square;
            }
        }

        // The Queue's Tube pocket and label pill (QueueView's SleeveView look), in Queue units under a scaled root.
        private sealed class TubeSleeve
        {
            private readonly SpriteRenderer rim;
            private readonly SpriteRenderer pocket;
            private readonly SpriteRenderer labelRim;
            private readonly SpriteRenderer label;
            private readonly TextMeshPro count;

            public TubeSleeve(Transform parent, int index, SpriteLibrary sprites, int baseOrder)
            {
                rim = sprites.MakeRounded(parent, "TubePocketRim" + index, Layout.TubePocketRimColor, baseOrder + UnderRimLayer);
                pocket = sprites.MakeRounded(parent, "TubePocket" + index, Layout.TubePocketColor, baseOrder + UnderFillLayer);
                labelRim = sprites.MakeRounded(parent, "TubeLabelRim" + index, Layout.TubeLabelRimColor, baseOrder + PartTextLayer);
                label = sprites.MakeRounded(parent, "TubeLabel" + index, Layout.TubeLabelColor, baseOrder + LabelFillLayer);
                count = sprites.MakeNumberText(parent, "TubeCount" + index, Layout.TubeLabelFontSize, baseOrder + LabelTextLayer);
                count.color = Layout.TubeLabelTextColor;
                Hide();
            }

            public void Show(Vector2 position, string text)
            {
                QueueView.PlaceTubeSleeve(rim, pocket, labelRim, label, count.transform, position);
                count.SetText(text);
                SetActive(rim.gameObject, true);
                SetActive(pocket.gameObject, true);
                SetActive(labelRim.gameObject, true);
                SetActive(label.gameObject, true);
                SetActive(count.gameObject, text.Length > 0);
            }

            public void Hide()
            {
                SetActive(rim.gameObject, false);
                SetActive(pocket.gameObject, false);
                SetActive(labelRim.gameObject, false);
                SetActive(label.gameObject, false);
                SetActive(count.gameObject, false);
            }

            private static void SetActive(GameObject go, bool isActive)
            {
                if (go.activeSelf != isActive)
                {
                    go.SetActive(isActive);
                }
            }
        }
    }
}
