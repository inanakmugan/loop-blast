using System;
using System.Collections.Generic;

namespace LoopBlast.Meta
{
    /// <summary>Which part of the game a <see cref="Feature"/> belongs to.</summary>
    public enum FeatureCategory
    {
        /// <summary>Forced tutorial steps of the first levels.</summary>
        Tutorial = 0,

        /// <summary>A booster on the booster bar.</summary>
        Booster = 1,

        /// <summary>A Queue feature (Surprise Shooter, links, Locks, Tube).</summary>
        QueueFeature = 2,

        /// <summary>A Board Element.</summary>
        BoardElement = 3,

        /// <summary>A difficulty tier.</summary>
        Tier = 4,

        /// <summary>A meta screen or event.</summary>
        MetaScreen = 5
    }

    /// <summary>
    /// Everything that unlocks at a level (D27, D57). One entry per intro card or
    /// gate; the level for each lives in <see cref="UnlockSchedule"/>, never in code.
    /// </summary>
    public enum Feature
    {
        /// <summary>Tutorial: pick a Shooter.</summary>
        TutorialPickShooter,

        /// <summary>Tutorial: five Trays.</summary>
        TutorialFiveTrays,

        /// <summary>Tutorial: Slots full.</summary>
        TutorialSlotsFull,

        /// <summary>Booster: Add Tray.</summary>
        AddTray,

        /// <summary>Booster: Hand.</summary>
        Hand,

        /// <summary>Booster: Shuffle.</summary>
        Shuffle,

        /// <summary>Booster: Super Shooter.</summary>
        SuperShooter,

        /// <summary>Queue: Surprise Shooter.</summary>
        SurpriseShooter,

        /// <summary>Queue: Linked Shooter.</summary>
        LinkedShooter,

        /// <summary>Queue: Locks (with Keys on the Board).</summary>
        Lock,

        /// <summary>Queue: Shooter Tube.</summary>
        ShooterTube,

        /// <summary>Board: Hard Pixel.</summary>
        HardPixel,

        /// <summary>Board: Key.</summary>
        Key,

        /// <summary>Board: Door.</summary>
        Door,

        /// <summary>Board: Pixel Pipe.</summary>
        PixelPipe,

        /// <summary>Board: Surprise Pixel.</summary>
        SurprisePixel,

        /// <summary>Board: Snake.</summary>
        Snake,

        /// <summary>Board: Wall.</summary>
        Wall,

        /// <summary>Board: Ice Block.</summary>
        IceBlock,

        /// <summary>Board: Plank and Hammer.</summary>
        PlankAndHammer,

        /// <summary>Board: Pixel Pipe colour chains.</summary>
        PipeColourChains,

        /// <summary>Tier: first Hard level.</summary>
        HardTier,

        /// <summary>Tier: first Very Hard level.</summary>
        VeryHardTier,

        /// <summary>Meta: daily rewards.</summary>
        DailyRewards,

        /// <summary>Meta: Win Streak event.</summary>
        WinStreak,

        /// <summary>Meta: Pixel Pass event.</summary>
        PixelPass,

        /// <summary>Meta: the win screen's x2 for a representative ad (D67), offered when the level won is at least this one.</summary>
        WinAdDouble
    }

    /// <summary>One schedule row: a feature and the level where it first appears.</summary>
    public readonly struct UnlockEntry
    {
        /// <summary>Creates a row; throws when the level is below 1.</summary>
        public UnlockEntry(Feature feature, int level)
        {
            if (level < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, $"Unlock level of {feature} must be at least 1.");
            }

            Feature = feature;
            Level = level;
        }

        /// <summary>The feature.</summary>
        public Feature Feature { get; }

        /// <summary>The level where it first appears (its intro level).</summary>
        public int Level { get; }
    }

    /// <summary>
    /// The unlock schedule as data (D27: never hardcoded; D57: the 40-level
    /// schedule). A feature is unlocked once the player's current level (the next
    /// level to play) reaches its level. Immutable; build another to tune it.
    /// </summary>
    public sealed class UnlockSchedule
    {
        private readonly int[] levels;
        private readonly UnlockEntry[] entries;

        /// <summary>
        /// Builds a schedule. Every <see cref="Feature"/> must appear exactly once,
        /// otherwise this throws naming the feature.
        /// </summary>
        public UnlockSchedule(IEnumerable<UnlockEntry> rows)
        {
            if (rows == null)
            {
                throw new ArgumentNullException(nameof(rows));
            }

            var values = (Feature[])Enum.GetValues(typeof(Feature));
            levels = new int[values.Length];
            var list = new List<UnlockEntry>();
            foreach (var row in rows)
            {
                var index = (int)row.Feature;
                if (index < 0 || index >= levels.Length)
                {
                    throw new ArgumentException($"Unknown feature {row.Feature}.", nameof(rows));
                }

                if (levels[index] != 0)
                {
                    throw new ArgumentException($"Feature {row.Feature} is scheduled twice.", nameof(rows));
                }

                levels[index] = row.Level;
                list.Add(row);
            }

            foreach (var feature in values)
            {
                if (levels[(int)feature] == 0)
                {
                    throw new ArgumentException($"Feature {feature} has no unlock level.", nameof(rows));
                }
            }

            entries = list.ToArray();
        }

        /// <summary>
        /// The D57 schedule; meta screens as in D27 ("daily rewards after 3" is
        /// level 4 as the current level, Win Streak 9, Pixel Pass 15).
        /// </summary>
        public static readonly UnlockSchedule Default = new UnlockSchedule(new[]
        {
            new UnlockEntry(Feature.TutorialPickShooter, 1),
            new UnlockEntry(Feature.TutorialFiveTrays, 2),
            new UnlockEntry(Feature.TutorialSlotsFull, 3),
            new UnlockEntry(Feature.AddTray, 4),
            new UnlockEntry(Feature.SurpriseShooter, 5),
            new UnlockEntry(Feature.Hand, 6),
            new UnlockEntry(Feature.LinkedShooter, 7),
            new UnlockEntry(Feature.Shuffle, 8),
            new UnlockEntry(Feature.HardPixel, 10),
            new UnlockEntry(Feature.HardTier, 10),
            new UnlockEntry(Feature.SuperShooter, 11),
            new UnlockEntry(Feature.Lock, 13),
            new UnlockEntry(Feature.Key, 13),
            new UnlockEntry(Feature.Door, 16),
            new UnlockEntry(Feature.PixelPipe, 19),
            new UnlockEntry(Feature.SurprisePixel, 22),
            new UnlockEntry(Feature.Snake, 25),
            new UnlockEntry(Feature.Wall, 28),
            new UnlockEntry(Feature.VeryHardTier, 28),
            new UnlockEntry(Feature.ShooterTube, 31),
            new UnlockEntry(Feature.IceBlock, 33),
            new UnlockEntry(Feature.PlankAndHammer, 35),
            new UnlockEntry(Feature.PipeColourChains, 37),
            new UnlockEntry(Feature.DailyRewards, 4),
            new UnlockEntry(Feature.WinStreak, 9),
            new UnlockEntry(Feature.PixelPass, 15),
            new UnlockEntry(Feature.WinAdDouble, 10)
        });

        /// <summary>All rows in the order given.</summary>
        public IReadOnlyList<UnlockEntry> Entries => entries;

        /// <summary>The level where <paramref name="feature"/> first appears.</summary>
        public int LevelOf(Feature feature) => levels[(int)feature];

        /// <summary>True once <paramref name="currentLevel"/> has reached the feature's level.</summary>
        public bool IsUnlocked(Feature feature, int currentLevel) => currentLevel >= LevelOf(feature);

        /// <summary>Features whose intro is <paramref name="level"/>, in <see cref="Feature"/> order (intro cards).</summary>
        public IReadOnlyList<Feature> IntroducedAt(int level)
        {
            var result = new List<Feature>();
            for (var i = 0; i < levels.Length; i++)
            {
                if (levels[i] == level)
                {
                    result.Add((Feature)i);
                }
            }

            return result;
        }

        /// <summary>The category of <paramref name="feature"/>.</summary>
        public static FeatureCategory CategoryOf(Feature feature)
        {
            switch (feature)
            {
                case Feature.TutorialPickShooter:
                case Feature.TutorialFiveTrays:
                case Feature.TutorialSlotsFull:
                    return FeatureCategory.Tutorial;
                case Feature.AddTray:
                case Feature.Hand:
                case Feature.Shuffle:
                case Feature.SuperShooter:
                    return FeatureCategory.Booster;
                case Feature.SurpriseShooter:
                case Feature.LinkedShooter:
                case Feature.Lock:
                case Feature.ShooterTube:
                    return FeatureCategory.QueueFeature;
                case Feature.HardTier:
                case Feature.VeryHardTier:
                    return FeatureCategory.Tier;
                case Feature.DailyRewards:
                case Feature.WinStreak:
                case Feature.PixelPass:
                case Feature.WinAdDouble:
                    return FeatureCategory.MetaScreen;
                default:
                    return FeatureCategory.BoardElement;
            }
        }
    }
}
