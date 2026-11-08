using LoopBlast.Core;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// One pooled Pipe (D38, D47, D49, D62): the one generated pipe sprite scaled
    /// uniformly over its N x N Cells (3 to 8; every LitShapes Pipe proportion is
    /// a share of the side, so the look is the same at every size), inset like
    /// Cubes, tinted with its current stage's Color, and the capacity left over
    /// all its stages as a number in its hole, sized by <see cref="CountStyle"/>
    /// for the digits of its starting total (Module 28). The root is
    /// scaled to one board cell, so sizes and the font are in cell units.
    /// Colour and number always come from the simulation (start, restart,
    /// CubeRefilled, PipeStageChanged); a change of Colour flashes from
    /// PipeStageFlashColor to the new Colour while the Pipe punches (Module 22).
    /// </summary>
    public sealed class PipeView
    {
        private readonly Transform root;
        private readonly SpriteRenderer body;
        private readonly SpriteRenderer shadow;
        private readonly TextMeshPro label;
        private readonly EffectsConfig config;
        private readonly SpriteLibrary sprites;
        private readonly ProgressTween stageChange;
        private int shownCapacity = int.MinValue;
        private Color color;
        private float cellSize = 1f;

        /// <summary>Creates an inactive Pipe view under <paramref name="parent"/>; its stage-change tween carries <paramref name="levelId"/>.</summary>
        public PipeView(Transform parent, EffectsConfig config, object levelId, SpriteLibrary sprites)
        {
            this.config = config != null ? config : throw new System.ArgumentNullException(nameof(config));
            this.sprites = sprites ?? throw new System.ArgumentNullException(nameof(sprites));
            stageChange = new ProgressTween(levelId, ApplyStageChange, null);
            root = new GameObject("Pipe").transform;
            root.SetParent(parent, false);
            body = sprites.MakeTinted(root, "Body", sprites.Art.Pipe, Color.white, Layout.Sorting.Board);
            shadow = sprites.MakeShadow(body, Layout.Sorting.BoardShadow);
            label = sprites.MakeNumberText(root, "Capacity", 1f, Layout.Sorting.ElementText);
            root.gameObject.SetActive(false);
        }

        /// <summary>True while the Pipe is on screen.</summary>
        public bool IsShown => root.gameObject.activeSelf;

        /// <summary>
        /// Where the hole of a Pipe drawn over <paramref name="widthCells"/> x
        /// <paramref name="heightCells"/> cells sits, in cells from its centre:
        /// its number goes there and refill flights start there. <paramref name="hole"/> is the
        /// Pipe sprite's hole centre (GameplaySprites.PipeHoleCenter, 0..1 from the top-left).
        /// </summary>
        public static Vector2 HoleOffset(Vector2 hole, int widthCells, int heightCells)
        {
            var gap = 1f - Layout.CubeFillFraction;
            return new Vector2((hole.x - 0.5f) * (widthCells - gap), (0.5f - hole.y) * (heightCells - gap));
        }

        /// <summary>
        /// Shows the Pipe centred at <paramref name="center"/>, covering
        /// <paramref name="widthCells"/> x <paramref name="heightCells"/> cells of
        /// <paramref name="cellSize"/>, in <paramref name="stageColor"/> with
        /// <paramref name="capacity"/> on it, sized for the digits of
        /// <paramref name="startTotal"/>, without a flash.
        /// </summary>
        public void Show(Vector2 center, int widthCells, int heightCells, float cellSize, Color stageColor, int capacity, int startTotal)
        {
            stageChange.Stop();
            this.cellSize = cellSize;
            root.localPosition = center;
            root.localScale = new Vector3(cellSize, cellSize, 1f);
            var gap = 1f - Layout.CubeFillFraction;
            body.transform.localScale = SpriteLibrary.FitScale(body.sprite, widthCells - gap, heightCells - gap);
            SpriteLibrary.SyncShadow(shadow, body);
            label.transform.localPosition = HoleOffset(sprites.Art.PipeHoleCenter, widthCells, heightCells);
            sprites.Counts.Fit(label, ElementType.Pipe, widthCells, heightCells, ElementMarks.DigitCount(startTotal), cellSize);
            color = stageColor;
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
            label.SetText("{0}", capacity);
        }

        /// <summary>
        /// The Pipe moved to a later stage (PipeStageChanged): it shows
        /// <paramref name="capacity"/> and, when <paramref name="stageColor"/>
        /// differs from the shown one, flashes, punches and settles on it.
        /// </summary>
        public void SetStage(Color stageColor, int capacity)
        {
            SetCapacity(capacity);
            if (stageColor == color)
            {
                return;
            }

            color = stageColor;
            if (!IsShown)
            {
                body.color = color;
                return;
            }

            stageChange.Start(config.PipeStageFlashSeconds);
            ApplyStageChange();
        }

        /// <summary>Hides the Pipe; it stays in the pool, and a running stage change stops.</summary>
        public void Hide()
        {
            StopStageChange();
            root.gameObject.SetActive(false);
        }

        // From the flash colour to the stage Colour, swelling and settling back to one cell per cell.
        private void ApplyStageChange()
        {
            var progress = stageChange.IsRunning ? stageChange.Value : 1f;
            body.color = Color.Lerp(config.PipeStageFlashColor, color, progress);
            var scale = cellSize * EffectCurves.Punch(stageChange.Elapsed, stageChange.Seconds, config.PipeStagePunch);
            root.localScale = new Vector3(scale, scale, 1f);
        }

        private void StopStageChange()
        {
            if (stageChange.IsRunning)
            {
                stageChange.Stop();
                body.color = color;
                root.localScale = new Vector3(cellSize, cellSize, 1f);
            }
        }
    }
}
