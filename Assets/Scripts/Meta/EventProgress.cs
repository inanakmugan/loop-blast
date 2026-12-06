using System;
using System.Collections.Generic;

namespace LoopBlast.Meta
{
    /// <summary>
    /// One player's progress in one event: points and how many tiers of each
    /// track were paid out. Tiers are paid once each while the points climb. A
    /// loss under <see cref="LossRule.ResetToZero"/> (the Win Streak, D71) returns
    /// the points to 0 with every tier unpaid, so the next run pays them again; a
    /// rule that repeats after its top tier starts again the same way once the top
    /// tier is paid. Immutable; outside the event's window wins and losses change nothing.
    /// </summary>
    public sealed class EventProgress
    {
        /// <summary>Creates a state whose best is its current points; throws on negative values.</summary>
        public EventProgress(string eventId, int points, int freeTiersPaid, int paidTiersPaid, bool hasPaidTrack)
            : this(eventId, points, freeTiersPaid, paidTiersPaid, hasPaidTrack, points)
        {
        }

        /// <summary>
        /// Creates a state with its best points (Module 47); throws on negative values or a best below
        /// <paramref name="points"/>.
        /// </summary>
        public EventProgress(string eventId, int points, int freeTiersPaid, int paidTiersPaid, bool hasPaidTrack, int bestPoints)
        {
            if (string.IsNullOrEmpty(eventId))
            {
                throw new ArgumentException("Event id is empty.", nameof(eventId));
            }

            if (points < 0 || freeTiersPaid < 0 || paidTiersPaid < 0)
            {
                throw new ArgumentException($"Invalid progress for event {eventId}.");
            }

            if (bestPoints < points)
            {
                throw new ArgumentException($"Best points {bestPoints} of event {eventId} are below its points {points}.", nameof(bestPoints));
            }

            EventId = eventId;
            Points = points;
            FreeTiersPaid = freeTiersPaid;
            PaidTiersPaid = paidTiersPaid;
            HasPaidTrack = hasPaidTrack;
            BestPoints = bestPoints;
        }

        /// <summary>Fresh progress for <paramref name="def"/>.</summary>
        public static EventProgress Start(EventDef def) => new EventProgress(def.Id, 0, 0, 0, false);

        /// <summary>The event this belongs to.</summary>
        public string EventId { get; }

        /// <summary>Current points.</summary>
        public int Points { get; }

        /// <summary>Free-track tiers already paid since the points last started from 0, counted from the first.</summary>
        public int FreeTiersPaid { get; }

        /// <summary>Paid-track tiers already paid since the points last started from 0, counted from the first.</summary>
        public int PaidTiersPaid { get; }

        /// <summary>Whether the paid track is unlocked (representative purchase, D24).</summary>
        public bool HasPaidTrack { get; }

        /// <summary>
        /// The most points ever reached (Module 47, D82: the profile's best win streak). Raised by every win to the
        /// points it reached, before a repeating rule starts again at 0; never lowered by a loss or that restart.
        /// </summary>
        public int BestPoints { get; }

        /// <summary>Adds the win points of a Normal level while active and pays every newly reached tier.</summary>
        public EventProgress RecordWin(EventDef def, DateTime nowUtc, out IReadOnlyList<RewardGrant> grants) =>
            RecordWin(def, nowUtc, DifficultyTier.Normal, out grants);

        /// <summary>
        /// Adds the win points of a level of <paramref name="tier"/> while active and pays every newly reached
        /// tier; a repeating rule whose top tier was just paid then starts again at 0 with every tier unpaid.
        /// </summary>
        public EventProgress RecordWin(EventDef def, DateTime nowUtc, DifficultyTier tier, out IReadOnlyList<RewardGrant> grants) =>
            AddPoints(def, nowUtc, def?.Rule.PointsFor(tier) ?? 0, out grants);

        /// <summary>
        /// Adds <paramref name="points"/> while active and pays every newly reached tier, with the restart rule of
        /// <see cref="RecordWin(EventDef, DateTime, DifficultyTier, out IReadOnlyList{RewardGrant})"/> (the Dev
        /// panel's Add star). Throws when <paramref name="points"/> is below 1.
        /// </summary>
        public EventProgress AddPoints(EventDef def, DateTime nowUtc, int points, out IReadOnlyList<RewardGrant> grants)
        {
            Require(def);
            if (points < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(points), points, "Points added must be at least 1.");
            }

            if (!def.IsActive(nowUtc))
            {
                grants = new RewardGrant[0];
                return this;
            }

            var reached = checked(Points + points);
            var next = new EventProgress(EventId, reached, FreeTiersPaid, PaidTiersPaid, HasPaidTrack, Math.Max(BestPoints, reached))
                .PayReached(def, out grants);
            if (def.Rule.RepeatsAfterTop && def.Tiers.Count > 0 && next.FreeTiersPaid >= def.Tiers.Count)
            {
                return next.With(0, 0, 0, HasPaidTrack);
            }

            return next;
        }

        /// <summary>
        /// Applies the loss rule while active. Under <see cref="LossRule.ResetToZero"/> the points return to 0 and
        /// every tier is unpaid again (D71: each Win Streak run pays its chests again); a progress already at 0 with
        /// nothing paid is returned as it is.
        /// </summary>
        public EventProgress RecordLoss(EventDef def, DateTime nowUtc)
        {
            Require(def);
            if (!def.IsActive(nowUtc))
            {
                return this;
            }

            if (def.Rule.LossRule == LossRule.ResetToZero)
            {
                return Points == 0 && FreeTiersPaid == 0 && PaidTiersPaid == 0 ? this : With(0, 0, 0, HasPaidTrack);
            }

            var after = def.Rule.PointsAfterLoss(Points);
            return after == Points ? this : With(after, FreeTiersPaid, PaidTiersPaid, HasPaidTrack);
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

            result = With(Points, FreeTiersPaid, PaidTiersPaid, true).PayReached(def, out grants);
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

        // Keeps the best points (raised when the new points pass them).
        private EventProgress With(int points, int freeTiersPaid, int paidTiersPaid, bool hasPaidTrack) =>
            new EventProgress(EventId, points, freeTiersPaid, paidTiersPaid, hasPaidTrack, Math.Max(BestPoints, points));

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
                : With(Points, freePaid, paidPaid, HasPaidTrack);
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
