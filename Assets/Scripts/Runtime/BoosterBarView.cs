using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The booster bar, code-drawn: a light blue strip across the bottom of the
    /// screen with a lighter top edge, and per booster a round button (a light
    /// disc in a darker rim) with its icon and its count in a blue badge at the
    /// bottom right; no name, the icon says it. Shows what it is told; whether a press
    /// does anything is decided by GameView and the simulation. The locked
    /// ("Lv N") and "+" states come with the Meta phase.
    /// </summary>
    public sealed class BoosterBarView
    {
        private readonly Transform root;
        private readonly SpriteRenderer[] rims = new SpriteRenderer[BoosterKinds.Count];
        private readonly SpriteRenderer[] discs = new SpriteRenderer[BoosterKinds.Count];
        private readonly SpriteRenderer[] icons = new SpriteRenderer[BoosterKinds.Count];
        private readonly SpriteRenderer[] badges = new SpriteRenderer[BoosterKinds.Count];
        private readonly TextMeshPro[] countLabels = new TextMeshPro[BoosterKinds.Count];
        private readonly int[] shownCounts = new int[BoosterKinds.Count];
        private readonly bool[] shownEnabled = new bool[BoosterKinds.Count];

        /// <summary>True while the bar is showing (it hides during the colour pick).</summary>
        public bool IsVisible => root.gameObject.activeSelf;

        /// <summary>Creates the bar under <paramref name="parent"/>.</summary>
        public BoosterBarView(Transform parent)
        {
            root = new GameObject("BoosterBar").transform;
            root.SetParent(parent, false);

            // The strip reaches far below its top so tall screens, which get margin below the reference area, show no gap.
            var stripWidth = Layout.BoosterBarWidth;
            var strip = SpriteLibrary.MakeSquare(
                root, "Strip", Layout.BoosterBarColor, new Vector2(stripWidth, Layout.BoosterBarDepth), Layout.Sorting.BoosterStrip);
            strip.transform.localPosition = new Vector2(0f, Layout.BoosterBarTopY - Layout.BoosterBarDepth / 2f);
            var edge = SpriteLibrary.MakeSquare(
                root, "StripEdge", Layout.BoosterBarEdgeColor, new Vector2(stripWidth, Layout.BoosterBarEdgeHeight), Layout.Sorting.BoosterStrip);
            edge.transform.localPosition = new Vector2(0f, Layout.BoosterBarTopY - Layout.BoosterBarEdgeHeight / 2f);

            var discSize = Layout.BoosterButtonSize * (1f - 2f * Layout.BoosterRimFraction);
            for (var i = 0; i < BoosterKinds.Count; i++)
            {
                var center = Layout.BoosterButtonCenter(i, BoosterKinds.Count);
                rims[i] = Disc("Rim" + i, center, Layout.BoosterButtonSize, Layout.BoosterRimColor, Layout.Sorting.BoosterBar);
                discs[i] = Disc("Disc" + i, center, discSize, Layout.BoosterDiscColor, Layout.Sorting.BoosterDisc);

                icons[i] = SpriteLibrary.MakeSprite(root, "Icon" + i, Icon((BoosterKind)i), Color.white, Layout.Sorting.BoosterIcon);
                icons[i].transform.localPosition = center;
                icons[i].transform.localScale = SpriteLibrary.FitInside(icons[i].sprite, Layout.BoosterButtonSize * Layout.BoosterIconFraction);

                badges[i] = Disc("Badge" + i, center + Layout.BoosterBadgeOffset, Layout.BoosterBadgeSize, Layout.BoosterBadgeColor, Layout.Sorting.BoosterBadge);

                countLabels[i] = SpriteLibrary.MakeNumberText(root, "Count" + i, Layout.BoosterCountFontSize, Layout.Sorting.BoosterBarText);
                countLabels[i].transform.localPosition = center + Layout.BoosterBadgeOffset;
                shownCounts[i] = int.MinValue;
                shownEnabled[i] = true;
            }
        }

        /// <summary>Shows or hides the whole bar.</summary>
        public void SetVisible(bool isVisible)
        {
            if (root.gameObject.activeSelf != isVisible)
            {
                root.gameObject.SetActive(isVisible);
            }
        }

        /// <summary>Shows <paramref name="count"/> on the button of <paramref name="kind"/>, dimmed when not enabled; rewrites only on change.</summary>
        public void SetButton(BoosterKind kind, int count, bool isEnabled)
        {
            var i = (int)kind;
            if (count != shownCounts[i])
            {
                shownCounts[i] = count;
                countLabels[i].SetText("{0}", count);
            }

            if (isEnabled == shownEnabled[i])
            {
                return;
            }

            shownEnabled[i] = isEnabled;
            var alpha = isEnabled ? 1f : Layout.BoosterDisabledAlpha;
            SetAlpha(rims[i], Layout.BoosterRimColor, alpha);
            SetAlpha(discs[i], Layout.BoosterDiscColor, alpha);
            SetAlpha(icons[i], Color.white, alpha);
            SetAlpha(badges[i], Layout.BoosterBadgeColor, alpha);
            countLabels[i].alpha = alpha;
        }

        /// <summary>The booster whose button contains <paramref name="worldPoint"/>, or null; also null while hidden.</summary>
        public BoosterKind? HitTest(Vector2 worldPoint)
        {
            if (!IsVisible)
            {
                return null;
            }

            var half = Layout.BoosterButtonSize / 2f;
            for (var i = 0; i < BoosterKinds.Count; i++)
            {
                var center = Layout.BoosterButtonCenter(i, BoosterKinds.Count);
                if (Mathf.Abs(worldPoint.x - center.x) <= half && Mathf.Abs(worldPoint.y - center.y) <= half)
                {
                    return (BoosterKind)i;
                }
            }

            return null;
        }

        private static Sprite Icon(BoosterKind kind)
        {
            var art = SpriteLibrary.Art;
            switch (kind)
            {
                case BoosterKind.AddTray:
                    return art.BoosterAddTray;
                case BoosterKind.Hand:
                    return art.BoosterHand;
                case BoosterKind.Shuffle:
                    return art.BoosterShuffle;
                default:
                    return art.BoosterSuper;
            }
        }

        private static void SetAlpha(SpriteRenderer renderer, Color color, float alpha)
        {
            color.a = alpha;
            renderer.color = color;
        }

        private SpriteRenderer Disc(string name, Vector2 center, float diameter, Color color, int sortingOrder)
        {
            var disc = SpriteLibrary.MakeSprite(root, name, SpriteLibrary.Circle, color, sortingOrder);
            disc.transform.localPosition = center;
            disc.transform.localScale = new Vector3(diameter, diameter, 1f);
            return disc;
        }
    }
}
