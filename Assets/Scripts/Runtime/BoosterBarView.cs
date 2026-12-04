using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The booster row along the bottom of the screen; no name, the icon says it. Shows what it is told; whether a press
    /// does anything is decided by GameView and the simulation. Module 32 added the locked state and the empty state (a "+"
    /// badge that opens Booster purchase). Module 44 (D79 as updated): a quiet row: each booster's coloured icon on a flat
    /// indigo disc, the four discs centred across the screen with their top on the strip top
    /// (<see cref="ScreenLayout.BoosterStripTopY"/>, the Queue's lower limit), over a dark band from the discs' centre line
    /// to the screen bottom with a thin light top edge, so the Queue's peek row shows between the discs' upper halves. The
    /// count sits in white on a navy badge at the disc's lower right, widening per digit; empty, the green badge with the
    /// "+"; locked, the icon greyed by a tint and drawn pale, the game's Lock small at the disc's upper right and "Lv N"
    /// under the disc, no badge; disabled, the icon and badge dimmed. The disc itself is never transparent: off, it is
    /// darkened by a tint (<see cref="BoosterDiscStyle"/>). The disc face is the tap area. Placed by <see cref="BoosterButtonLayout"/>;
    /// the band is two plain quads made once here and only rescaled on a screen change. No press squash, as before.
    /// </summary>
    public sealed class BoosterBarView
    {
        private readonly SpriteLibrary sprites;
        private readonly BoosterRowSizes sizes;
        private readonly Color lockedIconTint;
        private readonly float lockedIconAlpha;
        private readonly Color discOffTint;
        private readonly Transform root;
        private readonly SpriteRenderer band;
        private readonly SpriteRenderer bandEdge;
        private readonly SpriteRenderer[] discs = new SpriteRenderer[BoosterKinds.Count];
        private readonly SpriteRenderer[] icons = new SpriteRenderer[BoosterKinds.Count];
        private readonly SpriteRenderer[] badges = new SpriteRenderer[BoosterKinds.Count];
        private readonly SpriteRenderer[] plusIcons = new SpriteRenderer[BoosterKinds.Count];
        private readonly SpriteRenderer[] locks = new SpriteRenderer[BoosterKinds.Count];
        private readonly TextMeshPro[] countLabels = new TextMeshPro[BoosterKinds.Count];
        private readonly TextMeshPro[] lockLabels = new TextMeshPro[BoosterKinds.Count];
        private readonly int[] shownCounts = new int[BoosterKinds.Count];
        private readonly int[] shownDigits = new int[BoosterKinds.Count];
        private readonly bool[] shownEnabled = new bool[BoosterKinds.Count];
        private readonly LoopBlast.UI.BoosterButtonState[] shownStates = new LoopBlast.UI.BoosterButtonState[BoosterKinds.Count];
        private readonly int[] shownLockLevels = new int[BoosterKinds.Count];

        // The strip top the row stands on (the discs' top).
        private float rowTop;

        /// <summary>True while the row is showing (it hides during the colour pick).</summary>
        public bool IsVisible => root.gameObject.activeSelf;

        /// <summary>Creates the row under <paramref name="parent"/> from <paramref name="sprites"/>, laid out for 9:16 until <see cref="ApplyLayout"/>.</summary>
        public BoosterBarView(Transform parent, SpriteLibrary sprites, UiConfig config)
        {
            this.sprites = sprites ?? throw new System.ArgumentNullException(nameof(sprites));
            if (config == null)
            {
                throw new System.ArgumentNullException(nameof(config));
            }

            sizes = config.BoosterRow;
            lockedIconTint = config.BoosterLockedIconTint;
            lockedIconAlpha = config.BoosterLockedIconAlpha;
            discOffTint = config.BoosterDiscOffTint;
            root = new GameObject("BoosterBar").transform;
            root.SetParent(parent, false);
            var kit = sprites.Kit;

            band = sprites.MakeSquare(root, "Band", config.BoosterBandColor, Vector2.one, Layout.Sorting.BoosterStrip);
            bandEdge = sprites.MakeSquare(root, "BandEdge", config.BoosterBandEdgeColor, Vector2.one, Layout.Sorting.BoosterBar);
            var discFace = new Vector2(sizes.DiscFaceSize, sizes.DiscFaceSize);
            var plusSide = sizes.BadgeFaceHeight * config.BoosterPlusIconFraction;
            for (var i = 0; i < BoosterKinds.Count; i++)
            {
                var kind = (BoosterKind)i;
                discs[i] = sprites.MakeToy(root, "Disc" + i, kit.ToyDisc, discFace, Vector2.zero, Layout.Sorting.BoosterDisc);

                icons[i] = sprites.MakeSprite(root, "Icon" + i, Icon(kind), Color.white, Layout.Sorting.BoosterIcon);
                icons[i].transform.localScale = SpriteLibrary.FitInside(icons[i].sprite, sizes.IconBox);

                badges[i] = sprites.MakeToy(root, "Badge" + i, kit.ToyBadgeCount(false), BadgeFaceSize(1), Vector2.zero, Layout.Sorting.BoosterBadge);

                countLabels[i] = sprites.MakeDisplayText(root, "Count" + i, config.BoosterCountFontSize, Layout.Sorting.BoosterBarText);
                countLabels[i].color = config.ButtonTextColor;

                plusIcons[i] = sprites.MakeSprite(root, "Plus" + i, kit.IconPlus, Color.white, Layout.Sorting.BoosterBarText);
                plusIcons[i].transform.localScale = SpriteLibrary.FitInside(kit.IconPlus, plusSide);
                plusIcons[i].gameObject.SetActive(false);

                locks[i] = sprites.MakeSprite(root, "Lock" + i, sprites.Art.Lock, Color.white, Layout.Sorting.BoosterBadge);
                locks[i].transform.localScale = SpriteLibrary.FitInside(sprites.Art.Lock, sizes.LockIconSize);
                locks[i].gameObject.SetActive(false);
                lockLabels[i] = sprites.MakeDisplayText(root, "LockLabel" + i, config.BoosterLockFontSize, Layout.Sorting.BoosterBarText);
                lockLabels[i].color = config.ButtonTextColor;
                lockLabels[i].gameObject.SetActive(false);

                shownCounts[i] = int.MinValue;
                shownDigits[i] = 1;
                shownEnabled[i] = true;
                shownStates[i] = LoopBlast.UI.BoosterButtonState.Available;
                shownLockLevels[i] = -1;
            }

            Place(ScreenLayout.Reference);
        }

        /// <summary>Test hook (Module 44): the dark band behind the row.</summary>
        internal SpriteRenderer Band => band;

        /// <summary>Test hook (Module 44): the band's light top edge.</summary>
        internal SpriteRenderer BandEdge => bandEdge;

        /// <summary>Test hook (Module 44): the disc under <paramref name="kind"/>'s icon.</summary>
        internal SpriteRenderer DiscOf(BoosterKind kind) => discs[(int)kind];

        /// <summary>Test hook (Module 44 follow-up): the badge of <paramref name="kind"/>, shown or not.</summary>
        internal SpriteRenderer BadgeRendererOf(BoosterKind kind) => badges[(int)kind];

        /// <summary>Test hook (Module 44): the icon of <paramref name="kind"/> as drawn now (its tint greys it while locked).</summary>
        internal SpriteRenderer IconRendererOf(BoosterKind kind) => icons[(int)kind];

        /// <summary>Test hook (Module 42): the badge image of <paramref name="kind"/>'s disc, or null while it is hidden.</summary>
        internal Sprite BadgeSpriteOf(BoosterKind kind) => badges[(int)kind].gameObject.activeSelf ? badges[(int)kind].sprite : null;

        /// <summary>Test hook (Module 42): whether <paramref name="kind"/> shows the Lock and "Lv N".</summary>
        internal bool IsLockShown(BoosterKind kind) => locks[(int)kind].gameObject.activeSelf && lockLabels[(int)kind].gameObject.activeSelf;

        /// <summary>
        /// Shows <paramref name="button"/> on its booster's disc (Module 32): the count on the navy badge while Available,
        /// the green "+" badge while Empty, the greyed icon with the Lock and "Lv N" and no badge while Locked; dimmed when
        /// not <paramref name="isEnabled"/>. Rewrites only what changed.
        /// </summary>
        public void SetButton(BoosterKind kind, in LoopBlast.UI.BoosterButton button, bool isEnabled)
        {
            var i = (int)kind;
            var state = button.State;
            if (state != shownStates[i])
            {
                shownStates[i] = state;
                var isLocked = state == LoopBlast.UI.BoosterButtonState.Locked;
                var isEmpty = state == LoopBlast.UI.BoosterButtonState.Empty;
                SetActive(countLabels[i].gameObject, state == LoopBlast.UI.BoosterButtonState.Available);
                SetActive(plusIcons[i].gameObject, isEmpty);
                SetActive(badges[i].gameObject, !isLocked);
                SetActive(locks[i].gameObject, isLocked);
                SetActive(lockLabels[i].gameObject, isLocked);
                PlaceBadge(i);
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
        /// Moves the row to <paramref name="layout"/>: the discs' top on <see cref="ScreenLayout.BoosterStripTopY"/>, the band
        /// from their centre line down to the visible screen bottom.
        /// </summary>
        public void ApplyLayout(in ScreenLayout layout) => Place(layout);

        /// <summary>World centre of the disc of <paramref name="kind"/> (where an Add Tray flight and the booster hint start).</summary>
        public Vector2 ButtonCenter(BoosterKind kind) => BoosterButtonLayout.DiscCenter((int)kind, BoosterKinds.Count, rowTop, sizes);

        /// <summary>The square around the disc face of <paramref name="kind"/>: a tutorial step's Booster target (Module 44).</summary>
        public Rect DiscFaceRect(BoosterKind kind) => BoosterButtonLayout.DiscFaceRect((int)kind, BoosterKinds.Count, rowTop, sizes);

        /// <summary>Shows or hides the whole row.</summary>
        public void SetVisible(bool isVisible)
        {
            if (root.gameObject.activeSelf != isVisible)
            {
                root.gameObject.SetActive(isVisible);
            }
        }

        /// <summary>Shows <paramref name="count"/> on the badge of <paramref name="kind"/>, dimmed when not enabled; rewrites only on change.</summary>
        public void SetButton(BoosterKind kind, int count, bool isEnabled)
        {
            var i = (int)kind;
            if (count != shownCounts[i])
            {
                shownCounts[i] = count;
                countLabels[i].SetText("{0}", count);
                var digits = BoosterButtonLayout.Digits(count);
                if (digits != shownDigits[i])
                {
                    shownDigits[i] = digits;
                    PlaceBadge(i);
                }
            }

            if (isEnabled == shownEnabled[i])
            {
                return;
            }

            shownEnabled[i] = isEnabled;
            ApplyButtonColors(i);
        }

        /// <summary>The booster whose disc face contains <paramref name="worldPoint"/>, or null; also null while hidden.</summary>
        public BoosterKind? HitTest(Vector2 worldPoint)
        {
            if (!IsVisible)
            {
                return null;
            }

            for (var i = 0; i < BoosterKinds.Count; i++)
            {
                if (BoosterButtonLayout.IsOnDisc(worldPoint, ButtonCenter((BoosterKind)i), sizes))
                {
                    return (BoosterKind)i;
                }
            }

            return null;
        }

        /// <summary>The icon of <paramref name="kind"/> (Booster purchase shows it).</summary>
        public Sprite IconOf(BoosterKind kind) => Icon(kind);

        private Vector2 BadgeFaceSize(int digits) => new Vector2(BoosterButtonLayout.BadgeFaceWidth(digits, sizes), sizes.BadgeFaceHeight);

        // Everything in world units from the strip top; runs at creation and on a screen change, never per frame.
        private void Place(in ScreenLayout layout)
        {
            rowTop = layout.BoosterStripTopY;
            var bandRect = BoosterButtonLayout.BandRect(rowTop, layout.VisibleRect.yMin, 0f, Layout.BoosterBarWidth, sizes);
            SetQuad(band, bandRect);
            SetQuad(bandEdge, BoosterButtonLayout.BandEdgeRect(rowTop, 0f, Layout.BoosterBarWidth, sizes));

            var discFace = new Vector2(sizes.DiscFaceSize, sizes.DiscFaceSize);
            for (var i = 0; i < BoosterKinds.Count; i++)
            {
                var center = BoosterButtonLayout.DiscCenter(i, BoosterKinds.Count, rowTop, sizes);
                SpriteLibrary.SetToyFace(discs[i], sprites.Kit.ToyDisc, discFace, center);
                icons[i].transform.localPosition = BoosterButtonLayout.IconCenter(center, sizes);
                locks[i].transform.localPosition = BoosterButtonLayout.LockCenter(center, sizes);
                lockLabels[i].transform.localPosition = BoosterButtonLayout.LockLabelCenter(center, sizes);
                PlaceBadge(i);
            }
        }

        // Navy with the count (as wide as its digits), or green at its narrowest with the "+" while empty.
        private void PlaceBadge(int i)
        {
            var isEmpty = shownStates[i] == LoopBlast.UI.BoosterButtonState.Empty;
            var center = BoosterButtonLayout.BadgeCenter(BoosterButtonLayout.DiscCenter(i, BoosterKinds.Count, rowTop, sizes), sizes);
            SpriteLibrary.SetToyFace(badges[i], sprites.Kit.ToyBadgeCount(isEmpty), BadgeFaceSize(isEmpty ? 1 : shownDigits[i]), center);
            countLabels[i].transform.localPosition = center;
            plusIcons[i].transform.localPosition = center;
        }

        // BoosterDiscStyle: the disc stays opaque (darkened while off); a locked icon is greyed and pale; a disabled
        // booster's parts are dimmed over the disc; the Lock and "Lv N" stay readable.
        private void ApplyButtonColors(int i)
        {
            var isEnabled = shownEnabled[i];
            var isLocked = shownStates[i] == LoopBlast.UI.BoosterButtonState.Locked;
            discs[i].color = BoosterDiscStyle.DiscColor(isEnabled, isLocked, discOffTint);
            icons[i].color = BoosterDiscStyle.IconColor(isEnabled, isLocked, lockedIconTint, lockedIconAlpha, Layout.BoosterDisabledAlpha);
            var alpha = BoosterDiscStyle.PartAlpha(isEnabled, Layout.BoosterDisabledAlpha);
            SetAlpha(badges[i], alpha);
            SetAlpha(plusIcons[i], alpha);
            countLabels[i].alpha = alpha;
            SetAlpha(locks[i], 1f);
            lockLabels[i].alpha = 1f;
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

        // A plain square quad (scale = size) covering rect.
        private static void SetQuad(SpriteRenderer quad, Rect rect)
        {
            quad.transform.localScale = new Vector3(rect.width, Mathf.Max(rect.height, 0f), 1f);
            quad.transform.localPosition = rect.center;
        }

        private static void SetActive(GameObject target, bool isActive)
        {
            if (target.activeSelf != isActive)
            {
                target.SetActive(isActive);
            }
        }

        private static void SetAlpha(SpriteRenderer renderer, float alpha)
        {
            var color = renderer.color;
            color.a = alpha;
            renderer.color = color;
        }
    }
}
