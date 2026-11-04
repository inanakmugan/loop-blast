using System;
using System.Collections.Generic;
using LoopBlast.Meta;

namespace LoopBlast.Platform
{
    /// <summary>
    /// The complete persisted Meta state: one immutable snapshot that
    /// <see cref="ISaveStore"/> saves and loads. Every Meta rule result is folded
    /// back into a new snapshot with the With methods. The reward queue is not
    /// part of it: rewards are applied when earned and only their presentation
    /// would be lost on a restart.
    /// </summary>
    public sealed class MetaState
    {
        /// <summary>Snapshot format; a store that reads an older one migrates or discards it.</summary>
        public const int CurrentFormatVersion = 1;

        private readonly EventProgress[] events;

        /// <summary>Creates a snapshot; throws on a null part or two progress entries for one event.</summary>
        public MetaState(int formatVersion, Wallet wallet, Hearts hearts, BoosterInventory boosters, Progression progression,
            ContinueTracker continues, DailyRewards daily, IReadOnlyList<EventProgress> events)
        {
            FormatVersion = formatVersion;
            Wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            Hearts = hearts ?? throw new ArgumentNullException(nameof(hearts));
            Boosters = boosters ?? throw new ArgumentNullException(nameof(boosters));
            Progression = progression ?? throw new ArgumentNullException(nameof(progression));
            Continues = continues ?? throw new ArgumentNullException(nameof(continues));
            Daily = daily ?? throw new ArgumentNullException(nameof(daily));
            var source = events ?? new EventProgress[0];
            this.events = new EventProgress[source.Count];
            for (var i = 0; i < source.Count; i++)
            {
                var item = source[i] ?? throw new ArgumentException($"Event progress {i} is null.", nameof(events));
                for (var j = 0; j < i; j++)
                {
                    if (string.Equals(this.events[j].EventId, item.EventId, StringComparison.Ordinal))
                    {
                        throw new ArgumentException($"Event {item.EventId} has two progress entries.", nameof(events));
                    }
                }

                this.events[i] = item;
            }
        }

        /// <summary>A new player's state.</summary>
        public static MetaState New(MetaConfig config, LevelTierTable tiers, DateTime nowUtc) =>
            new MetaState(CurrentFormatVersion, Wallet.Starting(config), Hearts.Full(config, nowUtc), BoosterInventory.Empty(),
                Progression.New(tiers.LevelCount), ContinueTracker.New(), DailyRewards.New(), new EventProgress[0]);

        /// <summary>Format the snapshot was written in.</summary>
        public int FormatVersion { get; }

        /// <summary>Coins.</summary>
        public Wallet Wallet { get; }

        /// <summary>Hearts.</summary>
        public Hearts Hearts { get; }

        /// <summary>Booster inventory.</summary>
        public BoosterInventory Boosters { get; }

        /// <summary>Campaign progress.</summary>
        public Progression Progression { get; }

        /// <summary>Continue pricing state.</summary>
        public ContinueTracker Continues { get; }

        /// <summary>Daily rewards.</summary>
        public DailyRewards Daily { get; }

        /// <summary>Progress per event the player has taken part in.</summary>
        public IReadOnlyList<EventProgress> Events => events;

        /// <summary>Progress of event <paramref name="eventId"/>, or null when never touched.</summary>
        public EventProgress EventOf(string eventId)
        {
            foreach (var item in events)
            {
                if (string.Equals(item.EventId, eventId, StringComparison.Ordinal))
                {
                    return item;
                }
            }

            return null;
        }

        /// <summary>Copy with another wallet.</summary>
        public MetaState WithWallet(Wallet value) => new MetaState(FormatVersion, value, Hearts, Boosters, Progression, Continues, Daily, events);

        /// <summary>Copy with other hearts.</summary>
        public MetaState WithHearts(Hearts value) => new MetaState(FormatVersion, Wallet, value, Boosters, Progression, Continues, Daily, events);

        /// <summary>Copy with another inventory.</summary>
        public MetaState WithBoosters(BoosterInventory value) => new MetaState(FormatVersion, Wallet, Hearts, value, Progression, Continues, Daily, events);

        /// <summary>Copy with other progress.</summary>
        public MetaState WithProgression(Progression value) => new MetaState(FormatVersion, Wallet, Hearts, Boosters, value, Continues, Daily, events);

        /// <summary>Copy with another continue tracker.</summary>
        public MetaState WithContinues(ContinueTracker value) => new MetaState(FormatVersion, Wallet, Hearts, Boosters, Progression, value, Daily, events);

        /// <summary>Copy with other daily rewards.</summary>
        public MetaState WithDaily(DailyRewards value) => new MetaState(FormatVersion, Wallet, Hearts, Boosters, Progression, Continues, value, events);

        /// <summary>Copy with <paramref name="value"/> replacing (or adding) the progress of its event.</summary>
        public MetaState WithEvent(EventProgress value)
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            var list = new List<EventProgress>(events.Length + 1);
            var isReplaced = false;
            foreach (var item in events)
            {
                if (string.Equals(item.EventId, value.EventId, StringComparison.Ordinal))
                {
                    list.Add(value);
                    isReplaced = true;
                }
                else
                {
                    list.Add(item);
                }
            }

            if (!isReplaced)
            {
                list.Add(value);
            }

            return new MetaState(FormatVersion, Wallet, Hearts, Boosters, Progression, Continues, Daily, list);
        }
    }
}
