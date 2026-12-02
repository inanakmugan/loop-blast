using System;
using LoopBlast.Platform;

namespace LoopBlast.UI
{
    /// <summary>Why the level was lost, as the result flow sees it (the UI assembly does not see the simulation).</summary>
    public enum LossKind
    {
        /// <summary>"Out of space": a Shooter came back to full Slots (LossReason.SlotOverflow).</summary>
        OutOfSpace,

        /// <summary>"Locked": no move is left (LossReason.Stall, D15, D23).</summary>
        Locked
    }

    /// <summary>What a tap on the continue offer's Continue led to.</summary>
    public enum ContinueOutcome
    {
        /// <summary>Nothing happened.</summary>
        None,

        /// <summary>The continue is paid (or free): send the simulation's continue input and close the offer.</summary>
        Accepted,

        /// <summary>Too few coins: open the coin-pack card for <see cref="ContinueOfferPresenter.MissingCoins"/>; nothing changed.</summary>
        NeedsCoins
    }

    /// <summary>
    /// The continue offer (Module 33, D25, D67): one title and one line per loss
    /// reason in our own words, the price from the Meta core's steps ("Free" for
    /// the free continue), the coin balance, Continue and close (which declines).
    /// Unlimited per attempt (D65); the price is read from MetaSession every time,
    /// so each continue moves to the next step. With too few coins Continue opens
    /// the coin-pack card; after buying the player taps Continue again. "Show the
    /// game" hides the dialog while held. A level list run (development) gets a
    /// free offer that never touches Meta.
    /// </summary>
    public sealed class ContinueOfferPresenter
    {
        /// <summary>Title after "Out of space".</summary>
        public const string OutOfSpaceTitle = "Out of space!";

        /// <summary>Line after "Out of space".</summary>
        public const string OutOfSpaceLine = "Make room in the Slots and keep blasting!";

        /// <summary>Title after "Locked".</summary>
        public const string LockedTitle = "Locked!";

        /// <summary>Line after "Locked".</summary>
        public const string LockedLine = "Free the front locks and keep blasting!";

        /// <summary>The price of the free continue.</summary>
        public const string FreeText = "Free";

        /// <summary>The main button; {0} is the price text.</summary>
        public const string ContinueFormat = "Continue {0}";

        /// <summary>The hold button that shows the Board.</summary>
        public const string ShowGameLabel = "Show the game";

        /// <summary>The note of a development run's offer.</summary>
        public const string DevNote = "Development run: free";

        private readonly MetaSession session;

        private ContinueOfferPresenter(MetaSession session, LossKind kind)
        {
            this.session = session;
            Kind = kind;
        }

        /// <summary>The offer of a campaign level, priced by <paramref name="session"/>.</summary>
        public static ContinueOfferPresenter ForCampaign(MetaSession session, LossKind kind) =>
            new ContinueOfferPresenter(session ?? throw new ArgumentNullException(nameof(session)), kind);

        /// <summary>The free offer of a development level list run: no coins, no Meta.</summary>
        public static ContinueOfferPresenter ForDevelopment(LossKind kind) => new ContinueOfferPresenter(null, kind);

        /// <summary>The loss reason.</summary>
        public LossKind Kind { get; }

        /// <summary>Whether this is a development run's free offer.</summary>
        public bool IsDevelopment => session == null;

        /// <summary>Title.</summary>
        public string Title => Kind == LossKind.Locked ? LockedTitle : OutOfSpaceTitle;

        /// <summary>The one line under the title.</summary>
        public string Line => LineOf(Kind);

        /// <summary>The line of a loss of <paramref name="kind"/>; also the level list's loss overlay (Module 41 review fixes).</summary>
        public static string LineOf(LossKind kind) => kind == LossKind.Locked ? LockedLine : OutOfSpaceLine;

        /// <summary>Coins the next continue costs now (0 for the free one and in development runs).</summary>
        public int Price => session == null ? 0 : session.ContinuePrice;

        /// <summary>"Free" or the price ("1,900").</summary>
        public string PriceText => Price == 0 ? FreeText : CoinOffer.Amount(Price);

        /// <summary>The Continue button's label.</summary>
        public string ContinueText => string.Format(System.Globalization.CultureInfo.InvariantCulture, ContinueFormat, PriceText);

        /// <summary>Coins in the wallet (0 in development runs).</summary>
        public int Coins => session == null ? 0 : session.State.Wallet.Coins;

        /// <summary>The balance line, or the development note.</summary>
        public string CoinsText => session == null ? DevNote : CoinOffer.BalanceText(Coins);

        /// <summary>Coins the continue still lacks now (0 when affordable).</summary>
        public int MissingCoins => Math.Max(0, Price - Coins);

        /// <summary>Whether "Show the game" is held: the dialog and its backdrop are hidden.</summary>
        public bool IsShowingGame { get; private set; }

        /// <summary>"Show the game" pressed (true) or released (false).</summary>
        public void SetShowingGame(bool isHeld) => IsShowingGame = isHeld;

        /// <summary>
        /// Continue: buys the continue through MetaSession (the free one first). NeedsCoins, changing nothing, when
        /// the wallet is short; None when the purchase is refused.
        /// </summary>
        public ContinueOutcome TapContinue()
        {
            if (session == null)
            {
                return ContinueOutcome.Accepted;
            }

            if (MissingCoins > 0)
            {
                return ContinueOutcome.NeedsCoins;
            }

            return session.TryBuyContinue() ? ContinueOutcome.Accepted : ContinueOutcome.None;
        }

        /// <summary>The coin-pack card for what the continue lacks now (after <see cref="ContinueOutcome.NeedsCoins"/>).</summary>
        public CoinPackCardPresenter CoinPackCard() =>
            session == null ? throw new InvalidOperationException("A development offer is free.") : new CoinPackCardPresenter(session, MissingCoins);
    }
}
