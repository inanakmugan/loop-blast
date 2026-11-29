using System;
using LoopBlast.UI;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The two event medallions of the Map tab (Module 37, D71): round buttons in a column under the top bar on the
    /// left, the Win Streak (its colour, the flame icon and the streak inside, Module 39) and below it the Pixel Pass
    /// (its colour, the star icon and the stars inside, the time left in a caption under it). Built once with the map page; a medallion that is not
    /// unlocked is hidden and the one below moves up. Draws an <see cref="EventMedallionPresenter"/>, redrawing only
    /// when its revision moves.
    /// </summary>
    public sealed class EventMedallionsView
    {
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

            // Module 39 (D73): the flame and the star images, each with its number beside it.
            // Both numbers come from one helper, so the streak and the stars are always drawn alike (Module 39 follow-up).
            AddIcon(Streak.Root, "Flame", sprites.Icons.Streak, sprites, config, baseOrder);
            StreakText = AddNumber(Streak.Root, "Streak", sprites, config, baseOrder);
            AddIcon(Pass.Root, "Star", sprites.Icons.Star, sprites, config, baseOrder);
            StarsText = AddNumber(Pass.Root, "Stars", sprites, config, baseOrder);
            captionText = sprites.MakeUiText(Pass.Root, "TimeLeft", config.MedallionCaptionFontSize, baseOrder + UiLayout.DialogLayer.Text);
            captionText.color = config.ButtonTextColor;
            captionText.fontStyle = FontStyles.Bold;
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

        /// <summary>Test hook (Module 39): the Win Streak number as drawn beside the flame.</summary>
        internal TextMeshPro StreakText { get; }

        /// <summary>Test hook (Module 39 follow-up): the Win Streak number's font size.</summary>
        internal float StreakFontSize => StreakText.fontSize;

        /// <summary>Test hook (Module 39 follow-up): the Pixel Pass number's font size.</summary>
        internal float StarsFontSize => StarsText.fontSize;

        /// <summary>Test hook (Module 39 follow-up): the Win Streak number's world scale (y).</summary>
        internal float StreakScale => StreakText.transform.lossyScale.y;

        /// <summary>Test hook (Module 39 follow-up): the Pixel Pass number's world scale (y).</summary>
        internal float StarsScale => StarsText.transform.lossyScale.y;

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
            if (StreakText.text != presenter.StreakText)
            {
                StreakText.SetText(presenter.StreakText);
            }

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

        // A medallion's icon left of its number, sized and placed by UiConfig, on the button so it squashes with it.
        private static void AddIcon(Transform medallion, string name, Sprite sprite, SpriteLibrary sprites, UiConfig config, int baseOrder)
        {
            var size = config.MedallionSize;
            var icon = sprites.MakeSprite(medallion, name, sprite, Color.white, baseOrder + UiLayout.DialogLayer.Icon);
            icon.transform.localScale = SpriteLibrary.FitInside(icon.sprite, size * config.MedallionIconFraction);
            icon.transform.localPosition = new Vector2(size * config.MedallionIconXFraction, 0f);
        }

        // A medallion's number right of its icon, on the button so it squashes with it (Module 39 follow-up 2): about half
        // the medallion high (MedallionFontSize), in a box that ends inside the circle; a longer number shrinks to fit the
        // box, down to MedallionMinFontSize (TMP auto size, run only when the text changes).
        private static TextMeshPro AddNumber(Transform medallion, string name, SpriteLibrary sprites, UiConfig config, int baseOrder)
        {
            var size = config.MedallionSize;
            var text = sprites.MakeUiText(medallion, name, config.MedallionFontSize, baseOrder + UiLayout.DialogLayer.Text);
            text.color = config.ButtonTextColor;
            text.fontStyle = FontStyles.Bold;

            // Left-aligned (follow-up 4): the number starts at its box's left edge, so its gap to the icon is that of the
            // box, whatever the digit count, and a single digit pairs with the icon centred in the circle.
            text.alignment = TextAlignmentOptions.Left;
            text.rectTransform.sizeDelta = new Vector2(size * config.MedallionNumberWidthFraction, Layout.TextBoxHeight);
            text.fontSizeMin = config.MedallionMinFontSize;
            text.fontSizeMax = config.MedallionFontSize;
            text.enableAutoSizing = true;
            text.transform.localPosition = new Vector2(size * config.MedallionNumberXFraction, 0f);
            return text;
        }

        private static Color Darker(Color color) => Color.Lerp(color, Color.black, ShadowDarkening);

        // How much darker a medallion's shadow is than its face.
        private const float ShadowDarkening = 0.3f;
    }
}
