using System;
using System.Globalization;

namespace LoopBlast.UI
{
    /// <summary>Who runs the level the pause panel belongs to.</summary>
    public enum LevelRun
    {
        /// <summary>A campaign level hosted by the map: Restart and Return go through the level loop.</summary>
        Campaign,

        /// <summary>A development level list run: Return goes back to the list.</summary>
        LevelList,

        /// <summary>The Game scene started on its own: there is no map, so Return is hidden.</summary>
        Direct,

        /// <summary>A free play level from Level Select (Module 50): Restart in place, Return goes back to Level Select.</summary>
        FreePlay
    }

    /// <summary>
    /// The pause panel of a level and the settings panel of the map (Module 32):
    /// which buttons show, the Sound toggle and the two volume sliders, which
    /// snap to UiConfig's slider step. Holds the shown values; the view applies
    /// them to the sound and saves on a toggle or a slider release.
    /// Restart and Return themselves are the level loop's
    /// (<see cref="LevelLoopPresenter.Restart"/>, <see cref="LevelLoopPresenter.LeaveToMap"/>).
    /// </summary>
    public sealed class PausePresenter
    {
        /// <summary>Title in a level.</summary>
        public const string PauseTitle = "Paused";

        /// <summary>Title on the map.</summary>
        public const string SettingsTitle = "Settings";

        /// <summary>Resume button.</summary>
        public const string ResumeLabel = "Resume";

        /// <summary>Restart button.</summary>
        public const string RestartLabel = "Restart";

        /// <summary>Return button of a campaign level.</summary>
        public const string MapLabel = "Map";

        /// <summary>Return button of a level list run.</summary>
        public const string LevelsLabel = "Levels";

        /// <summary>Credits button of the settings panel.</summary>
        public const string CreditsLabel = "Credits";

        /// <summary>The settings panel's Level Select button, and the Return button of a free play level (Module 50).</summary>
        public const string LevelSelectLabel = "Level Select";

        /// <summary>Sound toggle row.</summary>
        public const string SoundLabel = "Sound";

        /// <summary>Music slider row.</summary>
        public const string MusicLabel = "Music";

        /// <summary>Effects slider row.</summary>
        public const string EffectsLabel = "Effects";

        /// <summary>Toggle value while sound plays.</summary>
        public const string OnText = "On";

        /// <summary>Toggle value while muted.</summary>
        public const string OffText = "Off";

        /// <summary>The version line; {0} is the build version.</summary>
        public const string VersionFormat = "Version {0}";

        private readonly float step;

        private PausePresenter(bool isInLevel, LevelRun run, string version, float sliderStep)
        {
            if (!(sliderStep > 0f && sliderStep <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(sliderStep), sliderStep, "The slider step must be within (0, 1].");
            }

            IsInLevel = isInLevel;
            Run = run;
            step = sliderStep;
            VersionText = string.Format(CultureInfo.InvariantCulture, VersionFormat, version ?? string.Empty);
        }

        /// <summary>The pause panel of a level of kind <paramref name="run"/>.</summary>
        public static PausePresenter ForLevel(LevelRun run, string version, float sliderStep) => new PausePresenter(true, run, version, sliderStep);

        /// <summary>The settings panel of the map.</summary>
        public static PausePresenter ForMap(string version, float sliderStep) => new PausePresenter(false, LevelRun.Campaign, version, sliderStep);

        /// <summary>The pause panel (true) or the map's settings panel.</summary>
        public bool IsInLevel { get; }

        /// <summary>Who runs the level.</summary>
        public LevelRun Run { get; }

        /// <summary>Title.</summary>
        public string Title => IsInLevel ? PauseTitle : SettingsTitle;

        /// <summary>Resume shows (pause panel).</summary>
        public bool HasResume => IsInLevel;

        /// <summary>Restart shows (pause panel).</summary>
        public bool HasRestart => IsInLevel;

        /// <summary>Return shows: in a campaign level (to the map) and a level list run (to the list).</summary>
        public bool HasReturn => IsInLevel && Run != LevelRun.Direct;

        /// <summary>The Return button's label.</summary>
        public string ReturnLabel => Run == LevelRun.LevelList ? LevelsLabel : Run == LevelRun.FreePlay ? LevelSelectLabel : MapLabel;

        /// <summary>Credits shows (settings panel).</summary>
        public bool HasCredits => !IsInLevel;

        /// <summary>The Level Select button shows (the map's settings panel, every build, Module 50).</summary>
        public bool HasLevelSelect => !IsInLevel;

        /// <summary>"Version 1.0".</summary>
        public string VersionText { get; }

        /// <summary>Sound is off.</summary>
        public bool IsMuted { get; private set; }

        /// <summary>Music volume shown, snapped.</summary>
        public float MusicVolume { get; private set; } = 1f;

        /// <summary>Effects volume shown, snapped.</summary>
        public float EffectsVolume { get; private set; } = 1f;

        /// <summary>"On" or "Off".</summary>
        public string SoundText => IsMuted ? OffText : OnText;

        /// <summary>Takes the saved values when the panel opens (volumes snapped).</summary>
        public void Load(bool isMuted, float musicVolume, float effectsVolume)
        {
            IsMuted = isMuted;
            MusicVolume = Snap(musicVolume);
            EffectsVolume = Snap(effectsVolume);
        }

        /// <summary>The Sound row was tapped; returns the new muted state.</summary>
        public bool ToggleSound()
        {
            IsMuted = !IsMuted;
            return IsMuted;
        }

        /// <summary>The music slider moved to <paramref name="raw"/>; true when the snapped value changed.</summary>
        public bool SetMusic(float raw)
        {
            var value = Snap(raw);
            if (value == MusicVolume)
            {
                return false;
            }

            MusicVolume = value;
            return true;
        }

        /// <summary>The effects slider moved to <paramref name="raw"/>; true when the snapped value changed.</summary>
        public bool SetEffects(float raw)
        {
            var value = Snap(raw);
            if (value == EffectsVolume)
            {
                return false;
            }

            EffectsVolume = value;
            return true;
        }

        /// <summary><paramref name="raw"/> clamped to 0..1 and rounded to the nearest step (halves up); NaN reads 0.</summary>
        public float Snap(float raw)
        {
            if (float.IsNaN(raw) || raw <= 0f)
            {
                return 0f;
            }

            if (raw >= 1f)
            {
                return 1f;
            }

            var steps = Math.Floor(raw / step + 0.5);
            var value = (float)(steps * step);
            return value > 1f ? 1f : value;
        }
    }
}
