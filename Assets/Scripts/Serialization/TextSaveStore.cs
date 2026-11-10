using System;
using LoopBlast.Meta;
using LoopBlast.Platform;

namespace LoopBlast.Serialization
{
    /// <summary>
    /// The game's <see cref="ISaveStore"/> (Module 31): the Meta snapshot as JSON
    /// under one key of an <see cref="ITextStorage"/>, flushed after every save.
    /// MetaSession saves only on a state change (a menu action, a level start or
    /// end), never per tick, so flushing each time is cheap and a closed browser
    /// tab loses nothing already committed. An unreadable save (bad JSON, a newer
    /// format, values the Meta rules reject) is kept under the backup key, the
    /// main key is removed, one warning is logged and the load reports nothing
    /// saved, so MetaSession starts a fresh state. It never throws on a load.
    /// </summary>
    public sealed class TextSaveStore : ISaveStore
    {
        private readonly ITextStorage storage;
        private readonly MetaConfig config;
        private readonly LevelTierTable tiers;
        private readonly IClock clock;
        private readonly Action<string> warn;

        /// <summary>
        /// Creates a store over <paramref name="storage"/> at <paramref name="key"/>, keeping unreadable text under
        /// <paramref name="backupKey"/> and reporting it through <paramref name="warn"/>. Missing keys of a saved
        /// state take the new player's values for <paramref name="config"/> and <paramref name="tiers"/>.
        /// </summary>
        public TextSaveStore(ITextStorage storage, string key, string backupKey, MetaConfig config, LevelTierTable tiers, IClock clock,
            Action<string> warn)
        {
            this.storage = storage ?? throw new ArgumentNullException(nameof(storage));
            Key = string.IsNullOrEmpty(key) ? throw new ArgumentException("The key is empty.", nameof(key)) : key;
            BackupKey = string.IsNullOrEmpty(backupKey) || backupKey == key
                ? throw new ArgumentException("The backup key must be set and differ from the key.", nameof(backupKey))
                : backupKey;
            this.config = config ?? throw new ArgumentNullException(nameof(config));
            this.tiers = tiers ?? throw new ArgumentNullException(nameof(tiers));
            this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
            this.warn = warn ?? throw new ArgumentNullException(nameof(warn));
        }

        /// <summary>Where the snapshot is stored.</summary>
        public string Key { get; }

        /// <summary>Where the text of the last unreadable save is kept.</summary>
        public string BackupKey { get; }

        /// <inheritdoc />
        public bool TryLoad(out MetaState state)
        {
            state = null;
            if (!storage.HasKey(Key))
            {
                return false;
            }

            var text = storage.GetString(Key);
            try
            {
                state = MetaStateMapper.Read(text, config, tiers, clock.UtcNow);
                return true;
            }
            catch (Exception exception)
            {
                storage.SetString(BackupKey, text ?? string.Empty);
                storage.DeleteKey(Key);
                storage.Flush();
                warn($"The saved progress could not be read ({exception.Message}); starting fresh. The old text is kept under '{BackupKey}'.");
                state = null;
                return false;
            }
        }

        /// <inheritdoc />
        public void Save(MetaState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            storage.SetString(Key, MetaStateMapper.Write(state));
            storage.Flush();
        }

        /// <summary>Removes the snapshot and its backup (Clear Saved Data); the settings record is another key and stays.</summary>
        public void Delete()
        {
            storage.DeleteKey(Key);
            storage.DeleteKey(BackupKey);
            storage.Flush();
        }
    }
}
