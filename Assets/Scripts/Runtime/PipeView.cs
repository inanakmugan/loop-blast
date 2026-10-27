using System.Globalization;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// One pooled Pipe (D38): a darker border square over its 3x3 Cells, a fill
    /// in the Pipe's Color inside it, and the capacity left as a number. The
    /// root is scaled to one board cell, so sizes and the font are in cell
    /// units. The capacity always comes from the simulation (start, restart,
    /// CubeRefilled).
    /// </summary>
    public sealed class PipeView
    {
        private readonly Transform root;
        private readonly SpriteRenderer border;
        private readonly SpriteRenderer fill;
        private readonly TextMeshPro label;
        private int shownCapacity = int.MinValue;

        /// <summary>Creates an inactive Pipe view under <paramref name="parent"/>.</summary>
        public PipeView(Transform parent)
        {
            root = new GameObject("Pipe").transform;
            root.SetParent(parent, false);
            border = SpriteLibrary.MakeSquare(root, "Border", Color.white, Vector2.one, Layout.Sorting.Board);
            fill = SpriteLibrary.MakeSquare(root, "Fill", Color.white, Vector2.one, Layout.Sorting.PipeFill);
            label = SpriteLibrary.MakeText(root, "Capacity", Layout.ElementFontSizePerUnit, Layout.Sorting.ElementText);
            root.gameObject.SetActive(false);
        }

        /// <summary>True while the Pipe is on screen.</summary>
        public bool IsShown => root.gameObject.activeSelf;

        /// <summary>
        /// Shows the Pipe centred at <paramref name="center"/>, covering
        /// <paramref name="widthCells"/> x <paramref name="heightCells"/> cells of
        /// <paramref name="cellSize"/>, with <paramref name="capacity"/> on it.
        /// </summary>
        public void Show(Vector2 center, int widthCells, int heightCells, float cellSize, Color color, int capacity)
        {
            root.localPosition = center;
            root.localScale = new Vector3(cellSize, cellSize, 1f);
            var gap = 1f - Layout.CubeCellFraction;
            var outerWidth = widthCells - gap;
            var outerHeight = heightCells - gap;
            border.transform.localScale = new Vector3(outerWidth, outerHeight, 1f);
            border.color = new Color(color.r * Layout.PipeBorderDarken, color.g * Layout.PipeBorderDarken, color.b * Layout.PipeBorderDarken, color.a);
            var inset = 2f * Layout.PipeBorderCells;
            fill.transform.localScale = new Vector3(Mathf.Max(0f, outerWidth - inset), Mathf.Max(0f, outerHeight - inset), 1f);
            fill.color = color;
            SetCapacity(capacity);
            root.gameObject.SetActive(true);
        }

        /// <summary>Shows <paramref name="capacity"/> as the number.</summary>
        public void SetCapacity(int capacity)
        {
            if (capacity == shownCapacity)
            {
                return;
            }

            shownCapacity = capacity;
            label.SetText(capacity.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>Hides the Pipe; it stays in the pool.</summary>
        public void Hide() => root.gameObject.SetActive(false);
    }
}
