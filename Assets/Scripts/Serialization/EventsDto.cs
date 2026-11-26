using System;

namespace LoopBlast.Serialization
{
    /// <summary>
    /// JSON shape of the event data file, Assets/Resources/Events/events.json (Module 37, D71). Public fields because
    /// JsonUtility needs them; see <see cref="Meta.EventSettings"/> for their meaning. Enum values are written by name.
    /// </summary>
    [Serializable]
    public sealed class EventsDto
    {
        /// <summary>File format (<see cref="EventsJson.FormatVersion"/>).</summary>
        public int formatVersion;

        /// <summary>The Win Streak.</summary>
        public WinStreakDto winStreak = new WinStreakDto();

        /// <summary>The Pixel Pass seasons.</summary>
        public PixelPassDto pixelPass = new PixelPassDto();
    }

    /// <summary>JSON shape of the Win Streak settings.</summary>
    [Serializable]
    public sealed class WinStreakDto
    {
        /// <summary>The progress id.</summary>
        public string id = string.Empty;

        /// <summary>The checkpoints, ascending by wins.</summary>
        public StreakCheckpointDto[] checkpoints = new StreakCheckpointDto[0];
    }

    /// <summary>JSON shape of one Win Streak checkpoint and its chest.</summary>
    [Serializable]
    public sealed class StreakCheckpointDto
    {
        /// <summary>Wins in a row needed.</summary>
        public int wins;

        /// <summary>The chest.</summary>
        public RewardDto[] rewards = new RewardDto[0];
    }

    /// <summary>JSON shape of the Pixel Pass settings.</summary>
    [Serializable]
    public sealed class PixelPassDto
    {
        /// <summary>Season ids are this prefix plus the season number.</summary>
        public string idPrefix = string.Empty;

        /// <summary>The first moment of season 1, ISO 8601 in UTC ("2026-11-02T00:00:00Z").</summary>
        public string seasonStartUtc = string.Empty;

        /// <summary>Length of a season in days.</summary>
        public int seasonDays;

        /// <summary>Stars per win by level tier.</summary>
        public StarsPerWinDto starsPerWin = new StarsPerWinDto();

        /// <summary>The tier table, ascending by stars.</summary>
        public PassTierDto[] tiers = new PassTierDto[0];
    }

    /// <summary>
    /// JSON shape of the stars per win by level tier. An absent value keeps <see cref="EventsJson.MissingValue"/>,
    /// so a file without it (or with the pre-D71 name keysPerWin) is rejected with the field named.
    /// </summary>
    [Serializable]
    public sealed class StarsPerWinDto
    {
        /// <summary>A Normal level.</summary>
        public int normal = EventsJson.MissingValue;

        /// <summary>A Hard level.</summary>
        public int hard = EventsJson.MissingValue;

        /// <summary>A Very Hard level.</summary>
        public int veryHard = EventsJson.MissingValue;
    }

    /// <summary>JSON shape of one Pixel Pass tier.</summary>
    [Serializable]
    public sealed class PassTierDto
    {
        /// <summary>Stars needed; <see cref="EventsJson.MissingValue"/> when absent (or written with the pre-D71 name keys).</summary>
        public int stars = EventsJson.MissingValue;

        /// <summary>Free-track rewards.</summary>
        public RewardDto[] free = new RewardDto[0];

        /// <summary>Paid-track rewards.</summary>
        public RewardDto[] paid = new RewardDto[0];
    }

    /// <summary>JSON shape of one reward.</summary>
    [Serializable]
    public sealed class RewardDto
    {
        /// <summary>Meta.RewardKind by name: Coins, Booster or UnlimitedHeartsMinutes.</summary>
        public string kind = string.Empty;

        /// <summary>Coins, booster count or minutes.</summary>
        public int amount;

        /// <summary>Meta.BoosterId by name, for Booster rewards only.</summary>
        public string booster = string.Empty;
    }
}
