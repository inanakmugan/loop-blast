using LoopBlast.UI;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>What a frame of input on the pause or settings panel asked for.</summary>
    public enum SettingsAction
    {
        /// <summary>Nothing.</summary>
        None,

        /// <summary>Resume (pause panel), or the close button.</summary>
        Resume,

        /// <summary>Restart the level.</summary>
        Restart,

        /// <summary>Back to the map, or to the level list.</summary>
        Return,

        /// <summary>The Sound row's toggle.</summary>
        ToggleSound,

        /// <summary>The Credits button (settings panel).</summary>
        Credits,

        /// <summary>The music slider moved; <see cref="SettingsPanelView.Raw"/> holds its position.</summary>
        MusicMoved,

        /// <summary>The music slider was let go: save now.</summary>
        MusicReleased,

        /// <summary>The effects slider moved.</summary>
        EffectsMoved,

        /// <summary>The effects slider was let go: save now.</summary>
        EffectsReleased
    }

    /// <summary>
    /// The pause panel of a level and the settings panel of the map (Module 32),
    /// one view configured by a <see cref="PausePresenter"/>: Resume, Restart and
    /// Return in a level; the Sound toggle, the Music and Effects sliders and the
    /// version line in both; Credits on the map. Every part is built once and
    /// shown or hidden; rows close up when a button is hidden.
    /// </summary>
    public sealed class SettingsPanelView : DialogView
    {
        private const float FirstRowY = 6.2f;
        private const float VersionInset = 1.4f;
        private const float SoundIconOffsetX = 0.9f;

        private readonly UiButton resume;
        private readonly UiButton restart;
        private readonly UiButton leave;
        private readonly UiButton sound;
        private readonly UiButton credits;
        private readonly UiSlider music;
        private readonly UiSlider effects;
        private readonly TextMeshPro soundLabel;
        private readonly TextMeshPro musicLabel;
        private readonly TextMeshPro effectsLabel;
        private readonly TextMeshPro version;
        private readonly SpriteRenderer speaker;
        private readonly UiButton[] dialogButtons;
        private bool? shownMuted;

        /// <summary>Creates the hidden panel under <paramref name="parent"/>, sorted from <paramref name="baseOrder"/>.</summary>
        public SettingsPanelView(Transform parent, SpriteLibrary sprites, UiConfig config, int baseOrder)
            : base(parent, "SettingsPanel", sprites, config, UiLayout.PausePanelSize, PausePresenter.PauseTitle, baseOrder)
        {
            resume = Button("Resume", UiLayout.WideButtonSize, PausePresenter.ResumeLabel, false);
            restart = Button("Restart", UiLayout.WideButtonSize, PausePresenter.RestartLabel, true);
            leave = Button("Return", UiLayout.WideButtonSize, PausePresenter.MapLabel, true);
            credits = Button("Credits", UiLayout.WideButtonSize, PausePresenter.CreditsLabel, true);
            sound = Button("Sound", UiLayout.ToggleSize, PausePresenter.OnText, false);
            soundLabel = Line("SoundLabel", 0f, UiLayout.DialogBodyFontSize);
            soundLabel.SetText(PausePresenter.SoundLabel);
            musicLabel = Line("MusicLabel", 0f, UiLayout.DialogBodyFontSize);
            musicLabel.SetText(PausePresenter.MusicLabel);
            effectsLabel = Line("EffectsLabel", 0f, UiLayout.DialogBodyFontSize);
            effectsLabel.SetText(PausePresenter.EffectsLabel);
            speaker = sprites.MakeSprite(Root, "Speaker", sprites.Speaker, Layout.MuteIconColor, baseOrder + UiLayout.DialogLayer.Icon);
            speaker.transform.localScale = new Vector3(UiLayout.SoundIconSize, UiLayout.SoundIconSize, 1f);
            music = new UiSlider(Root, "Music", sprites, config, baseOrder);
            effects = new UiSlider(Root, "Effects", sprites, config, baseOrder);
            version = Line("Version", -UiLayout.PausePanelSize.y / 2f + VersionInset, UiLayout.DialogNoteFontSize);
            dialogButtons = new[] { resume, restart, leave, sound, credits, CloseButton };
        }

        /// <summary>The slider position of the last MusicMoved, MusicReleased, EffectsMoved or EffectsReleased.</summary>
        public float Raw { get; private set; }

        /// <summary>Shows the buttons <paramref name="presenter"/> offers, in rows from the top, and its values.</summary>
        public void Configure(PausePresenter presenter)
        {
            SetTitle(presenter.Title);
            leave.SetLabel(presenter.ReturnLabel);
            version.SetText(presenter.VersionText);
            var y = FirstRowY;
            y = PlaceButton(resume, presenter.HasResume, y);
            y = PlaceButton(restart, presenter.HasRestart, y);
            y = PlaceButton(leave, presenter.HasReturn, y);
            PlaceRow(soundLabel, y);
            sound.SetLocalPosition(new Vector2(UiLayout.RowControlX, y));
            speaker.transform.localPosition = new Vector2(UiLayout.RowControlX - UiLayout.ToggleSize.x / 2f - SoundIconOffsetX, y);
            y -= UiLayout.PanelRowSpacing;
            PlaceRow(musicLabel, y);
            music.SetLocalPosition(new Vector2(UiLayout.RowControlX, y));
            y -= UiLayout.PanelRowSpacing;
            PlaceRow(effectsLabel, y);
            effects.SetLocalPosition(new Vector2(UiLayout.RowControlX, y));
            y -= UiLayout.PanelRowSpacing;
            PlaceButton(credits, presenter.HasCredits, y);
            Refresh(presenter);
        }

        /// <summary>Draws the Sound toggle and the slider values of <paramref name="presenter"/>.</summary>
        public void Refresh(PausePresenter presenter)
        {
            if (shownMuted != presenter.IsMuted)
            {
                shownMuted = presenter.IsMuted;
                sound.SetLabel(presenter.SoundText);
                speaker.sprite = presenter.IsMuted ? Sprites.SpeakerMuted : Sprites.Speaker;
            }

            music.SetValue(presenter.MusicVolume);
            effects.SetValue(presenter.EffectsVolume);
        }

        /// <summary>Handles one frame of <paramref name="input"/>; nothing while coming in or going out.</summary>
        public SettingsAction Poll(in UiPointer input)
        {
            if (IsBusy)
            {
                Press.Cancel();
                music.Cancel();
                effects.Cancel();
                return SettingsAction.None;
            }

            if (music.Poll(input, out var raw, out var isReleased))
            {
                Press.Cancel();
                Raw = raw;
                return isReleased ? SettingsAction.MusicReleased : SettingsAction.MusicMoved;
            }

            if (effects.Poll(input, out raw, out isReleased))
            {
                Press.Cancel();
                Raw = raw;
                return isReleased ? SettingsAction.EffectsReleased : SettingsAction.EffectsMoved;
            }

            var tapped = Press.Poll(input, dialogButtons);
            if (tapped == null)
            {
                return SettingsAction.None;
            }

            if (tapped == restart)
            {
                return SettingsAction.Restart;
            }

            if (tapped == leave)
            {
                return SettingsAction.Return;
            }

            if (tapped == sound)
            {
                return SettingsAction.ToggleSound;
            }

            return tapped == credits ? SettingsAction.Credits : SettingsAction.Resume;
        }

        /// <summary>Advances the motion and the press squash.</summary>
        public void Animate(float deltaSeconds) => AnimateDialog(deltaSeconds, dialogButtons);

        // Shows or hides a full-width row button at y; the next row starts below it only when it shows.
        private static float PlaceButton(UiButton button, bool isShown, float y)
        {
            button.SetVisible(isShown);
            if (!isShown)
            {
                return y;
            }

            button.SetLocalPosition(new Vector2(0f, y));
            return y - UiLayout.PanelRowSpacing;
        }

        private static void PlaceRow(TextMeshPro label, float y) => label.transform.localPosition = new Vector2(UiLayout.RowLabelX, y);
    }

    /// <summary>
    /// The Credits page over the map's settings panel (Module 32): the plain text
    /// of Assets/Resources/Credits.txt (made from CREDITS.md by Loop Blast > UI >
    /// Update Credits Text), wrapped to the panel; close returns to Settings.
    /// </summary>
    public sealed class CreditsDialogView : DialogView
    {
        /// <summary>Title.</summary>
        public const string TitleText = "Credits";

        /// <summary>Shown when the credits file is missing.</summary>
        public const string MissingText = "Credits are not available in this build.";

        private const float TextInset = 1.2f;
        private const float TextTop = 1.4f;

        private readonly UiButton[] dialogButtons;

        /// <summary>Creates the hidden page under <paramref name="parent"/> with <paramref name="text"/> (null or empty: a placeholder).</summary>
        public CreditsDialogView(Transform parent, SpriteLibrary sprites, UiConfig config, int baseOrder, string text)
            : base(parent, "Credits", sprites, config, UiLayout.CreditsSize, TitleText, baseOrder)
        {
            var body = Line("Body", 0f, UiLayout.CreditsFontSize);
            var width = UiLayout.CreditsSize.x - 2f * TextInset;
            var height = UiLayout.CreditsSize.y - UiLayout.DialogTitleInset - TextTop - TextInset;
            body.textWrappingMode = TextWrappingModes.Normal;
            body.alignment = TextAlignmentOptions.TopLeft;
            body.rectTransform.sizeDelta = new Vector2(width, height);
            body.transform.localPosition = new Vector2(0f, UiLayout.CreditsSize.y / 2f - UiLayout.DialogTitleInset - TextTop - height / 2f);
            body.SetText(string.IsNullOrEmpty(text) ? MissingText : text);
            dialogButtons = new[] { CloseButton };
        }

        /// <summary>True on the frame the close button was tapped.</summary>
        public bool Poll(in UiPointer input)
        {
            if (IsBusy)
            {
                Press.Cancel();
                return false;
            }

            return Press.Poll(input, dialogButtons) != null;
        }

        /// <summary>Advances the motion and the press squash.</summary>
        public void Animate(float deltaSeconds) => AnimateDialog(deltaSeconds, dialogButtons);
    }
}
