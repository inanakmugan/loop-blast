using System;
using System.Linq;
using LoopBlast.Meta;
using LoopBlast.Serialization;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>The event data file (Module 37): reading, refused text, and the shipped file.</summary>
    public sealed class EventsJsonTests
    {
        private const string Small =
            "{\"formatVersion\":1," +
            "\"winStreak\":{\"id\":\"ws\",\"checkpoints\":[{\"wins\":2,\"rewards\":[{\"kind\":\"Coins\",\"amount\":30}]}]}," +
            "\"pixelPass\":{\"idPrefix\":\"pp-\",\"seasonStartUtc\":\"2026-11-02T00:00:00Z\",\"seasonDays\":7," +
            "\"starsPerWin\":{\"normal\":1,\"hard\":4,\"veryHard\":9}," +
            "\"tiers\":[{\"stars\":3,\"free\":[{\"kind\":\"Booster\",\"amount\":2,\"booster\":\"Shuffle\"}]," +
            "\"paid\":[{\"kind\":\"UnlimitedHeartsMinutes\",\"amount\":30}]}]}}";

        [Test]
        public void Read_EveryField_Mapped()
        {
            var settings = EventsJson.Read(Small);

            Assert.AreEqual("ws", settings.WinStreakId);
            Assert.AreEqual(2, settings.Checkpoints.Single().Threshold);
            Assert.AreEqual(new RewardSpec(RewardKind.Coins, 30), settings.Checkpoints[0].Free.Single());
            Assert.AreEqual("pp-", settings.SeasonIdPrefix);
            Assert.AreEqual(new DateTime(2026, 11, 2, 0, 0, 0, DateTimeKind.Utc), settings.SeasonStartUtc);
            Assert.AreEqual(DateTimeKind.Utc, settings.SeasonStartUtc.Kind);
            Assert.AreEqual(7, settings.SeasonDays);
            CollectionAssert.AreEqual(new[] { 1, 4, 9 }, settings.StarsPerTier);
            var tier = settings.PassTiers.Single();
            Assert.AreEqual(3, tier.Threshold);
            Assert.AreEqual(new RewardSpec(RewardKind.Booster, 2, BoosterId.Shuffle), tier.Free.Single());
            Assert.AreEqual(new RewardSpec(RewardKind.UnlimitedHeartsMinutes, 30), tier.Paid.Single());
            CollectionAssert.IsEmpty(settings.Validate());
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("not json")]
        public void Read_NotTheFile_Throws(string text)
        {
            Assert.Throws<FormatException>(() => EventsJson.Read(text));
        }

        [Test]
        public void Read_OtherFormat_Throws()
        {
            var ex = Assert.Throws<FormatException>(() => EventsJson.Read(Small.Replace("\"formatVersion\":1", "\"formatVersion\":2")));

            StringAssert.Contains("format 2", ex.Message);
        }

        [Test]
        public void Read_UnknownRewardKind_ThrowsNamingTheEntry()
        {
            var ex = Assert.Throws<FormatException>(() => EventsJson.Read(Small.Replace("\"Coins\"", "\"Gems\"")));

            StringAssert.Contains("Win Streak checkpoint 1 reward 1 kind 'Gems'", ex.Message);
        }

        [Test]
        public void Read_UnknownBooster_ThrowsNamingTheEntry()
        {
            var ex = Assert.Throws<FormatException>(() => EventsJson.Read(Small.Replace("\"Shuffle\"", "\"Hammer\"")));

            StringAssert.Contains("Pixel Pass tier 1 free reward 1 booster 'Hammer'", ex.Message);
        }

        [Test]
        public void Read_BoosterNumber_Throws()
        {
            Assert.Throws<FormatException>(() => EventsJson.Read(Small.Replace("\"Shuffle\"", "\"2\"")));
        }

        [TestCase("2026-11-02")]
        [TestCase("2026-11-02T00:00:00+03:00")]
        [TestCase("someday")]
        public void Read_StartNotAUtcTime_Throws(string start)
        {
            var ex = Assert.Throws<FormatException>(() => EventsJson.Read(Small.Replace("2026-11-02T00:00:00Z", start)));

            StringAssert.Contains("seasonStartUtc", ex.Message);
        }

        [Test]
        public void Read_MissingLists_ReadButRejectedByValidate()
        {
            var settings = EventsJson.Read("{\"formatVersion\":1,\"winStreak\":{\"id\":\"ws\"},\"pixelPass\":{\"idPrefix\":\"pp-\"," +
                                           "\"seasonStartUtc\":\"2026-11-02T00:00:00Z\",\"seasonDays\":14," +
                                           "\"starsPerWin\":{\"normal\":0,\"hard\":2,\"veryHard\":3}}}");
            var errors = settings.Validate();

            Assert.IsTrue(errors.Any(e => e.Contains("no Win Streak checkpoint")));
            Assert.IsTrue(errors.Any(e => e.Contains("no Pixel Pass tier")));
            Assert.IsTrue(errors.Any(e => e.Contains("Stars per win for Normal")));
        }

        // D71: the pass counts stars; a file with the old names (keysPerWin, keys) is refused with the field named.
        [Test]
        public void Read_OldKeysPerWinName_ThrowsNamingStarsPerWin()
        {
            var ex = Assert.Throws<FormatException>(() => EventsJson.Read(Small.Replace("starsPerWin", "keysPerWin")));

            StringAssert.Contains("pixelPass.starsPerWin.normal is missing", ex.Message);
            StringAssert.Contains("keysPerWin", ex.Message);
        }

        [Test]
        public void Read_OldTierKeysName_ThrowsNamingStars()
        {
            var ex = Assert.Throws<FormatException>(() => EventsJson.Read(Small.Replace("\"stars\":3", "\"keys\":3")));

            StringAssert.Contains("Pixel Pass tier 1 has no stars", ex.Message);
        }

        [Test]
        public void Read_OneStarsPerWinValueMissing_ThrowsNamingIt()
        {
            var ex = Assert.Throws<FormatException>(() => EventsJson.Read(Small.Replace(",\"veryHard\":9", string.Empty)));

            StringAssert.Contains("pixelPass.starsPerWin.veryHard is missing", ex.Message);
        }

        // D71: the shipped data: checkpoints 3, 6, 10; 14-day seasons from 2026-11-02; stars Normal 1, Hard 2, Very Hard 3.
        [Test]
        public void ShippedFile_ReadsAndValidates()
        {
            var settings = EventsJson.Read(SimTestHelpers.ShippedEventsJson());

            CollectionAssert.IsEmpty(settings.Validate());
            Assert.AreEqual("win-streak", settings.WinStreakId);
            CollectionAssert.AreEqual(new[] { 3, 6, 10 }, settings.Checkpoints.Select(c => c.Threshold).ToArray());
            Assert.AreEqual("pixel-pass-", settings.SeasonIdPrefix);
            Assert.AreEqual(new DateTime(2026, 11, 2, 0, 0, 0, DateTimeKind.Utc), settings.SeasonStartUtc);
            Assert.AreEqual(14, settings.SeasonDays);
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, settings.StarsPerTier);
            Assert.AreEqual(10, settings.PassTiers.Count);
        }

        // The shipped tables match the EventDefs code defaults they were copied from (D71: the code defaults stay for tests).
        [Test]
        public void ShippedFile_MatchesTheCodeDefaults()
        {
            var catalog = EventsJson.Read(SimTestHelpers.ShippedEventsJson()).BuildCatalog();
            var fileStreak = catalog.FixedEvents.Single();
            var filePass = catalog.Seasons.DefinitionOf(1);
            var codeStreak = EventDefs.WinStreak("s", MetaTime.Start, MetaTime.Start.AddDays(1));
            var codePass = EventDefs.PixelPass("p", MetaTime.Start, MetaTime.Start.AddDays(1));

            AssertSameTiers(codeStreak, fileStreak);
            AssertSameTiers(codePass, filePass);
            Assert.AreEqual(codeStreak.Rule.LossRule, fileStreak.Rule.LossRule, "D71: both reset the streak to 0");
            Assert.AreEqual(codeStreak.Rule.RepeatsAfterTop, fileStreak.Rule.RepeatsAfterTop);
        }

        private static void AssertSameTiers(EventDef expected, EventDef actual)
        {
            Assert.AreEqual(expected.Tiers.Count, actual.Tiers.Count);
            for (var i = 0; i < expected.Tiers.Count; i++)
            {
                Assert.AreEqual(expected.Tiers[i].Threshold, actual.Tiers[i].Threshold, $"tier {i + 1}");
                CollectionAssert.AreEqual(expected.Tiers[i].Free, actual.Tiers[i].Free, $"tier {i + 1} free");
                CollectionAssert.AreEqual(expected.Tiers[i].Paid, actual.Tiers[i].Paid, $"tier {i + 1} paid");
            }
        }
    }
}
