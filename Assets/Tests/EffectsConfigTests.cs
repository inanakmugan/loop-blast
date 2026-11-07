using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    public sealed class EffectsConfigTests
    {
        private const float Tolerance = 1e-6f;
        private EffectsConfig config;

        [SetUp]
        public void SetUp() => config = ScriptableObject.CreateInstance<EffectsConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        [Test]
        public void Validate_Defaults_HasNoErrors()
        {
            CollectionAssert.IsEmpty(config.Validate());
        }

        // Module 22 pass 1 values named in the spec.
        [Test]
        public void Defaults_ShotAndPop_MatchTheSpec()
        {
            Assert.AreEqual(0.15f, config.ProjectileSeconds, Tolerance);
            Assert.AreEqual(0.7f, config.ProjectileSizeCells, Tolerance);
            Assert.AreEqual(0.55f, config.ProjectileCoreFraction, Tolerance);
            Assert.AreEqual(0.6f, config.ProjectileTrailLength, Tolerance);
            Assert.AreEqual(0.35f, config.DebrisSizeCells, Tolerance);
            Assert.AreEqual(0.8f, config.DebrisDistanceCells, Tolerance);
            Assert.AreEqual(0.08f, config.MuzzleFlashSeconds, Tolerance);
            Assert.AreEqual(0.08f, config.BotRecoilDistance, Tolerance);
            Assert.AreEqual(0.1f, config.BotRecoilSeconds, Tolerance);
            Assert.AreEqual(1.15f, config.CubePopScale, Tolerance);
            Assert.AreEqual(0.05f, config.CubePopGrowSeconds, Tolerance);
            Assert.AreEqual(0.12f, config.CubePopShrinkSeconds, Tolerance);
            Assert.AreEqual(4, config.DebrisCount);
            Assert.AreEqual(0.1f, config.RefillPopInSeconds, Tolerance);
            Assert.AreEqual(2, config.ElementDebrisCount);
        }

        [Test]
        public void Defaults_BotMotionAndQueue_MatchTheSpec()
        {
            Assert.AreEqual(new Vector2(0.9f, 1.15f), config.LaunchStretch);
            Assert.AreEqual(new Vector2(1.1f, 0.9f), config.LandSquash);
            Assert.AreEqual(0.1f, config.LaunchStretchSeconds, Tolerance);
            Assert.AreEqual(0.1f, config.LandSquashSeconds, Tolerance);
            Assert.AreEqual(0.2f, config.VanishPuffSeconds, Tolerance);
            Assert.AreEqual(0.12f, config.QueueShiftSeconds, Tolerance);
            Assert.AreEqual(0.45f, config.LedGlowSizeBots, Tolerance);
            Assert.AreEqual(1f, config.LedGlowAlpha, Tolerance);
            Assert.AreEqual(0.6f, config.LedCoreFraction, Tolerance);
            Assert.AreEqual(1.8f, config.LedPulseScale, Tolerance);
            Assert.AreEqual(0.5f, config.WinRevealMaxDelaySeconds, Tolerance);
        }

        // Pass 2 values; the ones moved from Layout keep their earlier values.
        [Test]
        public void Defaults_Pass2_MatchThePlan()
        {
            Assert.AreEqual(0.35f, config.IceShatterSeconds, Tolerance);
            Assert.AreEqual(6, config.IceShardColumns * config.IceShardRows);
            Assert.AreEqual(0.2f, config.SurpriseFlipSeconds, Tolerance);
            Assert.AreEqual(0.2f, config.PipeStageFlashSeconds, Tolerance);
            Assert.AreEqual(0.15f, config.DoorRetractSeconds, Tolerance);
            Assert.AreEqual(0.1f, config.SnakeRetractSeconds, Tolerance);
            Assert.AreEqual(0.2f, config.TubeRiseSeconds, Tolerance);
            Assert.AreEqual(0.45f, config.AddTrayFlySeconds, Tolerance);
            Assert.AreEqual(16, config.PuffPoolCap);
            Assert.AreEqual(2.15f, config.SuperFlyoverSeconds, Tolerance);
        }

        // Module 25: the Plank breaks like Ice; a landing Hammer punches it a little; a flight turns once.
        [Test]
        public void Defaults_PlankAndHammer_MatchThePlan()
        {
            Assert.AreEqual(config.IceShatterSeconds, config.PlankShatterSeconds, Tolerance);
            Assert.AreEqual(0.15f, config.PlankLandPunch, Tolerance);
            Assert.AreEqual(0.15f, config.PlankLandPunchSeconds, Tolerance);
            Assert.AreEqual(360f, config.HammerFlightSpinDegrees, Tolerance);
            CollectionAssert.IsEmpty(config.Validate());
        }

        // Module 27: the durations CODE-REVIEW-2 R3 found in Layout moved here with the values they had there.
        [Test]
        public void Defaults_DurationsMovedFromLayout_KeepTheirValues()
        {
            Assert.AreEqual(0.25f, config.BeltSpeedTweenSeconds, Tolerance);
            Assert.AreEqual(0.2f, config.PipeRefillFlightSeconds, Tolerance);
            Assert.AreEqual(0.5f, config.ShuffleLerpSeconds, Tolerance);
            Assert.AreEqual(0.3f, config.RejectShakeSeconds, Tolerance);
            Assert.AreEqual(0.8f, config.HandPulsePeriodSeconds, Tolerance);
            Assert.AreEqual(0.15f, config.TubeFadeSeconds, Tolerance);
            Assert.AreEqual(0.4f, config.KeyFadeSeconds, Tolerance);
            Assert.AreEqual(1f, config.AutoRestartDelaySeconds, Tolerance);
        }

        [TestCase("beltSpeedTweenSeconds")]
        [TestCase("shuffleLerpSeconds")]
        [TestCase("handPulsePeriodSeconds")]
        [TestCase("keyFadeSeconds")]
        public void Validate_MovedDurationZero_ReportsIt(string field)
        {
            JsonUtility.FromJsonOverwrite("{\"" + field + "\":0}", config);

            var errors = config.Validate();

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains(field, errors[0]);
        }

        [Test]
        public void Validate_PlankShatterSecondsZero_ReportsIt()
        {
            JsonUtility.FromJsonOverwrite("{\"plankShatterSeconds\":0}", config);

            var errors = config.Validate();

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("plankShatterSeconds", errors[0]);
        }

        [Test]
        public void Defaults_Pass2CountsWithinCaps()
        {
            Assert.LessOrEqual(config.IceShardColumns * config.IceShardRows, config.MaxIceShards);
            Assert.LessOrEqual(config.KeyTrailCount, config.MaxKeyTrail);
        }

        [Test]
        public void Validate_ShardGridAboveCap_ReportsIt()
        {
            JsonUtility.FromJsonOverwrite("{\"iceShardColumns\":4,\"iceShardRows\":2,\"maxIceShards\":6}", config);

            var errors = config.Validate();

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("iceShardColumns", errors[0]);
        }

        // MECHANICS 11: projectile flight 0.1-0.15 s.
        [Test]
        public void ProjectileSeconds_Default_IsWithinTheMeasuredFlight()
        {
            Assert.GreaterOrEqual(config.ProjectileSeconds, 0.1f);
            Assert.LessOrEqual(config.ProjectileSeconds, 0.15f + Tolerance);
        }

        // The projectile and LED cores are near white so they read on every Colour and board.
        [Test]
        public void CoreColors_Default_AreNearWhite()
        {
            Assert.GreaterOrEqual(Mathf.Min(config.ProjectileCoreColor.r, config.ProjectileCoreColor.g, config.ProjectileCoreColor.b), 0.9f);
            Assert.GreaterOrEqual(Mathf.Min(config.LedCoreColor.r, config.LedCoreColor.g, config.LedCoreColor.b), 0.9f);
        }

        [Test]
        public void Validate_TrailCountAboveCap_ReportsIt()
        {
            JsonUtility.FromJsonOverwrite("{\"projectileTrailCount\":5,\"maxProjectileTrail\":4}", config);

            var errors = config.Validate();

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("projectileTrailCount", errors[0]);
        }

        // Every pooled pop is built with MaxDebrisPerPop debris sprites; no count may ask for more.
        [Test]
        public void Defaults_CountsWithinCaps()
        {
            Assert.LessOrEqual(config.DebrisCount, config.MaxDebrisPerPop);
            Assert.LessOrEqual(config.ElementDebrisCount, config.MaxDebrisPerPop);
            Assert.LessOrEqual(config.ProjectileTrailCount, config.MaxProjectileTrail);
            Assert.GreaterOrEqual(config.ProjectilePoolCap, 1);
            Assert.GreaterOrEqual(config.PopPoolCap, 1);
            Assert.GreaterOrEqual(config.PuffPoolCap, 1);
        }

        [Test]
        public void ShotKickSeconds_Defaults_IsTheLongestOfRecoilFlashAndPulse()
        {
            Assert.AreEqual(0.1f, config.ShotKickSeconds, Tolerance);
        }

        [Test]
        public void PopSeconds_DebrisOutlastsTheCube_IsTheDebrisTime()
        {
            Assert.AreEqual(config.DebrisSeconds, config.PopSeconds, Tolerance);
        }

        [Test]
        public void Validate_ZeroProjectileSeconds_ReportsIt()
        {
            JsonUtility.FromJsonOverwrite("{\"projectileSeconds\":0}", config);

            var errors = config.Validate();

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("projectileSeconds", errors[0]);
        }

        [Test]
        public void Validate_DebrisCountAboveCap_ReportsIt()
        {
            JsonUtility.FromJsonOverwrite("{\"debrisCount\":7,\"maxDebrisPerPop\":6}", config);

            var errors = config.Validate();

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("debrisCount", errors[0]);
        }

        [Test]
        public void Validate_AlphaAboveOne_ReportsIt()
        {
            JsonUtility.FromJsonOverwrite("{\"ledGlowAlpha\":1.5}", config);

            var errors = config.Validate();

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("ledGlowAlpha", errors[0]);
        }

        [Test]
        public void Validate_ZeroPoolCap_ReportsIt()
        {
            JsonUtility.FromJsonOverwrite("{\"popPoolCap\":0}", config);

            var errors = config.Validate();

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("popPoolCap", errors[0]);
        }
    }
}
