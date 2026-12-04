using LoopBlast.Meta;
using LoopBlast.Platform;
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
        private LevelRequest(string levelName, int level, DifficultyTier tier, bool isDevPicker, bool isDevBoosters, bool isFpsShown)
        {
            LevelName = levelName;
            Level = level;
            Tier = tier;
            IsDevPicker = isDevPicker;
            IsDevBoosters = isDevBoosters;
            IsFpsShown = isFpsShown;
        }

        /// <summary>The level file to load; null for the level list.</summary>
        public string LevelName { get; }

        /// <summary>The campaign level number; 0 for the level list.</summary>
        public int Level { get; }

        /// <summary>The level's tier, which tints its UI.</summary>
        public DifficultyTier Tier { get; }

        /// <summary>The development level list: its runs never touch MetaSession or the save.</summary>
        public bool IsDevPicker { get; }

        /// <summary>
        /// The map's Dev boosters toggle was on (Module 32, development builds only): the level uses the D34
        /// development counts instead of the inventory.
        /// </summary>
        public bool IsDevBoosters { get; }

        /// <summary>
        /// The map's Dev panel fps option was on (Module 42, D76, development builds only): the level shows the fps
        /// readout. Off by default, so neither players nor captures see it.
        /// </summary>
        public bool IsFpsShown { get; }

        /// <summary>A campaign run of <paramref name="level"/> (an attempt MetaSession has started).</summary>
        public static LevelRequest Campaign(int level, DifficultyTier tier, bool isDevBoosters = false, bool isFpsShown = false) =>
            new LevelRequest(CampaignLevels.IdOf(level), level, tier, false, isDevBoosters, isFpsShown);

        /// <summary>The development level list.</summary>
        public static LevelRequest DevPicker(bool isFpsShown = false) => new LevelRequest(null, 0, DifficultyTier.Normal, true, true, isFpsShown);
    }

    /// <summary>
    /// The app root as seen from the Game scene (Module 31). GameBootstrap calls
    /// it at the end of a campaign level; it never calls MetaSession's rules
    /// itself, only the UI presenters built over <see cref="Session"/> do. A Game
    /// scene started without the Menu scene has no host and runs as before.
    /// Module 32: the host also lends its sound (music runs across the scene
    /// change) and takes the pause panel's Restart and Return and a failed load.
    /// </summary>
    public interface ILevelHost
    {
        /// <summary>The saved settings (sound, volumes), read at level start.</summary>
        GameSettings Settings { get; }

        /// <summary>Saves changed settings.</summary>
        void SaveSettings(GameSettings settings);

        /// <summary>The app root's sound, which lives for the whole run (Module 32); the Game scene never disposes it.</summary>
        SoundPlayer Sound { get; }

        /// <summary>The run's session: the booster strip and the purchase dialogs read it through UI presenters.</summary>
        MetaSession Session { get; }

        /// <summary>The Won event of a campaign level, <paramref name="ticks"/> after its start: the win is recorded now, once.</summary>
        void LevelWon(int ticks);

        /// <summary>The win result's Continue: back to the map.</summary>
        void ContinueAfterWin();

        /// <summary>
        /// The loss result's Retry: records the loss, then starts a new attempt. True when it started and the
        /// level restarts in place; false when the host leaves the level for Heart refill.
        /// </summary>
        bool RetryAfterLoss();

        /// <summary>
        /// The loss is accepted (Module 33): Give up on the loss warning, or a declined continue whose warning was
        /// skipped. Recorded once with its heart; free on levels 1 to 3 (the attempt is cancelled). The Defeated
        /// card follows; its Retry and Map are <see cref="RetryAfterLoss"/> and <see cref="MapAfterLoss"/>.
        /// </summary>
        void AcceptLoss();

        /// <summary>The loss result's Map: records the loss and returns to the map.</summary>
        void MapAfterLoss();

        /// <summary>
        /// The pause panel's Restart (Module 32): free on levels 1 to 3, a lost attempt elsewhere. True when the level
        /// restarts in place; false when the host leaves the level for Heart refill.
        /// </summary>
        bool RestartFromPause();

        /// <summary>The pause panel's Return to map (Module 32): free on levels 1 to 3, a lost attempt elsewhere.</summary>
        void ReturnToMapFromPause();

        /// <summary>
        /// The requested level could not be loaded (Module 32): the attempt is cancelled without a loss and the map
        /// shows a short notice. The Game scene has logged the reason once.
        /// </summary>
        void LevelFailedToLoad();

        /// <summary>Leaves the Game scene without a result (development Map).</summary>
        void LeaveLevel();
    }
}
