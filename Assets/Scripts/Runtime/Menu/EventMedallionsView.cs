using System;
using LoopBlast.UI;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The two event medallions of the Map tab (Module 37, D71) in a column under the top bar on the left: the Win
    /// Streak and below it the Pixel Pass. Module 40 (D74): the number on a small pill over the button's lower edge and,
    /// for the Pixel Pass, the time left on a second pill under it. Module 43 (D78): the round blue toy button with the
    /// icon inside its face, the numbers on navy toy plates. Built once with the map page; a medallion that is not unlocked is hidden and the one below moves up.
    /// Draws an <see cref="EventMedallionPresenter"/>, redrawing only when its revision moves.
    /// </summary>
    public sealed class EventMedallionsView
    {
        private readonly UiConfig config;
        private readonly PillLabel streakPill;
        private readonly PillLabel starsPill;
        private readonly PillLabel timePill;
        private int shownRevision = -1;
        private MenuLayout layout;
        private bool hasLayout;

        /// <summary>Creates the hidden medallions under <paramref name="parent"/> (the map page), sorted from <paramref name="baseOrder"/>.</summary>
        public EventMedallionsView(Transform parent, SpriteLibrary sprites, UiConfig config, int baseOrder)
        {
            this.config = config != null ? config : throw new ArgumentNullException(nameof(config));
            Streak = Frame(parent, "WinStreakMedallion", sprites.Icons.Streak, sprites, config, baseOrder);
            Pass = Frame(parent, "PixelPassMedallion", sprites.Icons.Star, sprites, config, baseOrder);

            // Both numbers come from one helper, so the streak and the stars are always drawn alike (Module 39 follow-up).
            var number = SideButtonLayout.NumberPill(config.MedallionSize, config.SidePillDrop);
            streakPill = new PillLabel(Streak.Root, "Streak", sprites, config, number, baseOrder + UiLayout.DialogLayer.Text);
            starsPill = new PillLabel(Pass.Root, "Stars", sprites, config, number, baseOrder + UiLayout.DialogLayer.Text);
            var time = SideButtonLayout.TimePill(config.MedallionSize, config.SidePillDrop, config.SidePillHeight, config.SidePillGap);
            timePill = new PillLabel(Pass.Root, "TimeLeft", sprites, config, time, baseOrder + UiLayout.DialogLayer.Text);
            Streak.SetVisible(false);
            Pass.SetVisible(false);
        }

        /// <summary>The Win Streak medallion.</summary>
        public UiButton Streak { get; }

        /// <summary>The Pixel Pass medallion.</summary>
        public UiButton Pass { get; }

        /// <summary>Test hook (Module 39 follow-up): the Win Streak number's font size.</summary>
        internal float StreakFontSize => streakPill.Text.fontSize;

        /// <summary>Test hook (Module 39 follow-up): the Pixel Pass number's font size.</summary>
        internal float StarsFontSize => starsPill.Text.fontSize;

        /// <summary>Test hook (Module 39 follow-up): the Win Streak number's world scale (y).</summary>
        internal float StreakScale => streakPill.Text.transform.lossyScale.y;

        /// <summary>Test hook (Module 39 follow-up): the Pixel Pass number's world scale (y).</summary>
        internal float StarsScale => starsPill.Text.transform.lossyScale.y;

        /// <summary>Test hook (Module 43): the Win Streak number's plate.</summary>
        internal Sprite StreakPlateSprite => streakPill.Plate.sprite;

        /// <summary>Test hook: the Pixel Pass stars as drawn, as text.</summary>
        internal string StarsShown => starsPill.Text.text;

        /// <summary>Test hook: the Pixel Pass time left as drawn.</summary>
        internal string TimeLeftShown => timePill.Text.text;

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
            streakPill.Set(presenter.StreakText);
            Pass.SetVisible(presenter.IsPassShown);
            starsPill.Set(presenter.StarsText);
            timePill.Set(presenter.TimeText);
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
            Streak.SetLocalPosition(layout.SideButton(false, slot, config.MedallionSize, config.MedallionGap));
            if (Streak.Root.gameObject.activeSelf)
            {
                slot++;
            }

            Pass.SetLocalPosition(layout.SideButton(false, slot, config.MedallionSize, config.MedallionGap));
        }

        // The disc with its icon over its top edge, on the button so it squashes with it.
        private static UiButton Frame(Transform parent, string name, Sprite iconSprite, SpriteLibrary sprites, UiConfig config, int baseOrder)
        {
            var size = config.MedallionSize;
            var button = UiButton.MakeToy(parent, name, sprites, config, sprites.Kit.ToyButtonRoundBlue, new Vector2(size, size), 0f, baseOrder);
            var icon = sprites.MakeSprite(button.Root, "Icon", iconSprite, Color.white, baseOrder + UiLayout.DialogLayer.Icon);
            icon.transform.localScale = SpriteLibrary.FitInside(icon.sprite, SideButtonLayout.IconSide(size, config.MedallionIconFraction));
            icon.transform.localPosition = SideButtonLayout.IconCenter(size, config.MedallionIconLift);
            return button;
        }

        // A toy plate (Module 43) at least its face's width, wider when its text needs it.
        internal sealed class PillLabel
        {
            private readonly UiConfig config;
            private readonly SpriteRenderer pill;
            private readonly ToySprite plate;
            private readonly Vector2 center;

            public PillLabel(Transform parent, string name, SpriteLibrary sprites, UiConfig config, Vector2 center, int order)
            {
                this.config = config;
                this.center = center;
                plate = sprites.Kit.ToyPlate;
                pill = sprites.MakePlate(parent, name + "Plate", new Vector2(config.SidePillMinWidth, config.SidePillHeight), center, order);
                Text = sprites.MakeDisplayText(parent, name, config.SidePillFontSize, order + 1);
                Text.color = config.ButtonTextColor;
                Text.transform.localPosition = center;
            }

            public TextMeshPro Text { get; }

            public void Set(string value)
            {
                if (Text.text == value)
                {
                    return;
                }

                Text.SetText(value);
                var width = KitSlice.PillWidth(Text.GetPreferredValues(value).x, config.PillTextPadding, config.SidePillMinWidth);
                SpriteLibrary.SetToyFace(pill, plate, new Vector2(width, config.SidePillHeight), center);
            }

            /// <summary>Test hook (Module 43): the plate's renderer.</summary>
            public SpriteRenderer Plate => pill;
        }
    }
}
