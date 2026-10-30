using System.Globalization;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// One pooled Pipe (D38, D47): a darker border square over its 3x3 Cells, a
    /// fill in its current stage's Color inside it, and the capacity left over
    /// all its stages as a number. The root is scaled to one board cell, so
    /// sizes and the font are in cell units. Colour and number always come from
    /// the simulation (start, restart, CubeRefilled, PipeStageChanged); a change
    /// of Colour flashes for <see cref="Layout.PipeStageFlashSeconds"/>.
    /// </summary>
    public sealed class PipeView
    {
        private readonly Transform root;
        private readonly SpriteRenderer border;
        private readonly SpriteRenderer fill;
        private readonly TextMeshPro label;
        private int shownCapacity = int.MinValue;
        private Color color;
        private float flashLeft;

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
        /// <paramref name="cellSize"/>, in <paramref name="stageColor"/> with
        /// <paramref name="capacity"/> on it, without a flash.
        /// </summary>
        public void Show(Vector2 center, int widthCells, int heightCells, float cellSize, Color stageColor, int capacity)
        {
            root.localPosition = center;
            root.localScale = new Vector3(cellSize, cellSize, 1f);
            var gap = 1f - Layout.CubeCellFraction;
            var outerWidth = widthCells - gap;
            var outerHeight = heightCells - gap;
            border.transform.localScale = new Vector3(outerWidth, outerHeight, 1f);
            var inset = 2f * Layout.PipeBorderCells;
            fill.transform.localScale = new Vector3(Mathf.Max(0f, outerWidth - inset), Mathf.Max(0f, outerHeight - inset), 1f);
            color = stageColor;
            flashLeft = 0f;
            ApplyColor(color);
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

        /// <summary>
        /// The Pipe moved to a later stage (PipeStageChanged): it shows
        /// <paramref name="capacity"/> and, when <paramref name="stageColor"/>
        /// differs from the shown one, flashes and settles on it.
        /// </summary>
        public void SetStage(Color stageColor, int capacity)
        {
            SetCapacity(capacity);
            if (stageColor == color)
            {
                return;
            }

            color = stageColor;
            flashLeft = Layout.PipeStageFlashSeconds;
            ApplyColor(Layout.PipeStageFlashColor);
        }

        /// <summary>Advances the stage-change flash by <paramref name="deltaSeconds"/>.</summary>
        public void Animate(float deltaSeconds)
        {
            if (flashLeft <= 0f)
            {
                return;
            }

            flashLeft = Mathf.Max(0f, flashLeft - deltaSeconds);
            ApplyColor(Color.Lerp(color, Layout.PipeStageFlashColor, flashLeft / Layout.PipeStageFlashSeconds));
        }

        /// <summary>Hides the Pipe; it stays in the pool.</summary>
        public void Hide()
        {
            flashLeft = 0f;
            root.gameObject.SetActive(false);
        }

        private void ApplyColor(Color shown)
        {
            border.color = new Color(shown.r * Layout.PipeBorderDarken, shown.g * Layout.PipeBorderDarken, shown.b * Layout.PipeBorderDarken, shown.a);
            fill.color = shown;
        }
    }
}
