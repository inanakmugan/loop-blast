using System;
using UnityEngine;

namespace LoopBlast.Serialization
{
    /// <summary>
    /// The player's settings, a record separate from the Meta snapshot (D65):
    /// Clear Saved Data and a fresh progress state leave it alone. Module 31
    /// keeps only the mute state; the settings screen (Module 32) adds to it.
    /// Immutable.
    /// </summary>
    public sealed class GameSettings
    {
        /// <summary>Format of the record as written now.</summary>
        public const int CurrentFormatVersion = 1;

        /// <summary>Creates settings.</summary>
        public GameSettings(bool isMuted)
        {
            IsMuted = isMuted;
        }

        /// <summary>A new player's settings: sound on.</summary>
        public static GameSettings Defaults() => new GameSettings(false);

        /// <summary>Music and effects are muted together (the HUD mute button, Module 23).</summary>
        public bool IsMuted { get; }

        /// <summary>Copy with another mute state.</summary>
        public GameSettings WithMuted(bool value) => new GameSettings(value);
    }

    /// <summary>JSON shape of <see cref="GameSettings"/>; absent keys read as the defaults.</summary>
    [Serializable]
    public sealed class SettingsDto
    {
        /// <summary>Record format.</summary>
        public int formatVersion = MetaStateMapper.MissingValue;

        /// <summary>Whether sound is muted.</summary>
        public bool isMuted;
    }

    /// <summary>
    /// Reads and writes <see cref="GameSettings"/> under its own key of an
    /// <see cref="ITextStorage"/>, flushed on every save. Unreadable text gives
    /// the defaults and one warning; it never throws on a load.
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

            try
            {
                var dto = JsonUtility.FromJson<SettingsDto>(storage.GetString(Key));
                if (dto == null)
                {
                    throw new FormatException("The settings are not a JSON object.");
                }

                var version = dto.formatVersion == MetaStateMapper.MissingValue ? GameSettings.CurrentFormatVersion : dto.formatVersion;
                if (version < 1 || version > GameSettings.CurrentFormatVersion)
                {
                    throw new FormatException($"Settings format {version} is not readable by this build.");
                }

                return new GameSettings(dto.isMuted);
            }
            catch (Exception exception)
            {
                warn($"The saved settings could not be read ({exception.Message}); using the defaults.");
                return GameSettings.Defaults();
            }
        }

        /// <summary>Saves <paramref name="settings"/> and flushes.</summary>
        public void Save(GameSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            var dto = new SettingsDto { formatVersion = GameSettings.CurrentFormatVersion, isMuted = settings.IsMuted };
            storage.SetString(Key, JsonUtility.ToJson(dto));
            storage.Flush();
        }
    }
}
