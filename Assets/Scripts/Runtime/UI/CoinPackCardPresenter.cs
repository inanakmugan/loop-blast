using System;
using System.Collections.Generic;
using System.Globalization;
using LoopBlast.Meta;
using LoopBlast.Platform;

namespace LoopBlast.UI
{
    /// <summary>One demo coin pack as a button shows it (shop and coin-pack card).</summary>
    public readonly struct CoinOffer
    {
        /// <summary>Creates an offer.</summary>
        public CoinOffer(int index, CoinPack pack, bool isEnabled)
        {
            Index = index;
            Pack = pack;
            IsEnabled = isEnabled;
        }

        /// <summary>The pack's index in MetaConfig.CoinPacks.</summary>
        public int Index { get; }

        /// <summary>The pack.</summary>
        public CoinPack Pack { get; }

        /// <summary>False when the pack would pass MetaConfig.MaxCoins.</summary>
        public bool IsEnabled { get; }

        /// <summary>The amount with thousands separators ("5,000").</summary>
        public string AmountText => Amount(Pack.Amount);

        /// <summary>"Popular", "Best" or empty.</summary>
        public string RibbonText => RibbonLabel(Pack.Ribbon);

        /// <summary>Coins written for a label ("1,900"), invariant culture.</summary>
        public static string Amount(int coins) => coins.ToString("N0", CultureInfo.InvariantCulture);

        /// <summary>The balance line of a dialog that spends coins (D66).</summary>
        public static string BalanceText(int coins) => string.Format(CultureInfo.InvariantCulture, BalanceFormat, Amount(coins));

        /// <summary>Format of the balance line; {0} is the coin count.</summary>
        public const string BalanceFormat = "You have {0}";

        /// <summary>The "Popular" ribbon.</summary>
        public const string PopularText = "Popular";

        /// <summary>The "Best" ribbon.</summary>
        public const string BestText = "Best";

        /// <summary>The label of <paramref name="ribbon"/>.</summary>
        public static string RibbonLabel(CoinPackRibbon ribbon)
        {
            switch (ribbon)
            {
                case CoinPackRibbon.Popular:
                    return PopularText;
                case CoinPackRibbon.Best:
                    return BestText;
                default:
                    return string.Empty;
            }
        }

        /// <summary>Offers for <paramref name="indices"/> of the session's packs, enabled while they fit the wallet cap.</summary>
        internal static CoinOffer[] For(MetaSession session, IReadOnlyList<int> indices)
        {
            var packs = session.Config.CoinPacks;
            var offers = new CoinOffer[indices.Count];
            for (var i = 0; i < offers.Length; i++)
            {
                var pack = packs[indices[i]];
                offers[i] = new CoinOffer(indices[i], pack, session.CanCredit(pack.Amount));
            }

            return offers;
        }
    }

    /// <summary>
    /// The single "not enough coins" card (D25, D66): the missing amount and the
    /// smallest demo pack that covers it plus the next larger one (only the
    /// largest when none covers it, or when the covering one is the largest).
    /// Buying credits the coins; the dialog that opened the card stays open and
    /// the player taps the original purchase again. Closing changes nothing.
    /// </summary>
    public sealed class CoinPackCardPresenter
    {
        /// <summary>Title.</summary>
        public const string Title = "Not enough coins";

        /// <summary>The missing line; {0} is the amount.</summary>
        public const string MissingFormat = "You need {0} more";

        /// <summary>Under the packs (D66).</summary>
        public const string DemoLabel = ShopPresenter.DemoLabel;

        /// <summary>The most packs the card offers (<see cref="Choose"/>: the covering pack and the next one); the view has a row for each.</summary>
        public const int MaxOffers = 2;

        private readonly MetaSession session;
        private readonly int[] choice;

        /// <summary>Creates the card for <paramref name="missingCoins"/> (at least 1).</summary>
        public CoinPackCardPresenter(MetaSession session, int missingCoins)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            MissingCoins = Math.Max(1, missingCoins);
            choice = Choose(session.Config.CoinPacks, MissingCoins);
        }

        /// <summary>The coins the opener's purchase lacked when the card opened.</summary>
        public int MissingCoins { get; }

        /// <summary>The missing line.</summary>
        public string MissingText => string.Format(CultureInfo.InvariantCulture, MissingFormat, CoinOffer.Amount(MissingCoins));

        /// <summary>The packs shown, smallest first (one or two).</summary>
        public IReadOnlyList<CoinOffer> Offers() => CoinOffer.For(session, choice);

        /// <summary>
        /// Buys the shown offer at <paramref name="offer"/> (0 or 1): credits its coins. Returns the coins credited;
        /// 0 (nothing changed) when it is out of range or disabled. The caller closes the card.
        /// </summary>
        public int Buy(int offer)
        {
            if (offer < 0 || offer >= choice.Length)
            {
                return 0;
            }

            var pack = session.Config.CoinPacks[choice[offer]];
            return session.CanCredit(pack.Amount) ? session.CreditCoins(pack.Amount) : 0;
        }

        /// <summary>
        /// Indices into <paramref name="packs"/> (ascending) for <paramref name="missingCoins"/>: the smallest pack
        /// holding at least that many and the next one; only the last when it is the covering one or none covers.
        /// </summary>
        public static int[] Choose(IReadOnlyList<CoinPack> packs, int missingCoins)
        {
            if (packs == null || packs.Count == 0)
            {
                throw new ArgumentException("No coin packs.", nameof(packs));
            }

            var last = packs.Count - 1;
            for (var i = 0; i < packs.Count; i++)
            {
                if (packs[i].Amount >= missingCoins)
                {
                    return i == last ? new[] { last } : new[] { i, i + 1 };
                }
            }

            return new[] { last };
        }
    }

    /// <summary>
    /// The demo coin shop (D24, D66), opened from the "+" next to the map's
    /// coins: every MetaConfig pack with its tag and the demo note; a tap
    /// credits the coins at once (the view flies a coin burst). A pack that
    /// would pass MetaConfig.MaxCoins is disabled. Module 42 (D76): the packs
    /// show made-up store prices (the view's), so the note says they are for
    /// demo only; nothing is charged.
    /// </summary>
    public sealed class ShopPresenter
    {
        /// <summary>Title.</summary>
        public const string Title = "Shop";

        /// <summary>The note that marks the shop's prices as a demo (D66, D76).</summary>
        public const string DemoLabel = "Prices are for demo only. Purchases are free.";

        private readonly MetaSession session;
        private readonly int[] all;

        /// <summary>Creates the shop over <paramref name="session"/>.</summary>
        public ShopPresenter(MetaSession session)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            all = new int[session.Config.CoinPacks.Count];
            for (var i = 0; i < all.Length; i++)
            {
                all[i] = i;
            }
        }

        /// <summary>Coins in the wallet.</summary>
        public int Coins => session.State.Wallet.Coins;

        /// <summary>Every pack, smallest first.</summary>
        public IReadOnlyList<CoinOffer> Offers() => CoinOffer.For(session, all);

        /// <summary>Credits pack <paramref name="index"/>; returns the coins credited, 0 when out of range or disabled.</summary>
        public int Buy(int index)
        {
            if (index < 0 || index >= all.Length)
            {
                return 0;
            }

            var pack = session.Config.CoinPacks[index];
            return session.CanCredit(pack.Amount) ? session.CreditCoins(pack.Amount) : 0;
        }
    }
}
