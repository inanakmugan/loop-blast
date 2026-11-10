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
    /// disabled colours and never count a tap.
    /// </summary>
    public sealed class UiButton
    {
        private readonly UiConfig config;
        private readonly SpriteRenderer shadow;
        private readonly SpriteRenderer face;
        private readonly TextMeshPro label;
        private readonly float cornerRadius;
        private Vector2 size;
        private Color faceColor;
        private Color shadowColor;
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
            if (label.text != text)
            {
                label.SetText(text);
            }
        }

        /// <summary>Sets the enabled colours (the tier tint of the result dialog).</summary>
        public void SetColors(Color faceValue, Color shadowValue)
        {
            faceColor = faceValue;
            shadowColor = shadowValue;
            ApplyColors();
        }

        /// <summary>Enables or disables it; disabled shows the disabled colours.</summary>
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
            return Mathf.Abs(local.x) <= size.x / 2f && local.y <= halfHeight && local.y >= -halfHeight - UiLayout.ButtonShadowDrop;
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

        private void ApplyColors()
        {
            face.color = IsEnabled ? faceColor : config.ButtonDisabledColor;
            shadow.color = IsEnabled ? shadowColor : config.ButtonDisabledShadowColor;
        }
    }

    /// <summary>A D51 panel (Module 31): a rounded outer panel with a darker rounded inner panel.</summary>
    public sealed class UiPanel
    {
        private readonly SpriteRenderer outer;
        private readonly SpriteRenderer inner;

        /// <summary>Creates a panel of <paramref name="size"/> under <paramref name="parent"/>, sorted from <paramref name="baseOrder"/>.</summary>
        public UiPanel(Transform parent, SpriteLibrary sprites, UiConfig config, Vector2 size, int baseOrder)
        {
            outer = sprites.MakeRounded(parent, "Panel", config.PanelColor, baseOrder + UiLayout.DialogLayer.Panel);
            inner = sprites.MakeRounded(parent, "PanelInner", config.PanelInnerColor, baseOrder + UiLayout.DialogLayer.Inner);
            SetSize(size);
        }

        /// <summary>Resizes both panels around the parent's origin.</summary>
        public void SetSize(Vector2 size)
        {
            SpriteLibrary.SetRoundedRect(outer, size, UiLayout.PanelCornerRadius);
            var innerSize = size - 2f * new Vector2(UiLayout.PanelInnerInset, UiLayout.PanelInnerInset);
            SpriteLibrary.SetRoundedRect(inner, innerSize, UiLayout.PanelInnerCornerRadius);
        }

        /// <summary>Sets both colours (the tier tint of the result dialog).</summary>
        public void SetColors(Color outerColor, Color innerColor)
        {
            outer.color = outerColor;
            inner.color = innerColor;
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
