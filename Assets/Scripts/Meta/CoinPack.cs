using System;

namespace LoopBlast.Meta
{
    /// <summary>The ribbon a demo shop pack wears (D66).</summary>
    public enum CoinPackRibbon
    {
        /// <summary>No ribbon.</summary>
        None = 0,

        /// <summary>"Popular".</summary>
        Popular = 1,

        /// <summary>"Best".</summary>
        Best = 2
    }

    /// <summary>
    /// One pack of the representative coin shop (D24, D66): tapping it credits
    /// <see cref="Amount"/> coins, no payment. The same packs feed the
    /// coin-pack card (D25). Immutable.
    /// </summary>
    public readonly struct CoinPack : IEquatable<CoinPack>
    {
        /// <summary>Creates a pack; throws when the amount is not positive.</summary>
        public CoinPack(int amount, CoinPackRibbon ribbon)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "A coin pack must hold at least one coin.");
            }

            Amount = amount;
            Ribbon = ribbon;
        }

        /// <summary>Coins credited by one tap.</summary>
        public int Amount { get; }

        /// <summary>The ribbon shown on the pack.</summary>
        public CoinPackRibbon Ribbon { get; }

        /// <inheritdoc />
        public bool Equals(CoinPack other) => Amount == other.Amount && Ribbon == other.Ribbon;

        /// <inheritdoc />
        public override bool Equals(object obj) => obj is CoinPack other && Equals(other);

        /// <inheritdoc />
        public override int GetHashCode() => Amount * 31 + (int)Ribbon;
    }
}
