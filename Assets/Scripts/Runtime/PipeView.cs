using System.Globalization;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// One pooled Pipe (D38, D47, D49): the pipe sprite over its 3x3 Cells
    /// (inset like Cubes), tinted with its current stage's Color, and the
    /// capacity left over all its stages as a number in its hole. The root is
    /// scaled to one board cell, so sizes and the font are in cell units.
    /// Colour and number always come from the simulation (start, restart,
    /// CubeRefilled, PipeStageChanged); a change of Colour flashes for
    /// <see cref="Layout.PipeStageFlashSeconds"/>.
    /// </summary>
    public sealed class PipeView
    {
        private readonly Transform root;
        private readonly SpriteRenderer body;
        private readonly SpriteRenderer shadow;
        private readonly TextMeshPro label;
        private int shownCapacity = int.MinValue;
        private Color color;
        private float flashLeft;

        /// <summary>Creates an inactive Pipe view under <paramref name="parent"/>.</summary>
        public PipeView(Transform parent)
        {
            root = new GameObject("Pipe").transform;
            root.SetParent(parent, false);
            body = SpriteLibrary.MakeTinted(root, "Body", SpriteLibrary.Art.Pipe, Color.white, Layout.Sorting.Board);
            shadow = SpriteLibrary.MakeShadow(body, Layout.Sorting.BoardShadow);
            label = SpriteLibrary.MakeNumberText(root, "Capacity", Layout.ElementFontSizePerUnit, Layout.Sorting.ElementText);
            root.gameObject.SetActive(false);
        }

        /// <summary>True while the Pipe is on screen.</summary>
        public bool IsShown => root.gameObject.activeSelf;

        /// <summary>
        /// Where the hole of a Pipe drawn over <paramref name="widthCells"/> x
        /// <paramref name="heightCells"/> cells sits, in cells from its centre:
        /// its number goes there and refill flights start there.
        /// </summary>
        public static Vector2 HoleOffset(int widthCells, int heightCells)
        {
            var gap = 1f - Layout.CubeFillFraction;
            var hole = SpriteLibrary.Art.PipeHoleCenter;
            return new Vector2((hole.x - 0.5f) * (widthCells - gap), (0.5f - hole.y) * (heightCells - gap));
        }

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
            var gap = 1f - Layout.CubeFillFraction;
            body.transform.localScale = SpriteLibrary.FitScale(body.sprite, widthCells - gap, heightCells - gap);
            SpriteLibrary.SyncShadow(shadow, body);
            label.transform.localPosition = HoleOffset(widthCells, heightCells);
            color = stageColor;
            flashLeft = 0f;
            body.color = color;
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
            body.color = Layout.PipeStageFlashColor;
        }

        /// <summary>Advances the stage-change flash by <paramref name="deltaSeconds"/>.</summary>
        public void Animate(float deltaSeconds)
        {
            if (flashLeft <= 0f)
            {
                return;
            }

            flashLeft = Mathf.Max(0f, flashLeft - deltaSeconds);
            body.color = Color.Lerp(color, Layout.PipeStageFlashColor, flashLeft / Layout.PipeStageFlashSeconds);
        }

        /// <summary>Hides the Pipe; it stays in the pool.</summary>
        public void Hide()
        {
            flashLeft = 0f;
            root.gameObject.SetActive(false);
        }
    }
}
