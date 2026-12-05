using LoopBlast.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// A D51 button, code-drawn (Module 31): a rounded face over a darker
    /// rounded shadow just below it, a Fredoka label, and a press squash while
    /// it is held. A tap counts on release over the same button (see
    /// <see cref="UiPress"/>). Shows what it is told; disabled buttons take the
    /// disabled colours and never count a tap. Module 40 (D74): the same button
    /// with a UI kit image as its face (<see cref="MakeImage"/>). Module 41 (D75):
    /// the wide dialog buttons of one family (<see cref="MakeKit"/>), grey while disabled. Module 43 (D78): a toy part
    /// as its face (<see cref="MakeToy"/>), sized and hit-tested by the part's face.
    /// </summary>
    public sealed class UiButton
    {
        private readonly UiConfig config;
        private readonly SpriteLibrary sprites;
        private readonly SpriteRenderer shadow;
        private readonly SpriteRenderer face;
        private readonly TextMeshPro label;
        private readonly float cornerRadius;
        private readonly float labelFontSize;
        private readonly int order;
        private readonly bool isImage;
        private readonly bool isKit;
        private readonly bool isToy;
        private ToySprite toyPart;
        private readonly Color faceColor;
        private readonly Color shadowColor;
        private UiButtonKind kind;
        private SpriteRenderer icon;
        private float iconSize;
        private Vector2 size;
        private float scale = 1f;
        private float targetScale = 1f;

        /// <summary>
        /// Creates the button under <paramref name="parent"/>, its parts sorted from <paramref name="baseOrder"/>
        /// (<see cref="UiLayout.DialogLayer"/>), main or <paramref name="isSecondary"/> colours, corners of
        /// <paramref name="corner"/> (<see cref="UiLayout.ButtonCornerRadius"/> when negative; half the height gives a round badge).
        /// </summary>
        public UiButton(Transform parent, string name, SpriteLibrary sprites, UiConfig config, Vector2 size, float fontSize, int baseOrder,
            bool isSecondary, float corner = -1f)
        {
            this.config = config != null ? config : throw new System.ArgumentNullException(nameof(config));
            this.sprites = sprites;
            order = baseOrder;
            cornerRadius = corner < 0f ? UiLayout.ButtonCornerRadius : corner;
            Root = new GameObject(name).transform;
            Root.SetParent(parent, false);
            shadow = sprites.MakeRounded(Root, "Shadow", Color.white, baseOrder + UiLayout.DialogLayer.ButtonShadow);
            face = sprites.MakeRounded(Root, "Face", Color.white, baseOrder + UiLayout.DialogLayer.ButtonFace);
            label = sprites.MakeUiText(Root, "Label", fontSize, baseOrder + UiLayout.DialogLayer.Text);
            label.color = config.ButtonTextColor;
            faceColor = isSecondary ? config.SecondaryButtonColor : config.ButtonColor;
            shadowColor = isSecondary ? config.SecondaryButtonShadowColor : config.ButtonShadowColor;
            SetSize(size);
            ApplyColors();
        }

        // The image form: one kit sprite as the face (none on a flat tab), no shadow, a display font label when it has one.
        private UiButton(Transform parent, string name, SpriteLibrary sprites, UiConfig config, Sprite image, Vector2 size, float fontSize, int baseOrder,
            bool isKit)
        {
            this.config = config != null ? config : throw new System.ArgumentNullException(nameof(config));
            this.sprites = sprites;
            this.isKit = isKit;
            order = baseOrder;
            labelFontSize = fontSize;
            isImage = true;
            Root = new GameObject(name).transform;
            Root.SetParent(parent, false);
            if (image != null)
            {
                var faceOrder = baseOrder + UiLayout.DialogLayer.ButtonFace;
                face = image.border == Vector4.zero
                    ? sprites.MakeSprite(Root, "Face", image, Color.white, faceOrder)
                    : sprites.MakeSliced(Root, "Face", image, Color.white, faceOrder);
            }

            if (fontSize > 0f)
            {
                label = sprites.MakeDisplayText(Root, "Label", fontSize, baseOrder + UiLayout.DialogLayer.Text);
                label.color = config.ButtonTextColor;
            }

            faceColor = Color.white;
            SetSize(size);
            ApplyColors();
        }

        // The toy form (Module 43): the part's image placed by its face, which is the button's size. Module 45: the kit
        // buttons too (isKit), whose part follows their kind and enabled state.
        private UiButton(Transform parent, string name, SpriteLibrary sprites, UiConfig config, ToySprite part, Vector2 size, float fontSize, int baseOrder,
            bool isKit = false)
            : this(parent, name, sprites, config, null, size, fontSize, baseOrder, isKit)
        {
            isToy = true;
            toyPart = part;
            face = sprites.MakeToy(Root, "Face", part, size, Vector2.zero, baseOrder + UiLayout.DialogLayer.ButtonFace);
            if (isKit)
            {
                ApplyColors();
            }
        }

        /// <summary>
        /// Creates a button from a toy part (Module 43, D78): its <paramref name="size"/> is the part's face, so layout and
        /// taps use the face and never the baked shadow or the lip. A <paramref name="fontSize"/> of 0 gives no label.
        /// Squash, tap and enabled rules are the drawn button's.
        /// </summary>
        public static UiButton MakeToy(Transform parent, string name, SpriteLibrary sprites, UiConfig config, ToySprite part, Vector2 size,
            float fontSize, int baseOrder) => new UiButton(parent, name, sprites, config, part, size, fontSize, baseOrder);

        /// <summary>
        /// Creates a button with a UI kit image as its face (Module 40): sliced across when the sprite has a border,
        /// stretched to <paramref name="size"/> otherwise, or no face at all when <paramref name="image"/> is null. A
        /// <paramref name="fontSize"/> of 0 gives no label. Squash, tap and enabled rules are the drawn button's.
        /// </summary>
        public static UiButton MakeImage(Transform parent, string name, SpriteLibrary sprites, UiConfig config, Sprite image, Vector2 size,
            float fontSize, int baseOrder) => new UiButton(parent, name, sprites, config, image, size, fontSize, baseOrder, false);

        /// <summary>
        /// Creates a wide dialog button (Module 41, D75; Module 45 on the toy kit, D80): the toy button of
        /// <paramref name="kind"/> (<see cref="DialogButtonStyle.ImageOf"/>) placed by its face, which is
        /// <paramref name="size"/>, sliced across; the label in the display font, shrunk when it would not fit, and an
        /// optional <paramref name="icon"/> left of it, the two centred together. Disabled shows the grey button. A tap
        /// counts on the face and the drop under it (<see cref="UiLayout.ButtonShadowDrop"/>), the area of the Module 41 button.
        /// </summary>
        public static UiButton MakeKit(Transform parent, string name, SpriteLibrary sprites, UiConfig config, UiButtonKind kind, Vector2 size,
            int baseOrder, Sprite icon = null) =>
            MakeKitSized(parent, name, sprites, config, kind, size, config.KitButtonFontSize, baseOrder, icon);

        /// <summary>
        /// A <see cref="MakeKit"/> button whose label starts at <paramref name="fontSize"/> instead of the dialog buttons'
        /// size (Module 42: the shop's smaller price buttons).
        /// </summary>
        public static UiButton MakeKitSized(Transform parent, string name, SpriteLibrary sprites, UiConfig config, UiButtonKind kind, Vector2 size,
            float fontSize, int baseOrder, Sprite icon = null)
        {
            var button = new UiButton(parent, name, sprites, config, sprites.Kit.ToyButtonOf(kind, true), size, fontSize, baseOrder, true);
            button.SetKind(kind);
            if (icon != null)
            {
                button.SetIcon(icon, config.KitButtonIconSize);
            }

            return button;
        }

        /// <summary>Test hook (Module 40): the face's sprite, or null without a face.</summary>
        internal Sprite FaceSprite => face != null ? face.sprite : null;

        /// <summary>Test hook (Module 41): the icon's sprite, or null without one.</summary>
        internal Sprite IconSprite => icon != null ? icon.sprite : null;

        /// <summary>Changes a <see cref="MakeKit"/> button's kind (the continue offer is green while it is free).</summary>
        public void SetKind(UiButtonKind value)
        {
            if (kind != value)
            {
                kind = value;
                ApplyColors();
            }
        }

        /// <summary>
        /// Shows <paramref name="sprite"/> inside a square of <paramref name="side"/> on an image button (Module 41): on
        /// its centre without a label, left of the label with one. Created once, then only re-sprited.
        /// </summary>
        public void SetIcon(Sprite sprite, float side)
        {
            if (icon == null)
            {
                icon = sprites.MakeSprite(Root, "Icon", sprite, Color.white, order + UiLayout.DialogLayer.Icon);
            }

            icon.sprite = sprite;
            icon.transform.localScale = SpriteLibrary.FitInside(sprite, side);
            iconSize = side;
            PlaceLabel();
        }

        /// <summary>The button's root; move it to place the button.</summary>
        public Transform Root { get; }

        /// <summary>Whether a tap on it counts.</summary>
        public bool IsEnabled { get; private set; } = true;

        /// <summary>Whether it shows (a hidden button takes no tap).</summary>
        public bool IsVisible => Root.gameObject.activeInHierarchy;

        /// <summary>Resizes the face and shadow.</summary>
        public void SetSize(Vector2 value)
        {
            size = value;
            if (isImage)
            {
                SizeImage();
                return;
            }

            SpriteLibrary.SetRoundedRect(face, size, cornerRadius);
            SpriteLibrary.SetRoundedRect(shadow, size, cornerRadius);
            shadow.transform.localPosition = new Vector3(0f, -UiLayout.ButtonShadowDrop, 0f);
        }

        /// <summary>Places the button's centre at <paramref name="position"/> in its parent.</summary>
        public void SetLocalPosition(Vector2 position)
        {
            var target = new Vector3(position.x, position.y, 0f);
            if (Root.localPosition != target)
            {
                Root.localPosition = target;
            }
        }

        /// <summary>Sets the label (rewrites the text only on change).</summary>
        public void SetLabel(string text)
        {
            if (label == null)
            {
                throw new System.InvalidOperationException($"Button '{Root.name}' was made without a label.");
            }

            if (label.text != text)
            {
                label.SetText(text);
                PlaceLabel();
            }
        }

        /// <summary>Enables or disables it; disabled shows the disabled colours, or the grey kit button.</summary>
        public void SetEnabled(bool value)
        {
            if (IsEnabled == value)
            {
                return;
            }

            IsEnabled = value;
            if (!value)
            {
                targetScale = 1f;
            }

            ApplyColors();
        }

        /// <summary>Shows or hides it.</summary>
        public void SetVisible(bool value)
        {
            if (Root.gameObject.activeSelf != value)
            {
                Root.gameObject.SetActive(value);
            }
        }

        /// <summary>Whether <paramref name="worldPoint"/> is on the face or its shadow; false while hidden.</summary>
        public bool Contains(Vector2 worldPoint)
        {
            if (!IsVisible)
            {
                return false;
            }

            var local = Root.InverseTransformPoint(new Vector3(worldPoint.x, worldPoint.y, 0f));
            var halfHeight = size.y / 2f;
            var shadowDrop = shadow != null || isKit ? UiLayout.ButtonShadowDrop : 0f;
            return Mathf.Abs(local.x) <= size.x / 2f && local.y <= halfHeight && local.y >= -halfHeight - shadowDrop;
        }

        /// <summary>Squashes it while held, springs back otherwise.</summary>
        public void SetHeld(bool isHeld) => targetScale = isHeld && IsEnabled ? config.PressSquashScale : 1f;

        /// <summary>Advances the press squash by <paramref name="deltaSeconds"/>.</summary>
        public void Animate(float deltaSeconds)
        {
            if (scale == targetScale)
            {
                return;
            }

            var step = (1f - config.PressSquashScale) * deltaSeconds / config.PressSquashSeconds;
            scale = Mathf.MoveTowards(scale, targetScale, step);
            Root.localScale = new Vector3(scale, scale, 1f);
        }

        private void SizeImage()
        {
            if (face == null)
            {
                return;
            }

            if (isToy)
            {
                SpriteLibrary.SetToyFace(face, toyPart, size, Vector2.zero);
                return;
            }

            if (face.drawMode == SpriteDrawMode.Sliced)
            {
                // A kit button's image covers the drawn button's face and the shadow under it.
                var drop = isKit ? UiLayout.ButtonShadowDrop : 0f;
                SpriteLibrary.SetSlice(face, KitSlice.ByHeight(face.sprite.bounds.size, size + new Vector2(0f, drop)));
                face.transform.localPosition = new Vector3(0f, -drop / 2f, 0f);
                return;
            }

            face.transform.localScale = SpriteLibrary.FitScale(face.sprite, size.x, size.y);
        }

        // A kit label shrinks to its room; with an icon the two are centred together. The map's image buttons keep their label.
        private void PlaceLabel()
        {
            if (!isKit)
            {
                return;
            }

            var gap = config.KitButtonIconGap;
            label.fontSize = labelFontSize;
            var width = string.IsNullOrEmpty(label.text) ? 0f : label.GetPreferredValues(label.text).x;
            var available = DialogLayout.LabelWidth(size.x, config.KitButtonPadding, iconSize, gap);
            label.fontSize = DialogLayout.FittedFontSize(labelFontSize, width, available);
            var drawn = Mathf.Min(width, available);
            var lift = config.KitButtonLabelLift;
            if (icon == null)
            {
                label.transform.localPosition = new Vector3(0f, lift, 0f);
                return;
            }

            icon.transform.localPosition = new Vector3(DialogLayout.PairIconX(drawn, iconSize, gap), lift, 0f);
            label.transform.localPosition = new Vector3(DialogLayout.PairLabelX(drawn, iconSize, gap), lift, 0f);
        }

        private void ApplyColors()
        {
            if (isKit)
            {
                // The toy face is made after the image constructor has run (Module 45).
                if (face == null)
                {
                    return;
                }

                toyPart = sprites.Kit.ToyButtonOf(kind, IsEnabled);
                SizeImage();
                return;
            }

            if (face != null)
            {
                face.color = IsEnabled ? faceColor : config.ButtonDisabledColor;
            }

            if (shadow != null)
            {
                shadow.color = IsEnabled ? shadowColor : config.ButtonDisabledShadowColor;
            }
        }
    }

    /// <summary>
    /// One frame of pointer input for the menus (Module 31): where the pointer is
    /// in world units and whether it went down or up this frame. Read once per
    /// frame by the app root and handed to the view on top.
    /// </summary>
    public readonly struct UiPointer
    {
        /// <summary>Creates a frame of input.</summary>
        public UiPointer(bool hasPointer, Vector2 world, bool wasPressed, bool isHeld, bool wasReleased, float wheel, bool isBack)
        {
            HasPointer = hasPointer;
            World = world;
            WasPressed = wasPressed;
            IsHeld = isHeld;
            WasReleased = wasReleased;
            Wheel = wheel;
            IsBack = isBack;
        }

        /// <summary>A pointer device exists.</summary>
        public bool HasPointer { get; }

        /// <summary>Pointer position in world units.</summary>
        public Vector2 World { get; }

        /// <summary>Went down this frame.</summary>
        public bool WasPressed { get; }

        /// <summary>Is down.</summary>
        public bool IsHeld { get; }

        /// <summary>Went up this frame.</summary>
        public bool WasReleased { get; }

        /// <summary>Mouse wheel notches this frame (positive up).</summary>
        public float Wheel { get; }

        /// <summary>The back action this frame (Escape, the Android back key).</summary>
        public bool IsBack { get; }

        /// <summary>This frame's input seen through <paramref name="camera"/>; no input when <paramref name="isBlocked"/>.</summary>
        public static UiPointer Read(Camera camera, bool isBlocked)
        {
            var pointer = Pointer.current;
            var keyboard = Keyboard.current;
            if (isBlocked || pointer == null || camera == null)
            {
                return new UiPointer(false, Vector2.zero, false, false, false, 0f, false);
            }

            var screen = pointer.position.ReadValue();
            var world = (Vector2)camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -camera.transform.position.z));
            var mouse = Mouse.current;
            var wheel = mouse != null ? mouse.scroll.ReadValue().y : 0f;
            var isBack = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
            return new UiPointer(true, world, pointer.press.wasPressedThisFrame, pointer.press.isPressed, pointer.press.wasReleasedThisFrame,
                wheel == 0f ? 0f : Mathf.Sign(wheel), isBack);
        }
    }

    /// <summary>
    /// The press rule of the menu buttons (Module 31): a press on an enabled
    /// button holds it (squash); releasing over the same button is the tap; a
    /// press that moves away or a drag cancels it.
    /// </summary>
    public sealed class UiPress
    {
        private UiButton held;

        /// <summary>The button held now, or null.</summary>
        public UiButton Held => held;

        /// <summary>Drops a held button without a tap (the screen changed or a drag began).</summary>
        public void Cancel()
        {
            held?.SetHeld(false);
            held = null;
        }

        /// <summary>
        /// Feeds this frame's <paramref name="input"/> over <paramref name="buttons"/>; returns the button tapped
        /// this frame, or null. Presses that hit no button return null and hold nothing.
        /// </summary>
        public UiButton Poll(in UiPointer input, UiButton[] buttons)
        {
            if (!input.HasPointer)
            {
                Cancel();
                return null;
            }

            if (input.WasPressed)
            {
                Cancel();
                for (var i = 0; i < buttons.Length; i++)
                {
                    var button = buttons[i];
                    if (button != null && button.IsEnabled && button.Contains(input.World))
                    {
                        held = button;
                        held.SetHeld(true);
                        break;
                    }
                }

                return null;
            }

            if (held == null)
            {
                return null;
            }

            var isOver = held.IsEnabled && held.Contains(input.World);
            if (input.WasReleased || !input.IsHeld)
            {
                var tapped = isOver ? held : null;
                Cancel();
                return tapped;
            }

            held.SetHeld(isOver);
            return null;
        }
    }

    /// <summary>
    /// The in and out motion of a dialog (Module 31): scale from
    /// <see cref="UiConfig.DialogInStartScale"/> with an overshoot, and out to
    /// <see cref="UiConfig.DialogOutEndScale"/> while it fades, on frame time.
    /// </summary>
    public sealed class DialogMotion
    {
        private readonly UiConfig config;
        private float elapsed;

        /// <summary>Creates the motion with <paramref name="config"/>'s timing.</summary>
        public DialogMotion(UiConfig config)
        {
            this.config = config != null ? config : throw new System.ArgumentNullException(nameof(config));
        }

        /// <summary>Coming in.</summary>
        public bool IsOpening { get; private set; }

        /// <summary>Going out.</summary>
        public bool IsClosing { get; private set; }

        /// <summary>In or out is running: input waits.</summary>
        public bool IsBusy => IsOpening || IsClosing;

        /// <summary>The scale of the dialog now.</summary>
        public float Scale { get; private set; } = 1f;

        /// <summary>The opacity of the dialog now (1 except while going out).</summary>
        public float Alpha { get; private set; } = 1f;

        /// <summary>Starts coming in.</summary>
        public void Open()
        {
            IsOpening = true;
            IsClosing = false;
            elapsed = 0f;
            Scale = config.DialogInStartScale;
            Alpha = 1f;
        }

        /// <summary>Stops any motion at full size (a dialog hidden under another, Module 41 follow-up).</summary>
        public void Finish()
        {
            IsOpening = false;
            IsClosing = false;
            Scale = 1f;
            Alpha = 1f;
        }

        /// <summary>Starts going out.</summary>
        public void Close()
        {
            IsOpening = false;
            IsClosing = true;
            elapsed = 0f;
        }

        /// <summary>Advances by <paramref name="deltaSeconds"/>; true on the frame the dialog has fully gone out.</summary>
        public bool Advance(float deltaSeconds)
        {
            if (!IsBusy)
            {
                return false;
            }

            elapsed += deltaSeconds;
            if (IsOpening)
            {
                var t = elapsed / config.DialogInSeconds;
                Scale = Mathf.LerpUnclamped(config.DialogInStartScale, 1f, UiMotion.OutBack(t, config.DialogOvershoot));
                if (t >= 1f)
                {
                    IsOpening = false;
                    Scale = 1f;
                }

                return false;
            }

            var u = UiMotion.Clamp01(elapsed / config.DialogOutSeconds);
            Scale = Mathf.Lerp(1f, config.DialogOutEndScale, u);
            Alpha = 1f - u;
            if (u < 1f)
            {
                return false;
            }

            IsClosing = false;
            return true;
        }
    }
}
