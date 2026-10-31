using System.Globalization;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// One pooled Door (D37, D49): the tinted door_bar sprite sliced along the
    /// Cells it still occupies, <see cref="Layout.DoorBarThickness"/> thick and
    /// plain, and the housing in the same Colour on the housing-end Cell, its slot turned
    /// toward the bar and on the bar's centreline, with the hits left (D31). The
    /// bar is drawn over the housing and ends at the slot, darkening into it,
    /// so it comes out of the opening; both cast a drop shadow. The root sits on the housing
    /// Cell and is scaled to one board cell, so the bar grows away from the
    /// housing in cell units. The length always comes from the simulation
    /// (start, restart, DoorRetracted); the view only lerps the bar toward it.
    /// </summary>
    public sealed class DoorView
    {
        private readonly Transform root;
        private readonly Transform barFrame;
        private readonly SpriteRenderer bar;
        private readonly SpriteRenderer housing;
        private readonly SpriteRenderer barShadow;
        private readonly SpriteRenderer housingShadow;
        private readonly SpriteRenderer fade;
        private readonly TextMeshPro label;
        private Vector2 direction;

        // How far along the bar's direction the housing's slot lies from the housing Cell's centre, in cells.
        private float slotAlong;
        private float shownLength;
        private float fromLength;
        private int targetLength;
        private float retractElapsed;
        private int shownHits = int.MinValue;
        private readonly ProgressTween punch;
        private readonly EffectsConfig config;
        private float punchAmount;

        /// <summary>Creates an inactive Door view under <paramref name="parent"/>; its hit squash carries <paramref name="levelId"/>.</summary>
        public DoorView(Transform parent, EffectsConfig config, object levelId)
        {
            this.config = config != null ? config : throw new System.ArgumentNullException(nameof(config));
            punch = new ProgressTween(levelId, ApplyPunch, null);
            root = new GameObject("Door").transform;
            root.SetParent(parent, false);

            // The bar sprite is 1 unit thick; this frame scales it to the bar thickness, so the round
            // ends (the slice border) keep their shape and SpriteRenderer.size counts in thicknesses.
            barFrame = new GameObject("BarFrame").transform;
            barFrame.SetParent(root, false);
            barFrame.localScale = new Vector3(Layout.DoorBarThickness, Layout.DoorBarThickness, 1f);
            bar = SpriteLibrary.MakeSliced(barFrame, "Bar", SpriteLibrary.Art.DoorBar, Color.white, Layout.Sorting.DoorBar);
            bar.sharedMaterial = SpriteLibrary.TintedMaterial;
            barShadow = SpriteLibrary.MakeShadow(bar, Layout.Sorting.BoardShadow);

            housing = SpriteLibrary.MakeTinted(root, "Housing", SpriteLibrary.Art.DoorHousing, Color.white, Layout.Sorting.DoorHousing);
            housing.transform.localScale = SpriteLibrary.FitScale(housing.sprite, Layout.DoorHousingFraction, Layout.DoorHousingFraction);
            housingShadow = SpriteLibrary.MakeShadow(housing, Layout.Sorting.BoardShadow);

            // The bar's last stretch darkens into the slot: the ramp's opaque end sits on the slot.
            fade = SpriteLibrary.MakeSprite(root, "BarFade", SpriteLibrary.FadeRamp, Layout.OpeningColor, Layout.Sorting.DoorBarFade);
            label = SpriteLibrary.MakeNumberText(root, "Hits", Layout.ElementFontSizePerUnit, Layout.Sorting.ElementText);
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
            StopPunch();
            root.localPosition = housingCenter;
            root.localScale = new Vector3(cellSize, cellSize, 1f);
            direction = towardFarEnd;
            bar.color = color;
            housing.color = color;

            // The housing's slot is on its right: mirrored for a bar to the left, turned for a vertical Door.
            var isHorizontal = towardFarEnd.x != 0f;
            var isMirrored = isHorizontal && towardFarEnd.x < 0f;
            var turn = isHorizontal ? 0f : towardFarEnd.y > 0f ? 90f : -90f;
            housing.flipX = isMirrored;
            housing.transform.localRotation = Quaternion.Euler(0f, 0f, turn);
            barFrame.localRotation = Quaternion.Euler(0f, 0f, isHorizontal ? 0f : 90f);

            // The measured slot, in cells from the housing's centre once mirrored and turned. The housing moves
            // across the bar so the slot lies on the bar's centreline; the bar then ends at the slot.
            var slot = SpriteLibrary.Art.DoorHousingSlotCenter;
            var size = Layout.DoorHousingFraction;
            var slotLocal = new Vector2((slot.x - 0.5f) * size * (isMirrored ? -1f : 1f), (0.5f - slot.y) * size);
            slotLocal = Quaternion.Euler(0f, 0f, turn) * slotLocal;
            slotAlong = Vector2.Dot(slotLocal, direction);
            housing.transform.localPosition = -(slotLocal - direction * slotAlong);
            SpriteLibrary.SyncShadow(housingShadow, housing);
            label.transform.localPosition = housing.transform.localPosition;

            fade.transform.localPosition = direction * (slotAlong + Layout.DoorEnterFadeCells * 0.5f);
            fade.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            fade.transform.localScale = new Vector3(Layout.DoorEnterFadeCells, Layout.DoorBarThickness, 1f);

            targetLength = length;
            fromLength = length;
            retractElapsed = config.DoorRetractSeconds;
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

        /// <summary>Advances the shrink by <paramref name="deltaSeconds"/>, easing out into the new length (Module 22).</summary>
        public void Animate(float deltaSeconds)
        {
            if (!IsShown || retractElapsed >= config.DoorRetractSeconds)
            {
                return;
            }

            retractElapsed += deltaSeconds;
            var t = EffectCurves.EaseOut(retractElapsed / config.DoorRetractSeconds);
            SetBar(Mathf.Lerp(fromLength, targetLength, t));
        }

        /// <summary>
        /// A hit landed (Module 22): the bar swells across its thickness by
        /// <paramref name="amount"/> and back over <paramref name="seconds"/>; its
        /// length stays what the simulation says. Nothing for a hidden Door.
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

        /// <summary>Hides the Door; it stays in the pool, and a running squash stops.</summary>
        public void Hide()
        {
            StopPunch();
            root.gameObject.SetActive(false);
        }

        // The bar frame's local y is across the bar whatever its turn, so only the thickness swells.
        private void ApplyPunch() =>
            barFrame.localScale = new Vector3(
                Layout.DoorBarThickness, Layout.DoorBarThickness * EffectCurves.Punch(punch.Elapsed, punch.Seconds, punchAmount), 1f);

        private void StopPunch()
        {
            if (punch.IsRunning)
            {
                punch.Stop();
                barFrame.localScale = new Vector3(Layout.DoorBarThickness, Layout.DoorBarThickness, 1f);
            }
        }

        // The bar runs from the housing's slot to its far end, length cells from the housing Cell (inset like
        // Cubes there), never shorter than its round ends; it is drawn over the housing so it comes out of the slot.
        private void SetBar(float length)
        {
            shownLength = length;
            var gap = 1f - Layout.TrimmedFillFraction;
            var farEnd = length - 0.5f - gap * 0.5f;
            var along = Mathf.Max(Layout.DoorBarThickness, farEnd - slotAlong);
            barFrame.localPosition = direction * (slotAlong + along * 0.5f);
            bar.size = new Vector2(along / Layout.DoorBarThickness, 1f);
            SpriteLibrary.SyncShadow(barShadow, bar);
        }
    }
}
