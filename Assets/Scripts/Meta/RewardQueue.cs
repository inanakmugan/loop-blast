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
