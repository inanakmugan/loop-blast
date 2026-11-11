using System;
using System.Collections.Generic;
using System.Globalization;
using LoopBlast.Meta;
using LoopBlast.Platform;

namespace LoopBlast.UI
{
    /// <summary>One reward card of the win screen: what was earned, in queue order (D67).</summary>
    public readonly struct RewardCard
    {
        /// <summary>Creates a card for <paramref name="grant"/>.</summary>
        public RewardCard(RewardGrant grant)
        {
            Grant = grant;
        }

        /// <summary>The grant the card shows.</summary>
        public RewardGrant Grant { get; }

        /// <summary>Where it was earned; the view picks the card's look by it.</summary>
        public RewardSource Source => Grant.Source;

        /// <summary>The reward.</summary>
        public Reward Reward => Grant.Reward;

        /// <summary>Whether the card shows coins (the count-up runs on these).</summary>
        public bool IsCoins => Grant.Reward.Kind == RewardKind.Coins;
    }

    /// <summary>
    /// The win screen (Module 33, D67): "Level N", "Completed", the reward cards
    /// of this win and Continue; from the UnlockSchedule's WinAdDouble level, "x2",
    /// which waits for the representative ad (UiConfig adWaitSeconds, frame time)
    /// and then credits the level's win coins once more, once per win. The win is
    /// already recorded at the Won event (Module 31); building this presenter takes
    /// this win's LevelWin entry out of MetaSession.Rewards and leaves every other
    /// entry (the BoosterIntro ones wait for Module 35). The cards are an ordered list
    /// so Module 36 can append event cards; here the list holds only the coins.
    /// </summary>
    public sealed class WinScreenPresenter
    {
        /// <summary>The title; {0} is the level.</summary>
        public const string TitleFormat = "Level {0}";

        /// <summary>Under the title.</summary>
        public const string SubtitleText = "Completed";

        /// <summary>The main button: back to the map.</summary>
        public const string ContinueLabel = "Continue";

        /// <summary>The x2 button.</summary>
        public const string DoubleLabel = "x2";

        /// <summary>The x2 button while the representative ad plays.</summary>
        public const string AdBusyText = "...";

        private readonly MetaSession session;
        private readonly float adWaitSeconds;
        private readonly List<RewardCard> cards = new List<RewardCard>();
        private float adElapsed;

        /// <summary>
        /// Creates the win screen of <paramref name="level"/>, which MetaSession has just recorded as won, and takes
        /// its LevelWin entry from the reward queue.
        /// </summary>
        public WinScreenPresenter(MetaSession session, int level, float adWaitSeconds)
        {
            if (!(adWaitSeconds >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(adWaitSeconds), adWaitSeconds, "The ad wait cannot be negative.");
            }

            this.session = session ?? throw new ArgumentNullException(nameof(session));
            this.adWaitSeconds = adWaitSeconds;
            Level = level;
            if (session.TryTakeReward(RewardSource.LevelWin, out var win))
            {
                cards.Add(new RewardCard(win));
            }

            HasDouble = level >= session.Schedule.LevelOf(Feature.WinAdDouble) && CoinsOnCards() > 0
                && RewardRules.AdBonusCoins(session.Config) > 0;
        }

        /// <summary>The level won.</summary>
        public int Level { get; }

        /// <summary>"Level N".</summary>
        public string TitleText => string.Format(CultureInfo.InvariantCulture, TitleFormat, Level);

        /// <summary>The reward cards in queue order.</summary>
        public IReadOnlyList<RewardCard> Cards => cards;

        /// <summary>Whether this win offers x2 (the level won is at least the WinAdDouble level).</summary>
        public bool HasDouble { get; }

        /// <summary>Whether the representative ad is running.</summary>
        public bool IsAdBusy { get; private set; }

        /// <summary>Whether x2 has paid out (at most once per win).</summary>
        public bool IsDoubled { get; private set; }

        /// <summary>Coins the x2 credited (0 until it paid; less than the win coins only at the wallet cap).</summary>
        public int BonusCoins { get; private set; }

        /// <summary>Coins the screen counts up to: the coin cards plus the x2 bonus once paid.</summary>
        public int ShownCoins => CoinsOnCards() + BonusCoins;

        /// <summary>The x2 button can be pressed.</summary>
        public bool IsDoubleEnabled => HasDouble && !IsDoubled && !IsAdBusy;

        /// <summary>Continue can be pressed (not while the ad plays).</summary>
        public bool IsContinueEnabled => !IsAdBusy;

        /// <summary>The x2 button's label.</summary>
        public string DoubleText => IsAdBusy ? AdBusyText : DoubleLabel;

        /// <summary>The x2 button: starts the ad wait. False when it is not offered, already used or busy.</summary>
        public bool TapDouble()
        {
            if (!IsDoubleEnabled)
            {
                return false;
            }

            IsAdBusy = true;
            adElapsed = 0f;
            return true;
        }

        /// <summary>Advances the ad wait by <paramref name="deltaSeconds"/>; true once, when the coins were credited again.</summary>
        public bool Advance(float deltaSeconds)
        {
            if (!IsAdBusy)
            {
                return false;
            }

            adElapsed += Math.Max(0f, deltaSeconds);
            if (adElapsed < adWaitSeconds)
            {
                return false;
            }

            IsAdBusy = false;
            IsDoubled = true;
            BonusCoins = session.CreditWinAdBonus();
            return true;
        }

        /// <summary>Continue: true when the player may leave for the map now.</summary>
        public bool TapContinue() => IsContinueEnabled;

        /// <summary>A coin amount as the card writes it ("1,040").</summary>
        public static string CoinsText(int coins) => CoinOffer.Amount(coins);

        private int CoinsOnCards()
        {
            var total = 0;
            for (var i = 0; i < cards.Count; i++)
            {
                if (cards[i].IsCoins)
                {
                    total += cards[i].Reward.Amount;
                }
            }

            return total;
        }
    }
}
