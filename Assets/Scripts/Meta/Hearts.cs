using System;

namespace LoopBlast.Meta
{
    /// <summary>
    /// Hearts with time-based regeneration and unlimited periods (MECHANICS 10).
    /// Immutable and clock-free: every rule takes the current UTC time, which the
    /// Platform session reads from IClock. Regeneration is computed lazily from an
    /// anchor, so any gap (minutes or weeks) settles in one step.
    /// </summary>
    public sealed class Hearts
    {
        /// <summary>
        /// Creates a state. <paramref name="regenAnchorUtc"/> is when the heart now
        /// regenerating started counting; ignored while full.
        /// </summary>
        public Hearts(int count, DateTime regenAnchorUtc, DateTime unlimitedUntilUtc)
        {
            if (count < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count), count, "Hearts cannot be negative.");
            }

            Count = count;
            RegenAnchorUtc = regenAnchorUtc;
            UnlimitedUntilUtc = unlimitedUntilUtc;
        }

        /// <summary>A new player's hearts: full, no unlimited period.</summary>
        public static Hearts Full(MetaConfig config, DateTime nowUtc) => new Hearts(config.MaxHearts, nowUtc, DateTime.MinValue);

        /// <summary>Stored count; call <see cref="Settle"/> first to include regeneration.</summary>
        public int Count { get; }

        /// <summary>Start of the current regeneration interval.</summary>
        public DateTime RegenAnchorUtc { get; }

        /// <summary>Unlimited hearts last until this time (exclusive).</summary>
        public DateTime UnlimitedUntilUtc { get; }

        /// <summary>True while an unlimited period is running.</summary>
        public bool IsUnlimited(DateTime nowUtc) => nowUtc < UnlimitedUntilUtc;

        /// <summary>
        /// Applies regeneration up to <paramref name="nowUtc"/>. A clock that moved
        /// backwards restarts the interval at now and grants nothing.
        /// </summary>
        public Hearts Settle(MetaConfig config, DateTime nowUtc)
        {
            if (Count >= config.MaxHearts)
            {
                return RegenAnchorUtc == nowUtc ? this : new Hearts(Count, nowUtc, UnlimitedUntilUtc);
            }

            if (nowUtc < RegenAnchorUtc)
            {
                return new Hearts(Count, nowUtc, UnlimitedUntilUtc);
            }

            var gained = (nowUtc - RegenAnchorUtc).Ticks / config.HeartRegenInterval.Ticks;
            if (gained == 0)
            {
                return this;
            }

            var missing = config.MaxHearts - Count;
            if (gained >= missing)
            {
                return new Hearts(config.MaxHearts, nowUtc, UnlimitedUntilUtc);
            }

            var anchor = RegenAnchorUtc + TimeSpan.FromTicks(gained * config.HeartRegenInterval.Ticks);
            return new Hearts(Count + (int)gained, anchor, UnlimitedUntilUtc);
        }

        /// <summary>Hearts available now, regeneration included.</summary>
        public int CountAt(MetaConfig config, DateTime nowUtc) => Settle(config, nowUtc).Count;

        /// <summary>True when a level can be started: unlimited, or at least one heart.</summary>
        public bool CanPlay(MetaConfig config, DateTime nowUtc) => IsUnlimited(nowUtc) || CountAt(config, nowUtc) > 0;

        /// <summary>When the next heart arrives, or null when full.</summary>
        public DateTime? NextHeartAtUtc(MetaConfig config, DateTime nowUtc)
        {
            var settled = Settle(config, nowUtc);
            if (settled.Count >= config.MaxHearts)
            {
                return null;
            }

            return settled.RegenAnchorUtc + config.HeartRegenInterval;
        }

        /// <summary>
        /// Takes one heart for a loss or give-up. Nothing is taken while unlimited
        /// hearts run, or when none is left. Losing from full starts the timer now.
        /// </summary>
        public Hearts Lose(MetaConfig config, DateTime nowUtc)
        {
            var settled = Settle(config, nowUtc);
            if (IsUnlimited(nowUtc) || settled.Count == 0)
            {
                return settled;
            }

            return new Hearts(settled.Count - 1, settled.RegenAnchorUtc, UnlimitedUntilUtc);
        }

        /// <summary>Adds one heart (rewarded ad), capped at the max.</summary>
        public Hearts AddOne(MetaConfig config, DateTime nowUtc)
        {
            var settled = Settle(config, nowUtc);
            if (settled.Count >= config.MaxHearts)
            {
                return settled;
            }

            var count = settled.Count + 1;
            var anchor = count >= config.MaxHearts ? nowUtc : settled.RegenAnchorUtc;
            return new Hearts(count, anchor, UnlimitedUntilUtc);
        }

        /// <summary>
        /// Refills to the max for <see cref="MetaConfig.HeartRefillPrice"/>. Fails,
        /// changing nothing, when already full or the wallet is short.
        /// </summary>
        public bool TryRefill(MetaConfig config, DateTime nowUtc, Wallet wallet, out Hearts hearts, out Wallet walletAfter)
        {
            var settled = Settle(config, nowUtc);
            if (settled.Count >= config.MaxHearts || !wallet.TrySpend(config.HeartRefillPrice, out walletAfter))
            {
                hearts = this;
                walletAfter = wallet;
                return false;
            }

            hearts = new Hearts(config.MaxHearts, nowUtc, UnlimitedUntilUtc);
            return true;
        }

        /// <summary>
        /// Extends the unlimited period by <paramref name="duration"/>: from its
        /// current end when one is running, from now otherwise.
        /// </summary>
        public Hearts GrantUnlimited(DateTime nowUtc, TimeSpan duration)
        {
            if (duration <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(duration), duration, "Duration must be positive.");
            }

            var start = UnlimitedUntilUtc > nowUtc ? UnlimitedUntilUtc : nowUtc;
            return new Hearts(Count, RegenAnchorUtc, start + duration);
        }
    }
}
