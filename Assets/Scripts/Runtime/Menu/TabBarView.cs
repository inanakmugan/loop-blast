using System;
using LoopBlast.UI;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The map's bottom tab bar (Module 36, D70): Shop, Map and Leaderboard along the bottom safe edge, drawn on every
    /// tab. Module 40 (D74): the UI kit's bar across the screen; the current tab is the kit's selected tab raised above
    /// it with a larger icon over its label, the others show their icon only, without a face. A tab's touch area is an
    /// even share of the bar. Built once; <see cref="Show"/> only moves, rescales and hides.
    /// </summary>
    public sealed class TabBarView
    {
        private readonly UiConfig config;
        private readonly SpriteRenderer bar;
        private readonly SpriteRenderer selected;
        private readonly UiButton[] buttons = new UiButton[MapTabsPresenter.TabCount];
        private readonly SpriteRenderer[] icons = new SpriteRenderer[MapTabsPresenter.TabCount];
        private readonly TextMeshPro[] labels = new TextMeshPro[MapTabsPresenter.TabCount];
        private readonly UiPress press = new UiPress();
        private readonly Vector2[] centers = new Vector2[MapTabsPresenter.TabCount];
        private Rect band;
        private Rect selectedFace;
        private MapTab shown = (MapTab)(-1);

        /// <summary>Creates the bar under <paramref name="parent"/>.</summary>
        public TabBarView(Transform parent, SpriteLibrary sprites, UiConfig config)
        {
            this.config = config != null ? config : throw new ArgumentNullException(nameof(config));
            var root = new GameObject("TabBar").transform;
            root.SetParent(parent, false);
            bar = sprites.MakeSliced(root, "Bar", sprites.Kit.TabBar, Color.white, UiLayout.Sorting.Band);
            selected = sprites.MakeSliced(root, "Selected", sprites.Kit.TabSelected, Color.white, UiLayout.Sorting.BarContent);
            for (var i = 0; i < buttons.Length; i++)
            {
                var tab = (MapTab)i;
                buttons[i] = UiButton.MakeImage(root, "Tab" + tab, sprites, config, null, Vector2.one, 0f, UiLayout.Sorting.BarContent);

                // On the button, so icon and label squash with it.
                icons[i] = sprites.MakeSprite(buttons[i].Root, "Icon", sprites.Icons.TabOf(tab), Color.white, UiLayout.Sorting.BarButton);
                labels[i] = sprites.MakeDisplayText(buttons[i].Root, "TabLabel", config.TabFontSize, UiLayout.Sorting.BarText);
                labels[i].color = config.ButtonTextColor;
                labels[i].transform.localPosition = TabBarLayout.LabelCenter(config.TabLabelDrop);
                labels[i].SetText(MapTabsPresenter.LabelOf(tab));
            }
        }

        /// <summary>Test hook (Module 39): the icon drawn on tab <paramref name="tab"/>.</summary>
        internal SpriteRenderer IconOf(MapTab tab) => icons[(int)tab];

        /// <summary>Test hook (Module 40): whether tab <paramref name="tab"/> shows its label.</summary>
        internal bool IsLabelShown(MapTab tab) => labels[(int)tab].gameObject.activeSelf;

        /// <summary>Test hook (Module 40): the bar's image.</summary>
        internal SpriteRenderer Bar => bar;

        /// <summary>Test hook (Module 40): the selected tab's image.</summary>
        internal SpriteRenderer Selected => selected;

        /// <summary>The tab drawn as current.</summary>
        public MapTab Shown => shown;

        /// <summary>Places the bar and the tabs for <paramref name="layout"/>.</summary>
        public void ApplyLayout(in MenuLayout layout)
        {
            band = layout.TabBand;

            // At the scale that draws the image as tall as the bar, whatever the home bar adds below it, so the corners
            // are the same on every phone.
            var scale = layout.TabBar.height / bar.sprite.bounds.size.y;
            bar.transform.localPosition = band.center;
            SpriteLibrary.SetSlice(bar, KitSlice.AtScale(scale, band.size));
            var tabSize = new Vector2(TabBarLayout.TabWidth(layout.TabBar, buttons.Length), layout.TabBar.height);
            for (var i = 0; i < buttons.Length; i++)
            {
                centers[i] = layout.TabButton(i, buttons.Length);
                buttons[i].SetSize(tabSize);
                buttons[i].SetLocalPosition(centers[i]);
            }

            Place();
        }

        /// <summary>Draws <paramref name="current"/> raised and the others flat.</summary>
        public void Show(MapTab current)
        {
            if (current == shown)
            {
                return;
            }

            shown = current;
            Place();
        }

        /// <summary>The tab tapped this frame (released over its button), or null.</summary>
        public MapTab? Poll(in UiPointer input)
        {
            var tapped = press.Poll(input, buttons);
            if (tapped == null)
            {
                return null;
            }

            for (var i = 0; i < buttons.Length; i++)
            {
                if (tapped == buttons[i])
                {
                    return (MapTab)i;
                }
            }

            return null;
        }

        /// <summary>Whether a press lands on the bar or on the selected tab raised above it (so the map under it does not take it).</summary>
        public bool Contains(Vector2 worldPoint)
        {
            if (selectedFace.Contains(worldPoint))
            {
                return true;
            }

            for (var i = 0; i < buttons.Length; i++)
            {
                if (buttons[i].Contains(worldPoint))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Drops a held button without a tap.</summary>
        public void Cancel() => press.Cancel();

        /// <summary>Advances the press squash.</summary>
        public void Animate(float deltaSeconds)
        {
            for (var i = 0; i < buttons.Length; i++)
            {
                buttons[i].Animate(deltaSeconds);
            }
        }

        private void Place()
        {
            for (var i = 0; i < buttons.Length; i++)
            {
                var isCurrent = i == (int)shown;
                var icon = icons[i];
                var side = TabBarLayout.IconSide(config.TabIconSize, config.TabCurrentIconScale, isCurrent);
                icon.transform.localScale = SpriteLibrary.FitInside(icon.sprite, side);
                icon.transform.localPosition = TabBarLayout.IconCenter(config.TabIconLift, isCurrent);
                if (labels[i].gameObject.activeSelf != isCurrent)
                {
                    labels[i].gameObject.SetActive(isCurrent);
                }

                if (isCurrent)
                {
                    PlaceSelected(centers[i].x);
                }
            }
        }

        // Its lower rim (the bottom slice border) stays below the screen, so it reads as rising out of the bar.
        private void PlaceSelected(float centerX)
        {
            var sprite = selected.sprite;
            var scale = config.TabSelectedWidth / sprite.bounds.size.x;
            var overrun = sprite.border.y / sprite.pixelsPerUnit * scale;
            selectedFace = TabBarLayout.SelectedFace(band, centerX, config.TabSelectedWidth, config.TabRaise, overrun);
            selected.transform.localPosition = selectedFace.center;
            SpriteLibrary.SetSlice(selected, KitSlice.ByWidth(sprite.bounds.size, selectedFace.size));
        }
    }
}
