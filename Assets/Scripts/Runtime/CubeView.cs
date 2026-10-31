using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// One pooled Cube: the Cube sprite drawn by the tinted material (shade
    /// map and gloss, D49), with a soft drop shadow. Color goes through
    /// SpriteRenderer.color (per vertex), so every Cube shares the atlas and the
    /// one tinted material and batches; the shadows batch on their own layer.
    /// </summary>
    public sealed class CubeView
    {
        private readonly SpriteRenderer renderer;
        private readonly SpriteRenderer shadow;

        /// <summary>Creates an inactive Cube under <paramref name="parent"/>.</summary>
        public CubeView(Transform parent)
        {
            renderer = SpriteLibrary.MakeTinted(parent, "Cube", SpriteLibrary.Art.Cube, Color.white, Layout.Sorting.Board);
            shadow = SpriteLibrary.MakeShadow(renderer, Layout.Sorting.BoardShadow);
            renderer.gameObject.SetActive(false);
        }

        /// <summary>Places, sizes (a square of <paramref name="size"/>), colors and shows the Cube.</summary>
        public void Show(Vector2 position, float size, Color color)
        {
            var t = renderer.transform;
            t.localPosition = position;
            t.localScale = SpriteLibrary.FitScale(renderer.sprite, size, size);
            SpriteLibrary.SyncShadow(shadow, renderer);
            renderer.color = color;
            renderer.gameObject.SetActive(true);
        }

        /// <summary>Moves the shown Cube without changing its size or color (the refusal shake).</summary>
        public void Move(Vector2 position) => renderer.transform.localPosition = position;

        /// <summary>Recolors the shown Cube (a Surprise Cube's reveal).</summary>
        public void SetColor(Color color) => renderer.color = color;

        /// <summary>Hides the Cube; it stays in the pool.</summary>
        public void Hide() => renderer.gameObject.SetActive(false);
    }
}
