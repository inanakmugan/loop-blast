using System;
using System.Collections.Generic;

namespace LoopBlast.Meta
{
    /// <summary>
    /// One player's progress in one event: points and how many tiers of each
    /// track were paid out. Tiers are paid once each, so a Win Streak that falls
    /// back and climbs again never pays a checkpoint twice. Immutable; outside the
    /// event's window wins and losses change nothing.
    /// </summary>
    public sealed class EventProgress
    {
        /// <summary>Creates a state; throws on negative values.</summary>
        public EventProgress(string eventId, int points, int freeTiersPaid, int paidTiersPaid, bool hasPaidTrack)
        {
            if (string.IsNullOrEmpty(eventId))
            {
                throw new ArgumentException("Event id is empty.", nameof(eventId));
            }

            if (points < 0 || freeTiersPaid < 0 || paidTiersPaid < 0)
            {
                throw new ArgumentException($"Invalid progress for event {eventId}.");
            }

            EventId = eventId;
            Points = points;
            FreeTiersPaid = freeTiersPaid;
            PaidTiersPaid = paidTiersPaid;
            HasPaidTrack = hasPaidTrack;
        }

        /// <summary>Fresh progress for <paramref name="def"/>.</summary>
        public static EventProgress Start(EventDef def) => new EventProgress(def.Id, 0, 0, 0, false);

        /// <summary>The event this belongs to.</summary>
        public string EventId { get; }

        /// <summary>Current points.</summary>
        public int Points { get; }

        /// <summary>Free-track tiers already paid, counted from the first.</summary>
        public int FreeTiersPaid { get; }

        /// <summary>Paid-track tiers already paid, counted from the first.</summary>
        public int PaidTiersPaid { get; }

        /// <summary>Whether the paid track is unlocked (representative purchase, D24).</summary>
        public bool HasPaidTrack { get; }

        /// <summary>Adds the win points while active and pays every newly reached tier.</summary>
        public EventProgress RecordWin(EventDef def, DateTime nowUtc, out IReadOnlyList<RewardGrant> grants)
        {
            Require(def);
            if (!def.IsActive(nowUtc))
            {
                grants = new RewardGrant[0];
                return this;
            }

            var next = new EventProgress(EventId, checked(Points + def.Rule.PointsPerWin), FreeTiersPaid, PaidTiersPaid, HasPaidTrack);
            return next.PayReached(def, out grants);
        }

        /// <summary>Applies the loss rule while active.</summary>
        public EventProgress RecordLoss(EventDef def, DateTime nowUtc)
        {
            Require(def);
            if (!def.IsActive(nowUtc))
            {
                return this;
            }

            var after = def.Rule.PointsAfterLoss(Points);
            return after == Points ? this : new EventProgress(EventId, after, FreeTiersPaid, PaidTiersPaid, HasPaidTrack);
        }

        /// <summary>Points a loss now would leave (equal to <see cref="Points"/> when nothing is lost or the event is inactive).</summary>
        public int PointsAfterLoss(EventDef def, DateTime nowUtc)
        {
            Require(def);
            return def.IsActive(nowUtc) ? def.Rule.PointsAfterLoss(Points) : Points;
        }

        /// <summary>
        /// Unlocks the paid track and pays the paid rewards of every tier already
        /// reached. Fails when already unlocked. Allowed after the event ends so a
        /// purchase is never lost; whether to offer it then is a UI choice.
        /// </summary>
        public bool TryUnlockPaidTrack(EventDef def, out EventProgress result, out IReadOnlyList<RewardGrant> grants)
        {
            Require(def);
            if (HasPaidTrack)
            {
                result = this;
                grants = new RewardGrant[0];
                return false;
            }

            result = new EventProgress(EventId, Points, FreeTiersPaid, PaidTiersPaid, true).PayReached(def, out grants);
            return true;
        }

        /// <summary>Number of tiers whose threshold is at or below the current points.</summary>
        public int TiersReached(EventDef def)
        {
            Require(def);
            var reached = 0;
            foreach (var tier in def.Tiers)
            {
                if (tier.Threshold <= Points)
                {
                    reached++;
                }
            }

            return reached;
        }

        private EventProgress PayReached(EventDef def, out IReadOnlyList<RewardGrant> grants)
        {
            var reached = TiersReached(def);
            var list = new List<RewardGrant>();
            var freePaid = FreeTiersPaid;
            var paidPaid = PaidTiersPaid;
            for (var i = 0; i < reached; i++)
            {
                if (i >= freePaid)
                {
                    foreach (var reward in def.Tiers[i].Free)
                    {
                        list.Add(new RewardGrant(RewardSource.EventFreeTier, reward, EventId));
                    }
                }

                if (HasPaidTrack && i >= paidPaid)
                {
                    foreach (var reward in def.Tiers[i].Paid)
                    {
                        list.Add(new RewardGrant(RewardSource.EventPaidTier, reward, EventId));
                    }
                }
            }

            freePaid = Math.Max(freePaid, reached);
            if (HasPaidTrack)
            {
                paidPaid = Math.Max(paidPaid, reached);
            }

            grants = list;
            return freePaid == FreeTiersPaid && paidPaid == PaidTiersPaid
                ? this
                : new EventProgress(EventId, Points, freePaid, paidPaid, HasPaidTrack);
        }

        private void Require(EventDef def)
        {
            if (def == null)
            {
                throw new ArgumentNullException(nameof(def));
            }

            if (!string.Equals(def.Id, EventId, StringComparison.Ordinal))
            {
                throw new ArgumentException($"Progress of event {EventId} used with event {def.Id}.", nameof(def));
            }
        }
    }
}
