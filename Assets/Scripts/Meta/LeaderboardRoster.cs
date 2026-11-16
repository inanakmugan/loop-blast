using System;
using System.Collections.Generic;

namespace LoopBlast.Meta
{
    /// <summary>
    /// What the representative leaderboard is generated from (Module 36, D70): a seed, how many invented players,
    /// the range of levels they have completed, two word lists whose pairs make their names, and the player's own
    /// row label. Read from the leaderboard data file; <see cref="Validate"/> lists everything wrong with it.
    /// </summary>
    public sealed class LeaderboardSettings
    {
        private readonly string[] firstWords;
        private readonly string[] secondWords;

        /// <summary>Creates settings; nothing is checked here (see <see cref="Validate"/>).</summary>
        public LeaderboardSettings(int seed, int playerCount, int minLevels, int maxLevels, IReadOnlyList<string> firstWords,
            IReadOnlyList<string> secondWords, string playerName)
        {
            Seed = seed;
            PlayerCount = playerCount;
            MinLevels = minLevels;
            MaxLevels = maxLevels;
            this.firstWords = Copy(firstWords);
            this.secondWords = Copy(secondWords);
            PlayerName = playerName ?? string.Empty;
        }

        /// <summary>The generator's seed: the same seed always gives the same players.</summary>
        public int Seed { get; }

        /// <summary>Invented players on the board (the player's own row comes on top of these).</summary>
        public int PlayerCount { get; }

        /// <summary>Fewest levels an invented player has completed.</summary>
        public int MinLevels { get; }

        /// <summary>Most levels an invented player has completed (at most the campaign's size).</summary>
        public int MaxLevels { get; }

        /// <summary>First halves of the invented names ("Sunny").</summary>
        public IReadOnlyList<string> FirstWords => firstWords;

        /// <summary>Second halves of the invented names ("Otter").</summary>
        public IReadOnlyList<string> SecondWords => secondWords;

        /// <summary>The label of the player's own row.</summary>
        public string PlayerName { get; }

        /// <summary>The name made of first word <paramref name="first"/> and second word <paramref name="second"/>.</summary>
        public string NameOf(int first, int second) => firstWords[first] + " " + secondWords[second];

        /// <summary>
        /// Every problem, named: no players, more players than distinct names, levels outside 0..<paramref name="levelCount"/>
        /// or min above max, an empty or repeated word, an empty player name or one an invented player could have.
        /// Empty when the settings are usable.
        /// </summary>
        public IReadOnlyList<string> Validate(int levelCount)
        {
            var errors = new List<string>();
            if (PlayerCount < 1)
            {
                errors.Add($"The leaderboard needs at least one invented player (has {PlayerCount}).");
            }

            if (MinLevels < 0 || MaxLevels > levelCount || MinLevels > MaxLevels)
            {
                errors.Add($"Levels completed must satisfy 0 <= min <= max <= {levelCount} (min {MinLevels}, max {MaxLevels}).");
            }

            CheckWords(firstWords, "first", errors);
            CheckWords(secondWords, "second", errors);
            var names = (long)firstWords.Length * secondWords.Length;
            if (PlayerCount > names)
            {
                errors.Add($"{PlayerCount} players need {PlayerCount} distinct names; the word lists make {names}.");
            }

            if (string.IsNullOrWhiteSpace(PlayerName))
            {
                errors.Add("The player's row has no name.");
            }
            else
            {
                for (var f = 0; f < firstWords.Length; f++)
                {
                    for (var s = 0; s < secondWords.Length; s++)
                    {
                        if (string.Equals(NameOf(f, s), PlayerName, StringComparison.Ordinal))
                        {
                            errors.Add($"The player name '{PlayerName}' is also an invented name.");
                        }
                    }
                }
            }

            return errors;
        }

        private static void CheckWords(string[] words, string which, List<string> errors)
        {
            if (words.Length == 0)
            {
                errors.Add($"The {which} word list is empty.");
            }

            for (var i = 0; i < words.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(words[i]))
                {
                    errors.Add($"The {which} word {i + 1} is empty.");
                    continue;
                }

                for (var j = 0; j < i; j++)
                {
                    if (string.Equals(words[i], words[j], StringComparison.Ordinal))
                    {
                        errors.Add($"The {which} word '{words[i]}' is listed twice.");
                    }
                }
            }
        }

        private static string[] Copy(IReadOnlyList<string> source)
        {
            var list = source ?? new string[0];
            var copy = new string[list.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = list[i] ?? string.Empty;
            }

            return copy;
        }
    }

    /// <summary>One row of the leaderboard: a name, the levels completed, and whether it is the player.</summary>
    public readonly struct LeaderboardEntry
    {
        /// <summary>Creates a row.</summary>
        public LeaderboardEntry(string name, int levelsCompleted, bool isPlayer)
        {
            Name = name ?? string.Empty;
            LevelsCompleted = levelsCompleted;
            IsPlayer = isPlayer;
        }

        /// <summary>The shown name.</summary>
        public string Name { get; }

        /// <summary>Levels completed: the score (D24, one per level won).</summary>
        public int LevelsCompleted { get; }

        /// <summary>Whether this is the player's own row.</summary>
        public bool IsPlayer { get; }
    }

    /// <summary>
    /// The representative leaderboard's invented players (Module 36, D70: no server, a fixed list from a seed).
    /// Names are drawn without repeats from the word pairs, levels completed evenly from the settings' range, both
    /// with a small SplitMix64 generator of its own (not System.Random), so every runtime builds the same list.
    /// Rows are sorted by levels completed, most first, then by name. The player goes in by levels completed,
    /// above every invented player with the same count. Immutable.
    /// </summary>
    public sealed class LeaderboardRoster
    {
        private readonly LeaderboardEntry[] entries;

        private LeaderboardRoster(LeaderboardEntry[] entries, string playerName)
        {
            this.entries = entries;
            PlayerName = playerName;
        }

        /// <summary>The invented players, sorted.</summary>
        public IReadOnlyList<LeaderboardEntry> Entries => entries;

        /// <summary>The label of the player's row.</summary>
        public string PlayerName { get; }

        /// <summary>
        /// Generates the roster of <paramref name="settings"/>; throws naming the first problem when they do not
        /// validate against a campaign of <paramref name="levelCount"/> levels.
        /// </summary>
        public static LeaderboardRoster Generate(LeaderboardSettings settings, int levelCount)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            var errors = settings.Validate(levelCount);
            if (errors.Count > 0)
            {
                throw new ArgumentException($"Leaderboard settings are invalid: {errors[0]}", nameof(settings));
            }

            var random = new SplitMix64(unchecked((ulong)settings.Seed));
            var seconds = settings.SecondWords.Count;
            var names = new int[settings.FirstWords.Count * seconds];
            for (var i = 0; i < names.Length; i++)
            {
                names[i] = i;
            }

            var list = new LeaderboardEntry[settings.PlayerCount];
            var span = settings.MaxLevels - settings.MinLevels + 1;
            for (var i = 0; i < list.Length; i++)
            {
                // A partial Fisher-Yates shuffle: the first PlayerCount pairs after it are distinct.
                var pick = i + random.NextBelow(names.Length - i);
                var name = names[pick];
                names[pick] = names[i];
                names[i] = name;
                var levels = settings.MinLevels + random.NextBelow(span);
                list[i] = new LeaderboardEntry(settings.NameOf(name / seconds, name % seconds), levels, false);
            }

            Array.Sort(list, Compare);
            return new LeaderboardRoster(list, settings.PlayerName);
        }

        /// <summary>The 0-based row of a player with <paramref name="levelsCompleted"/>: above every invented player with as many.</summary>
        public int PlayerIndex(int levelsCompleted)
        {
            var index = 0;
            while (index < entries.Length && entries[index].LevelsCompleted > levelsCompleted)
            {
                index++;
            }

            return index;
        }

        /// <summary>Every row with the player's inserted at <see cref="PlayerIndex"/>.</summary>
        public IReadOnlyList<LeaderboardEntry> WithPlayer(int levelsCompleted)
        {
            var index = PlayerIndex(levelsCompleted);
            var rows = new LeaderboardEntry[entries.Length + 1];
            Array.Copy(entries, 0, rows, 0, index);
            rows[index] = new LeaderboardEntry(PlayerName, levelsCompleted, true);
            Array.Copy(entries, index, rows, index + 1, entries.Length - index);
            return rows;
        }

        private static int Compare(LeaderboardEntry a, LeaderboardEntry b)
        {
            var byLevels = b.LevelsCompleted.CompareTo(a.LevelsCompleted);
            return byLevels != 0 ? byLevels : string.CompareOrdinal(a.Name, b.Name);
        }

        // SplitMix64 (Steele, Lea, Flood 2014): tiny, fast and the same on every runtime.
        private struct SplitMix64
        {
            private const ulong Gamma = 0x9E3779B97F4A7C15UL;
            private const ulong MixA = 0xBF58476D1CE4E5B9UL;
            private const ulong MixB = 0x94D049BB133111EBUL;
            private ulong state;

            public SplitMix64(ulong seed)
            {
                state = seed;
            }

            // 0 <= result < bound; the modulo bias is far below anything a generated list could show.
            public int NextBelow(int bound) => (int)(Next() % (ulong)bound);

            private ulong Next()
            {
                unchecked
                {
                    state += Gamma;
                    var z = state;
                    z = (z ^ (z >> 30)) * MixA;
                    z = (z ^ (z >> 27)) * MixB;
                    return z ^ (z >> 31);
                }
            }
        }
    }
}
