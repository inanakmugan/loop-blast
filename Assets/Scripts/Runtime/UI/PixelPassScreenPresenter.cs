using System;
using System.Collections.Generic;
using System.Globalization;
using LoopBlast.Meta;
using LoopBlast.Platform;

namespace LoopBlast.UI
{
    /// <summary>How a Pixel Pass tier row is drawn.</summary>
    public enum PassTierState
    {
        /// <summary>Reached: checked.</summary>
        Reached,

        /// <summary>The next tier to reach: highlighted.</summary>
        Next,

        /// <summary>A later tier.</summary>
        Upcoming
    }

    /// <summary>One tier row of the Pixel Pass screen.</summary>
    public readonly struct PassTierRow
    {
        /// <summary>Creates a row.</summary>
        public PassTierRow(int index, int stars, IReadOnlyList<Reward> free, IReadOnlyList<Reward> paid, PassTierState state, bool isPaidLocked)
        {
            Index = index;
            Stars = stars;
            Free = free;
            Paid = paid;
            State = state;
            IsPaidLocked = isPaidLocked;
        }

        /// <summary>0-based tier index.</summary>
        public int Index { get; }

        /// <summary>Stars needed.</summary>
        public int Stars { get; }

        /// <summary>Free-track rewards.</summary>
        public IReadOnlyList<Reward> Free { get; }

        /// <summary>Paid-track rewards.</summary>
        public IReadOnlyList<Reward> Paid { get; }

        /// <summary>How the row is drawn.</summary>
        public PassTierState State { get; }

        /// <summary>Whether the paid reward is drawn locked (the paid track is not unlocked).</summary>
        public bool IsPaidLocked { get; }

        /// <summary>The stars as the badge writes them.</summary>
        public string StarsText => Stars.ToString(CultureInfo.InvariantCulture);

        /// <summary>The free rewards in one short line.</summary>
        public string FreeText => EventRewardsPresenter.ListText(Free);

        /// <summary>The paid rewards in one short line.</summary>
        public string PaidText => EventRewardsPresenter.ListText(Paid);
    }

    /// <summary>
    /// The Pixel Pass screen (Module 37, D71): the season's time left and stars in the header, an Unlock button with a
    /// Demo label (only while the season runs and the paid track is not owned), and one row per tier with its stars,
    /// free and paid rewards: reached rows checked, the next one highlighted, paid rewards locked until unlocked.
    /// Unlock goes through MetaSession.TryUnlockPaidTrack and takes the paid rewards it queued out of the reward
    /// queue for the unlock dialog. Read when the screen opens (<see cref="Refresh"/>); the screen is built once.
    /// </summary>
    public sealed class PixelPassScreenPresenter
    {
        /// <summary>Title.</summary>
        public const string Title = EventTexts.PixelPassName;

        /// <summary>The time line; {0} is the time left.</summary>
        public const string EndsFormat = "Ends in {0}";

        /// <summary>The stars line; {0} is the stars.</summary>
        public const string StarsFormat = "{0} stars";

        /// <summary>The Unlock button.</summary>
        public const string UnlockLabel = "Unlock";

        /// <summary>The small label on the Unlock button: no payment (D24).</summary>
        public const string DemoLabel = "Demo";

        /// <summary>The free column's label.</summary>
        public const string FreeLabel = "Free";

        /// <summary>The paid column's label.</summary>
        public const string PaidLabel = "Pass";

        private readonly MetaSession session;
        private readonly List<PassTierRow> rows = new List<PassTierRow>();
        private EventDef def;

        /// <summary>Creates the screen's model over <paramref name="session"/> and reads it once.</summary>
        public PixelPassScreenPresenter(MetaSession session)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            Refresh();
        }

        /// <summary>Whether a season counts now (the screen opens only then).</summary>
        public bool IsAvailable => def != null;

        /// <summary>The season's stars.</summary>
        public int Stars { get; private set; }

        /// <summary>Whether the paid track is owned this season.</summary>
        public bool HasPaidTrack { get; private set; }

        /// <summary>The tier rows, ascending.</summary>
        public IReadOnlyList<PassTierRow> Rows => rows;

        /// <summary>The index of the next tier to reach, or the row count when every tier is reached.</summary>
        public int NextIndex { get; private set; }

        /// <summary>Whole minutes left in the season (the header redraws its time only when this changes).</summary>
        public long RemainingMinutes => def == null ? 0L : EventTexts.WholeMinutes(session.RemainingOf(def));

        /// <summary>"Ends in 3d 4h".</summary>
        public string EndsText => string.Format(CultureInfo.InvariantCulture, EndsFormat, EventTexts.TimeLeftText(session.RemainingOf(def)));

        /// <summary>"12 stars".</summary>
        public string StarsText => string.Format(CultureInfo.InvariantCulture, StarsFormat, Stars);

        /// <summary>Whether Unlock is offered: the season runs and the paid track is not owned.</summary>
        public bool CanUnlock => def != null && session.RemainingOf(def) > TimeSpan.Zero && !HasPaidTrack;

        /// <summary>Reads the session now.</summary>
        public void Refresh()
        {
            rows.Clear();
            def = session.ActiveEventOf(EventKind.PixelPass);
            if (def == null)
            {
                Stars = 0;
                HasPaidTrack = false;
                NextIndex = 0;
                return;
            }

            var progress = session.ProgressOf(def);
            Stars = progress.Points;
            HasPaidTrack = progress.HasPaidTrack;
            NextIndex = progress.TiersReached(def);
            for (var i = 0; i < def.Tiers.Count; i++)
            {
                var tier = def.Tiers[i];
                var state = i < NextIndex ? PassTierState.Reached : i == NextIndex ? PassTierState.Next : PassTierState.Upcoming;
                rows.Add(new PassTierRow(i, tier.Threshold, tier.Free, tier.Paid, state, !HasPaidTrack));
            }
        }

        /// <summary>
        /// Unlock: unlocks the paid track and returns the paid rewards it paid, taken out of the reward queue and
        /// merged for the unlock dialog (empty when no tier was reached yet). Null, changing nothing, when Unlock is
        /// not offered. Reads the session again.
        /// </summary>
        public IReadOnlyList<Reward> Unlock()
        {
            if (!CanUnlock || !session.TryUnlockPaidTrack(def.Id))
            {
                return null;
            }

            var paid = session.TakeRewards(RewardSource.EventPaidTier);
            Refresh();
            return EventRewardsPresenter.Merge(paid);
        }
    }
}
