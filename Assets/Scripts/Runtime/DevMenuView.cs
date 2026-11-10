using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>What a press on the development menu hit.</summary>
    public enum DevMenuHit
    {
        /// <summary>Nothing of the menu: the press goes on to the game.</summary>
        None,

        /// <summary>The "Dev" button, or anywhere outside the open panel: open or close the panel.</summary>
        Toggle,

        /// <summary>The panel's "Levels" item: leave the level for the level list.</summary>
        Levels,

        /// <summary>The panel's "Auto" item: toggle autoplay (Module 24).</summary>
        Auto,

        /// <summary>The panel's "Map" item: leave the level list for the map (Module 31, started from the Menu scene).</summary>
        Map
    }

    /// <summary>
    /// The development menu (Module 27): one small "Dev" button at the top left
    /// of the title row, mirroring the mute button, and a small panel under it
    /// with "Levels" (while the level list is active) and "Auto" (while the
    /// performance tools show). A tap on Dev opens or closes the panel; while it
    /// is open a tap anywhere else closes it and does nothing more. Choosing
    /// Auto keeps the panel open so the new state shows; while autoplay is on
    /// the Dev button is green too. Everything draws above the win and loss
    /// overlay. Created only in development builds and the Editor; it shows what
    /// it is told and GameBootstrap owns the state.
    /// </summary>
    public sealed class DevMenuView
    {
        /// <summary>Label on the menu button.</summary>
        public const string Label = "Dev";

        /// <summary>Label of the item that returns to the level list.</summary>
        public const string LevelsLabel = "Levels";

        /// <summary>Label of the autoplay item.</summary>
        public const string AutoLabel = "Auto";

        /// <summary>Label of the item that returns to the map (Module 31).</summary>
        public const string MapLabel = "Map";

        private readonly Transform root;
        private readonly Transform panelRoot;
        private readonly SpriteRenderer button;
        private readonly SpriteRenderer panel;
        private readonly SpriteRenderer levelsItem;
        private readonly TextMeshPro levelsText;
        private readonly SpriteRenderer autoItem;
        private readonly TextMeshPro autoText;
        private readonly SpriteRenderer mapItem;
        private readonly TextMeshPro mapText;
        private bool hasMap;
        private bool hasLevels;
        private bool hasAuto;
        private bool shownAutoOn;

        // How far the title row sits above its 9:16 place (Module 27).
        private Vector2 offset;

        /// <summary>True while the "Dev" button shows.</summary>
        public bool IsVisible => root.gameObject.activeSelf;

        /// <summary>True while the panel is open.</summary>
        public bool IsOpen => IsVisible && panelRoot.gameObject.activeSelf;

        /// <summary>True while the panel offers "Auto" (the performance tools show).</summary>
        public bool HasAuto => IsVisible && hasAuto;

        /// <summary>Creates the hidden menu under <paramref name="parent"/>.</summary>
        public DevMenuView(Transform parent, SpriteLibrary sprites)
        {
            if (sprites == null)
            {
                throw new System.ArgumentNullException(nameof(sprites));
            }

            root = new GameObject("DevMenu").transform;
            root.SetParent(parent, false);

            button = sprites.MakeSquare(root, "Button", Layout.LevelsButtonColor, Layout.DevButtonSize, Layout.Sorting.DevButton);
            button.transform.localPosition = Layout.DevButtonPosition;
            var label = sprites.MakeText(root, "Label", Layout.LevelsButtonFontSize, Layout.Sorting.DevButtonText);
            label.transform.localPosition = Layout.DevButtonPosition;
            label.SetText(Label);

            panelRoot = new GameObject("Panel").transform;
            panelRoot.SetParent(root, false);
            panel = sprites.MakeSquare(panelRoot, "Backing", Layout.DevPanelColor, Vector2.one, Layout.Sorting.DevPanel);
            levelsItem = sprites.MakeSquare(panelRoot, "Levels", Layout.LevelsButtonColor, Layout.DevItemSize, Layout.Sorting.DevItem);
            levelsText = sprites.MakeText(panelRoot, "LevelsLabel", Layout.LevelsButtonFontSize, Layout.Sorting.DevItemText);
            levelsText.SetText(LevelsLabel);
            autoItem = sprites.MakeSquare(panelRoot, "Auto", Layout.LevelsButtonColor, Layout.DevItemSize, Layout.Sorting.DevItem);
            autoText = sprites.MakeText(panelRoot, "AutoLabel", Layout.LevelsButtonFontSize, Layout.Sorting.DevItemText);
            autoText.SetText(AutoLabel);
            mapItem = sprites.MakeSquare(panelRoot, "Map", Layout.LevelsButtonColor, Layout.DevItemSize, Layout.Sorting.DevItem);
            mapText = sprites.MakeText(panelRoot, "MapLabel", Layout.LevelsButtonFontSize, Layout.Sorting.DevItemText);
            mapText.SetText(MapLabel);

            panelRoot.gameObject.SetActive(false);
            root.gameObject.SetActive(false);
        }

        /// <summary>
        /// Whether the "Dev" button shows: only when the panel would offer something
        /// (<paramref name="hasLevels"/>: the level list is active and a level runs; <paramref name="hasAuto"/>:
        /// the performance tools show, Module 24).
        /// </summary>
        public static bool IsButtonShown(bool hasLevels, bool hasAuto, bool hasMap = false) => hasLevels || hasAuto || hasMap;

        /// <summary>Items in the panel for these offers: Levels first, then Auto, then Map (<paramref name="hasMap"/>: started from the Menu scene).</summary>
        public static int ItemCount(bool hasLevels, bool hasAuto, bool hasMap = false) => (hasLevels ? 1 : 0) + (hasAuto ? 1 : 0) + (hasMap ? 1 : 0);

        /// <summary>
        /// The panel's rect for <paramref name="itemCount"/> items: from under the Dev button, downward, its right
        /// edge on the button's right edge (the button sits top right since Module 32).
        /// </summary>
        public static Rect PanelRect(int itemCount)
        {
            var left = PanelLeft();
            var top = Layout.DevButtonPosition.y - Layout.DevButtonSize.y / 2f - Layout.DevPanelGap;
            var width = Layout.DevItemSize.x + 2f * Layout.DevPanelPadding;
            var height = itemCount * (Layout.DevItemSize.y + Layout.DevPanelPadding) + Layout.DevPanelPadding;
            return new Rect(left, top - height, width, height);
        }

        private static float PanelLeft() =>
            Layout.DevButtonPosition.x + Layout.DevButtonSize.x / 2f - (Layout.DevItemSize.x + 2f * Layout.DevPanelPadding);

        /// <summary>Centre of item <paramref name="index"/> (0 at the top) in the panel.</summary>
        public static Vector2 ItemCenter(int index)
        {
            var left = PanelLeft();
            var top = Layout.DevButtonPosition.y - Layout.DevButtonSize.y / 2f - Layout.DevPanelGap;
            return new Vector2(
                left + Layout.DevPanelPadding + Layout.DevItemSize.x / 2f,
                top - Layout.DevPanelPadding - Layout.DevItemSize.y / 2f - index * (Layout.DevItemSize.y + Layout.DevPanelPadding));
        }

        /// <summary>
        /// Sets what the panel offers and closes it; the button hides when it offers nothing. Called at every
        /// level start and on the way back to the list.
        /// </summary>
        public void SetItems(bool offersLevels, bool offersAuto, bool offersMap = false)
        {
            hasLevels = offersLevels;
            hasAuto = offersAuto;
            hasMap = offersMap;
            var count = ItemCount(hasLevels, hasAuto, hasMap);
            var rect = PanelRect(count);
            panel.transform.localScale = new Vector3(rect.width, rect.height, 1f);
            panel.transform.localPosition = rect.center;

            SetActive(levelsItem.gameObject, hasLevels);
            SetActive(levelsText.gameObject, hasLevels);
            SetActive(autoItem.gameObject, hasAuto);
            SetActive(autoText.gameObject, hasAuto);
            var levelsCenter = ItemCenter(0);
            levelsItem.transform.localPosition = levelsCenter;
            levelsText.transform.localPosition = levelsCenter;
            var autoCenter = ItemCenter(hasLevels ? 1 : 0);
            autoItem.transform.localPosition = autoCenter;
            autoText.transform.localPosition = autoCenter;
            SetActive(mapItem.gameObject, hasMap);
            SetActive(mapText.gameObject, hasMap);
            var mapCenter = ItemCenter(MapIndex);
            mapItem.transform.localPosition = mapCenter;
            mapText.transform.localPosition = mapCenter;

            SetActive(panelRoot.gameObject, false);
            SetActive(root.gameObject, IsButtonShown(hasLevels, hasAuto, hasMap));
        }

        // The Map item comes after Levels and Auto, whichever show.
        private int MapIndex => (hasLevels ? 1 : 0) + (hasAuto ? 1 : 0);

        /// <summary>Opens or closes the panel; nothing while the button is hidden.</summary>
        public void SetOpen(bool isOpen) => SetActive(panelRoot.gameObject, isOpen && IsVisible);

        /// <summary>Shows autoplay on or off on the Auto item and the Dev button; changes colours only when the state changed.</summary>
        public void SetAutoOn(bool isOn)
        {
            if (shownAutoOn == isOn)
            {
                return;
            }

            shownAutoOn = isOn;
            var color = isOn ? Layout.AutoButtonOnColor : Layout.LevelsButtonColor;
            autoItem.color = color;
            button.color = color;
        }

        /// <summary>
        /// Moves the button and its panel with the title row of <paramref name="layout"/>, so they stay under the
        /// top safe edge (Module 27). <see cref="PanelRect"/> and <see cref="ItemCenter"/> stay in the 9:16 frame;
        /// <see cref="HitTest"/> takes the offset into account.
        /// </summary>
        public void ApplyLayout(in ScreenLayout layout)
        {
            offset = layout.TitleRowOffset;
            var position = new Vector3(offset.x, offset.y, 0f);
            if (root.localPosition != position)
            {
                root.localPosition = position;
            }
        }

        /// <summary>What a press at <paramref name="worldPoint"/> hits; <see cref="DevMenuHit.None"/> while hidden.</summary>
        public DevMenuHit HitTest(Vector2 worldPoint)
        {
            if (!IsVisible)
            {
                return DevMenuHit.None;
            }

            // Into the 9:16 frame the button and items are laid out in.
            worldPoint -= offset;

            if (Contains(Layout.DevButtonPosition, Layout.DevButtonSize, worldPoint))
            {
                return DevMenuHit.Toggle;
            }

            if (!IsOpen)
            {
                return DevMenuHit.None;
            }

            if (hasLevels && Contains(ItemCenter(0), Layout.DevItemSize, worldPoint))
            {
                return DevMenuHit.Levels;
            }

            if (hasAuto && Contains(ItemCenter(hasLevels ? 1 : 0), Layout.DevItemSize, worldPoint))
            {
                return DevMenuHit.Auto;
            }

            if (hasMap && Contains(ItemCenter(MapIndex), Layout.DevItemSize, worldPoint))
            {
                return DevMenuHit.Map;
            }

            // Anywhere else, panel backing included, closes the open panel and nothing more.
            return DevMenuHit.Toggle;
        }

        private static bool Contains(Vector2 center, Vector2 size, Vector2 point) =>
            Mathf.Abs(point.x - center.x) <= size.x / 2f && Mathf.Abs(point.y - center.y) <= size.y / 2f;

        private static void SetActive(GameObject go, bool isActive)
        {
            if (go.activeSelf != isActive)
            {
                go.SetActive(isActive);
            }
        }
    }
}
