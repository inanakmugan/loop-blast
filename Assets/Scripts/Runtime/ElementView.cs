using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// One pooled rectangular Board Element (D49): a Hard Pixel is the tinted
    /// hard_pixel sprite sliced over its Cells (inset like Cubes) with its hits
    /// left as a number; a Wall is one wall sprite per Cell; an Ice Block is the
    /// ice sprite sliced over its full Cells with its count; the Plank (D56) is
    /// the plank sprite the same way, its count larger on a larger Plank. The root is scaled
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
        private readonly List<SpriteRenderer> wallShadows = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> wallCells = new List<SpriteRenderer>();
        private readonly TextMeshPro label;
        private int shownHits = int.MinValue;

        /// <summary>Creates an inactive element view under <paramref name="parent"/>; its hit squash carries <paramref name="levelId"/>.</summary>
        public ElementView(Transform parent, object levelId)
        {
            punch = new ProgressTween(levelId, ApplyPunch, null);
            root = new GameObject("Element").transform;
            root.SetParent(parent, false);
            body = SpriteLibrary.MakeSliced(root, "Body", SpriteLibrary.Art.HardPixel, Color.white, Layout.Sorting.Board);
            bodyShadow = SpriteLibrary.MakeShadow(body, Layout.Sorting.BoardShadow);
            label = SpriteLibrary.MakeNumberText(root, "Hits", Layout.ElementFontSizePerUnit, Layout.Sorting.ElementText);
            root.gameObject.SetActive(false);
        }

        /// <summary>True while the element is on screen.</summary>
        public bool IsShown => root.gameObject.activeSelf;

        /// <summary>
        /// Shows a Hard Pixel centred at <paramref name="center"/>, covering
        /// <paramref name="widthCells"/> x <paramref name="heightCells"/> cells of
        /// <paramref name="cellSize"/>, tinted <paramref name="color"/>, with <paramref name="hitsLeft"/> on it.
        /// </summary>
        public void Show(Vector2 center, int widthCells, int heightCells, float cellSize, Color color, int hitsLeft)
        {
            Place(center, cellSize);
            var gap = 1f - Layout.CubeFillFraction;
            ShowBody(SpriteLibrary.Art.HardPixel, new Vector2(widthCells - gap, heightCells - gap), color, Layout.Sorting.Board, true);
            HideWallCells(0);
            SetLabelScale(1f);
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
            var count = widthCells * heightCells;
            var wall = SpriteLibrary.Art.Wall;
            while (wallCells.Count < count)
            {
                var cellRenderer = SpriteLibrary.MakeSprite(root, "WallCell", wall, Color.white, Layout.Sorting.Board);
                wallCells.Add(cellRenderer);
                wallShadows.Add(SpriteLibrary.MakeShadow(cellRenderer, Layout.Sorting.BoardShadow));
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
        /// Cells it covers, opaque, above the Cubes, with <paramref name="count"/> on it.
        /// </summary>
        public void ShowIce(Vector2 center, int widthCells, int heightCells, float cellSize, int count)
        {
            Place(center, cellSize);
            ShowBody(SpriteLibrary.Art.Ice, new Vector2(widthCells, heightCells), Color.white, Layout.Sorting.Ice, false);
            HideWallCells(0);
            SetLabelScale(1f);
            SetHits(count);
            root.gameObject.SetActive(true);
        }

        /// <summary>
        /// Shows the unbroken Plank (D56): the plank sprite sliced over the full
        /// Cells it covers, opaque, above the Cubes, with <paramref name="count"/>
        /// on it, grown with the Plank's shorter side up to <see cref="Layout.PlankCountMaxScale"/>.
        /// </summary>
        public void ShowPlank(Vector2 center, int widthCells, int heightCells, float cellSize, int count)
        {
            Place(center, cellSize);
            ShowBody(SpriteLibrary.Art.Plank, new Vector2(widthCells, heightCells), Color.white, Layout.Sorting.Plank, false);
            HideWallCells(0);
            SetLabelScale(Mathf.Min(Mathf.Min(widthCells, heightCells), Layout.PlankCountMaxScale));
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

            var material = isTinted ? SpriteLibrary.TintedMaterial : SpriteLibrary.SpriteMaterial;
            if (body.sharedMaterial != material)
            {
                body.sharedMaterial = material;
            }

            // A body smaller than its two borders (a 1x1 Plank) is drawn scaled down, so its corners shrink to fit
            // instead of overlapping; otherwise at scale 1 with SpriteRenderer.size in cells.
            var border = sprite.border / sprite.pixelsPerUnit;
            var fit = Mathf.Min(1f, FitBorders(size.x, border.x + border.z), FitBorders(size.y, border.y + border.w));
            body.transform.localScale = new Vector3(fit, fit, 1f);
            body.size = size / fit;
            body.color = color;
            bodyShadow.color = new Color(0f, 0f, 0f, Layout.ShadowAlpha);
            body.sortingOrder = sortingOrder;
            SpriteLibrary.SyncShadow(bodyShadow, body);
            body.gameObject.SetActive(true);
        }

        // The scale at which a side of the given length fits its two borders; 1 when it already does.
        private static float FitBorders(float length, float borders) => borders > length ? length / borders : 1f;

        // The number at scale times the element number size (Hard Pixel and Door size at 1).
        private void SetLabelScale(float scale)
        {
            var fontSize = Layout.ElementFontSizePerUnit * scale;
            if (!Mathf.Approximately(label.fontSize, fontSize))
            {
                label.fontSize = fontSize;
            }
        }

        private void HideWallCells(int from)
        {
            for (var i = from; i < wallCells.Count; i++)
            {
                wallCells[i].gameObject.SetActive(false);
            }
        }
    }
}
