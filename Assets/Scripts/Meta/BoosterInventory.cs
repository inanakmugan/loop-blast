using System;
using System.Collections.Generic;

namespace LoopBlast.Meta
{
    /// <summary>
    /// Booster counts that persist across levels (MECHANICS 9), plus which intro
    /// grants were already handed out. Immutable; changes return a new inventory.
    /// Replaces the development counts of D34 once Runtime switches over.
    /// </summary>
    public sealed class BoosterInventory
    {
        private readonly int[] counts;
        private readonly bool[] introClaimed;

        /// <summary>Creates an inventory from per-booster counts and intro flags (both <see cref="BoosterIds.Count"/> long).</summary>
        public BoosterInventory(IReadOnlyList<int> counts, IReadOnlyList<bool> introClaimed)
        {
            if (counts == null || counts.Count != BoosterIds.Count)
            {
                throw new ArgumentException($"Expected {BoosterIds.Count} counts.", nameof(counts));
            }

            if (introClaimed == null || introClaimed.Count != BoosterIds.Count)
            {
                throw new ArgumentException($"Expected {BoosterIds.Count} intro flags.", nameof(introClaimed));
            }

            this.counts = new int[BoosterIds.Count];
            this.introClaimed = new bool[BoosterIds.Count];
            for (var i = 0; i < BoosterIds.Count; i++)
            {
                if (counts[i] < 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(counts), counts[i], $"Count of {(BoosterId)i} cannot be negative.");
                }

                this.counts[i] = counts[i];
                this.introClaimed[i] = introClaimed[i];
            }
        }

        /// <summary>A new player's inventory: nothing, no intro claimed.</summary>
        public static BoosterInventory Empty() => new BoosterInventory(new int[BoosterIds.Count], new bool[BoosterIds.Count]);

        /// <summary>Counts indexed by <see cref="BoosterId"/>.</summary>
        public IReadOnlyList<int> Counts => counts;

        /// <summary>Intro-grant flags indexed by <see cref="BoosterId"/>.</summary>
        public IReadOnlyList<bool> IntroClaimed => introClaimed;

        /// <summary>How many of <paramref name="id"/> the player holds.</summary>
        public int Count(BoosterId id) => counts[(int)id];

        /// <summary>Whether the intro grant of <paramref name="id"/> was handed out.</summary>
        public bool IsIntroClaimed(BoosterId id) => introClaimed[(int)id];

        /// <summary>Whether <paramref name="id"/> is on the bar at <paramref name="currentLevel"/> (otherwise it shows "Lv N").</summary>
        public static bool IsUnlocked(BoosterId id, UnlockSchedule schedule, int currentLevel) =>
            schedule.IsUnlocked(BoosterIds.FeatureOf(id), currentLevel);

        /// <summary>Adds boosters (rewards, purchases); throws on a negative amount.</summary>
        public BoosterInventory Add(BoosterId id, int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "Amount cannot be negative.");
            }

            if (amount == 0)
            {
                return this;
            }

            var next = (int[])counts.Clone();
            next[(int)id] = checked(next[(int)id] + amount);
            return new BoosterInventory(next, introClaimed);
        }

        /// <summary>Spends one booster when held; false and unchanged at 0.</summary>
        public bool TryUse(BoosterId id, out BoosterInventory result)
        {
            if (counts[(int)id] == 0)
            {
                result = this;
                return false;
            }

            var next = (int[])counts.Clone();
            next[(int)id]--;
            result = new BoosterInventory(next, introClaimed);
            return true;
        }

        /// <summary>
        /// Buys one pack (<see cref="MetaConfig.BoosterPackSize"/> for
        /// <see cref="MetaConfig.BoosterPackPrice"/>). Fails, changing nothing, while
        /// the booster is locked or the wallet is short (the coin-pack card, D25).
        /// </summary>
        public bool TryBuyPack(BoosterId id, MetaConfig config, UnlockSchedule schedule, int currentLevel,
            Wallet wallet, out BoosterInventory result, out Wallet walletAfter)
        {
            if (!IsUnlocked(id, schedule, currentLevel) || !wallet.TrySpend(config.BoosterPackPrice, out walletAfter))
            {
                result = this;
                walletAfter = wallet;
                return false;
            }

            result = Add(id, config.BoosterPackSize);
            return true;
        }

        /// <summary>
        /// Hands out the intro grant ("Claim!") of every booster unlocked at
        /// <paramref name="currentLevel"/> whose grant is still unclaimed, in bar order.
        /// </summary>
        public BoosterInventory ClaimIntroGrants(MetaConfig config, UnlockSchedule schedule, int currentLevel,
            out IReadOnlyList<BoosterId> granted)
        {
            var list = new List<BoosterId>();
            var nextCounts = (int[])counts.Clone();
            var nextClaimed = (bool[])introClaimed.Clone();
            for (var i = 0; i < BoosterIds.Count; i++)
            {
                var id = (BoosterId)i;
                if (nextClaimed[i] || !IsUnlocked(id, schedule, currentLevel))
                {
                    continue;
                }

                nextClaimed[i] = true;
                nextCounts[i] = checked(nextCounts[i] + config.BoosterIntroGrant);
                list.Add(id);
            }

            granted = list;
            return list.Count == 0 ? this : new BoosterInventory(nextCounts, nextClaimed);
        }
    }
}
