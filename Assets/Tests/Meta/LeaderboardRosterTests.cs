using System;
using System.Collections.Generic;
using System.Linq;
using LoopBlast.Meta;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>Module 36 (D70): the representative leaderboard's invented players from a seed.</summary>
    public sealed class LeaderboardRosterTests
    {
        private const int Campaign = 50;

        private static readonly string[] First = { "Sunny", "Mint", "Turbo", "Lucky", "Fuzzy", "Brave", "Jolly", "Swift" };
        private static readonly string[] Second = { "Otter", "Comet", "Panda", "Rocket", "Pebble", "Falcon", "Muffin", "Tiger" };

        private static LeaderboardSettings Settings(int seed = 7, int count = 49, int min = 0, int max = Campaign, string[] first = null,
            string[] second = null) =>
            new LeaderboardSettings(seed, count, min, max, first ?? First, second ?? Second);

        [Test]
        public void Generate_SameSeed_SameList()
        {
            var a = LeaderboardRoster.Generate(Settings(), Campaign).Entries;
            var b = LeaderboardRoster.Generate(Settings(), Campaign).Entries;

            CollectionAssert.AreEqual(a.Select(e => e.Name + ":" + e.LevelsCompleted), b.Select(e => e.Name + ":" + e.LevelsCompleted));
        }

        [Test]
        public void Generate_OtherSeed_OtherList()
        {
            var a = LeaderboardRoster.Generate(Settings(seed: 1), Campaign).Entries;
            var b = LeaderboardRoster.Generate(Settings(seed: 2), Campaign).Entries;

            CollectionAssert.AreNotEqual(a.Select(e => e.Name + ":" + e.LevelsCompleted), b.Select(e => e.Name + ":" + e.LevelsCompleted));
        }

        // A fixed list: the generator is SplitMix64, so this exact first row holds on every runtime (CI and Unity alike).
        [Test]
        public void Generate_Seed7_PinnedRows()
        {
            var entries = LeaderboardRoster.Generate(Settings(), Campaign).Entries;

            Assert.AreEqual(49, entries.Count);
            Assert.AreEqual("Fuzzy Comet", entries[0].Name);
            Assert.AreEqual(50, entries[0].LevelsCompleted);
            Assert.AreEqual("Swift Comet", entries[48].Name);
            Assert.AreEqual(3, entries[48].LevelsCompleted);
        }

        [Test]
        public void Generate_NamesDistinctAndFromTheWordLists()
        {
            var entries = LeaderboardRoster.Generate(Settings(count: 64), Campaign).Entries;

            Assert.AreEqual(64, entries.Select(e => e.Name).Distinct().Count(), "every pair once");
            foreach (var entry in entries)
            {
                var parts = entry.Name.Split(' ');
                Assert.AreEqual(2, parts.Length, entry.Name);
                CollectionAssert.Contains(First, parts[0]);
                CollectionAssert.Contains(Second, parts[1]);
                Assert.IsFalse(entry.IsPlayer);
            }
        }

        [Test]
        public void Generate_LevelsWithinRangeAndSpread()
        {
            var entries = LeaderboardRoster.Generate(Settings(count: 64, min: 5, max: 40), Campaign).Entries;

            Assert.IsTrue(entries.All(e => e.LevelsCompleted >= 5 && e.LevelsCompleted <= 40));
            Assert.Greater(entries.Select(e => e.LevelsCompleted).Distinct().Count(), 10, "spread, not clumped");
        }

        [Test]
        public void Generate_SortedByLevelsThenName()
        {
            var entries = LeaderboardRoster.Generate(Settings(), Campaign).Entries;

            for (var i = 1; i < entries.Count; i++)
            {
                var a = entries[i - 1];
                var b = entries[i];
                Assert.IsTrue(a.LevelsCompleted > b.LevelsCompleted
                    || (a.LevelsCompleted == b.LevelsCompleted && string.CompareOrdinal(a.Name, b.Name) < 0), $"row {i}");
            }
        }

        [Test]
        public void PlayerIndex_AboveTies()
        {
            var roster = LeaderboardRoster.Generate(Settings(count: 64), Campaign);
            var levels = roster.Entries[10].LevelsCompleted;

            var index = roster.PlayerIndex(levels);

            Assert.AreEqual(roster.Entries.Count(e => e.LevelsCompleted > levels), index);
            Assert.AreEqual(levels, roster.Entries[index].LevelsCompleted, "the first invented player with as many sits under the player");
        }

        [TestCase(0)]
        [TestCase(25)]
        [TestCase(Campaign)]
        public void WithPlayer_InsertedOnceAtPlayerIndex(int levels)
        {
            var roster = LeaderboardRoster.Generate(Settings(), Campaign);

            var rows = roster.WithPlayer(levels, "Ada");

            Assert.AreEqual(roster.Entries.Count + 1, rows.Count);
            Assert.AreEqual(1, rows.Count(r => r.IsPlayer));
            var player = rows[roster.PlayerIndex(levels)];
            Assert.IsTrue(player.IsPlayer);
            Assert.AreEqual("Ada", player.Name, "Module 47: the player's row carries the profile name");
            Assert.AreEqual(levels, player.LevelsCompleted);
        }

        [Test]
        public void WithPlayer_AboveEveryone_FirstRow()
        {
            var roster = LeaderboardRoster.Generate(Settings(max: 30), Campaign);

            Assert.IsTrue(roster.WithPlayer(31, "Ada")[0].IsPlayer);
        }

        [Test]
        public void WithPlayer_BelowEveryone_LastRow()
        {
            var roster = LeaderboardRoster.Generate(Settings(min: 3), Campaign);

            var rows = roster.WithPlayer(0, "Ada");

            Assert.IsTrue(rows[rows.Count - 1].IsPlayer);
        }

        [Test]
        public void Validate_Usable_Empty()
        {
            CollectionAssert.IsEmpty(Settings().Validate(Campaign));
        }

        [Test]
        public void Validate_Problems_EachNamed()
        {
            Assert.IsNotEmpty(Settings(count: 0).Validate(Campaign), "no players");
            Assert.IsNotEmpty(Settings(count: 65).Validate(Campaign), "more players than names");
            Assert.IsNotEmpty(Settings(min: 10, max: 5).Validate(Campaign), "min above max");
            Assert.IsNotEmpty(Settings(max: Campaign + 1).Validate(Campaign), "past the campaign");
            Assert.IsNotEmpty(Settings(min: -1).Validate(Campaign), "negative");
            Assert.IsNotEmpty(Settings(first: new string[0]).Validate(Campaign), "no first words");
            Assert.IsNotEmpty(Settings(second: new[] { "Otter", "Otter" }, count: 2).Validate(Campaign), "a word twice");
            Assert.IsNotEmpty(Settings(first: new[] { "Mint", "" }).Validate(Campaign), "an empty word");
        }

        // Module 47 (D82): the player's row shows whatever name the profile holds, an invented name included.
        [Test]
        public void WithPlayer_NameOfAnInventedPlayer_StillOnePlayerRow()
        {
            var roster = LeaderboardRoster.Generate(Settings(), Campaign);

            var rows = roster.WithPlayer(25, roster.Entries[0].Name);

            Assert.AreEqual(1, rows.Count(r => r.IsPlayer));
        }

        [Test]
        public void Generate_Invalid_Throws()
        {
            Assert.Throws<ArgumentException>(() => LeaderboardRoster.Generate(Settings(count: 0), Campaign));
        }

        [Test]
        public void Generate_AllNames_UsesEveryPairOnce()
        {
            var entries = LeaderboardRoster.Generate(Settings(count: First.Length * Second.Length), Campaign).Entries;

            var names = new HashSet<string>(entries.Select(e => e.Name));
            Assert.AreEqual(First.Length * Second.Length, names.Count);
        }
    }
}
