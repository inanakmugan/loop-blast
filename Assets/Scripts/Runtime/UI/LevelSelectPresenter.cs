using System;
using System.Globalization;
using LoopBlast.Meta;
using LoopBlast.Platform;

namespace LoopBlast.UI
{
    /// <summary>One node of Level Select (Module 50).</summary>
    public readonly struct LevelSelectNode
    {
        /// <summary>Creates a node.</summary>
        public LevelSelectNode(int level, DifficultyTier tier, bool isCurrent, bool isWon)
        {
            Level = level;
            Tier = tier;
            IsCurrent = isCurrent;
            IsWon = isWon;
        }

        /// <summary>Campaign level, 1-based.</summary>
        public int Level { get; }

        /// <summary>Its tier: the node keeps the tier's colour (Normal blue, Hard red, Very Hard magenta).</summary>
        public DifficultyTier Tier { get; }

        /// <summary>The player's current level: the yellow current node on a Normal level, and the glow on any tier.</summary>
        public bool IsCurrent { get; }

        /// <summary>A level the player has won: the map's small check beside the number.</summary>
        public bool IsWon { get; }

        /// <summary>"Hard", "Very Hard", or empty on a Normal level.</summary>
        public string TierLabel => MapPresenter.TierLabel(Tier);

        /// <summary>The number, shown on every node.</summary>
        public string NumberText => Level.ToString(CultureInfo.InvariantCulture);

        /// <summary>
        /// The map image the node shows: the current image on the current Normal level, the won (blue) image on every
        /// other Normal level, whatever the progress (every node is playable, none is grey); Hard and Very Hard take their
        /// tier's image in every state (<see cref="LoopBlast.Meta.DifficultyTier"/> through MapNodeStyle).
        /// </summary>
        public MapNodeState ImageState => IsCurrent ? MapNodeState.Current : MapNodeState.Won;
    }

    /// <summary>
    /// Level Select (Module 50): every campaign level of the tier table, in a grid of <see cref="Columns"/> columns, each
    /// playable in free play whatever the progress. The current level and the won levels are marked from the session's
    /// progress, read when the dialog opens; nothing is written. A pick is any level 1..<see cref="LevelCount"/>.
    /// </summary>
    public sealed class LevelSelectPresenter
    {
        /// <summary>The dialog's title.</summary>
        public const string Title = PausePresenter.LevelSelectLabel;

        /// <summary>The note under the title.</summary>
        public const string NoteText = "Free play: no hearts, no rewards";

        private readonly MetaSession session;

        /// <summary>Level Select over <paramref name="session"/>'s tier table, in <paramref name="columns"/> columns; throws below 1 column.</summary>
        public LevelSelectPresenter(MetaSession session, int columns)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
            if (columns < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(columns), columns, "Level Select needs at least one column.");
            }

            Columns = columns;
        }

        /// <summary>Columns of the grid.</summary>
        public int Columns { get; }

        /// <summary>Campaign levels shown.</summary>
        public int LevelCount => session.Tiers.LevelCount;

        /// <summary>Rows of the grid.</summary>
        public int RowCount => RowOf(LevelCount) + 1;

        /// <summary>The player's current level now, or 0 once the whole campaign is won (no node is current then).</summary>
        public int CurrentLevel => session.State.Progression.IsCampaignComplete ? 0 : session.CurrentLevel;

        /// <summary>The 0-based row of <paramref name="level"/> (level 1 in row 0).</summary>
        public int RowOf(int level) => (Math.Max(1, level) - 1) / Columns;

        /// <summary>The 0-based column of <paramref name="level"/>.</summary>
        public int ColumnOf(int level) => (Math.Max(1, level) - 1) % Columns;

        /// <summary>The node of <paramref name="level"/> for the progress now; throws outside 1..<see cref="LevelCount"/>.</summary>
        public LevelSelectNode NodeOf(int level)
        {
            if (level < 1 || level > LevelCount)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, $"Level Select shows levels 1..{LevelCount}.");
            }

            var progression = session.State.Progression;
            return new LevelSelectNode(level, session.Tiers.TierOf(level), level == CurrentLevel, level <= progression.HighestCompleted);
        }

        /// <summary>Whether a tap on <paramref name="level"/> starts it in free play: every campaign level does.</summary>
        public bool TryPick(int level, out int picked)
        {
            picked = level >= 1 && level <= LevelCount ? level : 0;
            return picked > 0;
        }
    }
}
