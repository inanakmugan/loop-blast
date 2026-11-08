using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// One pooled Cube: the Cube sprite drawn by the tinted material (shade
    /// map and gloss, D49), with a soft drop shadow. Color goes through
    /// SpriteRenderer.color (per vertex), so every Cube shares the atlas and the
    /// one tinted material and batches; the shadows batch on their own layer.
    /// A refilled Cube can scale in from nothing (<see cref="PopIn"/>, Module 22);
    /// its pop when destroyed is a separate pooled sprite, so this view is free
    /// for the next Cube in its Cell at once.
    /// </summary>
    public sealed class CubeView
    {
        private readonly SpriteRenderer renderer;
        private readonly SpriteRenderer shadow;
        private readonly ProgressTween popIn;
        private readonly ProgressTween flip;
        private Vector3 fullScale = Vector3.one;
        private Color color = Color.white;

        /// <summary>Creates an inactive Cube under <paramref name="parent"/>; its pop-in and flip tweens carry <paramref name="levelId"/>.</summary>
        public CubeView(Transform parent, object levelId, SpriteLibrary sprites)
        {
            if (sprites == null)
            {
                throw new System.ArgumentNullException(nameof(sprites));
            }

            renderer = sprites.MakeTinted(parent, "Cube", sprites.Art.Cube, Color.white, Layout.Sorting.Board);
            shadow = sprites.MakeShadow(renderer, Layout.Sorting.BoardShadow);
            renderer.gameObject.SetActive(false);
            popIn = new ProgressTween(levelId, ApplyPopIn, null);
            flip = new ProgressTween(levelId, ApplyFlip, ApplyFlip);
        }

        /// <summary>True while the Cube is drawn.</summary>
        public bool IsShown => renderer.gameObject.activeSelf;

        /// <summary>The Cube's Colour; during a Surprise flip already the revealed one. The colour its pop takes.</summary>
        public Color Color => color;

        /// <summary>How far a running Surprise flip is, 0..1; 1 when none runs. The "?" goes at 0.5.</summary>
        public float FlipProgress => flip.IsRunning ? flip.Value : 1f;

        /// <summary>Places, sizes (a square of <paramref name="size"/>), colors and shows the Cube at full size.</summary>
        public void Show(Vector2 position, float size, Color color)
        {
            popIn.Stop();
            flip.Stop();
            var t = renderer.transform;
            t.localPosition = position;
            fullScale = SpriteLibrary.FitScale(renderer.sprite, size, size);
            t.localScale = fullScale;
            SpriteLibrary.SyncShadow(shadow, renderer);
            this.color = color;
            renderer.color = color;
            renderer.gameObject.SetActive(true);
        }

        /// <summary>
        /// A hidden Surprise Cube shows <paramref name="revealed"/> (SurpriseRevealed,
        /// Module 22): it narrows to nothing, turns to the Colour at the middle and
        /// widens back over <paramref name="seconds"/>. <see cref="Color"/> is the new one at once.
        /// </summary>
        public void Flip(Color revealed, float seconds)
        {
            popIn.Stop();
            color = revealed;
            if (!IsShown)
            {
                renderer.color = revealed;
                return;
            }

            flip.Start(seconds);
            ApplyFlip();
        }

        /// <summary>Shows the Cube like <see cref="Show"/>, scaling it from 0 to full over <paramref name="seconds"/> (a refilled Cube landing).</summary>
        public void PopIn(Vector2 position, float size, Color color, float seconds)
        {
            Show(position, size, color);
            popIn.Start(seconds);
            ApplyPopIn();
        }

        /// <summary>Moves the shown Cube without changing its size or color (the refusal shake).</summary>
        public void Move(Vector2 position) => renderer.transform.localPosition = position;

        /// <summary>Hides the Cube; it stays in the pool, and a running pop-in or flip stops.</summary>
        public void Hide()
        {
            popIn.Stop();
            flip.Stop();
            renderer.gameObject.SetActive(false);
        }

        // The shadow is the Cube's child, so it scales in with it.
        private void ApplyPopIn() => renderer.transform.localScale = fullScale * EffectCurves.PopIn(popIn.IsRunning ? popIn.Value : 1f);

        // Grey until the middle of the flip, its Colour after; at the end (completion) full width in its Colour.
        private void ApplyFlip()
        {
            var progress = FlipProgress;
            renderer.color = progress < 0.5f ? Layout.SurpriseColor : color;
            var scale = fullScale;
            scale.x *= EffectCurves.FlipScaleX(progress);
            renderer.transform.localScale = scale;
        }
    }
}
