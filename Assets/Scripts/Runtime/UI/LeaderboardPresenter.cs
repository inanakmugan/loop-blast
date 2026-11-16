using System;
using System.Collections.Generic;
using System.Globalization;
using LoopBlast.Meta;
using LoopBlast.Platform;

namespace LoopBlast.UI
{
    /// <summary>One drawn row of the leaderboard.</summary>
    public readonly struct LeaderboardRow
    {
        /// <summary>Creates a row.</summary>
        public LeaderboardRow(int rank, LeaderboardEntry entry)
        {
            Rank = rank;
            Entry = entry;
        }

        /// <summary>1-based place.</summary>
        public int Rank { get; }

        /// <summary>The name, levels completed and whether it is the player.</summary>
        public LeaderboardEntry Entry { get; }

        /// <summary>The place as shown.</summary>
        public string RankText => Rank.ToString(CultureInfo.InvariantCulture);

        /// <summary>"N levels" (or "1 level").</summary>
        public string LevelsText => string.Format(CultureInfo.InvariantCulture,
            Entry.LevelsCompleted == 1 ? LeaderboardPresenter.OneLevelFormat : LeaderboardPresenter.LevelsFormat, Entry.LevelsCompleted);
    }

    /// <summary>
    /// The representative leaderboard (Module 36, D70): the fixed roster of invented players with the player
    /// inserted by levels completed (HighestCompleted, one point per level won, D24), above any tie. The page
    /// labels itself a demo; nothing goes over a network. <see cref="ScrollFor"/> places the player's row in view.
    /// </summary>
    public sealed class LeaderboardPresenter
    {
        /// <summary>Title.</summary>
        public const string Title = "Leaderboard";

        /// <summary>The label that marks the board as a demo (D70).</summary>
        public const string DemoLabel = "Demo";

        /// <summary>A row's score; {0} is the levels completed.</summary>
        public const string LevelsFormat = "{0} levels";

        /// <summary>A row's score for exactly one level.</summary>
        public const string OneLevelFormat = "{0} level";

        private readonly LeaderboardRoster roster;
        private readonly MetaSession session;

        /// <summary>Creates the board from <paramref name="roster"/> for the player of <paramref name="session"/>.</summary>
        public LeaderboardPresenter(LeaderboardRoster roster, MetaSession session)
        {
            this.roster = roster ?? throw new ArgumentNullException(nameof(roster));
            this.session = session ?? throw new ArgumentNullException(nameof(session));
        }

        /// <summary>Rows on the board: the invented players and the player.</summary>
        public int RowCount => roster.Entries.Count + 1;

        /// <summary>The player's levels completed now.</summary>
        public int PlayerLevels => session.State.Progression.HighestCompleted;

        /// <summary>The 0-based row of the player now.</summary>
        public int PlayerIndex => roster.PlayerIndex(PlayerLevels);

        /// <summary>Every row, first place first, the player's included.</summary>
        public IReadOnlyList<LeaderboardRow> Rows()
        {
            var entries = roster.WithPlayer(PlayerLevels);
            var rows = new LeaderboardRow[entries.Count];
            for (var i = 0; i < rows.Length; i++)
            {
                rows[i] = new LeaderboardRow(i + 1, entries[i]);
            }

            return rows;
        }

        /// <summary>
        /// The scroll position (0 shows row 0 at the top) that centres row <paramref name="index"/> of
        /// <paramref name="rowCount"/> rows of <paramref name="rowHeight"/> in a page <paramref name="viewHeight"/>
        /// tall, clamped so the list never scrolls past either end. Throws on a row height that is not above 0.
        /// </summary>
        public static float ScrollFor(int index, int rowCount, float rowHeight, float viewHeight)
        {
            if (!(rowHeight > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(rowHeight), rowHeight, "Row height must be above 0.");
            }

            var max = MaxScroll(rowCount, rowHeight, viewHeight);
            var centred = (index + 0.5f) * rowHeight - viewHeight / 2f;
            return centred < 0f ? 0f : (centred > max ? max : centred);
        }

        /// <summary>The farthest scroll of <paramref name="rowCount"/> rows in a page <paramref name="viewHeight"/> tall (0 when they fit).</summary>
        public static float MaxScroll(int rowCount, float rowHeight, float viewHeight) => Math.Max(0f, rowCount * rowHeight - viewHeight);
    }
}
