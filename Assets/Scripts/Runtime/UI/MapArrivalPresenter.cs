using System;
using System.Collections.Generic;
using LoopBlast.Meta;
using LoopBlast.Platform;

namespace LoopBlast.UI
{
    /// <summary>What the map opens by itself next.</summary>
    public enum MapArrival
    {
        /// <summary>Nothing is waiting.</summary>
        None,

        /// <summary>A map intro card (<see cref="MapArrivalPresenter.Current"/>).</summary>
        Card,

        /// <summary>The daily rewards calendar.</summary>
        Calendar
    }

    /// <summary>
    /// What opens by itself when the map opens (Module 36, D70): first every map intro card due at the current level
    /// and not yet seen (Daily rewards, Win Streak, Pixel Pass from the tutorial data, in level order, with the
    /// Module 35 seen flags), then the daily rewards calendar on the first map open of a local day while today's
    /// reward is unclaimed. Closing a card saves it as seen; showing the calendar saves the day (the app root calls
    /// <see cref="MetaSession.MarkDailyShown"/> whenever the calendar opens, also from its button).
    /// </summary>
    public sealed class MapArrivalPresenter
    {
        private readonly TutorialScript script;
        private readonly MetaSession session;
        private readonly List<FeatureCard> cards = new List<FeatureCard>();
        private int next;
        private bool isCalendarPending;

        /// <summary>Creates the presenter over <paramref name="script"/>'s map cards and <paramref name="session"/>.</summary>
        public MapArrivalPresenter(TutorialScript script, MetaSession session)
        {
            this.script = script ?? throw new ArgumentNullException(nameof(script));
            this.session = session ?? throw new ArgumentNullException(nameof(session));
        }

        /// <summary>The card open now, or null.</summary>
        public IntroCard Current { get; private set; }

        /// <summary>Cards not yet opened, plus one while the calendar may still open.</summary>
        public int Waiting => cards.Count - next + (isCalendarPending ? 1 : 0);

        /// <summary>The map opened: collects what is due now, dropping anything left from an earlier open.</summary>
        public void Begin()
        {
            Clear();
            var level = session.CurrentLevel;
            var flags = session.Tutorials;
            foreach (var card in script.MapCardsUnlockedAt(session.Schedule, level))
            {
                var isSeen = true;
                foreach (var feature in card.Features)
                {
                    isSeen &= flags.IsFeatureCardSeen(feature, session.Schedule.LevelOf(feature));
                }

                if (!isSeen)
                {
                    cards.Add(card);
                }
            }

            isCalendarPending = true;
        }

        /// <summary>
        /// What to open next: the next card (now <see cref="Current"/>), then the calendar when it should still open
        /// by itself (checked now, so a claim in between cancels it), else <see cref="MapArrival.None"/>. Nothing
        /// while a card is open.
        /// </summary>
        public MapArrival TryNext()
        {
            if (Current != null)
            {
                return MapArrival.None;
            }

            if (next < cards.Count)
            {
                Current = IntroCard.ForMapCard(cards[next++]);
                return MapArrival.Card;
            }

            if (isCalendarPending)
            {
                isCalendarPending = false;
                if (session.ShouldAutoShowDaily)
                {
                    return MapArrival.Calendar;
                }
            }

            return MapArrival.None;
        }

        /// <summary>Closes the open card and saves its features as seen.</summary>
        public void CloseCurrent()
        {
            var card = Current;
            if (card == null)
            {
                return;
            }

            Current = null;
            foreach (var feature in card.Feature.Features)
            {
                session.MarkFeatureCardSeen(feature);
            }
        }

        /// <summary>Drops everything waiting, the open card included, without saving anything (tests, a new session).</summary>
        public void Clear()
        {
            cards.Clear();
            next = 0;
            isCalendarPending = false;
            Current = null;
        }
    }
}
