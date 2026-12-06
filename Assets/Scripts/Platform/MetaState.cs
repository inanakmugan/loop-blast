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
        public const int CurrentFormatVersion = 2;

        /// <summary>The format before Module 35's tutorial flags; such a save reads with every level passed counted as seen.</summary>
        public const int FormatVersionBeforeTutorials = 1;

        /// <summary><see cref="PendingAttempt"/> when no attempt is running.</summary>
        public const int NoPendingAttempt = 0;

        private readonly EventProgress[] events;

        /// <summary>Creates a snapshot with no pending attempt; throws on a null part or two progress entries for one event.</summary>
        public MetaState(int formatVersion, Wallet wallet, Hearts hearts, BoosterInventory boosters, Progression progression,
            ContinueTracker continues, DailyRewards daily, IReadOnlyList<EventProgress> events)
            : this(formatVersion, wallet, hearts, boosters, progression, continues, daily, events, NoPendingAttempt)
        {
        }

        /// <summary>
        /// Creates a snapshot; throws on a null part, two progress entries for one event or a negative
        /// <paramref name="pendingAttempt"/>.
        /// </summary>
        public MetaState(int formatVersion, Wallet wallet, Hearts hearts, BoosterInventory boosters, Progression progression,
            ContinueTracker continues, DailyRewards daily, IReadOnlyList<EventProgress> events, int pendingAttempt)
            : this(formatVersion, wallet, hearts, boosters, progression, continues, daily, events, pendingAttempt, TutorialFlags.None)
        {
        }

        /// <summary>
        /// Creates a snapshot with tutorial flags (Module 35); throws as the other constructors do, and on null
        /// <paramref name="tutorials"/>.
        /// </summary>
        public MetaState(int formatVersion, Wallet wallet, Hearts hearts, BoosterInventory boosters, Progression progression,
            ContinueTracker continues, DailyRewards daily, IReadOnlyList<EventProgress> events, int pendingAttempt, TutorialFlags tutorials)
            : this(formatVersion, wallet, hearts, boosters, progression, continues, daily, events, pendingAttempt, tutorials,
                PlayerProfile.New(MetaConfig.Default))
        {
        }

        /// <summary>
        /// Creates a snapshot with a profile (Module 47); throws as the other constructors do, and on null
        /// <paramref name="profile"/>.
        /// </summary>
        public MetaState(int formatVersion, Wallet wallet, Hearts hearts, BoosterInventory boosters, Progression progression,
            ContinueTracker continues, DailyRewards daily, IReadOnlyList<EventProgress> events, int pendingAttempt, TutorialFlags tutorials,
            PlayerProfile profile)
        {
            Profile = profile ?? throw new ArgumentNullException(nameof(profile));
            Tutorials = tutorials ?? throw new ArgumentNullException(nameof(tutorials));
            if (pendingAttempt < NoPendingAttempt)
            {
                throw new ArgumentOutOfRangeException(nameof(pendingAttempt), pendingAttempt, "A pending attempt is a level number or 0.");
            }

            FormatVersion = formatVersion;
            Wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            Hearts = hearts ?? throw new ArgumentNullException(nameof(hearts));
            Boosters = boosters ?? throw new ArgumentNullException(nameof(boosters));
            Progression = progression ?? throw new ArgumentNullException(nameof(progression));
            Continues = continues ?? throw new ArgumentNullException(nameof(continues));
            Daily = daily ?? throw new ArgumentNullException(nameof(daily));
            PendingAttempt = pendingAttempt;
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
                Progression.New(tiers.LevelCount), ContinueTracker.New(), DailyRewards.New(), new EventProgress[0], NoPendingAttempt,
                TutorialFlags.None, PlayerProfile.New(config));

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

        /// <summary>
        /// The level of the attempt started and not yet won or lost, or <see cref="NoPendingAttempt"/>.
        /// Saved with the snapshot, so an attempt left by closing the game still ends as a loss
        /// (Module 31): MetaSession records it when it next loads the state.
        /// </summary>
        public int PendingAttempt { get; }

        /// <summary>Tutorial steps done and intro cards seen (Module 35).</summary>
        public TutorialFlags Tutorials { get; }

        /// <summary>The player's name and avatar choice (Module 47, D82).</summary>
        public PlayerProfile Profile { get; }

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
        public MetaState WithWallet(Wallet value) =>
            new MetaState(FormatVersion, value, Hearts, Boosters, Progression, Continues, Daily, events, PendingAttempt, Tutorials, Profile);

        /// <summary>Copy with other hearts.</summary>
        public MetaState WithHearts(Hearts value) =>
            new MetaState(FormatVersion, Wallet, value, Boosters, Progression, Continues, Daily, events, PendingAttempt, Tutorials, Profile);

        /// <summary>Copy with another inventory.</summary>
        public MetaState WithBoosters(BoosterInventory value) =>
            new MetaState(FormatVersion, Wallet, Hearts, value, Progression, Continues, Daily, events, PendingAttempt, Tutorials, Profile);

        /// <summary>Copy with other progress.</summary>
        public MetaState WithProgression(Progression value) =>
            new MetaState(FormatVersion, Wallet, Hearts, Boosters, value, Continues, Daily, events, PendingAttempt, Tutorials, Profile);

        /// <summary>Copy with another continue tracker.</summary>
        public MetaState WithContinues(ContinueTracker value) =>
            new MetaState(FormatVersion, Wallet, Hearts, Boosters, Progression, value, Daily, events, PendingAttempt, Tutorials, Profile);

        /// <summary>Copy with other daily rewards.</summary>
        public MetaState WithDaily(DailyRewards value) =>
            new MetaState(FormatVersion, Wallet, Hearts, Boosters, Progression, Continues, value, events, PendingAttempt, Tutorials, Profile);

        /// <summary>Copy with another pending attempt (a level number, or <see cref="NoPendingAttempt"/>).</summary>
        public MetaState WithPendingAttempt(int level) =>
            new MetaState(FormatVersion, Wallet, Hearts, Boosters, Progression, Continues, Daily, events, level, Tutorials, Profile);

        /// <summary>Copy with other tutorial flags (Module 35).</summary>
        public MetaState WithTutorials(TutorialFlags value) =>
            new MetaState(FormatVersion, Wallet, Hearts, Boosters, Progression, Continues, Daily, events, PendingAttempt, value, Profile);

        /// <summary>Copy with another profile (Module 47).</summary>
        public MetaState WithProfile(PlayerProfile value) =>
            new MetaState(FormatVersion, Wallet, Hearts, Boosters, Progression, Continues, Daily, events, PendingAttempt, Tutorials, value);

        /// <summary>Copy stamped with another format version (a migrated save is written in the current one).</summary>
        public MetaState WithFormatVersion(int value) =>
            new MetaState(value, Wallet, Hearts, Boosters, Progression, Continues, Daily, events, PendingAttempt, Tutorials, Profile);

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

            return new MetaState(FormatVersion, Wallet, Hearts, Boosters, Progression, Continues, Daily, list, PendingAttempt, Tutorials, Profile);
        }

        /// <summary>
        /// Copy without the progress entries <paramref name="isDropped"/> selects (Module 37: past Pixel Pass seasons,
        /// or every event for the Dev panel's Reset events). The same instance when nothing is dropped.
        /// </summary>
        public MetaState WithoutEvents(Predicate<EventProgress> isDropped)
        {
            if (isDropped == null)
            {
                throw new ArgumentNullException(nameof(isDropped));
            }

            var list = new List<EventProgress>(events.Length);
            foreach (var item in events)
            {
                if (!isDropped(item))
                {
                    list.Add(item);
                }
            }

            return list.Count == events.Length
                ? this
                : new MetaState(FormatVersion, Wallet, Hearts, Boosters, Progression, Continues, Daily, list, PendingAttempt, Tutorials, Profile);
        }
    }
}
