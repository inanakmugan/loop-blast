using LoopBlast.Meta;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The wide dialog buttons (Module 41, D75; Module 45 on the toy kit, D80): each kind's toy image is
    /// <see cref="DialogButtonStyle.ImageOf"/>'s; a disabled one of any kind is grey.
    /// </summary>
    public enum UiButtonKind
    {
        /// <summary>The main action, yellow.</summary>
        Main,

        /// <summary>The second action, blue.</summary>
        Second,

        /// <summary>Leaving or giving up, red.</summary>
        Leave,

        /// <summary>What costs coins, or the demo pass: yellow too (D80), keeping its price or coin.</summary>
        Special,

        /// <summary>Cancel beside a yellow Save (Module 47 third follow-up, the name dialog): red, like leaving.</summary>
        Cancel
    }

    /// <summary>
    /// The panel and the title of every dialog (Module 41; Module 45 on the toy kit, D80): the toy panel placed by its face
    /// on the dialog's size and sliced both ways at one scale (<see cref="ToyFace.StretchBoth"/>), so its corners, lip and
    /// lower tone band never stretch, and the toy title plate centred on the panel's top edge with the title in white
    /// display font, the plate widening through its slice for a long title (<see cref="DialogLayout.TitlePlateWidth"/>)
    /// and the font shrinking when even the widest plate is too short. On Hard and Very Hard levels both take the tier's
    /// parts (D67, <see cref="DialogTint"/>). The close button is the dialog's (<see cref="DialogView"/>).
    /// </summary>
    public sealed class UiDialogFrame
    {
        private readonly UiConfig config;
        private readonly UiKitSet kit;
        private readonly SpriteRenderer panel;
        private readonly SpriteRenderer plate;
        private readonly TextMeshPro title;
        private Vector2 size;
        private DifficultyTier panelTier;
        private DifficultyTier plateTier;
        private Vector2 plateFace;
        private Vector2 plateCenter;

        /// <summary>Creates the frame under <paramref name="parent"/>, sorted from <paramref name="baseOrder"/>.</summary>
        public UiDialogFrame(Transform parent, SpriteLibrary sprites, UiConfig config, Vector2 size, int baseOrder)
        {
            this.config = config;
            kit = sprites.Kit;
            panel = sprites.MakeToy(parent, "Frame", kit.ToyPanelOf(DifficultyTier.Normal), size, Vector2.zero, baseOrder + UiLayout.DialogLayer.Panel,
                config.DialogPanelScale);
            plateFace = new Vector2(config.DialogTitleMinWidth, config.DialogTitleFaceHeight);
            plate = sprites.MakeToy(parent, "TitlePlate", kit.ToyTitlePlateOf(DifficultyTier.Normal), plateFace, Vector2.zero,
                baseOrder + UiLayout.DialogLayer.TitlePlate);
            title = sprites.MakeDisplayText(parent, "Title", config.DialogTitleFontSize, baseOrder + UiLayout.DialogLayer.Text);
            title.color = config.ButtonTextColor;
            SetSize(size);
        }

        /// <summary>Test hook: the panel's sprite.</summary>
        internal Sprite PanelSprite => panel.sprite;

        /// <summary>Test hook (Module 45): the title plate's sprite.</summary>
        internal Sprite TitlePlateSprite => plate.sprite;

        /// <summary>Test hook (Module 45): the title plate's face width now.</summary>
        internal float TitlePlateWidth => plateFace.x;

        /// <summary>Test hook (Module 45): the title plate's face centre.</summary>
        internal Vector2 TitlePlateCenter => plateCenter;

        /// <summary>Test hook (Module 45): the title's font size now.</summary>
        internal float TitleFontSize => title.fontSize;

        /// <summary>Resizes the panel around the parent's origin and moves the title plate to its top edge.</summary>
        public void SetSize(Vector2 value)
        {
            size = value;
            SpriteLibrary.SetToyFace(panel, kit.ToyPanelOf(panelTier), size, Vector2.zero, config.DialogPanelScale);
            LayOutTitle();
        }

        /// <summary>Sets the title (rewrites only on change); the plate follows its width.</summary>
        public void SetTitle(string text)
        {
            if (title.text == text)
            {
                return;
            }

            title.SetText(text);
            LayOutTitle();
        }

        /// <summary>Shows the parts of a level of <paramref name="tier"/> (<see cref="DialogTint"/>); Normal restores the normal look.</summary>
        public void SetTier(DifficultyTier tier)
        {
            panelTier = DialogTint.TierOf(DialogElement.Frame, tier);
            plateTier = DialogTint.TierOf(DialogElement.TitlePlate, tier);
            SpriteLibrary.SetToyFace(panel, kit.ToyPanelOf(panelTier), size, Vector2.zero, config.DialogPanelScale);
            SpriteLibrary.SetToyFace(plate, kit.ToyTitlePlateOf(plateTier), plateFace, plateCenter);
        }

        // The plate as wide as the title with its padding, between the drawn plate and the room beside the close button;
        // a title wider than that shrinks.
        private void LayOutTitle()
        {
            var maxWidth = DialogLayout.TitlePlateMaxWidth(size, config.CloseFaceWidth, config.CloseFaceOffset, config.DialogTitleSideGap,
                config.DialogTitleMaxWidth);
            title.fontSize = config.DialogTitleFontSize;
            var textWidth = string.IsNullOrEmpty(title.text) ? 0f : title.GetPreferredValues(title.text).x;
            var width = DialogLayout.TitlePlateWidth(textWidth, config.DialogTitlePadding, config.DialogTitleMinWidth, maxWidth);
            title.fontSize = DialogLayout.FittedFontSize(config.DialogTitleFontSize, textWidth, width - 2f * config.DialogTitlePadding);
            plateFace = new Vector2(width, config.DialogTitleFaceHeight);
            plateCenter = DialogLayout.TitlePlateCenter(size, config.DialogTitleDrop);
            SpriteLibrary.SetToyFace(plate, kit.ToyTitlePlateOf(plateTier), plateFace, plateCenter);
            title.transform.localPosition = plateCenter + new Vector2(0f, config.DialogTitleLift);
        }
    }

    /// <summary>Which toy card a <see cref="UiCard"/> shows (Module 46, D81); both have the same shape and face.</summary>
    public enum ToyCardImage
    {
        /// <summary>The warm cream card of rows, boxes and event cards.</summary>
        Cream,

        /// <summary>The yellow card: the player's Leaderboard row and today's Daily card.</summary>
        Yellow
    }

    /// <summary>
    /// A cream card (Module 41; Module 45 on the toy kit, D80): rows, boxes and event cards. The toy card placed by its face
    /// and sliced both ways at one scale, so its corners and outline never stretch; tinted to highlight. Module 46 (D81): it
    /// can show the yellow card instead (<see cref="SetImage"/>).
    /// </summary>
    public sealed class UiCard
    {
        private readonly UiConfig config;
        private readonly UiKitSet kit;
        private readonly SpriteRenderer card;
        private ToySprite part;
        private ToyCardImage image;
        private Vector2 size;
        private Vector2 center;

        /// <summary>Creates a card of <paramref name="size"/> under <paramref name="parent"/> at sorting order <paramref name="order"/>.</summary>
        public UiCard(Transform parent, string name, SpriteLibrary sprites, UiConfig config, Vector2 size, int order)
        {
            this.config = config;
            kit = sprites.Kit;
            image = ToyCardImage.Cream;
            part = kit.ToyCardOf(image);
            this.size = size;
            card = sprites.MakeToy(parent, name, part, size, Vector2.zero, order, config.CardPartScale);
        }

        /// <summary>Test hook: the card's sprite.</summary>
        internal Sprite Sprite => card.sprite;

        /// <summary>The card shown now (Module 46).</summary>
        public ToyCardImage Image => image;

        /// <summary>The card's renderer, so a page can fade it with its content (Module 46: claimed Daily days).</summary>
        public SpriteRenderer Renderer => card;

        /// <summary>Shows the cream or the yellow card (Module 46); nothing changes when it already shows.</summary>
        public void SetImage(ToyCardImage value)
        {
            if (value == image)
            {
                return;
            }

            image = value;
            part = kit.ToyCardOf(value);
            card.sprite = part.Sprite;
            Place();
        }

        /// <summary>Resizes the card around its centre.</summary>
        public void SetSize(Vector2 value)
        {
            size = value;
            Place();
        }

        /// <summary>Places the card's centre at <paramref name="position"/> in its parent.</summary>
        public void SetLocalPosition(Vector2 position)
        {
            center = position;
            Place();
        }

        /// <summary>Makes the card cover <paramref name="rect"/> of its parent.</summary>
        public void SetRect(Rect rect)
        {
            size = rect.size;
            center = rect.center;
            Place();
        }

        /// <summary>Tints the card; white is its own look.</summary>
        public void SetTint(Color color) => card.color = color;

        private void Place() => SpriteLibrary.SetToyFace(card, part, size, center, config.CardPartScale);
    }

    /// <summary>
    /// The Sound row's on/off switch (Module 41 follow-up; Module 45 on the toy kit): the toy track, filled green while on,
    /// with the toy knob at its right end when on and its left end when off. Only a picture: the tap goes to the button it
    /// is built under, so the press squash and the hit test are the buttons'.
    /// </summary>
    public sealed class UiSwitch
    {
        private readonly UiProgressBar bar;
        private readonly SpriteRenderer knob;
        private readonly ToySprite knobPart;
        private readonly Vector2 knobFace;
        private readonly Vector2 size;

        /// <summary>Creates the switch, off, under <paramref name="parent"/>, its parts sorted from <paramref name="baseOrder"/>.</summary>
        public UiSwitch(Transform parent, SpriteLibrary sprites, UiConfig config, int baseOrder)
        {
            size = config.SoundSwitchSize;
            bar = new UiProgressBar(parent, "Switch", sprites, config, size, config.SliderFillColor, baseOrder);
            knobPart = sprites.Kit.ToyKnob;
            knobFace = new Vector2(config.SliderKnobFaceSize, config.SliderKnobFaceSize);
            knob = sprites.MakeToy(bar.Root, "Knob", knobPart, knobFace, Vector2.zero, baseOrder + UiLayout.DialogLayer.Icon);
            SetOn(false);
        }

        /// <summary>Whether it shows on.</summary>
        public bool IsOn { get; private set; }

        /// <summary>Test hook: the knob's x in the switch.</summary>
        internal float KnobX => knob.transform.localPosition.x;

        /// <summary>Test hook (Module 45): the knob's sprite.</summary>
        internal Sprite KnobSprite => knob.sprite;

        /// <summary>Shows on (filled, knob right) or off (empty, knob left).</summary>
        public void SetOn(bool isOn)
        {
            IsOn = isOn;
            bar.SetFraction(isOn ? 1f : 0f);
            var end = (size.x - size.y) / 2f;
            SpriteLibrary.SetToyFace(knob, knobPart, knobFace, new Vector2(isOn ? end : -end, 0f));
        }
    }

    /// <summary>
    /// A progress bar (Module 41; Module 45 on the toy kit, D80): the dark toy track placed by its face at the bar's size,
    /// and the white toy fill inside its rim, tinted per use. Nothing shows filled until the fill is as long as it is tall,
    /// so its round ends keep their shape.
    /// </summary>
    public sealed class UiProgressBar
    {
        private readonly UiConfig config;
        private readonly ToySprite fillPart;
        private readonly SpriteRenderer track;
        private readonly SpriteRenderer fill;
        private readonly Vector2 size;

        /// <summary>
        /// Creates an empty bar of <paramref name="size"/> under <paramref name="parent"/>, its track and fill sorted at
        /// the button shadow and face layers from <paramref name="baseOrder"/>.
        /// </summary>
        public UiProgressBar(Transform parent, string name, SpriteLibrary sprites, UiConfig config, Vector2 size, Color tint, int baseOrder)
        {
            this.config = config;
            this.size = size;
            Root = new GameObject(name).transform;
            Root.SetParent(parent, false);
            track = sprites.MakeToy(Root, "Track", sprites.Kit.ToyTrack, size, Vector2.zero, baseOrder + UiLayout.DialogLayer.ButtonShadow);
            fillPart = sprites.Kit.ToyFill;
            var full = DialogLayout.BarFill(size, 1f, config.BarFillInsetFraction);
            fill = sprites.MakeToy(Root, "Fill", fillPart, full.size, full.center, baseOrder + UiLayout.DialogLayer.ButtonFace);
            fill.color = tint;
            SetFraction(0f);
        }

        /// <summary>The bar's root; its centre is the track's centre.</summary>
        public Transform Root { get; }

        /// <summary>Test hook: the fill's renderer.</summary>
        internal SpriteRenderer Fill => fill;

        /// <summary>Test hook (Module 45): the track's sprite.</summary>
        internal Sprite TrackSprite => track.sprite;

        /// <summary>Tints the fill.</summary>
        public void SetTint(Color color) => fill.color = color;

        /// <summary>Fills <paramref name="fraction"/> (0..1) of the track from the left.</summary>
        public void SetFraction(float fraction)
        {
            var rect = DialogLayout.BarFill(size, fraction, config.BarFillInsetFraction);
            var isFilled = rect.width > 0f;
            if (fill.gameObject.activeSelf != isFilled)
            {
                fill.gameObject.SetActive(isFilled);
            }

            if (isFilled)
            {
                SpriteLibrary.SetToyFace(fill, fillPart, rect.size, rect.center);
            }
        }
    }
}
