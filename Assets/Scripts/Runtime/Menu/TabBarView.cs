using System;
using LoopBlast.UI;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The map's bottom tab bar (Module 36, D70): Shop, Map and Leaderboard as D51 buttons on an opaque band along
    /// the bottom safe edge, drawn on every tab. The current tab is raised: lifted by UiConfig.TabRaise, a little
    /// larger and in the main button colour; the others are flat in the secondary colour. Module 39 (D73): each
    /// button shows its icon with a small label under it (<see cref="TabBarLayout"/>); the current tab's icon is larger. Each button sits under a
    /// holder transform that carries the raise, so the press squash of the button itself stays untouched. Built
    /// once; <see cref="Show"/> only moves and recolours.
    /// </summary>
    public sealed class TabBarView
    {
        private readonly UiConfig config;
        private readonly SpriteRenderer band;
        private readonly Transform[] holders = new Transform[MapTabsPresenter.TabCount];
        private readonly UiButton[] buttons = new UiButton[MapTabsPresenter.TabCount];
        private readonly SpriteRenderer[] icons = new SpriteRenderer[MapTabsPresenter.TabCount];
        private readonly UiPress press = new UiPress();
        private readonly Vector2[] centers = new Vector2[MapTabsPresenter.TabCount];
        private MapTab shown = (MapTab)(-1);

        /// <summary>Creates the bar under <paramref name="parent"/>.</summary>
        public TabBarView(Transform parent, SpriteLibrary sprites, UiConfig config)
        {
            this.config = config != null ? config : throw new ArgumentNullException(nameof(config));
            var root = new GameObject("TabBar").transform;
            root.SetParent(parent, false);
            band = sprites.MakeSquare(root, "Band", config.TopBarColor, Vector2.one, UiLayout.Sorting.Band);
            for (var i = 0; i < buttons.Length; i++)
            {
                var tab = (MapTab)i;
                holders[i] = new GameObject("Tab" + tab).transform;
                holders[i].SetParent(root, false);
                var order = UiLayout.Sorting.BarContent - UiLayout.DialogLayer.ButtonShadow;
                buttons[i] = new UiButton(holders[i], "Button", sprites, config, config.TabButtonSize, config.TabFontSize, order, true);
                buttons[i].SetLabel(string.Empty);

                // Module 39 (D73): the tab's icon with a small label under it, on the button so they squash with it.
                icons[i] = sprites.MakeSprite(buttons[i].Root, "Icon", sprites.Icons.TabOf(tab), Color.white, order + UiLayout.DialogLayer.Icon);
                var label = sprites.MakeUiText(buttons[i].Root, "TabLabel", config.TabFontSize, order + UiLayout.DialogLayer.Text);
                label.color = config.ButtonTextColor;
                label.transform.localPosition = TabBarLayout.LabelCenter(config.TabLabelDrop);
                label.SetText(MapTabsPresenter.LabelOf(tab));
            }
        }

        /// <summary>Test hook (Module 39): the icon drawn on tab <paramref name="tab"/>.</summary>
        internal SpriteRenderer IconOf(MapTab tab) => icons[(int)tab];

        /// <summary>The tab drawn as current.</summary>
        public MapTab Shown => shown;

        /// <summary>Places the band and the buttons on <paramref name="layout"/>'s tab bar.</summary>
        public void ApplyLayout(in MenuLayout layout)
        {
            var bandRect = layout.TabBand;
            band.transform.localPosition = bandRect.center;
            band.transform.localScale = new Vector3(bandRect.width, bandRect.height, 1f);
            for (var i = 0; i < holders.Length; i++)
            {
                centers[i] = layout.TabButton(i, holders.Length);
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
            for (var i = 0; i < buttons.Length; i++)
            {
                var isCurrent = i == (int)current;
                buttons[i].SetColors(isCurrent ? config.ButtonColor : config.SecondaryButtonColor,
                    isCurrent ? config.ButtonShadowColor : config.SecondaryButtonShadowColor);
            }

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

        /// <summary>Whether a press this frame lands on the bar (so the page under it does not take it).</summary>
        public bool Contains(Vector2 worldPoint)
        {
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
            for (var i = 0; i < holders.Length; i++)
            {
                var isCurrent = i == (int)shown;
                var lift = isCurrent ? config.TabRaise : 0f;
                var scale = isCurrent ? config.TabRaisedScale : 1f;
                holders[i].localPosition = new Vector3(centers[i].x, centers[i].y + lift, 0f);
                holders[i].localScale = new Vector3(scale, scale, 1f);
                var icon = icons[i];
                var side = TabBarLayout.IconSide(config.TabIconSize, config.TabCurrentIconScale, isCurrent);
                icon.transform.localScale = SpriteLibrary.FitInside(icon.sprite, side);
                icon.transform.localPosition = TabBarLayout.IconCenter(config.TabIconSize, config.TabCurrentIconScale, config.TabIconLift, isCurrent);
            }
        }
    }
}
