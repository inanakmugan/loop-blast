using System;
using System.Collections.Generic;
using System.Globalization;
using LoopBlast.Meta;
using LoopBlast.Platform;

namespace LoopBlast.UI
{
    /// <summary>How a map node is drawn.</summary>
    public enum MapNodeState
    {
        /// <summary>Won: a check mark; tapping it replays the level.</summary>
        Won,

        /// <summary>The next level to play: larger and pulsing.</summary>
        Current,

        /// <summary>Not reached yet: dimmed, its number shown; a tap does nothing.</summary>
        Locked
    }

    /// <summary>One node of the map path.</summary>
    public readonly struct MapNode
    {
        /// <summary>Creates a node.</summary>
        public MapNode(int level, MapNodeState state, DifficultyTier tier)
        {
            Level = level;
            State = state;
            Tier = tier;
        }

        /// <summary>Campaign level, 1-based.</summary>
        public int Level { get; }

        /// <summary>How it is drawn.</summary>
        public MapNodeState State { get; }

        /// <summary>Its tier; Hard and Very Hard nodes take the tier colour.</summary>
        public DifficultyTier Tier { get; }

        /// <summary>The line under the node: "Hard", "Very Hard", or empty on Normal levels.</summary>
        public string TierLabel => MapPresenter.TierLabel(Tier);

        /// <summary>The number on a node that is not won.</summary>
        public string NumberText => Level.ToString(CultureInfo.InvariantCulture);

        /// <summary>Whether a tap on it plays its level.</summary>
        public bool IsPlayable => State != MapNodeState.Locked;
    }

    /// <summary>Where the map opens and whether the current marker moves.</summary>
    public readonly struct MapOpening
    {
        /// <summary>Creates an opening.</summary>
        public MapOpening(int scrollLevel, int markerFrom, int markerTo)
        {
            ScrollLevel = scrollLevel;
            MarkerFrom = markerFrom;
            MarkerTo = markerTo;
        }

        /// <summary>The node the path is first centred on.</summary>
        public int ScrollLevel { get; }

        /// <summary>Where the current marker starts (the level just won), or equals <see cref="MarkerTo"/>.</summary>
        public int MarkerFrom { get; }

        /// <summary>Where the current marker ends: the current level.</summary>
        public int MarkerTo { get; }

        /// <summary>Whether the marker animates from the won node to the next one.</summary>
        public bool IsMarkerMoving => MarkerFrom != MarkerTo;
    }

    /// <summary>
    /// The map's logic (Module 31): one node per campaign level with its state
    /// and tier, which taps play, and where the map opens. Reads MetaSession only; the view draws what it returns.
    /// </summary>
    public sealed class MapPresenter
    {
        /// <summary>Label under Hard nodes (STRINGS hard_level).</summary>
        public const string HardLabel = "Hard";

        /// <summary>Label under Very Hard nodes (STRINGS very_hard_level).</summary>
        public const string VeryHardLabel = "Very Hard";

        /// <summary>The map's Play button (STRINGS play_map; Module 43, D78).</summary>
        public const string PlayLabel = "Play";

        /// <summary>The plate under the daily rewards button (Module 43).</summary>
        public const string DailyLabel = "Daily";

        private readonly MetaSession session;

        /// <summary>Creates the presenter over <paramref name="session"/>.</summary>
        public MapPresenter(MetaSession session)
        {
            this.session = session ?? throw new ArgumentNullException(nameof(session));
        }

        /// <summary>Nodes on the path: every campaign level.</summary>
        public int LevelCount => session.Tiers.LevelCount;

        /// <summary>The level to play next; with every level won it is the last one, already won.</summary>
        public int CurrentLevel => session.CurrentLevel;

        /// <summary>The node of <paramref name="level"/> (1-based); throws outside the campaign.</summary>
        public MapNode NodeOf(int level)
        {
            var tier = session.Tiers.TierOf(level);
            var progression = session.State.Progression;
            MapNodeState state;
            if (level <= progression.HighestCompleted)
            {
                state = MapNodeState.Won;
            }
            else if (level == progression.CurrentLevel)
            {
                state = MapNodeState.Current;
            }
            else
            {
                state = MapNodeState.Locked;
            }

            return new MapNode(level, state, tier);
        }

        /// <summary>Every node, level 1 first.</summary>
        public IReadOnlyList<MapNode> Nodes()
        {
            var nodes = new MapNode[LevelCount];
            for (var i = 0; i < nodes.Length; i++)
            {
                nodes[i] = NodeOf(i + 1);
            }

            return nodes;
        }

        /// <summary>
        /// The level a tap on node <paramref name="level"/> plays, through the Play flow: won
        /// and current nodes play their level; false for a locked node or a level outside the campaign.
        /// </summary>
        public bool TryPick(int level, out int levelToPlay)
        {
            levelToPlay = 0;
            if (level < 1 || level > LevelCount || !NodeOf(level).IsPlayable)
            {
                return false;
            }

            levelToPlay = level;
            return true;
        }

        /// <summary>
        /// The level the Play button starts (Module 43, D78): the current node's, as a tap on it. False when no node is
        /// current (every level won), and the button is hidden.
        /// </summary>
        public bool TryPickCurrent(out int level)
        {
            level = 0;
            var current = CurrentLevel;
            if (current < 1 || current > LevelCount || NodeOf(current).State != MapNodeState.Current)
            {
                return false;
            }

            level = current;
            return true;
        }

        /// <summary>
        /// Where the map opens, given the current level before the last level run
        /// (<paramref name="previousCurrentLevel"/>; pass <see cref="CurrentLevel"/> on a plain open).
        /// After a win that moved the campaign on, the map opens on the won node and the marker moves to
        /// the new current one; otherwise it opens on the current level.
        /// </summary>
        public MapOpening Opening(int previousCurrentLevel)
        {
            var current = CurrentLevel;
            if (previousCurrentLevel >= 1 && previousCurrentLevel < current)
            {
                return new MapOpening(previousCurrentLevel, previousCurrentLevel, current);
            }

            return new MapOpening(current, current, current);
        }

        /// <summary>The label under a node of <paramref name="tier"/>.</summary>
        public static string TierLabel(DifficultyTier tier)
        {
            switch (tier)
            {
                case DifficultyTier.Hard:
                    return HardLabel;
                case DifficultyTier.VeryHard:
                    return VeryHardLabel;
                default:
                    return string.Empty;
            }
        }
    }
}
