using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// One pooled Door (D37, D49): the tinted door_bar sprite sliced along the
    /// Cells it still occupies, EffectsConfig.DoorBarCellFraction of a Cell thick
    /// (never below DoorBarMinWorldThickness, Module 28) and plain, and the
    /// housing in the same Colour on the housing-end Cell, its slot turned
    /// toward the bar and on the bar's centreline, with the hits left (D31). The
    /// bar is drawn over the housing and ends at the slot, darkening into it,
    /// so it comes out of the opening; both cast a drop shadow. The root sits on the housing
    /// Cell and is scaled to one board cell, so the bar grows away from the
    /// housing in cell units. The housing is a multiple of the bar's thickness;
    /// its count is fitted to its round face and hidden when even the count
    /// floor does not fit there (the bar's length shows progress). A darker
    /// edge in the Door's Colour outlines the bar and the housing so they read
    /// against Cubes of the same Colour (Module 28 follow-ups). The length always comes from the simulation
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
        private readonly SpriteRenderer barEdge;
        private readonly SpriteRenderer housingEdge;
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
        private readonly SpriteLibrary sprites;
        private float punchAmount;

        // The bar's thickness across its length, in Cells, for the shown Door's Cell size (Module 28).
        private float barThickness = 1f;

        // The dark edge's width on each side, in bar thicknesses (Module 28 follow-up).
        private float edgeFraction;

        /// <summary>Creates an inactive Door view under <paramref name="parent"/>; its hit squash carries <paramref name="levelId"/>.</summary>
        public DoorView(Transform parent, EffectsConfig config, object levelId, SpriteLibrary sprites)
        {
            this.config = config != null ? config : throw new System.ArgumentNullException(nameof(config));
            this.sprites = sprites ?? throw new System.ArgumentNullException(nameof(sprites));
            punch = new ProgressTween(levelId, ApplyPunch, null);
            root = new GameObject("Door").transform;
            root.SetParent(parent, false);

            // The bar sprite is 1 unit thick; this frame scales it to the bar thickness, so the round
            // ends (the slice border) keep their shape and SpriteRenderer.size counts in thicknesses.
            barFrame = new GameObject("BarFrame").transform;
            barFrame.SetParent(root, false);
            bar = sprites.MakeSliced(barFrame, "Bar", sprites.Art.DoorBar, Color.white, Layout.Sorting.DoorBar);
            bar.sharedMaterial = sprites.TintedMaterial;
            barShadow = sprites.MakeShadow(bar, Layout.Sorting.BoardShadow);

            // The dark edge (Module 28 follow-up): the same sliced sprite and tinted material, a little thicker and
            // longer, behind the bar in the bar's frame, so its round ends stay concentric and it swells with a hit.
            barEdge = sprites.MakeSliced(barFrame, "BarEdge", sprites.Art.DoorBar, Color.black, Layout.Sorting.DoorEdge);
            barEdge.sharedMaterial = sprites.TintedMaterial;

            housing = sprites.MakeTinted(root, "Housing", sprites.Art.DoorHousing, Color.white, Layout.Sorting.DoorHousing);
            housingShadow = sprites.MakeShadow(housing, Layout.Sorting.BoardShadow);
            housingEdge = sprites.MakeTinted(root, "HousingEdge", sprites.Art.DoorHousing, Color.black, Layout.Sorting.DoorEdge);

            // The bar's last stretch darkens into the slot: the ramp's opaque end sits on the slot.
            fade = sprites.MakeSprite(root, "BarFade", sprites.FadeRamp, Layout.OpeningColor, Layout.Sorting.DoorBarFade);
            label = sprites.MakeNumberText(root, "Hits", 1f, Layout.Sorting.ElementText);
            root.gameObject.SetActive(false);
        }

        /// <summary>True while the Door is on screen.</summary>
        public bool IsShown => root.gameObject.activeSelf;

        /// <summary>
        /// Shows the Door with its housing centred at <paramref name="housingCenter"/>,
        /// its bar <paramref name="length"/> cells long toward
        /// <paramref name="towardFarEnd"/> (a unit step in cells), and
        /// <paramref name="hitsLeft"/> on the housing, sized for the digits of
        /// <paramref name="startHits"/> (hidden when they do not fit on its face).
        /// <paramref name="stackDepth"/> is the Door's line's distance from the
        /// Board edge it sits on: 0 for the outer Door of a stack. No lerp is
        /// running afterwards.
        /// </summary>
        public void Show(
            Vector2 housingCenter, Vector2 towardFarEnd, int length, float cellSize, Color color, int hitsLeft, int startHits,
            int stackDepth)
        {
            StopPunch();

            // Stacked Doors (Level 82) overlap where their thick bars meet; every part shares its order with the other
            // Doors', so the camera distance decides: the outer Door is nearer and always draws over the inner one.
            root.localPosition = new Vector3(housingCenter.x, housingCenter.y, stackDepth * Layout.DoorStackDepthStep);
            root.localScale = new Vector3(cellSize, cellSize, 1f);
            direction = towardFarEnd;
            bar.color = color;
            housing.color = color;
            var edgeColor = new Color(color.r, color.g, color.b, 1f) * (1f - config.DoorEdgeDarkness);
            edgeColor.a = color.a;
            barEdge.color = edgeColor;
            housingEdge.color = edgeColor;

            // Module 28 second follow-up: the bar is a Cell multiple with a world floor and the housing a multiple of the
            // bar, both from the rule the Level Editor warns with, in Cells under the Cell-scaled root. The count is
            // fitted to the housing's round face and hidden when even the count floor would not fit there.
            var rule = sprites.Counts.Rule;
            barThickness = rule.DoorBarThickness(cellSize) / cellSize;
            barFrame.localScale = new Vector3(barThickness, barThickness, 1f);
            edgeFraction = config.DoorEdgeWidthFraction;
            var edgeScale = 1f + 2f * edgeFraction;
            barEdge.transform.localScale = new Vector3(edgeScale, edgeScale, 1f);
            var size = rule.DoorHousingSide(cellSize) / cellSize;
            housing.transform.localScale = SpriteLibrary.FitScale(housing.sprite, size, size);
            var edgeSize = size + 2f * edgeFraction * barThickness;
            housingEdge.transform.localScale = SpriteLibrary.FitScale(housingEdge.sprite, edgeSize, edgeSize);
            var digits = ElementMarks.DigitCount(startHits);
            var isCountShown = rule.IsDoorCountShown(cellSize, digits);
            label.gameObject.SetActive(isCountShown);
            if (isCountShown)
            {
                sprites.Counts.FitHeight(label, rule.DoorCountHeight(cellSize, digits), cellSize);
            }

            // The housing's slot is on its right: mirrored for a bar to the left, turned for a vertical Door.
            var isHorizontal = towardFarEnd.x != 0f;
            var isMirrored = isHorizontal && towardFarEnd.x < 0f;
            var turn = isHorizontal ? 0f : towardFarEnd.y > 0f ? 90f : -90f;
            housing.flipX = isMirrored;
            housing.transform.localRotation = Quaternion.Euler(0f, 0f, turn);
            housingEdge.flipX = isMirrored;
            housingEdge.transform.localRotation = housing.transform.localRotation;
            barFrame.localRotation = Quaternion.Euler(0f, 0f, isHorizontal ? 0f : 90f);

            // The measured slot, in cells from the housing's centre once mirrored and turned. The housing moves
            // across the bar so the slot lies on the bar's centreline; the bar then ends at the slot.
            var slot = sprites.Art.DoorHousingSlotCenter;
            var slotLocal = new Vector2((slot.x - 0.5f) * size * (isMirrored ? -1f : 1f), (0.5f - slot.y) * size);
            slotLocal = Quaternion.Euler(0f, 0f, turn) * slotLocal;
            slotAlong = Vector2.Dot(slotLocal, direction);
            housing.transform.localPosition = -(slotLocal - direction * slotAlong);
            SpriteLibrary.SyncShadow(housingShadow, housing);
            housingEdge.transform.localPosition = housing.transform.localPosition;

            // The count sits on the housing's round face, a little toward the side away from the slot.
            var faceLocal = new Vector2((Layout.DoorHousingFaceCenterX - 0.5f) * size * (isMirrored ? -1f : 1f), 0f);
            label.transform.localPosition = housing.transform.localPosition + Quaternion.Euler(0f, 0f, turn) * faceLocal;

            fade.transform.localPosition = direction * (slotAlong + Layout.DoorEnterFadeCells * 0.5f);
            fade.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            fade.transform.localScale = new Vector3(Layout.DoorEnterFadeCells, barThickness, 1f);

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
            label.SetText("{0}", hitsLeft);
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
                barThickness, barThickness * EffectCurves.Punch(punch.Elapsed, punch.Seconds, punchAmount), 1f);

        private void StopPunch()
        {
            if (punch.IsRunning)
            {
                punch.Stop();
                barFrame.localScale = new Vector3(barThickness, barThickness, 1f);
            }
        }

        // The bar runs from the housing's slot to its far end, length cells from the housing Cell (inset like
        // Cubes there), never shorter than its round ends; it is drawn over the housing so it comes out of the slot.
        private void SetBar(float length)
        {
            shownLength = length;
            var gap = 1f - Layout.TrimmedFillFraction;
            var farEnd = length - 0.5f - gap * 0.5f;
            var along = Mathf.Max(barThickness, farEnd - slotAlong);
            barFrame.localPosition = direction * (slotAlong + along * 0.5f);
            bar.size = new Vector2(along / barThickness, 1f);

            // In the edge's own scale: edgeFraction longer at each end, so the ends stay round and concentric.
            barEdge.size = new Vector2((bar.size.x + 2f * edgeFraction) / (1f + 2f * edgeFraction), 1f);
            SpriteLibrary.SyncShadow(barShadow, bar);
        }
    }
}
