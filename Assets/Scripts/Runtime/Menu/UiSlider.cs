using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// A slider (Module 32; Module 41 on the kit): a <see cref="UiProgressBar"/>
    /// filled to the value and the kit's knob over it. A press on the track or
    /// knob takes hold; dragging moves the value; release lets go. It reports the
    /// raw 0..1 position under the pointer; the presenter snaps it
    /// (UiConfig.SliderStep) and the view shows the snapped value back.
    /// Built once with its dialog; nothing is created while it is used.
    /// </summary>
    public sealed class UiSlider
    {
        private readonly UiProgressBar bar;
        private readonly SpriteRenderer knob;
        private readonly ToySprite knobPart;
        private readonly Vector2 knobFace;
        private bool isHeld;
        private float shown = -1f;

        /// <summary>
        /// Creates the slider under <paramref name="parent"/>, its parts sorted from <paramref name="baseOrder"/>. Module 45
        /// (D80): the toy track and green fill, and the toy knob placed by its face.
        /// </summary>
        public UiSlider(Transform parent, string name, SpriteLibrary sprites, UiConfig config, int baseOrder)
        {
            bar = new UiProgressBar(parent, name, sprites, config, new Vector2(UiLayout.SliderWidth, config.SliderBarHeight), config.SliderFillColor, baseOrder);
            knobPart = sprites.Kit.ToyKnob;
            knobFace = new Vector2(config.SliderKnobFaceSize, config.SliderKnobFaceSize);
            knob = sprites.MakeToy(Root, "Knob", knobPart, knobFace, Vector2.zero, baseOrder + UiLayout.DialogTopOffset);
            SetValue(1f);
        }

        /// <summary>Test hook (Module 45): the knob face's centre x on the track.</summary>
        internal float KnobX => KnobXOf(shown);

        /// <summary>The knob face's centre x on the track for <paramref name="value"/> (0..1): the track's left end to its right end.</summary>
        public static float KnobXOf(float value) => (Mathf.Clamp01(value) - 0.5f) * UiLayout.SliderWidth;

        /// <summary>The slider's root; its centre is the track's centre.</summary>
        public Transform Root => bar.Root;

        /// <summary>Test hook (Module 41): the knob's sprite.</summary>
        internal Sprite KnobSprite => knob.sprite;

        /// <summary>Whether a press is holding it.</summary>
        public bool IsHeld => isHeld;

        /// <summary>Places the track's centre at <paramref name="position"/> in its parent.</summary>
        public void SetLocalPosition(Vector2 position) => Root.localPosition = new Vector3(position.x, position.y, 0f);

        /// <summary>Shows <paramref name="value"/> (0..1, clamped); redraws only on change.</summary>
        public void SetValue(float value)
        {
            var v = Mathf.Clamp01(value);
            if (v == shown)
            {
                return;
            }

            shown = v;
            bar.SetFraction(v);
            SpriteLibrary.SetToyFace(knob, knobPart, knobFace, new Vector2(KnobXOf(v), 0f));
        }

        /// <summary>Drops a hold without a release (the dialog closed or moved).</summary>
        public void Cancel() => isHeld = false;

        /// <summary>
        /// Feeds this frame's <paramref name="input"/>. True while this slider holds the press (the caller then
        /// ignores the press for its buttons); <paramref name="raw"/> is the 0..1 position under the pointer and
        /// <paramref name="isReleased"/> is true on the frame the hold ends.
        /// </summary>
        public bool Poll(in UiPointer input, out float raw, out bool isReleased)
        {
            raw = shown;
            isReleased = false;
            if (!input.HasPointer)
            {
                isReleased = isHeld;
                isHeld = false;
                return isReleased;
            }

            if (input.WasPressed && Contains(input.World))
            {
                isHeld = true;
            }

            if (!isHeld)
            {
                return false;
            }

            raw = RawAt(input.World);
            if (input.WasReleased || !input.IsHeld)
            {
                isHeld = false;
                isReleased = true;
            }

            return true;
        }

        // Track plus the knob's reach, padded up and down so a thumb finds it.
        private bool Contains(Vector2 world)
        {
            if (!Root.gameObject.activeInHierarchy)
            {
                return false;
            }

            var local = Root.InverseTransformPoint(new Vector3(world.x, world.y, 0f));
            var halfWidth = UiLayout.SliderWidth / 2f + UiLayout.SliderKnobSize / 2f;
            var halfHeight = UiLayout.SliderKnobSize / 2f + UiLayout.SliderHitPadding;
            return Mathf.Abs(local.x) <= halfWidth && Mathf.Abs(local.y) <= halfHeight;
        }

        private float RawAt(Vector2 world)
        {
            var local = Root.InverseTransformPoint(new Vector3(world.x, world.y, 0f));
            return Mathf.Clamp01((local.x + UiLayout.SliderWidth / 2f) / UiLayout.SliderWidth);
        }
    }
}
