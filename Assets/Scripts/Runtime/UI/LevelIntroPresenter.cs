using System;
using System.Collections.Generic;
using LoopBlast.Meta;
using LoopBlast.Platform;

namespace LoopBlast.UI
{
    /// <summary>One intro card to show: a New Feature card or a booster intro card (Module 35).</summary>
    public sealed class IntroCard
    {
        /// <summary>Heading of a New Feature card.</summary>
        public const string NewFeatureText = "New feature";

        /// <summary>Heading of a booster intro card.</summary>
        public const string NewBoosterText = "New booster";

        /// <summary>Heading of a map card (Module 36: a meta screen or event).</summary>
        public const string NowUnlockedText = "Now unlocked";

        /// <summary>The green button under every card (Module 41 review fixes); a press anywhere closes the card.</summary>
        public const string GotItLabel = "Got it";

        /// <summary>The free grant line; {0} is the amount.</summary>
        public const string FreeFormat = "{0} free";

        private IntroCard(FeatureCard feature, BoosterCard booster, int freeAmount, bool isMapCard)
        {
            Feature = feature;
            Booster = booster;
            FreeAmount = freeAmount;
            IsMapCard = isMapCard;
        }

        internal static IntroCard ForFeature(FeatureCard card) => new IntroCard(card, null, 0, false);

        internal static IntroCard ForBooster(BoosterCard card, int freeAmount) => new IntroCard(null, card, freeAmount, false);

        internal static IntroCard ForMapCard(FeatureCard card) => new IntroCard(card, null, 0, true);

        /// <summary>Whether it is a booster intro card.</summary>
        public bool IsBooster => Booster != null;

        /// <summary>Whether it is a map card (Module 36), drawn like a New Feature card under its own heading.</summary>
        public bool IsMapCard { get; }

        /// <summary>The New Feature card, or null.</summary>
        public FeatureCard Feature { get; }

        /// <summary>The booster card, or null.</summary>
        public BoosterCard Booster { get; }

        /// <summary>The heading.</summary>
        public string Heading => IsBooster ? NewBoosterText : IsMapCard ? NowUnlockedText : NewFeatureText;

        /// <summary>The name.</summary>
        public string Title => IsBooster ? Booster.Title : Feature.Title;

        /// <summary>The one line.</summary>
        public string Line => IsBooster ? Booster.Line : Feature.Line;

        /// <summary>Boosters granted with this card's BoosterIntro entry; 0 when no entry was waiting (no "1 free" line).</summary>
        public int FreeAmount { get; }

        /// <summary>Whether the "1 free" line shows.</summary>
        public bool HasFreeGift => FreeAmount > 0;

        /// <summary>The "1 free" line, or empty.</summary>
        public string FreeText => HasFreeGift ? string.Format(System.Globalization.CultureInfo.InvariantCulture, FreeFormat, FreeAmount) : string.Empty;
    }

    /// <summary>
    /// The intro cards of a campaign level start (Module 35, D69): New Feature cards
    /// for the level's Queue features and Board Elements, then the intro card of a
    /// booster that unlocks there, each once (saved flags, or levels counted as
    /// seen). A booster card consumes exactly that booster's BoosterIntro entry when
    /// it opens; the grant is already in the inventory, so "1 free" shows only when
    /// an entry was taken. Closing a card marks it seen; after a booster card the
    /// hand rests on that booster's button (<see cref="BoosterHintPresenter"/>).
    /// </summary>
    public sealed class LevelIntroPresenter
    {
        private readonly MetaSession session;
        private readonly bool isTakingGrants;
        private readonly bool isSavingBoosterCards;
        private readonly List<FeatureCard> featureCards = new List<FeatureCard>();
        private readonly List<BoosterCard> boosterCards = new List<BoosterCard>();
        private int nextFeature;
        private int nextBooster;

        private LevelIntroPresenter(MetaSession session, bool isTakingGrants, bool isSavingBoosterCards)
        {
            this.session = session;
            this.isTakingGrants = isTakingGrants;
            this.isSavingBoosterCards = isSavingBoosterCards;
        }

        /// <summary>The cards of campaign level <paramref name="level"/> not yet seen, in order (a campaign run).</summary>
        public static LevelIntroPresenter ForLevel(TutorialScript script, MetaSession session, int level) =>
            ForLevel(script, session, level, LevelMode.Campaign);

        /// <summary>
        /// The cards of campaign level <paramref name="level"/> not yet seen, in order, for a run of <paramref name="mode"/>
        /// (Module 50): a booster card takes its BoosterIntro grant only where <see cref="LevelModeRules.TakesBoosterIntroGrant"/>
        /// says so; in free play it shows no "1 free" and leaves any waiting grant queued. Closing a booster card saves its
        /// seen flag only where <see cref="LevelModeRules.SavesBoosterCardFlag"/> says so (the campaign), so a card seen in
        /// free play still shows in the campaign; New Feature cards save theirs in both.
        /// </summary>
        public static LevelIntroPresenter ForLevel(TutorialScript script, MetaSession session, int level, LevelMode mode)
        {
            if (script == null)
            {
                throw new ArgumentNullException(nameof(script));
            }

            var presenter = new LevelIntroPresenter(session ?? throw new ArgumentNullException(nameof(session)),
                LevelModeRules.TakesBoosterIntroGrant(mode), LevelModeRules.SavesBoosterCardFlag(mode));
            var flags = session.Tutorials;
            foreach (var card in script.FeatureCardsAt(session.Schedule, level))
            {
                var isSeen = true;
                foreach (var feature in card.Features)
                {
                    isSeen &= flags.IsFeatureCardSeen(feature, level);
                }

                if (!isSeen)
                {
                    presenter.featureCards.Add(card);
                }
            }

            for (var i = 0; i < BoosterIds.Count; i++)
            {
                var id = (BoosterId)i;
                var card = script.BoosterCardOf(id);
                if (card != null && session.Schedule.LevelOf(BoosterIds.FeatureOf(id)) == level && !flags.IsBoosterCardSeen(id, level))
                {
                    presenter.boosterCards.Add(card);
                }
            }

            return presenter;
        }

        /// <summary>The card open now, or null.</summary>
        public IntroCard Current { get; private set; }

        /// <summary>Cards not yet opened.</summary>
        public int Waiting => featureCards.Count - nextFeature + boosterCards.Count - nextBooster;

        /// <summary>The booster whose card closed last: its button gets the hand. Null until then.</summary>
        public BoosterId? HintBooster { get; private set; }

        /// <summary>Opens the next card (a booster card takes its BoosterIntro entry now); false when none is left or one is open.</summary>
        public bool TryOpenNext()
        {
            if (Current != null)
            {
                return false;
            }

            if (nextFeature < featureCards.Count)
            {
                Current = IntroCard.ForFeature(featureCards[nextFeature++]);
                return true;
            }

            if (nextBooster < boosterCards.Count)
            {
                var card = boosterCards[nextBooster++];
                var amount = isTakingGrants && session.TryTakeBoosterIntro(card.Booster, out var grant) ? grant.Reward.Amount : 0;
                Current = IntroCard.ForBooster(card, amount);
                return true;
            }

            return false;
        }

        /// <summary>Closes the open card and saves it as seen; a booster card sets <see cref="HintBooster"/>.</summary>
        public void CloseCurrent()
        {
            var card = Current;
            if (card == null)
            {
                return;
            }

            Current = null;
            if (card.IsBooster)
            {
                if (isSavingBoosterCards)
                {
                    session.MarkBoosterCardSeen(card.Booster.Booster);
                }

                HintBooster = card.Booster.Booster;
                return;
            }

            foreach (var feature in card.Feature.Features)
            {
                session.MarkFeatureCardSeen(feature);
            }
        }
    }

    /// <summary>
    /// The pointing hand on a booster's button after its intro card (Module 35): it
    /// rests there until that button is tapped or the set play time passes; using
    /// the booster stays optional (D69).
    /// </summary>
    public sealed class BoosterHintPresenter
    {
        private float left;

        /// <summary>A hint on <paramref name="booster"/> for <paramref name="seconds"/> of play time; throws when not above 0.</summary>
        public BoosterHintPresenter(BoosterId booster, float seconds)
        {
            if (!(seconds > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "The hint time must be above 0.");
            }

            Booster = booster;
            left = seconds;
            IsShowing = true;
        }

        /// <summary>The booster pointed at.</summary>
        public BoosterId Booster { get; }

        /// <summary>Whether the hand shows.</summary>
        public bool IsShowing { get; private set; }

        /// <summary>Play time passed (not while the level is paused); the hint ends when its time is up.</summary>
        public void Advance(float deltaSeconds)
        {
            if (!IsShowing || !(deltaSeconds > 0f))
            {
                return;
            }

            left -= deltaSeconds;
            if (left <= 0f)
            {
                IsShowing = false;
            }
        }

        /// <summary>A booster button was tapped: the hint ends when it was this one.</summary>
        public void NotifyBoosterTap(BoosterId tapped)
        {
            if (tapped == Booster)
            {
                IsShowing = false;
            }
        }

        /// <summary>Ends the hint at once (a restart).</summary>
        public void Dismiss() => IsShowing = false;
    }
}
