using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// One pooled Cube square. Color goes through SpriteRenderer.color (per
    /// vertex), so every Cube shares the one sprite material and batches.
    /// </summary>
    public sealed class CubeView
    {
        private readonly SpriteRenderer renderer;

        /// <summary>Creates an inactive Cube square under <paramref name="parent"/>.</summary>
        public CubeView(Transform parent)
        {
            renderer = SpriteLibrary.MakeSquare(parent, "Cube", Color.white, Vector2.one, Layout.Sorting.Board);
            renderer.gameObject.SetActive(false);
        }

        /// <summary>Places, sizes, colors and shows the Cube.</summary>
        public void Show(Vector2 position, float size, Color color)
        {
            var t = renderer.transform;
            t.localPosition = position;
            t.localScale = new Vector3(size, size, 1f);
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
