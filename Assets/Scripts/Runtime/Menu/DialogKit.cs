using LoopBlast.Meta;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>The wide dialog buttons of the kit (Module 41, D75); a disabled one of any kind is grey.</summary>
    public enum UiButtonKind
    {
        /// <summary>The main action, green.</summary>
        Main,

        /// <summary>The second action, blue.</summary>
        Second,

        /// <summary>Leaving or giving up, red.</summary>
        Leave,

        /// <summary>What costs coins, or the demo pass: orange.</summary>
        Special
    }

    /// <summary>
    /// The frame and the title ribbon of every kit dialog (Module 41, D75): the panel image sliced to the dialog's size
    /// at one scale, so its corners never stretch, and the ribbon over its top edge with the title in the display font,
    /// shrunk when it would not fit. On Hard and Very Hard levels both take the tier's images (D67, <see cref="DialogTint"/>).
    /// </summary>
    public sealed class UiDialogFrame
    {
        private readonly UiConfig config;
        private readonly UiKitSet kit;
        private readonly SpriteRenderer panel;
        private readonly SpriteRenderer ribbon;
        private readonly TextMeshPro title;

        /// <summary>Creates the frame under <paramref name="parent"/>, sorted from <paramref name="baseOrder"/>.</summary>
        public UiDialogFrame(Transform parent, SpriteLibrary sprites, UiConfig config, Vector2 size, int baseOrder)
        {
            this.config = config;
            kit = sprites.Kit;
            panel = sprites.MakeSliced(parent, "Frame", kit.DialogPanelOf(DifficultyTier.Normal), Color.white, baseOrder + UiLayout.DialogLayer.Panel);
            ribbon = sprites.MakeSliced(parent, "Ribbon", kit.DialogTitleOf(DifficultyTier.Normal), Color.white, baseOrder + UiLayout.DialogLayer.Ribbon);
            title = sprites.MakeDisplayText(parent, "Title", config.RibbonTitleFontSize, baseOrder + UiLayout.DialogLayer.Text);
            title.color = config.ButtonTextColor;
            SetSize(size);
        }

        /// <summary>Test hook: the frame's sprite.</summary>
        internal Sprite PanelSprite => panel.sprite;

        /// <summary>Test hook: the ribbon's sprite.</summary>
        internal Sprite RibbonSprite => ribbon.sprite;

        /// <summary>Resizes the frame around the parent's origin and moves the ribbon to its top edge.</summary>
        public void SetSize(Vector2 size)
        {
            SpriteLibrary.SetSlice(panel, KitSlice.AtScale(config.DialogFrameScale, size));
            var width = DialogLayout.RibbonWidth(size, config.CloseButtonSize, config.RibbonSideGap, config.RibbonMaxWidth);
            SpriteLibrary.SetSlice(ribbon, KitSlice.ByHeight(ribbon.sprite.bounds.size, new Vector2(width, config.RibbonHeight)));
            var center = DialogLayout.RibbonCenter(size, config.RibbonDrop);
            ribbon.transform.localPosition = center;
            title.transform.localPosition = center + new Vector2(0f, config.RibbonTitleLift);
            FitTitle(width);
        }

        /// <summary>Sets the title (rewrites only on change).</summary>
        public void SetTitle(string text)
        {
            if (title.text == text)
            {
                return;
            }

            title.SetText(text);
            FitTitle(ribbon.size.x * ribbon.transform.localScale.x);
        }

        /// <summary>Shows the images of a level of <paramref name="tier"/> (<see cref="DialogTint"/>); Normal restores the normal look.</summary>
        public void SetTier(DifficultyTier tier)
        {
            panel.sprite = kit.DialogPanelOf(DialogTint.TierOf(DialogElement.Frame, tier));
            ribbon.sprite = kit.DialogTitleOf(DialogTint.TierOf(DialogElement.Ribbon, tier));
        }

        private void FitTitle(float ribbonWidth)
        {
            title.fontSize = config.RibbonTitleFontSize;
            if (string.IsNullOrEmpty(title.text))
            {
                return;
            }

            var width = title.GetPreferredValues(title.text).x;
            var available = DialogLayout.RibbonTextWidth(ribbonWidth, config.RibbonHeight, config.RibbonTextInset);
            title.fontSize = DialogLayout.FittedFontSize(config.RibbonTitleFontSize, width, available);
        }
    }

    /// <summary>A white card of the kit (Module 41, D75): rows, boxes and event cards. Sliced at one scale; tinted to highlight.</summary>
    public sealed class UiCard
    {
        private readonly UiConfig config;
        private readonly SpriteRenderer card;

        /// <summary>Creates a card of <paramref name="size"/> under <paramref name="parent"/> at sorting order <paramref name="order"/>.</summary>
        public UiCard(Transform parent, string name, SpriteLibrary sprites, UiConfig config, Vector2 size, int order)
        {
            this.config = config;
            card = sprites.MakeSliced(parent, name, sprites.Kit.CardInner, Color.white, order);
            SetSize(size);
        }

        /// <summary>Test hook: the card's sprite.</summary>
        internal Sprite Sprite => card.sprite;

        /// <summary>Resizes the card around its centre.</summary>
        public void SetSize(Vector2 size) => SpriteLibrary.SetSlice(card, KitSlice.AtScale(config.CardScale, size));

        /// <summary>Places the card's centre at <paramref name="position"/> in its parent.</summary>
        public void SetLocalPosition(Vector2 position) => card.transform.localPosition = position;

        /// <summary>Makes the card cover <paramref name="rect"/> of its parent.</summary>
        public void SetRect(Rect rect)
        {
            SetSize(rect.size);
            SetLocalPosition(rect.center);
        }

        /// <summary>Tints the card; white is its own look.</summary>
        public void SetTint(Color color) => card.color = color;
    }

    /// <summary>
    /// The Sound row's on/off switch (Module 41 follow-up), drawn from kit parts: a short track, filled green while on,
    /// with the knob at its right end when on and its left end when off. Only a picture: the tap goes to the button it
    /// is built under, so the press squash and the hit test are the buttons'.
    /// </summary>
    public sealed class UiSwitch
    {
        private readonly UiProgressBar bar;
        private readonly SpriteRenderer knob;
        private readonly Vector2 size;

        /// <summary>Creates the switch, off, under <paramref name="parent"/>, its parts sorted from <paramref name="baseOrder"/>.</summary>
        public UiSwitch(Transform parent, SpriteLibrary sprites, UiConfig config, int baseOrder)
        {
            size = config.SoundSwitchSize;
            bar = new UiProgressBar(parent, "Switch", sprites, config, size, config.SliderFillColor, baseOrder);
            knob = sprites.MakeSprite(bar.Root, "Knob", sprites.Kit.SliderKnob, Color.white, baseOrder + UiLayout.DialogLayer.Icon);
            knob.transform.localScale = SpriteLibrary.FitInside(knob.sprite, config.SliderKnobDrawSize);
            SetOn(false);
        }

        /// <summary>Whether it shows on.</summary>
        public bool IsOn { get; private set; }

        /// <summary>Test hook: the knob's x in the switch.</summary>
        internal float KnobX => knob.transform.localPosition.x;

        /// <summary>Shows on (filled, knob right) or off (empty, knob left).</summary>
        public void SetOn(bool isOn)
        {
            IsOn = isOn;
            bar.SetFraction(isOn ? 1f : 0f);
            var end = (size.x - size.y) / 2f;
            knob.transform.localPosition = new Vector3(isOn ? end : -end, 0f, 0f);
        }
    }

    /// <summary>
    /// A progress bar of the kit (Module 41, D75): the navy track, sliced across, and the fill inside its rim, tinted per
    /// use. Nothing shows filled until the fill is as long as it is tall, so its round ends keep their shape.
    /// </summary>
    public sealed class UiProgressBar
    {
        private readonly UiConfig config;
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
            var track = sprites.MakeSliced(Root, "Track", sprites.Kit.ProgressTrack, Color.white, baseOrder + UiLayout.DialogLayer.ButtonShadow);
            SpriteLibrary.SetSlice(track, KitSlice.ByHeight(track.sprite.bounds.size, size));
            fill = sprites.MakeSliced(Root, "Fill", sprites.Kit.ProgressFill, tint, baseOrder + UiLayout.DialogLayer.ButtonFace);
            SetFraction(0f);
        }

        /// <summary>The bar's root; its centre is the track's centre.</summary>
        public Transform Root { get; }

        /// <summary>Test hook: the fill's renderer.</summary>
        internal SpriteRenderer Fill => fill;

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
                SpriteLibrary.SetSlice(fill, KitSlice.ByHeight(fill.sprite.bounds.size, rect.size));
                fill.transform.localPosition = rect.center;
            }
        }
    }
}
