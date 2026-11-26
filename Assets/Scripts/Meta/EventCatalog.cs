using System;
using System.Collections.Generic;

namespace LoopBlast.Meta
{
    /// <summary>
    /// Where MetaSession gets the event definitions for a moment (Module 37, D71): fixed definitions (the always-on
    /// Win Streak; any list in tests) plus, when there are seasons, the Pixel Pass season running then. Immutable;
    /// <see cref="Current"/> is a pure function of the time.
    /// </summary>
    public sealed class EventCatalog
    {
        /// <summary>Start of an event that is always on.</summary>
        public static readonly DateTime AlwaysStartUtc = DateTime.SpecifyKind(DateTime.MinValue, DateTimeKind.Utc);

        /// <summary>End of an event that is always on: no reachable date is past it.</summary>
        public static readonly DateTime AlwaysEndUtc = DateTime.SpecifyKind(DateTime.MaxValue, DateTimeKind.Utc);

        /// <summary>A catalog without events.</summary>
        public static readonly EventCatalog None = new EventCatalog((IReadOnlyList<EventDef>)null, null);

        private readonly EventDef[] fixedEvents;

        /// <summary>The game's catalog: the Win Streak and the Pixel Pass seasons.</summary>
        public EventCatalog(EventDef winStreak, PixelPassSeasons seasons)
            : this(winStreak == null ? null : new[] { winStreak }, seasons)
        {
        }

        private EventCatalog(IReadOnlyList<EventDef> fixedEvents, PixelPassSeasons seasons)
        {
            var source = fixedEvents ?? new EventDef[0];
            this.fixedEvents = new EventDef[source.Count];
            for (var i = 0; i < source.Count; i++)
            {
                this.fixedEvents[i] = source[i] ?? throw new ArgumentException($"Event {i} is null.", nameof(fixedEvents));
                if (seasons != null && seasons.IsSeasonId(source[i].Id))
                {
                    throw new ArgumentException($"Event {source[i].Id} uses the season prefix {seasons.IdPrefix}.", nameof(fixedEvents));
                }

                for (var j = 0; j < i; j++)
                {
                    if (string.Equals(this.fixedEvents[j].Id, source[i].Id, StringComparison.Ordinal))
                    {
                        throw new ArgumentException($"Event {source[i].Id} is listed twice.", nameof(fixedEvents));
                    }
                }
            }

            Seasons = seasons;
        }

        /// <summary>A catalog of exactly <paramref name="events"/>, whatever the time (tests and fixed setups).</summary>
        public static EventCatalog Fixed(IReadOnlyList<EventDef> events) => new EventCatalog(events, null);

        /// <summary>The definitions that never change with the time, in order.</summary>
        public IReadOnlyList<EventDef> FixedEvents => fixedEvents;

        /// <summary>The Pixel Pass seasons, or null.</summary>
        public PixelPassSeasons Seasons { get; }

        /// <summary>Every definition at <paramref name="nowUtc"/>: the fixed ones, then the season running then (if any).</summary>
        public IReadOnlyList<EventDef> Current(DateTime nowUtc)
        {
            var list = new List<EventDef>(fixedEvents);
            var season = Seasons?.DefinitionAt(nowUtc);
            if (season != null)
            {
                list.Add(season);
            }

            return list;
        }
    }
}
