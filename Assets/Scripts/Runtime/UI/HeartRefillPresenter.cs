using System;
using System.Globalization;
using LoopBlast.Platform;

namespace LoopBlast.UI
{
    /// <summary>What the Heart refill dialog shows.</summary>
    public readonly struct HeartRefillModel
    {
        /// <summary>Creates a model.</summary>
        public HeartRefillModel(HeartStatus hearts, bool isAdEnabled, bool isAdBusy, bool isRefillEnabled, int refillPrice, int coins)
        {
            Hearts = hearts;
            IsAdEnabled = isAdEnabled;
            IsAdBusy = isAdBusy;
            IsRefillEnabled = isRefillEnabled;
            RefillPrice = refillPrice;
            Coins = coins;
        }

        /// <summary>Count and "MAX" or countdown.</summary>
        public HeartStatus Hearts { get; }

        /// <summary>The "+1" ad button can be pressed.</summary>
        public bool IsAdEnabled { get; }

        /// <summary>The representative ad is "playing".</summary>
        public bool IsAdBusy { get; }

        /// <summary>The Refill button can be pressed (also when coins are short: it then opens the coin-pack card).</summary>
        public bool IsRefillEnabled { get; }

        /// <summary>Coins a full refill costs (MetaConfig).</summary>
        public int RefillPrice { get; }

        /// <summary>Coins in the wallet, shown because the dialog spends coins (D66).</summary>
        public int Coins { get; }

        /// <summary>The Refill button's label.</summary>
        public string RefillText => string.Format(CultureInfo.InvariantCulture, HeartRefillPresenter.RefillFormat, RefillPrice);

        /// <summary>The balance line.</summary>
        public string CoinsText => CoinOffer.BalanceText(Coins);
    }

    /// <summary>What a Heart refill action led to.</summary>
    public enum RefillOutcome
    {
        /// <summary>Nothing more to do.</summary>
        None,

        /// <summary>A heart was added or hearts were refilled; the dialog stays open.</summary>
        HeartsAdded,

        /// <summary>Hearts were added and the dialog was opened from Play: close it and start the level.</summary>
        StartLevel,

        /// <summary>Refill was tapped with too few coins: open the coin-pack card for <see cref="HeartRefillPresenter.MissingCoins"/>.</summary>
        NeedsCoins
    }

    /// <summary>
    /// The Heart refill dialog (Module 31, Module 32): "+1" for a representative
    /// ad that waits <c>adWaitSeconds</c> (UiConfig) and then adds one heart, and
    /// a full refill at the MetaConfig price. With too few coins Refill opens the
    /// coin-pack card (D25); after buying coins the player taps Refill again.
    /// Opened from Play, any heart gained starts the level. The ad wait runs on
    /// frame time from the view, never the wall clock.
    /// </summary>
    public sealed class HeartRefillPresenter
    {
        /// <summary>Dialog title (STRINGS refill_hearts_title).</summary>
        public const string Title = "Refill Hearts!";

        /// <summary>Line above the countdown (STRINGS next_heart_in).</summary>
        public const string NextHeartLabel = "Next heart in:";

        /// <summary>The ad button's label (STRINGS watch_ad_heart).</summary>
        public const string AdText = "+1";

        /// <summary>The ad button's label while the representative ad plays.</summary>
        public const string AdBusyText = "...";

        /// <summary>The refill button's label; {0} is the price (STRINGS refill_now).</summary>
        public const string RefillFormat = "Refill {0}";

        private readonly MetaSession session;
        private readonly IClock clock;
        private readonly float adWaitSeconds;
        private float adElapsed;

        /// <summary>
        /// Creates the dialog's logic. <paramref name="playLevel"/> is the level whose Play opened it, or 0 when
        /// it was opened from the top bar's "+".
        /// </summary>
        public HeartRefillPresenter(MetaSession session, IClock clock, float adWaitSeconds, int playLevel)
        {
            if (!(adWaitSeconds >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(adWaitSeconds), adWaitSeconds, "The ad wait cannot be negative.");
            }

            this.session = session ?? throw new ArgumentNullException(nameof(session));
            this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
            this.adWaitSeconds = adWaitSeconds;
            PlayLevel = Math.Max(0, playLevel);
        }

        /// <summary>The level to start after a heart is gained, or 0 when not opened from Play.</summary>
        public int PlayLevel { get; }

        /// <summary>Whether the representative ad is running.</summary>
        public bool IsAdBusy { get; private set; }

        /// <summary>Coins a refill still lacks now (0 when affordable).</summary>
        public int MissingCoins => Math.Max(0, session.Config.HeartRefillPrice - session.State.Wallet.Coins);

        /// <summary>The coin-pack card for what a refill lacks now (after <see cref="RefillOutcome.NeedsCoins"/>).</summary>
        public CoinPackCardPresenter CoinPackCard() => new CoinPackCardPresenter(session, MissingCoins);

        /// <summary>What the dialog shows now.</summary>
        public HeartRefillModel Model()
        {
            var hearts = TopBarPresenter.StatusOf(session, clock.UtcNow);
            var canAdd = hearts.CanAddHearts;
            return new HeartRefillModel(hearts, canAdd && !IsAdBusy, IsAdBusy, canAdd && !IsAdBusy, session.Config.HeartRefillPrice,
                session.State.Wallet.Coins);
        }

        /// <summary>The "+1" button: starts the ad wait. False when the button is disabled.</summary>
        public bool TapAd()
        {
            if (!Model().IsAdEnabled)
            {
                return false;
            }

            IsAdBusy = true;
            adElapsed = 0f;
            return true;
        }

        /// <summary>Advances the ad wait by <paramref name="deltaSeconds"/>; adds the heart once when it ends.</summary>
        public RefillOutcome Advance(float deltaSeconds)
        {
            if (!IsAdBusy)
            {
                return RefillOutcome.None;
            }

            adElapsed += Math.Max(0f, deltaSeconds);
            if (adElapsed < adWaitSeconds)
            {
                return RefillOutcome.None;
            }

            IsAdBusy = false;
            session.AddHeartFromAd();
            return Gained();
        }

        /// <summary>
        /// The Refill button: buys a full refill. NeedsCoins (nothing changed) when coins are short; None when
        /// disabled or refused.
        /// </summary>
        public RefillOutcome TapRefill()
        {
            if (!Model().IsRefillEnabled)
            {
                return RefillOutcome.None;
            }

            if (MissingCoins > 0)
            {
                return RefillOutcome.NeedsCoins;
            }

            return session.TryRefillHearts() ? Gained() : RefillOutcome.None;
        }

        private RefillOutcome Gained() => PlayLevel > 0 ? RefillOutcome.StartLevel : RefillOutcome.HeartsAdded;
    }
}
