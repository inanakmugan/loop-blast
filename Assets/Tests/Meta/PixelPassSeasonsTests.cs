using System;
using LoopBlast.Meta;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>The Pixel Pass seasons (Module 37, D71): number, id and window at, before and across boundaries.</summary>
    public sealed class PixelPassSeasonsTests
    {
        private static readonly TimeSpan Length = TimeSpan.FromDays(14);

        private static PixelPassSeasons Seasons() => EventFixtures.Settings().BuildSeasons();

        [Test]
        public void SeasonAt_BeforeTheStartDate_NoSeason()
        {
            var seasons = Seasons();

            Assert.AreEqual(PixelPassSeasons.NoSeason, seasons.SeasonAt(EventFixtures.SeasonStart.AddTicks(-1)));
            Assert.AreEqual(PixelPassSeasons.NoSeason, seasons.SeasonAt(EventFixtures.SeasonStart.AddYears(-1)));
            Assert.IsNull(seasons.DefinitionAt(EventFixtures.SeasonStart.AddTicks(-1)));
        }

        [Test]
        public void SeasonAt_TheStartDate_SeasonOne()
        {
            var seasons = Seasons();

            Assert.AreEqual(1, seasons.SeasonAt(EventFixtures.SeasonStart));
            Assert.AreEqual("pixel-pass-1", seasons.DefinitionAt(EventFixtures.SeasonStart).Id);
        }

        [Test]
        public void SeasonAt_AcrossTheFirstBoundary_LastTickOfOneThenTwo()
        {
            var seasons = Seasons();
            var boundary = EventFixtures.SeasonStart + Length;

            Assert.AreEqual(1, seasons.SeasonAt(boundary.AddTicks(-1)));
            Assert.AreEqual(2, seasons.SeasonAt(boundary));
            Assert.AreEqual("pixel-pass-2", seasons.DefinitionAt(boundary).Id);
        }

        [Test]
        public void DefinitionOf_Window_StartInclusiveEndExclusive()
        {
            var def = Seasons().DefinitionOf(3);

            Assert.AreEqual(EventFixtures.SeasonStart + Length + Length, def.StartUtc);
            Assert.AreEqual(EventFixtures.SeasonStart + Length + Length + Length, def.EndUtc);
            Assert.IsTrue(def.IsActive(def.StartUtc));
            Assert.IsTrue(def.IsActive(def.EndUtc.AddTicks(-1)));
            Assert.IsFalse(def.IsActive(def.EndUtc));
            Assert.AreEqual(EventKind.PixelPass, def.Kind);
            Assert.AreEqual(4, def.Tiers.Count, "every season has the same tier table");
        }

        [Test]
        public void SeasonAt_FarFuture_KeepsCounting()
        {
            var seasons = Seasons();
            var now = new DateTime(3000, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var expected = (int)((now - EventFixtures.SeasonStart).Ticks / Length.Ticks) + 1;

            Assert.AreEqual(expected, seasons.SeasonAt(now));
            Assert.IsTrue(seasons.DefinitionAt(now).IsActive(now));
        }

        [Test]
        public void ShippedStartDate_TodayOfTheOwnerReview_IsSeasonTwo()
        {
            var seasons = EventFixtures.Settings(start: new DateTime(2026, 11, 2, 0, 0, 0, DateTimeKind.Utc)).BuildSeasons();

            Assert.AreEqual(2, seasons.SeasonAt(new DateTime(2026, 11, 24, 12, 0, 0, DateTimeKind.Utc)));
        }

        [Test]
        public void Rule_KeysFollowTheTier()
        {
            var rule = Seasons().Rule;

            Assert.AreEqual(1, rule.PointsFor(DifficultyTier.Normal));
            Assert.AreEqual(2, rule.PointsFor(DifficultyTier.Hard));
            Assert.AreEqual(3, rule.PointsFor(DifficultyTier.VeryHard));
            Assert.AreEqual(LossRule.Keep, rule.LossRule);
        }

        [Test]
        public void IdOf_BelowOne_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Seasons().IdOf(0));
        }

        [Test]
        public void IsSeasonId_ByPrefix()
        {
            var seasons = Seasons();

            Assert.IsTrue(seasons.IsSeasonId("pixel-pass-7"));
            Assert.IsFalse(seasons.IsSeasonId("win-streak"));
            Assert.IsFalse(seasons.IsSeasonId(null));
        }
    }
}
