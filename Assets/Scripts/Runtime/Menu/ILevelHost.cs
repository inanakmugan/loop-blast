using LoopBlast.Meta;
using LoopBlast.Serialization;
using LoopBlast.UI;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// What the Game scene is asked to run when the Menu scene's app root loads
    /// it (Module 31): a campaign level, or the development level list.
    /// </summary>
    public readonly struct LevelRequest
    {
        private LevelRequest(string levelName, int level, DifficultyTier tier, bool isDevPicker)
        {
            LevelName = levelName;
            Level = level;
            Tier = tier;
            IsDevPicker = isDevPicker;
        }

        /// <summary>The level file to load; null for the level list.</summary>
        public string LevelName { get; }

        /// <summary>The campaign level number; 0 for the level list.</summary>
        public int Level { get; }

        /// <summary>The level's tier, which tints its UI.</summary>
        public DifficultyTier Tier { get; }

        /// <summary>The development level list: its runs never touch MetaSession or the save.</summary>
        public bool IsDevPicker { get; }

        /// <summary>A campaign run of <paramref name="level"/> (an attempt MetaSession has started).</summary>
        public static LevelRequest Campaign(int level, DifficultyTier tier) => new LevelRequest(CampaignLevels.IdOf(level), level, tier, false);

        /// <summary>The development level list.</summary>
        public static LevelRequest DevPicker() => new LevelRequest(null, 0, DifficultyTier.Normal, true);
    }

    /// <summary>
    /// The app root as seen from the Game scene (Module 31). GameBootstrap calls
    /// it at the end of a campaign level; it never calls MetaSession itself. A
    /// Game scene started without the Menu scene has no host and runs as before.
    /// </summary>
    public interface ILevelHost
    {
        /// <summary>The saved settings (mute), read at level start.</summary>
        GameSettings Settings { get; }

        /// <summary>Saves changed settings.</summary>
        void SaveSettings(GameSettings settings);

        /// <summary>The Won event of a campaign level, <paramref name="ticks"/> after its start: the win is recorded now, once.</summary>
        void LevelWon(int ticks);

        /// <summary>The win result's Continue: back to the map.</summary>
        void ContinueAfterWin();

        /// <summary>
        /// The loss result's Retry: records the loss, then starts a new attempt. True when it started and the
        /// level restarts in place; false when the host leaves the level for Heart refill.
        /// </summary>
        bool RetryAfterLoss();

        /// <summary>The loss result's Map: records the loss and returns to the map.</summary>
        void MapAfterLoss();

        /// <summary>Leaves the Game scene without a result (development Map, a level that could not be started).</summary>
        void LeaveLevel();
    }
}
