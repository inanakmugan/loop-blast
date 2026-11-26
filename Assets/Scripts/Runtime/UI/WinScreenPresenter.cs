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
    /// One event card of the win screen (Module 37): what the win did to the Win Streak or the Pixel Pass, drawn as
    /// "before -> after" over a bar from the last threshold below the new value to the next one (a checkpoint or a
    /// tier), filling from <see cref="FromFraction"/> to <see cref="ToFraction"/>, with the goal at the bar's end.
    /// </summary>
    public readonly struct EventCard
    {
        /// <summary>Creates a card.</summary>
        public EventCard(EventKind kind, int before, int after, int added, float fromFraction, float toFraction, string goalText,
            string noteText, bool isGoalReached)
        {
            Kind = kind;
            Before = before;
            After = after;
            Added = added;
            FromFraction = fromFraction;
            ToFraction = toFraction;
            GoalText = goalText;
            NoteText = noteText;
            IsGoalReached = isGoalReached;
        }

        /// <summary>Which event.</summary>
        public EventKind Kind { get; }

        /// <summary>Points before the win.</summary>
        public int Before { get; }

        /// <summary>Points the win reached.</summary>
        public int After { get; }

        /// <summary>Points the win added.</summary>
        public int Added { get; }

        /// <summary>Where the bar's fill starts, 0 to 1.</summary>
        public float FromFraction { get; }

        /// <summary>Where the bar's fill ends, 0 to 1.</summary>
        public float ToFraction { get; }

        /// <summary>The label at the bar's end: the checkpoint's wins, or "Tier N".</summary>
        public string GoalText { get; }

        /// <summary>A line under the bar ("Chest earned!", "Tier 3 reached!"), or empty.</summary>
        public string NoteText { get; }

        /// <summary>Whether the win reached the goal at the bar's end (drawn checked).</summary>
        public bool IsGoalReached { get; }

        /// <summary>The card's title.</summary>
        public string Title => EventTexts.NameOf(Kind);

        /// <summary>"4 -> 5".</summary>
        public string ValueText => string.Format(CultureInfo.InvariantCulture, WinScreenPresenter.ValueFormat, Before, After);

        /// <summary>"+2 stars" ("+1 star") for the Pixel Pass, empty for the Win Streak.</summary>
        public string AddedText => Kind != EventKind.PixelPass
            ? string.Empty
            : Added == 1
                ? WinScreenPresenter.StarAddedText
                : string.Format(CultureInfo.InvariantCulture, WinScreenPresenter.StarsAddedFormat, Added);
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
    /// Module 37: after the coin cards, one <see cref="EventCard"/> per event that counted
    /// for this win (the Win Streak, then the Pixel Pass), from MetaSession.LastWin; then
    /// the event tier rewards the win earned, taken out of the reward queue and merged
    /// (<see cref="EventRewardsPresenter"/>), shown in sequence after the event cards.
    /// </summary>
    public sealed class WinScreenPresenter
    {
        /// <summary>An event card's value line; {0} before, {1} after.</summary>
        public const string ValueFormat = "{0} -> {1}";

        /// <summary>The Pixel Pass card's added stars; {0} stars.</summary>
        public const string StarsAddedFormat = "+{0} stars";

        /// <summary>The Pixel Pass card's added star when it is one.</summary>
        public const string StarAddedText = "+1 star";

        /// <summary>The Pixel Pass goal; {0} is the 1-based tier.</summary>
        public const string TierFormat = "Tier {0}";

        /// <summary>The note when the win paid a Win Streak chest (the top one too, after which the streak starts again at 0).</summary>
        public const string ChestEarnedText = "Chest earned!";

        /// <summary>The note when the win reached a Pixel Pass tier; {0} is the 1-based tier.</summary>
        public const string TierReachedFormat = "Tier {0} reached!";

        /// <summary>The note once every Pixel Pass tier is reached.</summary>
        public const string AllTiersText = "All tiers reached";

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
        private readonly List<EventCard> eventCards = new List<EventCard>();
        private readonly IReadOnlyList<Reward> tierRewards;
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

            if (session.LastWinLevel == level)
            {
                AddEventCard(session.LastWin, EventKind.WinStreak);
                AddEventCard(session.LastWin, EventKind.PixelPass);
            }

            tierRewards = EventRewardsPresenter.Merge(session.TakeEventTierRewards());
            HasDouble = level >= session.Schedule.LevelOf(Feature.WinAdDouble) && CoinsOnCards() > 0
                && RewardRules.AdBonusCoins(session.Config) > 0;
        }

        /// <summary>The level won.</summary>
        public int Level { get; }

        /// <summary>"Level N".</summary>
        public string TitleText => string.Format(CultureInfo.InvariantCulture, TitleFormat, Level);

        /// <summary>The reward cards in queue order.</summary>
        public IReadOnlyList<RewardCard> Cards => cards;

        /// <summary>The event cards after the coin cards: the Win Streak, then the Pixel Pass, each only when it counted.</summary>
        public IReadOnlyList<EventCard> EventCards => eventCards;

        /// <summary>The event tier rewards this win earned, merged, shown in sequence after the event cards.</summary>
        public IReadOnlyList<Reward> TierRewards => tierRewards;

        /// <summary>
        /// The bar of an event card: the thresholds around <paramref name="after"/> (the next one at or above it, the
        /// one before that or 0), and the fill from <paramref name="before"/> to <paramref name="after"/> along it. Past
        /// the top threshold the bar is full. <paramref name="goalIndex"/> is the index of the threshold at the bar's
        /// end, or -1 without thresholds.
        /// </summary>
        public static void BarOf(IReadOnlyList<RewardTier> tiers, int before, int after, out int goalIndex, out float fromFraction,
            out float toFraction)
        {
            goalIndex = -1;
            fromFraction = 1f;
            toFraction = 1f;
            if (tiers == null || tiers.Count == 0)
            {
                return;
            }

            goalIndex = tiers.Count - 1;
            for (var i = 0; i < tiers.Count; i++)
            {
                if (tiers[i].Threshold >= after)
                {
                    goalIndex = i;
                    break;
                }
            }

            var high = tiers[goalIndex].Threshold;
            if (after >= high)
            {
                fromFraction = after > high || before >= high ? 1f : Fraction(before, goalIndex > 0 ? tiers[goalIndex - 1].Threshold : 0, high);
                return;
            }

            var low = goalIndex > 0 ? tiers[goalIndex - 1].Threshold : 0;
            fromFraction = Fraction(before, low, high);
            toFraction = Fraction(after, low, high);
        }

        private static float Fraction(int value, int low, int high) =>
            high <= low ? 1f : Math.Max(0f, Math.Min(1f, (value - low) / (float)(high - low)));

        private void AddEventCard(IReadOnlyList<EventWinResult> results, EventKind kind)
        {
            foreach (var result in results)
            {
                if (result.Kind != kind)
                {
                    continue;
                }

                var tiers = result.Def.Tiers;
                BarOf(tiers, result.PointsBefore, result.PointsAfter, out var goal, out var from, out var to);
                var isReached = goal >= 0 && result.PointsAfter >= tiers[goal].Threshold && result.PointsBefore < tiers[goal].Threshold;
                var isPastTop = goal >= 0 && goal == tiers.Count - 1 && result.PointsAfter >= tiers[goal].Threshold;
                string goalText;
                string note;
                if (kind == EventKind.WinStreak)
                {
                    goalText = goal >= 0 ? tiers[goal].Threshold.ToString(CultureInfo.InvariantCulture) : string.Empty;
                    note = isReached ? ChestEarnedText : string.Empty;
                }
                else
                {
                    goalText = goal >= 0 ? string.Format(CultureInfo.InvariantCulture, TierFormat, goal + 1) : string.Empty;
                    note = isReached
                        ? string.Format(CultureInfo.InvariantCulture, TierReachedFormat, goal + 1)
                        : isPastTop ? AllTiersText : string.Empty;
                }

                eventCards.Add(new EventCard(kind, result.PointsBefore, result.PointsAfter, result.PointsAdded, from, to, goalText, note,
                    isReached || isPastTop));
                return;
            }
        }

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
