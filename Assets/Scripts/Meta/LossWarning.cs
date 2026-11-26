using System;
using System.Collections.Generic;

namespace LoopBlast.Meta
{
    /// <summary>One thing a give-up, restart or declined continue would cost.</summary>
    public readonly struct LossItem
    {
        /// <summary>Creates an item. For a heart, the event fields are null and the points are hearts.</summary>
        public LossItem(bool isHeart, string eventId, EventKind eventKind, int before, int after)
        {
            IsHeart = isHeart;
            EventId = eventId;
            EventKind = eventKind;
            Before = before;
            After = after;
        }

        /// <summary>True for the heart line; false for an event line.</summary>
        public bool IsHeart { get; }

        /// <summary>The event that loses progress, or null for the heart.</summary>
        public string EventId { get; }

        /// <summary>The event's kind (meaningless for the heart).</summary>
        public EventKind EventKind { get; }

        /// <summary>Hearts or points now.</summary>
        public int Before { get; }

        /// <summary>Hearts or points after the loss.</summary>
        public int After { get; }
    }

    /// <summary>
    /// The single loss dialog of D24: everything the player would lose, listed
    /// once, instead of one dialog per event. Built from the current state; holds
    /// no state itself. Pixel Pass keeps its stars on a loss, so it only appears
    /// when its rule says otherwise.
    /// </summary>
    public sealed class LossWarning
    {
        private readonly LossItem[] items;

        private LossWarning(LossItem[] items)
        {
            this.items = items;
        }

        /// <summary>The lines, heart first, then events in the order given.</summary>
        public IReadOnlyList<LossItem> Items => items;

        /// <summary>True when the loss costs nothing (unlimited hearts and no event at risk).</summary>
        public bool IsEmpty => items.Length == 0;

        /// <summary>
        /// Builds the warning. <paramref name="events"/> are the events that count
        /// for this player (unlocked); progress missing for an event means nothing to lose.
        /// </summary>
        public static LossWarning Build(MetaConfig config, Hearts hearts, DateTime nowUtc,
            IReadOnlyList<EventDef> events, IReadOnlyList<EventProgress> progress)
        {
            var list = new List<LossItem>();
            if (!hearts.IsUnlimited(nowUtc))
            {
                var count = hearts.CountAt(config, nowUtc);
                if (count > 0)
                {
                    list.Add(new LossItem(true, null, default, count, count - 1));
                }
            }

            if (events != null)
            {
                foreach (var def in events)
                {
                    var state = Find(progress, def.Id);
                    if (state == null)
                    {
                        continue;
                    }

                    var after = state.PointsAfterLoss(def, nowUtc);
                    if (after < state.Points)
                    {
                        list.Add(new LossItem(false, def.Id, def.Kind, state.Points, after));
                    }
                }
            }

            return new LossWarning(list.ToArray());
        }

        private static EventProgress Find(IReadOnlyList<EventProgress> progress, string id)
        {
            if (progress == null)
            {
                return null;
            }

            foreach (var state in progress)
            {
                if (string.Equals(state.EventId, id, StringComparison.Ordinal))
                {
                    return state;
                }
            }

            return null;
        }
    }
}
