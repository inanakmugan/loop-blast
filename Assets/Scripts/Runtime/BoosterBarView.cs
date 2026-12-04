using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The booster bar along the bottom of the screen, with per booster a round button and its icon; no name, the icon
    /// says it. Shows what it is told; whether a press does anything is decided by GameView and the simulation. Module
    /// 32 added the locked state and the empty state (a "+" badge that opens Booster purchase). Module 42 (D76): the
    /// kit's tab bar image across the bar's full width, untinted on every tier (Module 42 follow-up: a multiply only
    /// darkened the navy), the kit's round button, the count in the display font on the blue badge over the top right, the green badge with
    /// the kit's "+" while empty, and while locked the game's Lock over "Lv N" on the dimmed button, without badge or
    /// icon. No press squash, as before.
    /// </summary>
    public sealed class BoosterBarView
    {
        private readonly SpriteLibrary sprites;
        private readonly UiConfig config;
        private readonly Transform root;
        private readonly SpriteRenderer bar;
        private readonly SpriteRenderer[] faces = new SpriteRenderer[BoosterKinds.Count];
        private readonly SpriteRenderer[] icons = new SpriteRenderer[BoosterKinds.Count];
        private readonly SpriteRenderer[] badges = new SpriteRenderer[BoosterKinds.Count];
        private readonly SpriteRenderer[] plusIcons = new SpriteRenderer[BoosterKinds.Count];
        private readonly SpriteRenderer[] locks = new SpriteRenderer[BoosterKinds.Count];
        private readonly TextMeshPro[] countLabels = new TextMeshPro[BoosterKinds.Count];
        private readonly TextMeshPro[] lockLabels = new TextMeshPro[BoosterKinds.Count];
        private readonly int[] shownCounts = new int[BoosterKinds.Count];
        private readonly bool[] shownEnabled = new bool[BoosterKinds.Count];
        private readonly LoopBlast.UI.BoosterButtonState[] shownStates = new LoopBlast.UI.BoosterButtonState[BoosterKinds.Count];
        private readonly int[] shownLockLevels = new int[BoosterKinds.Count];

        // How far the buttons sit from their 9:16 place, and the bar's top in the root's frame.
        private float offsetY;
        private float stripTopLocalY = Layout.BoosterBarTopY;

        /// <summary>True while the bar is showing (it hides during the colour pick).</summary>
        public bool IsVisible => root.gameObject.activeSelf;

        /// <summary>Creates the bar under <paramref name="parent"/> from <paramref name="sprites"/>, laid out for 9:16 until <see cref="ApplyLayout"/>.</summary>
        public BoosterBarView(Transform parent, SpriteLibrary sprites, UiConfig config)
        {
            this.sprites = sprites ?? throw new System.ArgumentNullException(nameof(sprites));
            this.config = config != null ? config : throw new System.ArgumentNullException(nameof(config));
            root = new GameObject("BoosterBar").transform;
            root.SetParent(parent, false);
            var kit = sprites.Kit;

            // Built at the 9:16 positions under the root; ApplyLayout moves the root and the bar's top.
            bar = sprites.MakeSliced(root, "Bar", kit.TabBar, Color.white, Layout.Sorting.BoosterStrip);
            PlaceBar();

            var size = Layout.BoosterButtonSize;
            var lockLabelHeight = UiLayout.LineHeight(config.BoosterLockFontSize);
            var lockY = BoosterButtonLayout.LockY(config.BoosterLockIconSize, lockLabelHeight, config.BoosterLockGap);
            var lockLabelY = BoosterButtonLayout.LockLabelY(config.BoosterLockIconSize, lockLabelHeight, config.BoosterLockGap);
            for (var i = 0; i < BoosterKinds.Count; i++)
            {
                var center = Layout.BoosterButtonCenter(i, BoosterKinds.Count);
                var badgeCenter = BoosterButtonLayout.BadgeCenter(center, config.BoosterBadgeOffset);
                faces[i] = Place(sprites.MakeSprite(root, "Face" + i, kit.ButtonRound, Color.white, Layout.Sorting.BoosterBar), center);
                faces[i].transform.localScale = SpriteLibrary.FitScale(faces[i].sprite, size, size);

                icons[i] = Place(sprites.MakeSprite(root, "Icon" + i, Icon((BoosterKind)i), Color.white, Layout.Sorting.BoosterIcon), center);
                icons[i].transform.localScale = SpriteLibrary.FitInside(icons[i].sprite, size * config.BoosterIconFraction);

                badges[i] = Place(sprites.MakeSprite(root, "Badge" + i, kit.BadgeBlue, Color.white, Layout.Sorting.BoosterBadge), badgeCenter);
                badges[i].transform.localScale = SpriteLibrary.FitScale(kit.BadgeBlue, config.BoosterBadgeSize, config.BoosterBadgeSize);

                countLabels[i] = sprites.MakeDisplayText(root, "Count" + i, config.BoosterCountFontSize, Layout.Sorting.BoosterBarText);
                countLabels[i].color = config.ButtonTextColor;
                countLabels[i].transform.localPosition = badgeCenter;

                plusIcons[i] = Place(sprites.MakeSprite(root, "Plus" + i, kit.IconPlus, Color.white, Layout.Sorting.BoosterBarText), badgeCenter);
                plusIcons[i].transform.localScale = SpriteLibrary.FitInside(kit.IconPlus, config.BoosterBadgeSize * config.BoosterPlusIconFraction);
                plusIcons[i].gameObject.SetActive(false);

                locks[i] = Place(sprites.MakeSprite(root, "Lock" + i, sprites.Art.Lock, Color.white, Layout.Sorting.BoosterIcon),
                    center + new Vector2(0f, lockY));
                locks[i].transform.localScale = SpriteLibrary.FitInside(sprites.Art.Lock, config.BoosterLockIconSize);
                locks[i].gameObject.SetActive(false);
                lockLabels[i] = sprites.MakeDisplayText(root, "LockLabel" + i, config.BoosterLockFontSize, Layout.Sorting.BoosterBarText);
                lockLabels[i].color = config.ButtonTextColor;
                lockLabels[i].transform.localPosition = center + new Vector2(0f, lockLabelY);
                lockLabels[i].gameObject.SetActive(false);

                shownCounts[i] = int.MinValue;
                shownEnabled[i] = true;
                shownStates[i] = LoopBlast.UI.BoosterButtonState.Available;
                shownLockLevels[i] = -1;
            }
        }

        /// <summary>Test hook (Module 42): the bar image.</summary>
        internal SpriteRenderer Bar => bar;

        /// <summary>Test hook (Module 42): the badge image of <paramref name="kind"/>'s button, or null while it is hidden.</summary>
        internal Sprite BadgeSpriteOf(BoosterKind kind) => badges[(int)kind].gameObject.activeSelf ? badges[(int)kind].sprite : null;

        /// <summary>Test hook (Module 42): whether <paramref name="kind"/>'s button shows the Lock and "Lv N".</summary>
        internal bool IsLockShown(BoosterKind kind) => locks[(int)kind].gameObject.activeSelf && lockLabels[(int)kind].gameObject.activeSelf;

        /// <summary>
        /// Shows <paramref name="button"/> on its booster's button (Module 32): the count on the blue badge while
        /// Available, the green "+" badge while Empty, the Lock over "Lv N" with no badge and no icon while Locked; dimmed
        /// when not <paramref name="isEnabled"/>. Rewrites only what changed.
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
                SetActive(icons[i].gameObject, !isLocked);
                SetActive(locks[i].gameObject, isLocked);
                SetActive(lockLabels[i].gameObject, isLocked);
                badges[i].sprite = isEmpty ? sprites.Kit.BadgeGreen : sprites.Kit.BadgeBlue;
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
        /// bar's top to <see cref="ScreenLayout.BoosterStripTopY"/>. Its depth still reaches past the screen bottom.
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

            PlaceBar();
        }

        /// <summary>World centre of the button of <paramref name="kind"/> (where an Add Tray flight starts).</summary>
        public Vector2 ButtonCenter(BoosterKind kind) =>
            Layout.BoosterButtonCenter((int)kind, BoosterKinds.Count) + new Vector2(0f, offsetY);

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

        /// <summary>The icon of <paramref name="kind"/> (Booster purchase shows it).</summary>
        public Sprite IconOf(BoosterKind kind) => Icon(kind);

        // In the root's frame: from the bar's top down BoosterBarDepth, past the screen bottom, at the scale that draws
        // the image BoosterBarImageHeight tall, so its rim and corners are the same on every screen.
        private void PlaceBar()
        {
            var height = Layout.BoosterBarDepth;
            var scale = config.BoosterBarImageHeight / bar.sprite.bounds.size.y;
            SpriteLibrary.SetSlice(bar, KitSlice.AtScale(scale, new Vector2(Layout.BoosterBarWidth, height)));
            bar.transform.localPosition = new Vector2(0f, stripTopLocalY - height / 2f);
        }

        // Disabled buttons are dimmed; the Lock and "Lv N" stay readable.
        private void ApplyButtonColors(int i)
        {
            var alpha = shownEnabled[i] ? 1f : Layout.BoosterDisabledAlpha;
            SetAlpha(faces[i], alpha);
            SetAlpha(icons[i], alpha);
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

        private static SpriteRenderer Place(SpriteRenderer renderer, Vector2 position)
        {
            renderer.transform.localPosition = position;
            return renderer;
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
