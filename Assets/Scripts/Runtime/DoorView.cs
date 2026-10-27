using System.Globalization;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// One pooled Door (D37): a bar in the Door's Color over the Cells it still
    /// occupies and a darker housing square on the housing-end Cell with the
    /// hits left. The root sits on the housing Cell and is scaled to one board
    /// cell, so the bar grows away from the housing in cell units. The length
    /// always comes from the simulation (start, restart, DoorRetracted); the view
    /// only lerps the bar toward it.
    /// </summary>
    public sealed class DoorView
    {
        private readonly Transform root;
        private readonly SpriteRenderer bar;
        private readonly SpriteRenderer housing;
        private readonly TextMeshPro label;
        private Vector2 direction;
        private float shownLength;
        private float fromLength;
        private int targetLength;
        private float retractElapsed;
        private int shownHits = int.MinValue;

        /// <summary>Creates an inactive Door view under <paramref name="parent"/>.</summary>
        public DoorView(Transform parent)
        {
            root = new GameObject("Door").transform;
            root.SetParent(parent, false);
            bar = SpriteLibrary.MakeSquare(root, "Bar", Color.white, Vector2.one, Layout.Sorting.Board);
            housing = SpriteLibrary.MakeSquare(root, "Housing", Color.white, Vector2.one, Layout.Sorting.DoorHousing);
            label = SpriteLibrary.MakeText(root, "Hits", Layout.ElementFontSizePerUnit, Layout.Sorting.ElementText);
            root.gameObject.SetActive(false);
        }

        /// <summary>True while the Door is on screen.</summary>
        public bool IsShown => root.gameObject.activeSelf;

        /// <summary>
        /// Shows the Door with its housing centred at <paramref name="housingCenter"/>,
        /// its bar <paramref name="length"/> cells long toward
        /// <paramref name="towardFarEnd"/> (a unit step in cells), and
        /// <paramref name="hitsLeft"/> on the housing. No lerp is running afterwards.
        /// </summary>
        public void Show(Vector2 housingCenter, Vector2 towardFarEnd, int length, float cellSize, Color color, int hitsLeft)
        {
            root.localPosition = housingCenter;
            root.localScale = new Vector3(cellSize, cellSize, 1f);
            direction = towardFarEnd;
            bar.color = color;
            housing.color = new Color(color.r * Layout.DoorHousingDarken, color.g * Layout.DoorHousingDarken, color.b * Layout.DoorHousingDarken, color.a);
            var inset = Layout.CubeCellFraction;
            housing.transform.localScale = new Vector3(inset, inset, 1f);
            targetLength = length;
            fromLength = length;
            retractElapsed = Layout.DoorRetractSeconds;
            SetBar(length);
            SetHits(hitsLeft);
            root.gameObject.SetActive(true);
        }

        /// <summary>Shows <paramref name="hitsLeft"/> on the housing.</summary>
        public void SetHits(int hitsLeft)
        {
            if (hitsLeft == shownHits)
            {
                return;
            }

            shownHits = hitsLeft;
            label.SetText(hitsLeft.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>Starts shrinking the bar from its shown length to <paramref name="newLength"/> (DoorRetracted).</summary>
        public void Retract(int newLength)
        {
            fromLength = shownLength;
            targetLength = newLength;
            retractElapsed = 0f;
        }

        /// <summary>Advances the shrink lerp by <paramref name="deltaSeconds"/>.</summary>
        public void Animate(float deltaSeconds)
        {
            if (!IsShown || retractElapsed >= Layout.DoorRetractSeconds)
            {
                return;
            }

            retractElapsed += deltaSeconds;
            var t = Mathf.Clamp01(retractElapsed / Layout.DoorRetractSeconds);
            SetBar(Mathf.Lerp(fromLength, targetLength, t));
        }

        /// <summary>Hides the Door; it stays in the pool.</summary>
        public void Hide() => root.gameObject.SetActive(false);

        // The bar covers length cells from the housing Cell, inset like Cubes at both ends.
        private void SetBar(float length)
        {
            shownLength = length;
            var gap = 1f - Layout.CubeCellFraction;
            var along = Mathf.Max(0f, length - gap);
            var across = Layout.CubeCellFraction;
            bar.transform.localPosition = direction * ((length - 1f) * 0.5f);
            bar.transform.localScale = direction.x != 0f ? new Vector3(along, across, 1f) : new Vector3(across, along, 1f);
        }
    }
}
