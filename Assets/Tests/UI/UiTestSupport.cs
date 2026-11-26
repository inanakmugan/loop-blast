using System;
using System.Collections.Generic;
using LoopBlast.Meta;
using LoopBlast.Platform;
using LoopBlast.Serialization;

namespace LoopBlast.Tests
{
    /// <summary>A session over a fake clock and an in-memory store, for the Module 31 presenter tests.</summary>
    public sealed class UiTestSession
    {
        /// <summary>A new player at <paramref name="startUtc"/> (default <see cref="MetaTime.Start"/>), with <paramref name="events"/> (default none).</summary>
        public UiTestSession(LevelTierTable tiers = null, EventCatalog events = null, DateTime? startUtc = null)
        {
            Clock = new FakeClock(startUtc ?? MetaTime.Start);
            Store = new InMemorySaveStore();
            Tiers = tiers ?? LevelTierTable.Default;
            Events = events ?? EventCatalog.None;
            Session = NewSession();
        }

        /// <summary>The event catalog (Module 37).</summary>
        public EventCatalog Events { get; }

        /// <summary>The clock.</summary>
        public FakeClock Clock { get; }

        /// <summary>The store.</summary>
        public InMemorySaveStore Store { get; }

        /// <summary>The tier table.</summary>
        public LevelTierTable Tiers { get; }

        /// <summary>The session.</summary>
        public MetaSession Session { get; }

        /// <summary>Another session over the same clock and store (the next launch).</summary>
        public MetaSession NewSession() =>
            new MetaSession(Clock, Store, MetaConfig.Default, UnlockSchedule.Default, Tiers, Events);

        /// <summary>Wins the next <paramref name="count"/> levels in order.</summary>
        public void WinLevels(int count)
        {
            for (var i = 0; i < count; i++)
            {
                var level = Session.CurrentLevel;
                if (!Session.TryStartLevel(level))
                {
                    throw new InvalidOperationException($"Level {level} could not start.");
                }

                Session.RecordWin(level, 100, false);
            }
        }

        /// <summary>Loses level <paramref name="level"/> <paramref name="count"/> times (a heart each).</summary>
        public void LoseLevel(int level, int count)
        {
            for (var i = 0; i < count; i++)
            {
                if (!Session.TryStartLevel(level))
                {
                    throw new InvalidOperationException($"Level {level} could not start.");
                }

                Session.RecordLoss(level);
            }
        }
    }

    /// <summary>An <see cref="ITextStorage"/> in a dictionary, counting flushes.</summary>
    public sealed class DictionaryTextStorage : ITextStorage
    {
        private readonly Dictionary<string, string> values = new Dictionary<string, string>();

        /// <summary>Number of Flush calls.</summary>
        public int FlushCount { get; private set; }

        /// <summary>The stored keys.</summary>
        public IEnumerable<string> Keys => values.Keys;

        /// <inheritdoc />
        public bool HasKey(string key) => values.ContainsKey(key);

        /// <inheritdoc />
        public string GetString(string key) => values.TryGetValue(key, out var value) ? value : string.Empty;

        /// <inheritdoc />
        public void SetString(string key, string value) => values[key] = value;

        /// <inheritdoc />
        public void DeleteKey(string key) => values.Remove(key);

        /// <inheritdoc />
        public void Flush() => FlushCount++;
    }
}
