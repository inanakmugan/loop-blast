using System.Collections.Generic;
using LoopBlast.Core;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// One pooled rectangular Board Element (D49): a Hard Pixel is the tinted
    /// hard_pixel sprite sliced over its Cells (inset like Cubes) with its hits
    /// left as a number, and a darker tint of its Colour as an edge inside its
    /// Cells, so it reads against Cubes of its own Colour (Module 28 third
    /// follow-up); a Wall is one wall sprite per Cell; an Ice Block is the
    /// ice sprite sliced over its full Cells with its count; the Plank (D56) is
    /// the plank sprite the same way. Every count is sized by
    /// <see cref="CountStyle"/> from the element's rect and the digit count of
    /// the value it starts with (Module 28). The root is scaled
    /// to one board cell, so sizes and the font are in cell units. Text is only
    /// rewritten when the shown value changes. A hit squashes the block about
    /// its centre (<see cref="Punch"/>, Module 22).
    /// </summary>
    public sealed class ElementView
    {
        private readonly Transform root;
        private readonly ProgressTween punch;
        private float cellSize = 1f;
        private float punchAmount;
        private readonly SpriteRenderer body;
        private readonly SpriteRenderer bodyShadow;
        private readonly SpriteRenderer edge;
        private readonly SpriteRenderer edgeShadow;
        private readonly List<SpriteRenderer> wallShadows = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> wallCells = new List<SpriteRenderer>();
        private readonly TextMeshPro label;
        private readonly EffectsConfig config;
        private readonly SpriteLibrary sprites;
        private int shownHits = int.MinValue;

        /// <summary>
        /// Creates an inactive element view under <paramref name="parent"/>, its Hard Pixel edge sized by
        /// <paramref name="config"/>; its hit squash carries <paramref name="levelId"/>.
        /// </summary>
        public ElementView(Transform parent, EffectsConfig config, object levelId, SpriteLibrary sprites)
        {
            this.config = config != null ? config : throw new System.ArgumentNullException(nameof(config));
            this.sprites = sprites ?? throw new System.ArgumentNullException(nameof(sprites));
            punch = new ProgressTween(levelId, ApplyPunch, null);
            root = new GameObject("Element").transform;
            root.SetParent(parent, false);
            body = sprites.MakeSliced(root, "Body", sprites.Art.HardPixel, Color.white, Layout.Sorting.Board);
            bodyShadow = sprites.MakeShadow(body, Layout.Sorting.BoardShadow);

            // A Hard Pixel's dark edge (Module 28 third follow-up): the same sliced sprite and tinted material over its
            // full Cells, under the body, which is inset by the edge width; one order for every edge, so they batch.
            edge = sprites.MakeSliced(root, "Edge", sprites.Art.HardPixel, Color.black, Layout.Sorting.HardPixelEdge);
            edge.sharedMaterial = sprites.TintedMaterial;
            edgeShadow = sprites.MakeShadow(edge, Layout.Sorting.BoardShadow);
            edge.gameObject.SetActive(false);
            label = sprites.MakeNumberText(root, "Hits", 1f, Layout.Sorting.ElementText);
            root.gameObject.SetActive(false);
        }

        /// <summary>True while the element is on screen.</summary>
        public bool IsShown => root.gameObject.activeSelf;

        /// <summary>
        /// Shows a Hard Pixel centred at <paramref name="center"/>, covering
        /// <paramref name="widthCells"/> x <paramref name="heightCells"/> cells of
        /// <paramref name="cellSize"/>, tinted <paramref name="color"/>, with <paramref name="hitsLeft"/> on it,
        /// its count sized for the digits of <paramref name="startCount"/>.
        /// </summary>
        public void Show(Vector2 center, int widthCells, int heightCells, float cellSize, Color color, int hitsLeft, int startCount)
        {
            Place(center, cellSize);
            var gap = 1f - Layout.CubeFillFraction;
            var full = new Vector2(widthCells - gap, heightCells - gap);

            // The edge keeps the element's full rect, inside its own Cells, and casts the shadow; the body shrinks.
            var inset = 2f * config.HardPixelEdgeWidthFraction;
            ShowBody(sprites.Art.HardPixel, full - new Vector2(inset, inset), color, Layout.Sorting.Board, true);
            bodyShadow.gameObject.SetActive(false);
            var edgeColor = new Color(color.r, color.g, color.b, 1f) * (1f - config.HardPixelEdgeDarkness);
            edgeColor.a = color.a;
            edge.color = edgeColor;
            SetSliced(edge, full);
            SpriteLibrary.SyncShadow(edgeShadow, edge);
            edge.gameObject.SetActive(true);
            HideWallCells(0);
            FitLabel(ElementType.HardPixel, widthCells, heightCells, startCount);
            SetHits(hitsLeft);
            root.gameObject.SetActive(true);
        }

        /// <summary>
        /// Shows a Wall (D39): one wall sprite per Cell at <see cref="Layout.TrimmedFillFraction"/>,
        /// untinted, without a number, centred and sized like <see cref="Show"/>.
        /// </summary>
        public void ShowWall(Vector2 center, int widthCells, int heightCells, float cellSize)
        {
            Place(center, cellSize);
            body.gameObject.SetActive(false);
            edge.gameObject.SetActive(false);
            var count = widthCells * heightCells;
            var wall = sprites.Art.Wall;
            while (wallCells.Count < count)
            {
                var cellRenderer = sprites.MakeSprite(root, "WallCell", wall, Color.white, Layout.Sorting.Board);
                wallCells.Add(cellRenderer);
                wallShadows.Add(sprites.MakeShadow(cellRenderer, Layout.Sorting.BoardShadow));
            }

            var scale = SpriteLibrary.FitScale(wall, Layout.TrimmedFillFraction, Layout.TrimmedFillFraction);
            for (var i = 0; i < count; i++)
            {
                // Cell (i % width, i / width) of the rectangle, row 0 at the top, relative to its centre.
                var x = i % widthCells - (widthCells - 1) * 0.5f;
                var y = (heightCells - 1) * 0.5f - i / widthCells;
                var cell = wallCells[i];
                cell.transform.localPosition = new Vector3(x, y, 0f);
                cell.transform.localScale = scale;
                SpriteLibrary.SyncShadow(wallShadows[i], cell);
                cell.gameObject.SetActive(true);
            }

            HideWallCells(count);
            ClearHits();
            root.gameObject.SetActive(true);
        }

        /// <summary>
        /// Shows an unbroken Ice Block (D42): the ice sprite sliced over the full
        /// Cells it covers, opaque, above the Cubes, with <paramref name="count"/> on it,
        /// sized for the digits of <paramref name="startCount"/>.
        /// </summary>
        public void ShowIce(Vector2 center, int widthCells, int heightCells, float cellSize, int count, int startCount)
        {
            Place(center, cellSize);
            ShowBody(sprites.Art.Ice, new Vector2(widthCells, heightCells), Color.white, Layout.Sorting.Ice, false);
            HideEdge();
            HideWallCells(0);
            FitLabel(ElementType.Ice, widthCells, heightCells, startCount);
            SetHits(count);
            root.gameObject.SetActive(true);
        }

        /// <summary>
        /// Shows the unbroken Plank (D56): the plank sprite sliced over the full
        /// Cells it covers, opaque, above the Cubes, with <paramref name="count"/>
        /// on it, sized for the digits of <paramref name="startCount"/> like every count.
        /// </summary>
        public void ShowPlank(Vector2 center, int widthCells, int heightCells, float cellSize, int count, int startCount)
        {
            Place(center, cellSize);
            ShowBody(sprites.Art.Plank, new Vector2(widthCells, heightCells), Color.white, Layout.Sorting.Plank, false);
            HideEdge();
            HideWallCells(0);
            FitLabel(ElementType.Plank, widthCells, heightCells, startCount);
            SetHits(count);
            root.gameObject.SetActive(true);
        }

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
            label.SetText("{0}", hitsLeft);
        }

        /// <summary>
        /// A hit landed (Module 22): the shown block swells by <paramref name="amount"/>
        /// about its centre and back over <paramref name="seconds"/>. Nothing for a hidden one.
        /// </summary>
        public void Punch(float amount, float seconds)
        {
            if (!IsShown)
            {
                return;
            }

            punchAmount = amount;
            punch.Start(seconds);
        }

        /// <summary>Hides the element; it stays in the pool, and a running squash stops.</summary>
        public void Hide()
        {
            StopPunch();
            root.gameObject.SetActive(false);
        }

        private void Place(Vector2 center, float size)
        {
            StopPunch();
            cellSize = size;
            root.localPosition = center;
            root.localScale = new Vector3(size, size, 1f);
        }

        private void ApplyPunch()
        {
            var scale = cellSize * EffectCurves.Punch(punch.Elapsed, punch.Seconds, punchAmount);
            root.localScale = new Vector3(scale, scale, 1f);
        }

        private void StopPunch()
        {
            if (punch.IsRunning)
            {
                punch.Stop();
                root.localScale = new Vector3(cellSize, cellSize, 1f);
            }
        }

        // The sliced body at size cells; its border keeps its share of a cell because the root is one cell. A
        // tinted sprite (Hard Pixel) draws with the tinted material, a fixed one (Ice) with the plain one.
        private void ShowBody(Sprite sprite, Vector2 size, Color color, int sortingOrder, bool isTinted)
        {
            if (body.sprite != sprite)
            {
                body.sprite = sprite;
            }

            var material = isTinted ? sprites.TintedMaterial : sprites.SpriteMaterial;
            if (body.sharedMaterial != material)
            {
                body.sharedMaterial = material;
            }

            SetSliced(body, size);
            body.color = color;
            bodyShadow.color = new Color(0f, 0f, 0f, Layout.ShadowAlpha);
            body.sortingOrder = sortingOrder;
            SpriteLibrary.SyncShadow(bodyShadow, body);
            bodyShadow.gameObject.SetActive(true);
            body.gameObject.SetActive(true);
        }

        // A sliced renderer smaller than its sprite's two borders (a 1x1 Plank, an inset Hard Pixel body) is drawn
        // scaled down, so its corners shrink to fit instead of overlapping; otherwise at scale 1 with
        // SpriteRenderer.size in cells.
        private static void SetSliced(SpriteRenderer renderer, Vector2 size)
        {
            var sprite = renderer.sprite;
            var border = sprite.border / sprite.pixelsPerUnit;
            var fit = Mathf.Min(1f, FitBorders(size.x, border.x + border.z), FitBorders(size.y, border.y + border.w));
            renderer.transform.localScale = new Vector3(fit, fit, 1f);
            renderer.size = size / fit;
        }

        private void HideEdge() => edge.gameObject.SetActive(false);

        // The scale at which a side of the given length fits its two borders; 1 when it already does.
        private static float FitBorders(float length, float borders) => borders > length ? length / borders : 1f;

        // The count fitted to its type's box on an element of the given Cells (Module 28): the rule the Level Editor
        // warns with, so a Hard Pixel uses its own fractions and inset.
        private void FitLabel(ElementType type, int widthCells, int heightCells, int startCount) =>
            sprites.Counts.Fit(label, type, widthCells, heightCells, ElementMarks.DigitCount(startCount), cellSize);

        private void HideWallCells(int from)
        {
            for (var i = from; i < wallCells.Count; i++)
            {
                wallCells[i].gameObject.SetActive(false);
            }
        }
    }
}
