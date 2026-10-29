using System.Globalization;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// One pooled Board Element: a single square stretched over the element's
    /// cells (inset like Cubes) with its hits left as a number. The root is
    /// scaled to one board cell, so sizes and the font are in cell units. Text
    /// is only rewritten when the shown value changes.
    /// </summary>
    public sealed class ElementView
    {
        private readonly Transform root;
        private readonly SpriteRenderer body;
        private readonly TextMeshPro label;
        private int shownHits = int.MinValue;

        /// <summary>Creates an inactive element view under <paramref name="parent"/>.</summary>
        public ElementView(Transform parent)
        {
            root = new GameObject("Element").transform;
            root.SetParent(parent, false);
            body = SpriteLibrary.MakeSquare(root, "Body", Color.white, Vector2.one, Layout.Sorting.Board);
            label = SpriteLibrary.MakeText(root, "Hits", Layout.ElementFontSizePerUnit, Layout.Sorting.ElementText);
            root.gameObject.SetActive(false);
        }

        /// <summary>True while the element is on screen.</summary>
        public bool IsShown => root.gameObject.activeSelf;

        /// <summary>
        /// Shows the element centred at <paramref name="center"/>, covering
        /// <paramref name="widthCells"/> x <paramref name="heightCells"/> cells of
        /// <paramref name="cellSize"/>, with <paramref name="hitsLeft"/> on it.
        /// </summary>
        public void Show(Vector2 center, int widthCells, int heightCells, float cellSize, Color color, int hitsLeft)
        {
            body.sortingOrder = Layout.Sorting.Board;
            root.localPosition = center;
            root.localScale = new Vector3(cellSize, cellSize, 1f);
            var gap = 1f - Layout.CubeCellFraction;
            body.transform.localScale = new Vector3(widthCells - gap, heightCells - gap, 1f);
            body.color = new Color(color.r * Layout.ElementColorDarken, color.g * Layout.ElementColorDarken, color.b * Layout.ElementColorDarken, color.a);
            SetHits(hitsLeft);
            root.gameObject.SetActive(true);
        }

        /// <summary>
        /// Shows a plain block without a number, filled with <paramref name="color"/>
        /// as given (a Wall, D39), centred and sized like <see cref="Show"/>.
        /// </summary>
        public void ShowBlock(Vector2 center, int widthCells, int heightCells, float cellSize, Color color)
        {
            body.sortingOrder = Layout.Sorting.Board;
            root.localPosition = center;
            root.localScale = new Vector3(cellSize, cellSize, 1f);
            var gap = 1f - Layout.CubeCellFraction;
            body.transform.localScale = new Vector3(widthCells - gap, heightCells - gap, 1f);
            body.color = color;
            ClearHits();
            root.gameObject.SetActive(true);
        }

        /// <summary>
        /// Shows an unbroken Ice Block (D42): an opaque <see cref="Layout.IceColor"/>
        /// block over the full Cells it covers, above the Cubes, with
        /// <paramref name="count"/> on it.
        /// </summary>
        public void ShowIce(Vector2 center, int widthCells, int heightCells, float cellSize, int count)
        {
            body.sortingOrder = Layout.Sorting.Ice;
            root.localPosition = center;
            root.localScale = new Vector3(cellSize, cellSize, 1f);
            body.transform.localScale = new Vector3(widthCells, heightCells, 1f);
            body.color = Layout.IceColor;
            SetHits(count);
            root.gameObject.SetActive(true);
        }

        /// <summary>Recolours the shown block as given (an Ice Block's shatter fade).</summary>
        public void SetBodyColor(Color color) => body.color = color;

        /// <summary>Removes the number from the shown block.</summary>
        public void ClearHits()
        {
            shownHits = int.MinValue;
            label.SetText(string.Empty);
        }

        /// <summary>Shows <paramref name="hitsLeft"/> as the number.</summary>
        public void SetHits(int hitsLeft)
        {
            if (hitsLeft == shownHits)
            {
                return;
            }

            shownHits = hitsLeft;
            label.SetText(hitsLeft.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>Hides the element; it stays in the pool.</summary>
        public void Hide() => root.gameObject.SetActive(false);
    }
}
