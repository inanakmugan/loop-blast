using System.Collections.Generic;

namespace LoopBlast.Meta
{
    /// <summary>
    /// Rewards waiting to be shown, in the order earned (D24: shown where earned,
    /// several in sequence). Presentation only: rewards are applied to the
    /// player's state when earned, so a closed app never loses one. Immutable.
    /// </summary>
    public sealed class RewardQueue
    {
        private readonly RewardGrant[] items;

        /// <summary>Creates a queue holding <paramref name="items"/> in order.</summary>
        public RewardQueue(IReadOnlyList<RewardGrant> items)
        {
            var source = items ?? new RewardGrant[0];
            this.items = new RewardGrant[source.Count];
            for (var i = 0; i < source.Count; i++)
            {
                this.items[i] = source[i];
            }
        }

        /// <summary>An empty queue.</summary>
        public static readonly RewardQueue Empty = new RewardQueue(new RewardGrant[0]);

        /// <summary>Waiting grants, oldest first.</summary>
        public IReadOnlyList<RewardGrant> Items => items;

        /// <summary>Number waiting.</summary>
        public int Count => items.Length;

        /// <summary>True when nothing waits.</summary>
        public bool IsEmpty => items.Length == 0;

        /// <summary>Appends grants after the ones already waiting.</summary>
        public RewardQueue Enqueue(IReadOnlyList<RewardGrant> grants)
        {
            if (grants == null || grants.Count == 0)
            {
                return this;
            }

            var next = new RewardGrant[items.Length + grants.Count];
            items.CopyTo(next, 0);
            for (var i = 0; i < grants.Count; i++)
            {
                next[items.Length + i] = grants[i];
            }

            return new RewardQueue(next);
        }

        /// <summary>
        /// Takes the newest grant from <paramref name="source"/> and keeps every other
        /// grant in order (D67: the win screen takes its own LevelWin entry and leaves
        /// the BoosterIntro entries for their intro card). False and unchanged when
        /// none from that source waits.
        /// </summary>
        public bool TryTakeLast(RewardSource source, out RewardGrant grant, out RewardQueue rest) =>
            TryTakeLastWhere(source, null, out grant, out rest);

        /// <summary>
        /// Takes the newest booster grant from <paramref name="source"/> for <paramref name="booster"/> and keeps
        /// every other grant in order (Module 35: a booster intro card consumes exactly its own BoosterIntro entry).
        /// False and unchanged when none waits.
        /// </summary>
        public bool TryTakeLast(RewardSource source, BoosterId booster, out RewardGrant grant, out RewardQueue rest) =>
            TryTakeLastWhere(source, booster, out grant, out rest);

        /// <summary>
        /// Takes every grant from <paramref name="source"/> in queue order and keeps every other grant in order
        /// (Module 37: the win screen and the Pixel Pass unlock take the event tier rewards they show). Returns the
        /// taken grants, empty and unchanged when none waits.
        /// </summary>
        public IReadOnlyList<RewardGrant> TakeAll(RewardSource source, out RewardQueue rest) =>
            TakeAll(source, source, out rest);

        /// <summary>
        /// Takes every grant from <paramref name="first"/> or <paramref name="second"/> in queue order and keeps every
        /// other grant in order (the win screen takes the free and the paid event tier rewards, interleaved as earned).
        /// </summary>
        public IReadOnlyList<RewardGrant> TakeAll(RewardSource first, RewardSource second, out RewardQueue rest)
        {
            var taken = new List<RewardGrant>();
            var kept = new List<RewardGrant>(items.Length);
            foreach (var item in items)
            {
                (item.Source == first || item.Source == second ? taken : kept).Add(item);
            }

            rest = taken.Count == 0 ? this : new RewardQueue(kept);
            return taken;
        }

        private bool TryTakeLastWhere(RewardSource source, BoosterId? booster, out RewardGrant grant, out RewardQueue rest)
        {
            for (var i = items.Length - 1; i >= 0; i--)
            {
                if (items[i].Source != source)
                {
                    continue;
                }

                if (booster.HasValue && (items[i].Reward.Kind != RewardKind.Booster || items[i].Reward.Booster != booster.Value))
                {
                    continue;
                }

                grant = items[i];
                var next = new RewardGrant[items.Length - 1];
                System.Array.Copy(items, 0, next, 0, i);
                System.Array.Copy(items, i + 1, next, i, items.Length - i - 1);
                rest = new RewardQueue(next);
                return true;
            }

            grant = default;
            rest = this;
            return false;
        }

        /// <summary>Takes the oldest grant; false and unchanged when empty.</summary>
        public bool TryDequeue(out RewardGrant grant, out RewardQueue rest)
        {
            if (items.Length == 0)
            {
                grant = default;
                rest = this;
                return false;
            }

            grant = items[0];
            var next = new RewardGrant[items.Length - 1];
            System.Array.Copy(items, 1, next, 0, next.Length);
            rest = new RewardQueue(next);
            return true;
        }
    }
}
