using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The look of a forced tutorial step and of the booster hint (Module 35, D69):
    /// a dim with a hole over the target (four dim quads framing it and a thin
    /// ring), a text panel above or below the hole, and a pointing hand that bobs
    /// toward the target. The hand is a code-drawn placeholder (a chevron head on a
    /// rounded stem) until the image pass. Built once per Game scene and hidden;
    /// showing a step only moves, sizes, recolours and toggles these objects.
    /// Every size, colour and timing is a UiConfig value. Holds no tutorial rules.
    /// </summary>
    public sealed class TutorialOverlayView
    {
        private const int Sides = 4;
        private const float FullTurnRadians = 2f * Mathf.PI;

        // The placeholder hand's shape as fractions of UiConfig handSize: a chevron head, a rounded stem behind it.
        private const float HeadFraction = 0.6f;
        private const float StemLengthFraction = 0.6f;
        private const float StemThicknessFraction = 0.32f;
        private const float StemBackFraction = 0.45f;

        private readonly UiConfig config;
        private readonly Transform root;
        private readonly SpriteRenderer[] dims = new SpriteRenderer[Sides];
        private readonly SpriteRenderer[] ring = new SpriteRenderer[Sides];
        private readonly SpriteRenderer panel;
        private readonly TextMeshPro text;
        private readonly Transform hand;
        private readonly SpriteRenderer handHead;
        private readonly SpriteRenderer handStem;
        private Rect visible = new Rect(-9f, -16f, 18f, 32f);
        private bool isDimmed;
        private bool hasPanel;
        private float panelHeight;
        private float fade;
        private float bobTime;

        /// <summary>Creates the hidden overlay under <paramref name="parent"/>.</summary>
        public TutorialOverlayView(Transform parent, SpriteLibrary sprites, UiConfig config)
        {
            this.config = config != null ? config : throw new System.ArgumentNullException(nameof(config));
            if (sprites == null)
            {
                throw new System.ArgumentNullException(nameof(sprites));
            }

            root = new GameObject("TutorialOverlay").transform;
            root.SetParent(parent, false);
            for (var i = 0; i < Sides; i++)
            {
                dims[i] = sprites.MakeSquare(root, "Dim" + i, config.TutorialDimColor, Vector2.one, Layout.Sorting.TutorialDim);
                ring[i] = sprites.MakeSquare(root, "Ring" + i, config.TutorialRingColor, Vector2.one, Layout.Sorting.TutorialRing);
            }

            panel = sprites.MakeRounded(root, "Panel", config.PanelColor, Layout.Sorting.TutorialPanel);
            text = sprites.MakeUiText(root, "Text", config.TutorialFontSize, Layout.Sorting.TutorialPanelText);
            text.color = config.TextColor;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.rectTransform.sizeDelta = new Vector2(config.TutorialPanelWidth - 2f * config.TutorialPanelPadding, Layout.TextBoxHeight);

            hand = new GameObject("Hand").transform;
            hand.SetParent(root, false);
            handStem = sprites.MakeRounded(hand, "Stem", config.HandColor, Layout.Sorting.TutorialHand);
            var stemThickness = config.HandSize * StemThicknessFraction;
            SpriteLibrary.SetRoundedRect(handStem, new Vector2(config.HandSize * StemLengthFraction, stemThickness), stemThickness / 2f);
            handStem.transform.localPosition = new Vector2(-config.HandSize * StemBackFraction, 0f);
            handHead = sprites.MakeSprite(hand, "Head", sprites.Chevron, config.HandColor, Layout.Sorting.TutorialHand);
            handHead.transform.localScale = new Vector3(config.HandSize * HeadFraction, config.HandSize * HeadFraction, 1f);
            root.gameObject.SetActive(false);
        }

        /// <summary>Whether anything shows.</summary>
        public bool IsShown => root.gameObject.activeSelf;

        /// <summary>Test hook: whether the dim shows (a step), not only the hand (the booster hint).</summary>
        internal bool IsDimmed => IsShown && isDimmed;

        /// <summary>The visible rect of the screen, which the dim covers.</summary>
        public void ApplyLayout(in ScreenLayout layout) => visible = MenuLayout.From(layout).Visible;

        /// <summary>A new step: <paramref name="stepText"/> in the panel, with the dim and the hand; fades in.</summary>
        public void ShowStep(string stepText)
        {
            isDimmed = true;
            hasPanel = true;
            text.SetText(stepText);
            var preferred = text.GetPreferredValues(stepText, config.TutorialPanelWidth - 2f * config.TutorialPanelPadding, Layout.TextBoxHeight);
            panelHeight = preferred.y + 2f * config.TutorialPanelPadding;
            SpriteLibrary.SetRoundedRect(panel, new Vector2(config.TutorialPanelWidth, panelHeight), UiLayout.PanelInnerCornerRadius);
            Open(true);
        }

        /// <summary>The hand alone (the booster hint): no dim, no panel.</summary>
        public void ShowHand()
        {
            isDimmed = false;
            hasPanel = false;
            Open(false);
        }

        /// <summary>Hides everything at once.</summary>
        public void Hide()
        {
            if (root.gameObject.activeSelf)
            {
                root.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Places the dim, ring, panel and hand around <paramref name="target"/> (world rect of the target, before the
        /// margin) and advances the fade and the bob by <paramref name="deltaSeconds"/> of frame time.
        /// </summary>
        public void Place(Rect target, float deltaSeconds)
        {
            if (!IsShown)
            {
                return;
            }

            fade = Mathf.Min(1f, fade + deltaSeconds / config.TutorialFadeSeconds);
            bobTime = (bobTime + deltaSeconds) % config.HandBobSeconds;
            var margin = config.TutorialHoleMargin;
            var hole = Rect.MinMaxRect(target.xMin - margin, target.yMin - margin, target.xMax + margin, target.yMax + margin);
            if (isDimmed)
            {
                PlaceDims(hole);
                PlaceRing(hole);
            }

            if (hasPanel)
            {
                PlacePanel(hole);
            }

            PlaceHand(hole.center);
        }

        private void Open(bool isStep)
        {
            fade = 0f;
            bobTime = 0f;
            for (var i = 0; i < Sides; i++)
            {
                SetActive(dims[i], isStep);
                SetActive(ring[i], isStep);
            }

            SetActive(panel, isStep);
            if (text.gameObject.activeSelf != isStep)
            {
                text.gameObject.SetActive(isStep);
            }

            if (!root.gameObject.activeSelf)
            {
                root.gameObject.SetActive(true);
            }
        }

        // Top and bottom span the visible width; left and right fill the hole's height between them.
        private void PlaceDims(Rect hole)
        {
            var top = Mathf.Clamp(hole.yMax, visible.yMin, visible.yMax);
            var bottom = Mathf.Clamp(hole.yMin, visible.yMin, visible.yMax);
            var left = Mathf.Clamp(hole.xMin, visible.xMin, visible.xMax);
            var right = Mathf.Clamp(hole.xMax, visible.xMin, visible.xMax);
            Cover(dims[0], visible.xMin, top, visible.xMax, visible.yMax);
            Cover(dims[1], visible.xMin, visible.yMin, visible.xMax, bottom);
            Cover(dims[2], visible.xMin, bottom, left, top);
            Cover(dims[3], right, bottom, visible.xMax, top);
            var color = config.TutorialDimColor;
            color.a *= fade;
            for (var i = 0; i < Sides; i++)
            {
                dims[i].color = color;
            }
        }

        private void PlaceRing(Rect hole)
        {
            var w = config.TutorialRingWidth;
            Cover(ring[0], hole.xMin - w, hole.yMax, hole.xMax + w, hole.yMax + w);
            Cover(ring[1], hole.xMin - w, hole.yMin - w, hole.xMax + w, hole.yMin);
            Cover(ring[2], hole.xMin - w, hole.yMin, hole.xMin, hole.yMax);
            Cover(ring[3], hole.xMax, hole.yMin, hole.xMax + w, hole.yMax);
            var color = config.TutorialRingColor;
            color.a *= fade;
            for (var i = 0; i < Sides; i++)
            {
                ring[i].color = color;
            }
        }

        // Above the hole when there is more room above, else below; kept inside the visible rect.
        private void PlacePanel(Rect hole)
        {
            var gap = config.TutorialPanelGap;
            var isAbove = visible.yMax - hole.yMax >= hole.yMin - visible.yMin;
            var y = isAbove ? hole.yMax + gap + panelHeight / 2f : hole.yMin - gap - panelHeight / 2f;
            y = Mathf.Clamp(y, visible.yMin + panelHeight / 2f, visible.yMax - panelHeight / 2f);
            var halfWidth = config.TutorialPanelWidth / 2f;
            var x = Mathf.Clamp(hole.center.x, visible.xMin + halfWidth, visible.xMax - halfWidth);
            var position = new Vector2(x, y);
            panel.transform.localPosition = position;
            text.transform.localPosition = position;
            var panelColor = config.PanelColor;
            panelColor.a *= fade;
            panel.color = panelColor;
            var textColor = config.TextColor;
            textColor.a *= fade;
            text.color = textColor;
        }

        // At the offset from the target's centre, pointing at it, bobbing toward it.
        private void PlaceHand(Vector2 center)
        {
            var offset = config.HandOffset;
            var direction = offset.sqrMagnitude > 0f ? -offset.normalized : Vector2.up;
            var bob = (1f - Mathf.Cos(bobTime / config.HandBobSeconds * FullTurnRadians)) / 2f * config.HandBobDistance;
            hand.localPosition = center + offset + direction * bob;
            hand.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            var color = config.HandColor;
            color.a *= fade;
            handHead.color = color;
            handStem.color = color;
        }

        private static void Cover(SpriteRenderer quad, float xMin, float yMin, float xMax, float yMax)
        {
            var width = Mathf.Max(0f, xMax - xMin);
            var height = Mathf.Max(0f, yMax - yMin);
            quad.transform.localPosition = new Vector2(xMin + width / 2f, yMin + height / 2f);
            quad.transform.localScale = new Vector3(width, height, 1f);
        }

        private static void SetActive(Component part, bool isActive)
        {
            if (part.gameObject.activeSelf != isActive)
            {
                part.gameObject.SetActive(isActive);
            }
        }
    }
}
