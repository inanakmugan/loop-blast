using System;
using System.Collections.Generic;

namespace LoopBlast.Meta
{
    /// <summary>Per-level history: finished attempts, wins and the best (shortest) winning time.</summary>
    public readonly struct LevelRecord : IEquatable<LevelRecord>
    {
        /// <summary>Value meaning "never won".</summary>
        public const int NoBestTicks = -1;

        /// <summary>Creates a record; throws on negative counts or wins above attempts.</summary>
        public LevelRecord(int attempts, int wins, int bestTicks)
        {
            if (attempts < 0 || wins < 0 || wins > attempts)
            {
                throw new ArgumentException($"Invalid record: {wins} wins in {attempts} attempts.");
            }

            if (bestTicks < NoBestTicks || (wins == 0) != (bestTicks == NoBestTicks))
            {
                throw new ArgumentException($"Best ticks {bestTicks} do not match {wins} wins.");
            }

            Attempts = attempts;
            Wins = wins;
            BestTicks = bestTicks;
        }

        /// <summary>Finished attempts (wins and losses).</summary>
        public int Attempts { get; }

        /// <summary>Wins.</summary>
        public int Wins { get; }

        /// <summary>Fewest simulation ticks of any win, or <see cref="NoBestTicks"/>.</summary>
        public int BestTicks { get; }

        /// <inheritdoc />
        public bool Equals(LevelRecord other) => Attempts == other.Attempts && Wins == other.Wins && BestTicks == other.BestTicks;

        /// <inheritdoc />
        public override bool Equals(object obj) => obj is LevelRecord other && Equals(other);

        /// <inheritdoc />
        public override int GetHashCode() => (Attempts * 397 ^ Wins) * 31 + BestTicks;
    }

    /// <summary>
    /// Campaign progress: highest completed level and a record per level. The
    /// current level (the next to play, the map's node with the PLAY pill) drives
    /// every unlock. Immutable.
    /// </summary>
    public sealed class Progression
    {
        private readonly LevelRecord[] records;

        /// <summary>Creates progress; <paramref name="records"/> index 0 is level 1, one per campaign level.</summary>
        public Progression(int highestCompleted, IReadOnlyList<LevelRecord> records)
        {
            if (records == null || records.Count == 0)
            {
                throw new ArgumentException("Progression needs one record per level.", nameof(records));
            }

            if (highestCompleted < 0 || highestCompleted > records.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(highestCompleted), highestCompleted, $"Must be 0..{records.Count}.");
            }

            HighestCompleted = highestCompleted;
            this.records = new LevelRecord[records.Count];
            for (var i = 0; i < records.Count; i++)
            {
                this.records[i] = records[i];
            }
        }

        /// <summary>A new player's progress over <paramref name="levelCount"/> levels.</summary>
        public static Progression New(int levelCount)
        {
            if (levelCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(levelCount), levelCount, "Level count must be at least 1.");
            }

            return new Progression(0, new LevelRecord[levelCount].Fill(new LevelRecord(0, 0, LevelRecord.NoBestTicks)));
        }

        /// <summary>Highest level won (0 before the first win).</summary>
        public int HighestCompleted { get; }

        /// <summary>Levels in the campaign.</summary>
        public int LevelCount => records.Length;

        /// <summary>All records, index 0 is level 1.</summary>
        public IReadOnlyList<LevelRecord> Records => records;

        /// <summary>The next level to play; stays on the last level once the campaign is done.</summary>
        public int CurrentLevel => Math.Min(HighestCompleted + 1, LevelCount);

        /// <summary>True when every level has been won.</summary>
        public bool IsCampaignComplete => HighestCompleted == LevelCount;

        /// <summary>Whether <paramref name="level"/> may be started: any won level or the current one.</summary>
        public bool CanPlay(int level) => level >= 1 && level <= CurrentLevel;

        /// <summary>Record of <paramref name="level"/>; throws outside the campaign.</summary>
        public LevelRecord RecordOf(int level) => records[IndexOf(level)];

        /// <summary>Tier of <paramref name="level"/> from the campaign's tier table.</summary>
        public static DifficultyTier TierOf(LevelTierTable table, int level) => table.TierOf(level);

        /// <summary>Records a win in <paramref name="ticks"/> simulation ticks; throws when the level is not playable.</summary>
        public Progression RecordWin(int level, int ticks)
        {
            RequirePlayable(level);
            if (ticks < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(ticks), ticks, "Ticks cannot be negative.");
            }

            var index = IndexOf(level);
            var old = records[index];
            var best = old.BestTicks == LevelRecord.NoBestTicks ? ticks : Math.Min(old.BestTicks, ticks);
            var next = (LevelRecord[])records.Clone();
            next[index] = new LevelRecord(old.Attempts + 1, old.Wins + 1, best);
            return new Progression(Math.Max(HighestCompleted, level), next);
        }

        /// <summary>Records a lost or abandoned attempt; throws when the level is not playable.</summary>
        public Progression RecordLoss(int level)
        {
            RequirePlayable(level);
            var index = IndexOf(level);
            var old = records[index];
            var next = (LevelRecord[])records.Clone();
            next[index] = new LevelRecord(old.Attempts + 1, old.Wins, old.BestTicks);
            return new Progression(HighestCompleted, next);
        }

        /// <summary>
        /// Development tool (the map's Dev panel, Module 33): progress with
        /// <paramref name="level"/> as the current level, every level before it
        /// counted as won (the map draws won nodes from <see cref="HighestCompleted"/>).
        /// The level records are kept as they are: no win, attempt or best time is
        /// invented. Throws outside 1..<see cref="LevelCount"/>.
        /// </summary>
        public Progression WithCurrentLevel(int level)
        {
            IndexOf(level);
            return level - 1 == HighestCompleted ? this : new Progression(level - 1, records);
        }

        /// <summary>
        /// The same progress over a campaign of <paramref name="levelCount"/> levels:
        /// new levels start empty, removed levels are dropped and the highest
        /// completed level is capped. Used when a save predates a campaign change.
        /// </summary>
        public Progression WithLevelCount(int levelCount)
        {
            if (levelCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(levelCount), levelCount, "Level count must be at least 1.");
            }

            if (levelCount == records.Length)
            {
                return this;
            }

            var next = new LevelRecord[levelCount].Fill(new LevelRecord(0, 0, LevelRecord.NoBestTicks));
            Array.Copy(records, next, Math.Min(levelCount, records.Length));
            return new Progression(Math.Min(HighestCompleted, levelCount), next);
        }

        private void RequirePlayable(int level)
        {
            if (!CanPlay(level))
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, $"Level {level} is not playable; current is {CurrentLevel}.");
            }
        }

        private int IndexOf(int level)
        {
            if (level < 1 || level > records.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, $"Level must be 1..{records.Length}.");
            }

            return level - 1;
        }
    }

    internal static class ArrayFill
    {
        internal static T[] Fill<T>(this T[] array, T value)
        {
            for (var i = 0; i < array.Length; i++)
            {
                array[i] = value;
            }

            return array;
        }
    }
}
