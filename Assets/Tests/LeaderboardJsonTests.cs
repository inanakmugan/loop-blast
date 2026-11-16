using System;
using System.Linq;
using LoopBlast.Meta;
using LoopBlast.Serialization;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>The leaderboard data file (Module 36): reading, refused text, and the shipped file for the campaign.</summary>
    public sealed class LeaderboardJsonTests
    {
        private const string Small =
            "{\"formatVersion\":1,\"seed\":42,\"playerCount\":3,\"minLevels\":2,\"maxLevels\":9,\"playerName\":\"Me\"," +
            "\"firstWords\":[\"Mint\",\"Neon\"],\"secondWords\":[\"Otter\",\"Comet\"]}";

        [Test]
        public void Read_EveryField_Mapped()
        {
            var settings = LeaderboardJson.Read(Small);

            Assert.AreEqual(42, settings.Seed);
            Assert.AreEqual(3, settings.PlayerCount);
            Assert.AreEqual(2, settings.MinLevels);
            Assert.AreEqual(9, settings.MaxLevels);
            Assert.AreEqual("Me", settings.PlayerName);
            CollectionAssert.AreEqual(new[] { "Mint", "Neon" }, settings.FirstWords);
            CollectionAssert.AreEqual(new[] { "Otter", "Comet" }, settings.SecondWords);
        }

        [TestCase("")]
        [TestCase("{\"formatVersion\":2}")]
        [TestCase("{\"seed\":1}")]
        public void Read_NotTheFile_Throws(string json)
        {
            Assert.Throws<FormatException>(() => LeaderboardJson.Read(json));
        }

        [Test]
        public void Read_MissingWords_ReadsButDoesNotValidate()
        {
            var settings = LeaderboardJson.Read("{\"formatVersion\":1,\"playerCount\":1,\"maxLevels\":5,\"playerName\":\"Me\"}");

            Assert.IsNotEmpty(settings.Validate(LevelTierTable.Default.LevelCount));
        }

        // Plan review answer 8: 49 invented players plus you, levels spread evenly from 0 to 50, "You" as the player.
        [Test]
        public void ShippedFile_ReadsAndValidatesForTheCampaign()
        {
            var settings = LeaderboardJson.Read(SimTestHelpers.ShippedLeaderboardJson());

            CollectionAssert.IsEmpty(settings.Validate(LevelTierTable.Default.LevelCount));
            Assert.AreEqual(49, settings.PlayerCount);
            Assert.AreEqual(0, settings.MinLevels);
            Assert.AreEqual(LevelTierTable.Default.LevelCount, settings.MaxLevels);
            Assert.AreEqual("You", settings.PlayerName);
        }

        [Test]
        public void ShippedFile_RosterSpreadsAcrossTheCampaign()
        {
            var settings = LeaderboardJson.Read(SimTestHelpers.ShippedLeaderboardJson());
            var entries = LeaderboardRoster.Generate(settings, LevelTierTable.Default.LevelCount).Entries;

            Assert.AreEqual(49, entries.Count);
            Assert.Greater(entries[0].LevelsCompleted, LevelTierTable.Default.LevelCount / 2, "someone well past the middle");
            Assert.Less(entries[entries.Count - 1].LevelsCompleted, LevelTierTable.Default.LevelCount / 4, "someone near the start");
            Assert.AreEqual(49, entries.Select(e => e.Name).Distinct().Count());
        }
    }
}
