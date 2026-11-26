using System;
using System.Linq;
using LoopBlast.Meta;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>The event settings' validation (Module 37): every rule names its entry; the fixture is usable.</summary>
    public sealed class EventSettingsTests
    {
        private static void AssertError(EventSettings settings, string fragment)
        {
            var errors = settings.Validate();
            Assert.IsTrue(errors.Any(e => e.Contains(fragment)), $"expected an error with '{fragment}', got: {string.Join(" | ", errors)}");
        }

        [Test]
        public void Validate_Fixture_NoErrors()
        {
            CollectionAssert.IsEmpty(EventFixtures.Settings().Validate());
        }

        [Test]
        public void Validate_EmptyIds_Named()
        {
            AssertError(EventFixtures.Settings(streakId: ""), "Win Streak id is empty");
            AssertError(EventFixtures.Settings(prefix: " "), "prefix is empty");
        }

        [Test]
        public void Validate_StreakIdWithTheSeasonPrefix_Named()
        {
            AssertError(EventFixtures.Settings(streakId: "pixel-pass-streak"), "starts with the season prefix");
        }

        [Test]
        public void Validate_NoCheckpointsOrTiers_Named()
        {
            AssertError(EventFixtures.Settings(checkpoints: new EventTierSpec[0]), "no Win Streak checkpoint");
            AssertError(EventFixtures.Settings(passTiers: new EventTierSpec[0]), "no Pixel Pass tier");
        }

        [Test]
        public void Validate_ThresholdsNotAscending_Named()
        {
            var checkpoints = new[]
            {
                new EventTierSpec(5, new[] { EventFixtures.Coins(1) }, null),
                new EventTierSpec(5, new[] { EventFixtures.Coins(1) }, null)
            };

            AssertError(EventFixtures.Settings(checkpoints: checkpoints), "Win Streak checkpoint 2 (5) is not above");
        }

        [Test]
        public void Validate_ThresholdBelowOne_Named()
        {
            var tiers = new[] { new EventTierSpec(0, new[] { EventFixtures.Coins(1) }, null) };

            AssertError(EventFixtures.Settings(passTiers: tiers), "Pixel Pass tier 1 needs a threshold of at least 1");
        }

        [Test]
        public void Validate_ChestRules_Named()
        {
            AssertError(EventFixtures.Settings(checkpoints: new[] { new EventTierSpec(3, null, null) }), "has no chest rewards");
            AssertError(EventFixtures.Settings(checkpoints: new[] { new EventTierSpec(3, new[] { EventFixtures.Coins(1) }, new[] { EventFixtures.Coins(1) }) }),
                "no paid track");
        }

        [Test]
        public void Validate_TierWithoutRewards_Named()
        {
            AssertError(EventFixtures.Settings(passTiers: new[] { new EventTierSpec(2, null, null) }), "Pixel Pass tier 1 has no rewards");
        }

        [Test]
        public void Validate_BadRewards_Named()
        {
            var tiers = new[]
            {
                new EventTierSpec(2, new[] { EventFixtures.Coins(0) }, new[] { new RewardSpec((RewardKind)9, 5) }),
                new EventTierSpec(4, new[] { new RewardSpec(RewardKind.Booster, 1, (BoosterId)7) }, null)
            };
            var settings = EventFixtures.Settings(passTiers: tiers);

            AssertError(settings, "tier 1 free reward 1 needs an amount of at least 1");
            AssertError(settings, "tier 1 paid reward 1 has an unknown kind");
            AssertError(settings, "tier 2 free reward 1 has an unknown booster");
        }

        [Test]
        public void Validate_SeasonRules_Named()
        {
            AssertError(EventFixtures.Settings(seasonDays: 0), "at least 1 day");
            AssertError(EventFixtures.Settings(start: new DateTime(2026, 11, 2)), "is not UTC");
            AssertError(EventFixtures.Settings(starsPerTier: new[] { 1, 2 }), "need 3 values");
            AssertError(EventFixtures.Settings(starsPerTier: new[] { 1, 0, 3 }), "Stars per win for Hard must be at least 1");
        }

        [Test]
        public void Builders_InvalidSettings_Throw()
        {
            var settings = EventFixtures.Settings(seasonDays: 0);

            Assert.Throws<InvalidOperationException>(() => settings.BuildSeasons());
            Assert.Throws<InvalidOperationException>(() => settings.BuildCatalog());
        }

        [Test]
        public void BuildWinStreak_ChestsAsFreeTiers()
        {
            var streak = EventFixtures.Settings().BuildWinStreak();

            Assert.AreEqual(EventFixtures.StreakId, streak.Id);
            Assert.AreEqual(3, streak.Tiers.Count);
            Assert.AreEqual(Reward.CoinReward(EventFixtures.ChestCoins[2]), streak.Tiers[2].Free[0]);
            Assert.AreEqual(1, streak.Rule.PointsFor(DifficultyTier.VeryHard), "Win Streak stays 1 per win");
        }
    }
}
