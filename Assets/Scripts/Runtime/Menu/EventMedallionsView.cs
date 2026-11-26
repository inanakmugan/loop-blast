using System;
using LoopBlast.UI;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The two event medallions of the Map tab (Module 37, D71): round buttons in a column under the top bar on the
    /// left, the Win Streak (its colour, the streak inside) and below it the Pixel Pass (its colour, a code-drawn star
    /// and the stars inside, the time left in a caption under it). Built once with the map page; a medallion that is not
    /// unlocked is hidden and the one below moves up. Draws an <see cref="EventMedallionPresenter"/>, redrawing only
    /// when its revision moves.
    /// </summary>
    public sealed class EventMedallionsView
    {
        // The star inside the Pixel Pass medallion and the number beside it, as fractions of the medallion.
        private const float StarIconFraction = 0.42f;
        private const float StarIconXFraction = -0.2f;
        private const float StarsTextXFraction = 0.16f;

        // The caption's centre under the medallion, as a fraction of the medallion below its centre.
        private const float CaptionDropFraction = 0.72f;

        private readonly UiConfig config;
        private readonly TextMeshPro captionText;
        private int shownRevision = -1;
        private MenuLayout layout;
        private bool hasLayout;

        /// <summary>Creates the hidden medallions under <paramref name="parent"/> (the map page), sorted from <paramref name="baseOrder"/>.</summary>
        public EventMedallionsView(Transform parent, SpriteLibrary sprites, UiConfig config, int baseOrder)
        {
            this.config = config != null ? config : throw new ArgumentNullException(nameof(config));
            var size = config.MedallionSize;
            var square = new Vector2(size, size);
            Streak = new UiButton(parent, "WinStreakMedallion", sprites, config, square, config.MedallionFontSize, baseOrder, false, size / 2f);
            Streak.SetColors(config.StreakColor, Darker(config.StreakColor));
            Streak.SetLabel(string.Empty);
            Pass = new UiButton(parent, "PixelPassMedallion", sprites, config, square, config.MedallionFontSize, baseOrder, false, size / 2f);
            Pass.SetColors(config.PassColor, Darker(config.PassColor));
            Pass.SetLabel(string.Empty);
            var star = sprites.MakeSprite(Pass.Root, "Star", sprites.StarIcon, config.StarColor, baseOrder + UiLayout.DialogLayer.Icon);
            star.transform.localScale = SpriteLibrary.FitInside(star.sprite, size * StarIconFraction);
            star.transform.localPosition = new Vector2(size * StarIconXFraction, 0f);
            StarsText = sprites.MakeUiText(Pass.Root, "Stars", config.MedallionFontSize, baseOrder + UiLayout.DialogLayer.Text);
            StarsText.color = config.ButtonTextColor;
            StarsText.transform.localPosition = new Vector2(size * StarsTextXFraction, 0f);
            captionText = sprites.MakeUiText(Pass.Root, "TimeLeft", config.MedallionCaptionFontSize, baseOrder + UiLayout.DialogLayer.Text);
            captionText.color = config.ButtonTextColor;
            captionText.transform.localPosition = new Vector2(0f, -size * CaptionDropFraction);
            Streak.SetVisible(false);
            Pass.SetVisible(false);
        }

        /// <summary>The Win Streak medallion.</summary>
        public UiButton Streak { get; }

        /// <summary>The Pixel Pass medallion.</summary>
        public UiButton Pass { get; }

        /// <summary>Test hook: the Pixel Pass stars as drawn.</summary>
        internal TextMeshPro StarsText { get; }

        /// <summary>Test hook: the Pixel Pass stars as drawn, as text.</summary>
        internal string StarsShown => StarsText.text;

        /// <summary>Test hook: the Pixel Pass time left as drawn.</summary>
        internal string TimeLeftShown => captionText.text;

        /// <summary>Places the column for <paramref name="menuLayout"/>.</summary>
        public void ApplyLayout(in MenuLayout menuLayout)
        {
            layout = menuLayout;
            hasLayout = true;
            Place();
        }

        /// <summary>Draws <paramref name="presenter"/> when it changed since the last call.</summary>
        public void Refresh(EventMedallionPresenter presenter)
        {
            if (presenter.Revision == shownRevision)
            {
                return;
            }

            shownRevision = presenter.Revision;
            Streak.SetVisible(presenter.IsStreakShown);
            Streak.SetLabel(presenter.StreakText);
            Pass.SetVisible(presenter.IsPassShown);
            if (StarsText.text != presenter.StarsText)
            {
                StarsText.SetText(presenter.StarsText);
            }

            if (captionText.text != presenter.TimeText)
            {
                captionText.SetText(presenter.TimeText);
            }

            Place();
        }

        /// <summary>Forces the next <see cref="Refresh"/> to redraw (a new session after Clear Saved Data).</summary>
        public void Invalidate() => shownRevision = -1;

        /// <summary>Advances the press squash.</summary>
        public void Animate(float deltaSeconds)
        {
            Streak.Animate(deltaSeconds);
            Pass.Animate(deltaSeconds);
        }

        // Shown medallions fill the column from the top, so the pass moves up while the streak is hidden.
        private void Place()
        {
            if (!hasLayout)
            {
                return;
            }

            var slot = 0;
            Streak.SetLocalPosition(layout.Medallion(slot, config.MedallionSize, config.MedallionGap));
            if (Streak.Root.gameObject.activeSelf)
            {
                slot++;
            }

            Pass.SetLocalPosition(layout.Medallion(slot, config.MedallionSize, config.MedallionGap));
        }

        private static Color Darker(Color color) => Color.Lerp(color, Color.black, ShadowDarkening);

        // How much darker a medallion's shadow is than its face.
        private const float ShadowDarkening = 0.3f;
    }
}
