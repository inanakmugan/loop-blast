using System;
using System.Collections.Generic;
using UnityEngine;

namespace LoopBlast.Serialization
{
    /// <summary>
    /// The player's settings, a record separate from the Meta snapshot (D65):
    /// Clear Saved Data and a fresh progress state leave it alone. Holds the
    /// sound on/off toggle and the music and effects volumes (Module 32).
    /// Immutable.
    /// </summary>
    public sealed class GameSettings
    {
        /// <summary>Format of the record as written now; the volumes are optional keys, so it stays 1.</summary>
        public const int CurrentFormatVersion = 1;

        /// <summary>A new player's music and effects volume: full.</summary>
        public const float DefaultVolume = 1f;

        /// <summary>Lowest volume.</summary>
        public const float MinVolume = 0f;

        /// <summary>Highest volume.</summary>
        public const float MaxVolume = 1f;

        /// <summary>Creates settings; throws when a volume is outside 0..1 or not a number.</summary>
        public GameSettings(bool isMuted, float musicVolume = DefaultVolume, float effectsVolume = DefaultVolume)
        {
            if (!IsValidVolume(musicVolume))
            {
                throw new ArgumentOutOfRangeException(nameof(musicVolume), musicVolume, "A volume must be within 0..1.");
            }

            if (!IsValidVolume(effectsVolume))
            {
                throw new ArgumentOutOfRangeException(nameof(effectsVolume), effectsVolume, "A volume must be within 0..1.");
            }

            IsMuted = isMuted;
            MusicVolume = musicVolume;
            EffectsVolume = effectsVolume;
        }

        /// <summary>A new player's settings: sound on, full volumes.</summary>
        public static GameSettings Defaults() => new GameSettings(false);

        /// <summary>Music and effects are muted together (the Sound toggle of the pause and settings panels).</summary>
        public bool IsMuted { get; }

        /// <summary>Music volume, 0..1.</summary>
        public float MusicVolume { get; }

        /// <summary>Sound effect volume, 0..1.</summary>
        public float EffectsVolume { get; }

        /// <summary>Whether <paramref name="value"/> is a usable volume.</summary>
        public static bool IsValidVolume(float value) => value >= MinVolume && value <= MaxVolume;

        /// <summary>Copy with another mute state.</summary>
        public GameSettings WithMuted(bool value) => new GameSettings(value, MusicVolume, EffectsVolume);

        /// <summary>Copy with another music volume.</summary>
        public GameSettings WithMusicVolume(float value) => new GameSettings(IsMuted, value, EffectsVolume);

        /// <summary>Copy with another effects volume.</summary>
        public GameSettings WithEffectsVolume(float value) => new GameSettings(IsMuted, MusicVolume, value);

        /// <summary>Value equality, so a save can be skipped when nothing changed.</summary>
        public bool SameAs(GameSettings other) =>
            other != null && IsMuted == other.IsMuted && MusicVolume == other.MusicVolume && EffectsVolume == other.EffectsVolume;
    }

    /// <summary>JSON shape of <see cref="GameSettings"/>; absent keys read as the defaults.</summary>
    [Serializable]
    public sealed class SettingsDto
    {
        /// <summary>Written by no build: an absent volume key reads as this and becomes the default.</summary>
        public const float MissingVolume = -1f;

        /// <summary>Record format.</summary>
        public int formatVersion = MetaStateMapper.MissingValue;

        /// <summary>Whether sound is muted.</summary>
        public bool isMuted;

        /// <summary>Music volume 0..1.</summary>
        public float musicVolume = MissingVolume;

        /// <summary>Effects volume 0..1.</summary>
        public float effectsVolume = MissingVolume;
    }

    /// <summary>
    /// Reads and writes <see cref="GameSettings"/> under its own key of an
    /// <see cref="ITextStorage"/>, flushed on every save. Unreadable text gives
    /// the defaults and one warning; a missing volume reads as the default
    /// silently, an invalid one (outside 0..1, not a number) as the default with
    /// one warning while the rest of the record is kept. It never throws on a load.
    /// </summary>
    public sealed class SettingsStore
    {
        private readonly ITextStorage storage;
        private readonly Action<string> warn;

        /// <summary>Creates a store over <paramref name="storage"/> at <paramref name="key"/>.</summary>
        public SettingsStore(ITextStorage storage, string key, Action<string> warn)
        {
            this.storage = storage ?? throw new ArgumentNullException(nameof(storage));
            Key = string.IsNullOrEmpty(key) ? throw new ArgumentException("The key is empty.", nameof(key)) : key;
            this.warn = warn ?? throw new ArgumentNullException(nameof(warn));
        }

        /// <summary>Where the record is stored.</summary>
        public string Key { get; }

        /// <summary>The saved settings, or the defaults when none or unreadable.</summary>
        public GameSettings Load()
        {
            if (!storage.HasKey(Key))
            {
                return GameSettings.Defaults();
            }

            SettingsDto dto;
            try
            {
                dto = JsonUtility.FromJson<SettingsDto>(storage.GetString(Key));
                if (dto == null)
                {
                    throw new FormatException("The settings are not a JSON object.");
                }

                var version = dto.formatVersion == MetaStateMapper.MissingValue ? GameSettings.CurrentFormatVersion : dto.formatVersion;
                if (version < 1 || version > GameSettings.CurrentFormatVersion)
                {
                    throw new FormatException($"Settings format {version} is not readable by this build.");
                }
            }
            catch (Exception exception)
            {
                warn($"The saved settings could not be read ({exception.Message}); using the defaults.");
                return GameSettings.Defaults();
            }

            var invalid = new List<string>();
            var music = ReadVolume(dto.musicVolume, nameof(SettingsDto.musicVolume), invalid);
            var effects = ReadVolume(dto.effectsVolume, nameof(SettingsDto.effectsVolume), invalid);
            if (invalid.Count > 0)
            {
                warn($"The saved settings had an invalid {string.Join(" and ", invalid)}; using the default volume there.");
            }

            return new GameSettings(dto.isMuted, music, effects);
        }

        /// <summary>Saves <paramref name="settings"/> and flushes.</summary>
        public void Save(GameSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            var dto = new SettingsDto
            {
                formatVersion = GameSettings.CurrentFormatVersion,
                isMuted = settings.IsMuted,
                musicVolume = settings.MusicVolume,
                effectsVolume = settings.EffectsVolume
            };
            storage.SetString(Key, JsonUtility.ToJson(dto));
            storage.Flush();
        }

        // The sentinel means the key was absent (an older record): the default, no warning.
        private static float ReadVolume(float value, string name, List<string> invalid)
        {
            if (value == SettingsDto.MissingVolume)
            {
                return GameSettings.DefaultVolume;
            }

            if (GameSettings.IsValidVolume(value))
            {
                return value;
            }

            invalid.Add(name);
            return GameSettings.DefaultVolume;
        }
    }
}
