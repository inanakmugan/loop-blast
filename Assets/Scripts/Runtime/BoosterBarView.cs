using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The booster bar, code-drawn: a light blue strip across the bottom of the
    /// screen with a lighter top edge, and per booster a round button (a light
    /// disc in a darker rim) with its icon and its count in a blue badge at the
    /// bottom right; no name, the icon says it. Shows what it is told; whether a press
    /// does anything is decided by GameView and the simulation. Module 32 adds
    /// the locked state ("Lv N" over a dimmed button) and the empty state (a
    /// green "+" badge that opens Booster purchase).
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

        // Module 32: "Lv N" over a locked button and the green "+" badge of an empty one, built hidden.
        private readonly TextMeshPro[] lockLabels = new TextMeshPro[BoosterKinds.Count];
        private readonly TextMeshPro[] plusLabels = new TextMeshPro[BoosterKinds.Count];
        private readonly LoopBlast.UI.BoosterButtonState[] shownStates = new LoopBlast.UI.BoosterButtonState[BoosterKinds.Count];
        private readonly int[] shownLockLevels = new int[BoosterKinds.Count];
        private Color plusColor = Layout.BoosterBadgeColor;
        private readonly SpriteRenderer strip;
        private readonly SpriteRenderer edge;

        // The button colours now: the Layout colours, or their tier tint (D65).
        private Color rimColor = Layout.BoosterRimColor;
        private Color discColor = Layout.BoosterDiscColor;

        // How far the buttons sit from their 9:16 place, and the strip's top in the root's frame.
        private float offsetY;
        private float stripTopLocalY = Layout.BoosterBarTopY;

        /// <summary>True while the bar is showing (it hides during the colour pick).</summary>
        public bool IsVisible => root.gameObject.activeSelf;

        private readonly SpriteLibrary sprites;

        /// <summary>Creates the bar under <paramref name="parent"/> from <paramref name="sprites"/>, laid out for 9:16 until <see cref="ApplyLayout"/>.</summary>
        public BoosterBarView(Transform parent, SpriteLibrary sprites)
        {
            this.sprites = sprites ?? throw new System.ArgumentNullException(nameof(sprites));
            root = new GameObject("BoosterBar").transform;
            root.SetParent(parent, false);

            // Built at the 9:16 positions under the root; ApplyLayout moves the root and resizes the strip.
            strip = sprites.MakeSquare(root, "Strip", Layout.BoosterBarColor, Vector2.one, Layout.Sorting.BoosterStrip);
            edge = sprites.MakeSquare(
                root, "StripEdge", Layout.BoosterBarEdgeColor, new Vector2(Layout.BoosterBarWidth, Layout.BoosterBarEdgeHeight), Layout.Sorting.BoosterStrip);
            PlaceStrip();

            var discSize = Layout.BoosterButtonSize * (1f - 2f * Layout.BoosterRimFraction);
            for (var i = 0; i < BoosterKinds.Count; i++)
            {
                var center = Layout.BoosterButtonCenter(i, BoosterKinds.Count);
                rims[i] = Disc("Rim" + i, center, Layout.BoosterButtonSize, Layout.BoosterRimColor, Layout.Sorting.BoosterBar);
                discs[i] = Disc("Disc" + i, center, discSize, Layout.BoosterDiscColor, Layout.Sorting.BoosterDisc);

                icons[i] = sprites.MakeSprite(root, "Icon" + i, Icon((BoosterKind)i), Color.white, Layout.Sorting.BoosterIcon);
                icons[i].transform.localPosition = center;
                icons[i].transform.localScale = SpriteLibrary.FitInside(icons[i].sprite, Layout.BoosterButtonSize * Layout.BoosterIconFraction);

                badges[i] = Disc("Badge" + i, center + Layout.BoosterBadgeOffset, Layout.BoosterBadgeSize, Layout.BoosterBadgeColor, Layout.Sorting.BoosterBadge);

                countLabels[i] = sprites.MakeNumberText(root, "Count" + i, Layout.BoosterCountFontSize, Layout.Sorting.BoosterBarText);
                countLabels[i].transform.localPosition = center + Layout.BoosterBadgeOffset;

                plusLabels[i] = sprites.MakeUiText(root, "Plus" + i, Layout.BoosterPlusFontSize, Layout.Sorting.BoosterBarText);
                plusLabels[i].transform.localPosition = center + Layout.BoosterBadgeOffset;
                plusLabels[i].SetText(PlusText);
                plusLabels[i].gameObject.SetActive(false);
                lockLabels[i] = sprites.MakeUiText(root, "Lock" + i, Layout.BoosterLockFontSize, Layout.Sorting.BoosterBarText);
                lockLabels[i].transform.localPosition = center;
                lockLabels[i].gameObject.SetActive(false);

                shownCounts[i] = int.MinValue;
                shownEnabled[i] = true;
                shownStates[i] = LoopBlast.UI.BoosterButtonState.Available;
                shownLockLevels[i] = -1;
            }
        }

        /// <summary>The label of an empty booster's badge, which opens Booster purchase.</summary>
        public const string PlusText = "+";

        /// <summary>The badge colour of an empty booster (UiConfig's main button green).</summary>
        public void SetPlusColor(Color color)
        {
            plusColor = color;
            for (var i = 0; i < BoosterKinds.Count; i++)
            {
                ApplyButtonColors(i);
            }
        }

        /// <summary>
        /// Shows <paramref name="button"/> on its booster's button (Module 32): the count while Available, a green
        /// "+" badge while Empty, "Lv N" over a dimmed icon and no badge while Locked; dimmed when not
        /// <paramref name="isEnabled"/>. Rewrites only what changed.
        /// </summary>
        public void SetButton(BoosterKind kind, in LoopBlast.UI.BoosterButton button, bool isEnabled)
        {
            var i = (int)kind;
            var state = button.State;
            if (state != shownStates[i])
            {
                shownStates[i] = state;
                countLabels[i].gameObject.SetActive(state == LoopBlast.UI.BoosterButtonState.Available);
                plusLabels[i].gameObject.SetActive(state == LoopBlast.UI.BoosterButtonState.Empty);
                lockLabels[i].gameObject.SetActive(state == LoopBlast.UI.BoosterButtonState.Locked);
                badges[i].gameObject.SetActive(state != LoopBlast.UI.BoosterButtonState.Locked);
                ApplyButtonColors(i);
            }

            // Compared by level, so the "Lv N" string is built only when it changes (no per-frame allocation).
            if (state == LoopBlast.UI.BoosterButtonState.Locked && shownLockLevels[i] != button.UnlockLevel)
            {
                shownLockLevels[i] = button.UnlockLevel;
                lockLabels[i].SetText(button.LockText);
            }

            SetButton(kind, button.Count, isEnabled);
        }

        /// <summary>
        /// Moves the bar to <paramref name="layout"/>: the buttons to <see cref="ScreenLayout.BoosterBarY"/>, the
        /// strip's top to <see cref="ScreenLayout.BoosterStripTopY"/>. Its depth still reaches past the screen bottom.
        /// </summary>
        public void ApplyLayout(in ScreenLayout layout)
        {
            offsetY = layout.BoosterBarY - Layout.BoosterBarY;
            stripTopLocalY = layout.BoosterStripTopY - offsetY;
            var position = new Vector3(0f, offsetY, 0f);
            if (root.localPosition != position)
            {
                root.localPosition = position;
            }

            PlaceStrip();
        }

        /// <summary>World centre of the button of <paramref name="kind"/> (where an Add Tray flight starts).</summary>
        public Vector2 ButtonCenter(BoosterKind kind) =>
            Layout.BoosterButtonCenter((int)kind, BoosterKinds.Count) + new Vector2(0f, offsetY);

        // In the root's frame: from the strip top down BoosterBarDepth, past the screen bottom.
        private void PlaceStrip()
        {
            var top = stripTopLocalY;
            var height = Layout.BoosterBarDepth;
            strip.transform.localScale = new Vector3(Layout.BoosterBarWidth, height, 1f);
            strip.transform.localPosition = new Vector2(0f, top - height / 2f);
            edge.transform.localPosition = new Vector2(0f, top - Layout.BoosterBarEdgeHeight / 2f);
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
            ApplyButtonColors(i);
        }

        /// <summary>
        /// Colours the strip, its edge and the button rims and discs (the tier tint on Hard and Very Hard levels,
        /// D65); disabled buttons keep their dimmed alpha.
        /// </summary>
        public void SetColors(Color stripColor, Color edgeColor, Color buttonRimColor, Color buttonDiscColor)
        {
            strip.color = stripColor;
            edge.color = edgeColor;
            rimColor = buttonRimColor;
            discColor = buttonDiscColor;
            for (var i = 0; i < BoosterKinds.Count; i++)
            {
                ApplyButtonColors(i);
            }
        }

        private void ApplyButtonColors(int i)
        {
            var alpha = shownEnabled[i] ? 1f : Layout.BoosterDisabledAlpha;
            SetAlpha(rims[i], rimColor, alpha);
            SetAlpha(discs[i], discColor, alpha);
            SetAlpha(icons[i], Color.white, alpha);
            SetAlpha(badges[i], shownStates[i] == LoopBlast.UI.BoosterButtonState.Empty ? plusColor : Layout.BoosterBadgeColor, alpha);
            countLabels[i].alpha = alpha;
            plusLabels[i].alpha = alpha;
            lockLabels[i].alpha = 1f;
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
                var center = ButtonCenter((BoosterKind)i);
                if (Mathf.Abs(worldPoint.x - center.x) <= half && Mathf.Abs(worldPoint.y - center.y) <= half)
                {
                    return (BoosterKind)i;
                }
            }

            return null;
        }

        private Sprite Icon(BoosterKind kind)
        {
            var art = sprites.Art;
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
            var disc = sprites.MakeSprite(root, name, sprites.Circle, color, sortingOrder);
            disc.transform.localPosition = center;
            disc.transform.localScale = new Vector3(diameter, diameter, 1f);
            return disc;
        }

        /// <summary>The icon of <paramref name="kind"/> (Booster purchase shows it).</summary>
        public Sprite IconOf(BoosterKind kind) => Icon(kind);
    }
}
