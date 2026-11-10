using System;
using System.Collections.Generic;
using System.Globalization;
using LoopBlast.Meta;
using LoopBlast.Platform;

namespace LoopBlast.UI
{
    /// <summary>How a booster button of the level strip shows.</summary>
    public enum BoosterButtonState
    {
        /// <summary>Usable: the count shows.</summary>
        Available,

        /// <summary>None left: a green "+" opens Booster purchase (D65).</summary>
        Empty,

        /// <summary>Not unlocked yet: "Lv N", a tap does nothing.</summary>
        Locked
    }

    /// <summary>What one booster button shows.</summary>
    public readonly struct BoosterButton
    {
        /// <summary>Creates a button model.</summary>
        public BoosterButton(BoosterId id, int count, BoosterButtonState state, int unlockLevel)
        {
            Id = id;
            Count = count;
            State = state;
            UnlockLevel = unlockLevel;
        }

        /// <summary>The booster.</summary>
        public BoosterId Id { get; }

        /// <summary>Uses that can be sent now.</summary>
        public int Count { get; }

        /// <summary>Available, Empty or Locked.</summary>
        public BoosterButtonState State { get; }

        /// <summary>The level the booster unlocks at (UnlockSchedule).</summary>
        public int UnlockLevel { get; }

        /// <summary>"Lv N" while locked, else empty.</summary>
        public string LockText =>
            State == BoosterButtonState.Locked
                ? string.Format(CultureInfo.InvariantCulture, BoosterStripPresenter.LockFormat, UnlockLevel)
                : string.Empty;
    }

    /// <summary>
    /// The level's booster strip (Module 32): counts from the saved
    /// BoosterInventory, "Lv N" on boosters UnlockSchedule has not unlocked at
    /// the current level, a green "+" at 0. A use is taken from the inventory
    /// only after the simulation accepted it (<see cref="Spend"/> is called on
    /// the accepting event). The development mode (D34, the Dev boosters toggle
    /// and every run without the map) uses fixed counts, ignores unlocks, never
    /// offers "+" and never touches the save.
    /// </summary>
    public sealed class BoosterStripPresenter
    {
        /// <summary>The locked label; {0} is the unlock level.</summary>
        public const string LockFormat = "Lv {0}";

        private readonly MetaSession session;
        private readonly int[] devCounts;

        private BoosterStripPresenter(MetaSession session, int[] devCounts)
        {
            this.session = session;
            this.devCounts = devCounts;
        }

        /// <summary>The strip over the saved inventory of <paramref name="session"/>.</summary>
        public static BoosterStripPresenter Inventory(MetaSession session) =>
            new BoosterStripPresenter(session ?? throw new ArgumentNullException(nameof(session)), null);

        /// <summary>The development strip: <paramref name="counts"/> (in BoosterId order) at every start, no unlocks.</summary>
        public static BoosterStripPresenter Dev(IReadOnlyList<int> counts)
        {
            if (counts == null || counts.Count != BoosterIds.Count)
            {
                throw new ArgumentException($"Expected {BoosterIds.Count} counts.", nameof(counts));
            }

            var copy = new int[BoosterIds.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = Math.Max(0, counts[i]);
            }

            return new BoosterStripPresenter(null, copy);
        }

        /// <summary>Whether this is the development strip.</summary>
        public bool IsDev => devCounts != null;

        /// <summary>The count a level start or restart begins with: the inventory now, or the development count.</summary>
        public int StartCount(BoosterId id) => IsDev ? devCounts[(int)id] : session.State.Boosters.Count(id);

        /// <summary>Whether <paramref name="id"/> can be used at all in this level (always in development).</summary>
        public bool IsUnlocked(BoosterId id) => IsDev || BoosterInventory.IsUnlocked(id, session.Schedule, session.CurrentLevel);

        /// <summary>The button of <paramref name="id"/> with <paramref name="available"/> uses left that are not in flight.</summary>
        public BoosterButton Button(BoosterId id, int available)
        {
            var unlockLevel = IsDev ? 0 : session.Schedule.LevelOf(BoosterIds.FeatureOf(id));
            BoosterButtonState state;
            if (!IsUnlocked(id))
            {
                state = BoosterButtonState.Locked;
            }
            else if (!IsDev && available <= 0)
            {
                state = BoosterButtonState.Empty;
            }
            else
            {
                state = BoosterButtonState.Available;
            }

            return new BoosterButton(id, Math.Max(0, available), state, unlockLevel);
        }

        /// <summary>
        /// The simulation accepted a use of <paramref name="id"/>: one is taken from the inventory (nothing in
        /// development). False when nothing was taken.
        /// </summary>
        public bool Spend(BoosterId id) => !IsDev && session.TryUseBooster(id);
    }

    /// <summary>What a Booster purchase tap led to.</summary>
    public enum PurchaseOutcome
    {
        /// <summary>Nothing changed (locked).</summary>
        None,

        /// <summary>A pack was bought: the booster count rose.</summary>
        Bought,

        /// <summary>Too few coins: open the coin-pack card for <see cref="BoosterPurchasePresenter.MissingCoins"/>.</summary>
        NeedsCoins
    }

    /// <summary>
    /// The Booster purchase dialog (Module 32), opened from the green "+" of a
    /// booster at 0 (D65): icon, name, one line, "x3" and the MetaConfig price,
    /// the coin balance. With too few coins the coin-pack card opens (D25).
    /// </summary>
    public sealed class BoosterPurchasePresenter
    {
        /// <summary>The pack size label; {0} is MetaConfig.BoosterPackSize.</summary>
        public const string PackFormat = "x{0}";

        private readonly MetaSession session;

        /// <summary>Creates the dialog's logic for <paramref name="id"/>.</summary>
        public BoosterPurchasePresenter(MetaSession session, BoosterId id)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            Id = id;
        }

        /// <summary>The booster on offer.</summary>
        public BoosterId Id { get; }

        /// <summary>Its name.</summary>
        public string Name => NameOf(Id);

        /// <summary>One line on what it does.</summary>
        public string Description => DescriptionOf(Id);

        /// <summary>"x3".</summary>
        public string PackText => string.Format(CultureInfo.InvariantCulture, PackFormat, session.Config.BoosterPackSize);

        /// <summary>Coins one pack costs.</summary>
        public int Price => session.Config.BoosterPackPrice;

        /// <summary>The price button's label ("1,900").</summary>
        public string PriceText => CoinOffer.Amount(Price);

        /// <summary>Coins in the wallet.</summary>
        public int Coins => session.State.Wallet.Coins;

        /// <summary>The balance line.</summary>
        public string CoinsText => CoinOffer.BalanceText(Coins);

        /// <summary>Coins the pack still lacks (0 when affordable).</summary>
        public int MissingCoins => Math.Max(0, Price - Coins);

        /// <summary>The coin-pack card for what the pack lacks now (after <see cref="PurchaseOutcome.NeedsCoins"/>).</summary>
        public CoinPackCardPresenter CoinPackCard() => new CoinPackCardPresenter(session, MissingCoins);

        /// <summary>The price button: buys a pack, or asks for the coin-pack card when coins are short.</summary>
        public PurchaseOutcome TapBuy()
        {
            if (!BoosterInventory.IsUnlocked(Id, session.Schedule, session.CurrentLevel))
            {
                return PurchaseOutcome.None;
            }

            if (MissingCoins > 0)
            {
                return PurchaseOutcome.NeedsCoins;
            }

            return session.TryBuyBooster(Id) ? PurchaseOutcome.Bought : PurchaseOutcome.None;
        }

        /// <summary>The booster's name (STRINGS booster_* tone).</summary>
        public static string NameOf(BoosterId id)
        {
            switch (id)
            {
                case BoosterId.AddTray:
                    return "Add Tray";
                case BoosterId.Hand:
                    return "Hand";
                case BoosterId.Shuffle:
                    return "Shuffle";
                default:
                    return "Super Shooter";
            }
        }

        /// <summary>One line on what the booster does.</summary>
        public static string DescriptionOf(BoosterId id)
        {
            switch (id)
            {
                case BoosterId.AddTray:
                    return "One more tray on the belt!";
                case BoosterId.Hand:
                    return "Pick any Bot in the queue.";
                case BoosterId.Shuffle:
                    return "Mix up the Bots in the queue!";
                default:
                    return "Pick a colour and clear it all!";
            }
        }
    }
}
