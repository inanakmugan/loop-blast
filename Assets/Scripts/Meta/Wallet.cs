using System;

namespace LoopBlast.Meta
{
    /// <summary>
    /// The player's coins. Immutable: every change returns a new wallet, so a
    /// failed purchase can never leave a half-spent balance.
    /// </summary>
    public sealed class Wallet
    {
        /// <summary>Creates a wallet; throws on a negative balance.</summary>
        public Wallet(int coins)
        {
            if (coins < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(coins), coins, "Coins cannot be negative.");
            }

            Coins = coins;
        }

        /// <summary>A new player's wallet.</summary>
        public static Wallet Starting(MetaConfig config) => new Wallet(config.StartingCoins);

        /// <summary>Current balance.</summary>
        public int Coins { get; }

        /// <summary>True when the balance covers <paramref name="price"/>.</summary>
        public bool CanAfford(int price) => price >= 0 && Coins >= price;

        /// <summary>Adds coins; throws on a negative amount (a programming error, not player input).</summary>
        public Wallet Credit(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "Credit cannot be negative.");
            }

            return amount == 0 ? this : new Wallet(checked(Coins + amount));
        }

        /// <summary>
        /// Spends <paramref name="price"/> when affordable. Returns false and leaves
        /// <paramref name="result"/> equal to this wallet otherwise.
        /// </summary>
        public bool TrySpend(int price, out Wallet result)
        {
            if (!CanAfford(price))
            {
                result = this;
                return false;
            }

            result = price == 0 ? this : new Wallet(Coins - price);
            return true;
        }
    }
}
