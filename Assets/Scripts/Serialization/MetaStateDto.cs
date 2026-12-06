using System;

namespace LoopBlast.Serialization
{
    /// <summary>
    /// JSON shape of the saved Meta snapshot (Module 31). Public fields because
    /// JsonUtility needs them. Every number starts at a sentinel
    /// (<see cref="MetaStateMapper.MissingValue"/>, <see cref="MetaStateMapper.MissingTicks"/>),
    /// so a key absent from an older save is told apart from a written value and
    /// <see cref="MetaStateMapper"/> gives it the new player's value (the Module 29
    /// sentinel lesson). Absent booleans read false, the new player's value of
    /// every flag here. Times are UTC ticks.
    /// </summary>
    [Serializable]
    public sealed class MetaStateDto
    {
        /// <summary>Snapshot format (<see cref="Platform.MetaState.CurrentFormatVersion"/>).</summary>
        public int formatVersion = MetaStateMapper.MissingValue;

        /// <summary>Coins in the wallet.</summary>
        public int coins = MetaStateMapper.MissingValue;

        /// <summary>Hearts and their timers.</summary>
        public HeartsDto hearts = new HeartsDto();

        /// <summary>Booster counts and intro flags.</summary>
        public BoostersDto boosters = new BoostersDto();

        /// <summary>Campaign progress.</summary>
        public ProgressionDto progression = new ProgressionDto();

        /// <summary>Continue pricing state.</summary>
        public ContinuesDto continues = new ContinuesDto();

        /// <summary>Daily rewards state.</summary>
        public DailyDto daily = new DailyDto();

        /// <summary>Progress per event.</summary>
        public EventProgressDto[] events = new EventProgressDto[0];

        /// <summary>Level of the attempt not yet won or lost, 0 for none.</summary>
        public int pendingAttempt = MetaStateMapper.MissingValue;

        /// <summary>Tutorial steps done and intro cards seen (format 2, Module 35).</summary>
        public TutorialsDto tutorials = new TutorialsDto();

        /// <summary>The player's name and avatar choice (Module 47); absent in older saves, which read as a new player's. Format stays 2.</summary>
        public ProfileDto profile = new ProfileDto();
    }

    /// <summary>JSON shape of <see cref="Meta.PlayerProfile"/> (Module 47).</summary>
    [Serializable]
    public sealed class ProfileDto
    {
        /// <summary>The name; empty (absent) reads as the default name. Cleaned again by the name rules on load.</summary>
        public string name = string.Empty;

        /// <summary>The picked avatar's index, or <see cref="Meta.PlayerProfile.NoAvatarChoice"/>; absent reads as no pick.</summary>
        public int avatar = MetaStateMapper.MissingValue;
    }

    /// <summary>JSON shape of <see cref="Meta.TutorialFlags"/>.</summary>
    [Serializable]
    public sealed class TutorialsDto
    {
        /// <summary>Levels with tutorial steps done, parallel to <see cref="stepsDone"/>.</summary>
        public int[] stepLevels = new int[0];

        /// <summary>Steps done per entry of <see cref="stepLevels"/>.</summary>
        public int[] stepsDone = new int[0];

        /// <summary>Feature names (Meta.Feature) whose New Feature card was seen; names survive a reordered enum.</summary>
        public string[] featureCardsSeen = new string[0];

        /// <summary>Whether each booster's intro card was seen, in BoosterId order.</summary>
        public bool[] boosterCardsSeen = new bool[0];

        /// <summary>Every step and card of a level at or below this counts as seen.</summary>
        public int seenThroughLevel = MetaStateMapper.MissingValue;

        /// <summary>Whether the once-only Slots-full step was seen (Module 38 follow-up); absent reads false, format stays 2.</summary>
        public bool slotsFullStepSeen;
    }

    /// <summary>JSON shape of <see cref="Meta.Hearts"/>.</summary>
    [Serializable]
    public sealed class HeartsDto
    {
        /// <summary>Hearts held at the anchor.</summary>
        public int count = MetaStateMapper.MissingValue;

        /// <summary>UTC ticks when the regenerating heart started counting.</summary>
        public long regenAnchorTicks = MetaStateMapper.MissingTicks;

        /// <summary>UTC ticks until which hearts are unlimited.</summary>
        public long unlimitedUntilTicks = MetaStateMapper.MissingTicks;
    }

    /// <summary>JSON shape of <see cref="Meta.BoosterInventory"/>, in BoosterId order.</summary>
    [Serializable]
    public sealed class BoostersDto
    {
        /// <summary>Count per booster.</summary>
        public int[] counts = new int[0];

        /// <summary>Whether each booster's intro grant was claimed.</summary>
        public bool[] introClaimed = new bool[0];
    }

    /// <summary>JSON shape of <see cref="Meta.Progression"/>.</summary>
    [Serializable]
    public sealed class ProgressionDto
    {
        /// <summary>Highest level won.</summary>
        public int highestCompleted = MetaStateMapper.MissingValue;

        /// <summary>One record per level, index 0 is level 1.</summary>
        public LevelRecordDto[] records = new LevelRecordDto[0];
    }

    /// <summary>JSON shape of <see cref="Meta.LevelRecord"/>.</summary>
    [Serializable]
    public sealed class LevelRecordDto
    {
        /// <summary>Finished attempts.</summary>
        public int attempts = MetaStateMapper.MissingValue;

        /// <summary>Wins.</summary>
        public int wins = MetaStateMapper.MissingValue;

        /// <summary>Fewest ticks of a win, or <see cref="Meta.LevelRecord.NoBestTicks"/>.</summary>
        public int bestTicks = MetaStateMapper.MissingValue;
    }

    /// <summary>JSON shape of <see cref="Meta.ContinueTracker"/>.</summary>
    [Serializable]
    public sealed class ContinuesDto
    {
        /// <summary>Whether the game's free continue was used.</summary>
        public bool isFreeContinueUsed;

        /// <summary>Paid continues in the current attempt.</summary>
        public int paidThisAttempt = MetaStateMapper.MissingValue;
    }

    /// <summary>JSON shape of <see cref="Meta.DailyRewards"/>.</summary>
    [Serializable]
    public sealed class DailyDto
    {
        /// <summary>Days claimed in total.</summary>
        public int claimedDays = MetaStateMapper.MissingValue;

        /// <summary>Next calendar day (0-based).</summary>
        public int calendarIndex = MetaStateMapper.MissingValue;

        /// <summary>Day number of the last claim, or <see cref="Meta.DailyRewards.NeverClaimed"/>.</summary>
        public long lastClaimDay = MetaStateMapper.MissingTicks;

        /// <summary>
        /// Day number on which the calendar last opened, or <see cref="Meta.DailyRewards.NeverShown"/> (Module 36).
        /// Absent in older saves, which read as never shown; the format stays 2.
        /// </summary>
        public long lastShownDay = MetaStateMapper.MissingTicks;
    }

    /// <summary>JSON shape of <see cref="Meta.EventProgress"/>.</summary>
    [Serializable]
    public sealed class EventProgressDto
    {
        /// <summary>Event id.</summary>
        public string eventId = string.Empty;

        /// <summary>Points.</summary>
        public int points = MetaStateMapper.MissingValue;

        /// <summary>Free-track tiers paid out.</summary>
        public int freeTiersPaid = MetaStateMapper.MissingValue;

        /// <summary>Paid-track tiers paid out.</summary>
        public int paidTiersPaid = MetaStateMapper.MissingValue;

        /// <summary>Whether the paid track is owned.</summary>
        public bool hasPaidTrack;

        /// <summary>The most points reached (Module 47); absent in older saves, which start it at <see cref="points"/>. Format stays 2.</summary>
        public int bestPoints = MetaStateMapper.MissingValue;
    }
}
