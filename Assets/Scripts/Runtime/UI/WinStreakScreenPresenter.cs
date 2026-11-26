using System;
using System.Collections.Generic;
using System.Globalization;
using LoopBlast.Meta;
using LoopBlast.Platform;

namespace LoopBlast.UI
{
    /// <summary>One checkpoint of the Win Streak screen: its wins, its chest, and whether it was paid in this run.</summary>
    public readonly struct StreakCheckpoint
    {
        /// <summary>Creates a checkpoint.</summary>
        public StreakCheckpoint(int wins, IReadOnlyList<Reward> rewards, bool isPaid)
        {
            Wins = wins;
            Rewards = rewards;
            IsPaid = isPaid;
        }

        /// <summary>Wins in a row needed.</summary>
        public int Wins { get; }

        /// <summary>The chest.</summary>
        public IReadOnlyList<Reward> Rewards { get; }

        /// <summary>Whether the chest was paid in this run (drawn checked).</summary>
        public bool IsPaid { get; }

        /// <summary>The wins as the chest writes them.</summary>
        public string WinsText => Wins.ToString(CultureInfo.InvariantCulture);

        /// <summary>The chest's rewards in one short line.</summary>
        public string RewardsText => EventRewardsPresenter.ListText(Rewards);
    }

    /// <summary>
    /// The Win Streak screen (Module 37, D71): the current streak, a bar from 0 to the top checkpoint with each
    /// checkpoint's chest (checked once paid in this run), and one line of rules.
    /// Read from MetaSession when the screen opens (<see cref="Refresh"/>); the screen is built once.
    /// </summary>
    public sealed class WinStreakScreenPresenter
    {
        /// <summary>Title.</summary>
        public const string Title = EventTexts.WinStreakName;

        /// <summary>The streak line; {0} is the streak.</summary>
        public const string StreakFormat = "Streak {0}";

        /// <summary>The one line of rules.</summary>
        public const string RulesText = "A loss, or leaving a level, resets the streak to 0.";

        private readonly MetaSession session;
        private readonly List<StreakCheckpoint> checkpoints = new List<StreakCheckpoint>();

        /// <summary>Creates the screen's model over <paramref name="session"/> and reads it once.</summary>
        public WinStreakScreenPresenter(MetaSession session)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            Refresh();
        }

        /// <summary>Whether the Win Streak counts now (the screen opens only then).</summary>
        public bool IsAvailable { get; private set; }

        /// <summary>The current streak.</summary>
        public int Streak { get; private set; }

        /// <summary>"Streak N".</summary>
        public string StreakText => string.Format(CultureInfo.InvariantCulture, StreakFormat, Streak);

        /// <summary>The checkpoints, ascending.</summary>
        public IReadOnlyList<StreakCheckpoint> Checkpoints => checkpoints;

        /// <summary>The top checkpoint's wins (the bar's end), 0 without checkpoints.</summary>
        public int TopWins => checkpoints.Count == 0 ? 0 : checkpoints[checkpoints.Count - 1].Wins;

        /// <summary>How full the bar is, 0 to 1.</summary>
        public float BarFraction => TopWins <= 0 ? 0f : Math.Min(1f, Streak / (float)TopWins);

        /// <summary>Where checkpoint <paramref name="index"/> sits along the bar, 0 to 1.</summary>
        public float CheckpointFraction(int index) => TopWins <= 0 ? 0f : checkpoints[index].Wins / (float)TopWins;

        /// <summary>Reads the session now.</summary>
        public void Refresh()
        {
            checkpoints.Clear();
            var def = session.ActiveEventOf(EventKind.WinStreak);
            IsAvailable = def != null;
            if (def == null)
            {
                Streak = 0;
                return;
            }

            var progress = session.ProgressOf(def);
            Streak = progress.Points;
            for (var i = 0; i < def.Tiers.Count; i++)
            {
                checkpoints.Add(new StreakCheckpoint(def.Tiers[i].Threshold, def.Tiers[i].Free, i < progress.FreeTiersPaid));
            }
        }
    }
}
