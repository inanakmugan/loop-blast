using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// A code-drawn D51 slider (Module 32): a rounded track, its filled part left
    /// of the value, and a round knob with a soft shadow. A press on the track or
    /// knob takes hold; dragging moves the value; release lets go. It reports the
    /// raw 0..1 position under the pointer; the presenter snaps it
    /// (UiConfig.SliderStep) and the view shows the snapped value back.
    /// Built once with its dialog; nothing is created while it is used.
    /// </summary>
    public sealed class UiSlider
    {
        private readonly SpriteRenderer track;
        private readonly SpriteRenderer fill;
        private readonly SpriteRenderer knobShadow;
        private readonly SpriteRenderer knob;
        private bool isHeld;
        private float shown = -1f;

        /// <summary>Creates the slider under <paramref name="parent"/>, its parts sorted from <paramref name="baseOrder"/>.</summary>
        public UiSlider(Transform parent, string name, SpriteLibrary sprites, UiConfig config, int baseOrder)
        {
            Root = new GameObject(name).transform;
            Root.SetParent(parent, false);
            var radius = UiLayout.SliderTrackHeight / 2f;
            track = sprites.MakeRounded(Root, "Track", config.SliderTrackColor, baseOrder + UiLayout.DialogLayer.ButtonShadow);
            SpriteLibrary.SetRoundedRect(track, new Vector2(UiLayout.SliderWidth, UiLayout.SliderTrackHeight), radius);
            fill = sprites.MakeRounded(Root, "Fill", config.SliderFillColor, baseOrder + UiLayout.DialogLayer.ButtonFace);
            knobShadow = sprites.MakeSprite(Root, "KnobShadow", sprites.Circle, config.ButtonShadowColor, baseOrder + UiLayout.DialogTopOffset);
            knobShadow.transform.localScale = new Vector3(UiLayout.SliderKnobSize, UiLayout.SliderKnobSize, 1f);
            knob = sprites.MakeSprite(Root, "Knob", sprites.Circle, config.SliderKnobColor, baseOrder + UiLayout.DialogTopOffset + 1);
            knob.transform.localScale = new Vector3(UiLayout.SliderKnobSize, UiLayout.SliderKnobSize, 1f);
            SetValue(1f);
        }

        /// <summary>The slider's root; its centre is the track's centre.</summary>
        public Transform Root { get; }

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
            var left = -UiLayout.SliderWidth / 2f;
            var width = v * UiLayout.SliderWidth;
            var isFilled = width > 0f;
            if (fill.gameObject.activeSelf != isFilled)
            {
                fill.gameObject.SetActive(isFilled);
            }

            if (isFilled)
            {
                // Never narrower than the track is tall, so the rounded ends keep their shape.
                var drawn = Mathf.Max(width, UiLayout.SliderTrackHeight);
                SpriteLibrary.SetRoundedRect(fill, new Vector2(drawn, UiLayout.SliderTrackHeight), UiLayout.SliderTrackHeight / 2f);
                fill.transform.localPosition = new Vector3(left + drawn / 2f, 0f, 0f);
            }

            var knobX = left + width;
            knob.transform.localPosition = new Vector3(knobX, 0f, 0f);
            knobShadow.transform.localPosition = new Vector3(knobX, -UiLayout.ButtonShadowDrop, 0f);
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
