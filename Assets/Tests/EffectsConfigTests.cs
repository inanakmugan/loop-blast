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

        // Module 22 pass 1 values named in the spec; the projectile flight is 0.10 since Module 28.
        [Test]
        public void Defaults_ShotAndPop_MatchTheSpec()
        {
            Assert.AreEqual(0.10f, config.ProjectileSeconds, Tolerance);
            Assert.AreEqual(1.2f, config.ProjectileSizeCells, Tolerance, "Module 30: the owner's tuned size is the default");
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
        }

        // Module 49 (D84): a 2-second flight of launch, sweep and exit, and the plan's defaults.
        [Test]
        public void Defaults_SuperBot_MatchThePlan()
        {
            Assert.AreEqual(2f, config.SuperBotTotalSeconds, Tolerance);
            Assert.AreEqual(0.35f, config.SuperBotLaunchSeconds, Tolerance);
            Assert.AreEqual(1.3f, config.SuperBotSweepSeconds, Tolerance);
            Assert.AreEqual(0.35f, config.SuperBotExitSeconds, Tolerance);
            Assert.AreEqual(0.08f, config.SuperBotTurnSeconds, Tolerance);
            Assert.AreEqual(0.4f, config.SuperBotMaxTurnShare, Tolerance);
            Assert.AreEqual(5, config.SuperBotMaxPasses);
            Assert.AreEqual(0.12f, config.SuperBotShotSeconds, Tolerance);
            Assert.AreEqual(11f, config.SuperBotShotSoundsPerSecond, Tolerance);
            Assert.AreEqual(11f, config.SuperBotPopSoundsPerSecond, Tolerance);
            Assert.AreEqual(8, config.SuperBotPitchSteps.Count);
            Assert.AreEqual(120, config.SuperShotPoolSize);
            Assert.AreEqual(0.3f, config.CameraPullSeconds, Tolerance);
        }

        [Test]
        public void SuperBotTiming_Defaults_AddUpToTheTotal()
        {
            Assert.AreEqual(config.SuperBotTotalSeconds, config.SuperBotTiming.TotalSeconds, 1e-5f);
            Assert.AreEqual(config.SuperBotMaxPasses, config.SuperBotTiming.MaxPasses);
        }

        [Test]
        public void Validate_SuperBotPartsNotAddingUpToTheTotal_ReportsIt()
        {
            JsonUtility.FromJsonOverwrite("{\"superBotSweepSeconds\":1.5}", config);

            var errors = config.Validate();

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("superBotTotalSeconds", errors[0]);
        }

        [Test]
        public void Validate_SuperBotShotLongerThanTheExit_ReportsIt()
        {
            JsonUtility.FromJsonOverwrite("{\"superBotShotSeconds\":0.5}", config);

            var errors = config.Validate();

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("superBotShotSeconds", errors[0]);
        }

        [TestCase("superBotTurnSeconds", "0")]
        [TestCase("superBotMaxFrameSeconds", "0")]
        [TestCase("superBotMaxTurnShare", "0")]
        [TestCase("superBotMaxTurnShare", "1")]
        [TestCase("superBotMaxPasses", "0")]
        [TestCase("superBotHeightCells", "-1")]
        [TestCase("superBotTurnBulgeCells", "-1")]
        [TestCase("superBotExitDriftCells", "-1")]
        [TestCase("superBotTiltDegrees", "-1")]
        [TestCase("superBotSizeScale", "0")]
        [TestCase("superBotSquash", "1")]
        [TestCase("superBotShotSoundsPerSecond", "0")]
        [TestCase("superBotPopSoundsPerSecond", "0")]
        [TestCase("superShotPoolSize", "0")]
        public void Validate_BadSuperBotValue_ReportsIt(string field, string value)
        {
            JsonUtility.FromJsonOverwrite("{\"" + field + "\":" + value + "}", config);

            var errors = config.Validate();

            Assert.AreEqual(1, errors.Count, string.Join("\n", errors));
            StringAssert.Contains(field, errors[0]);
        }

        // Each time is positive; changing the launch alone also breaks the total, so two errors.
        [Test]
        public void Validate_SuperBotLaunchZero_ReportsItAndTheTotal()
        {
            JsonUtility.FromJsonOverwrite("{\"superBotLaunchSeconds\":0}", config);

            var errors = config.Validate();

            Assert.AreEqual(2, errors.Count, string.Join("\n", errors));
            StringAssert.Contains("superBotLaunchSeconds", errors[0]);
        }

        [TestCase("[]")]
        [TestCase("[1.0, 0.0]")]
        [TestCase("[1.0, 3.5]")]
        public void Validate_BadSuperBotPitchSteps_ReportsIt(string steps)
        {
            JsonUtility.FromJsonOverwrite("{\"superBotPitchSteps\":" + steps + "}", config);

            var errors = config.Validate();

            Assert.AreEqual(1, errors.Count, string.Join("\n", errors));
            StringAssert.Contains("superBotPitchSteps", errors[0]);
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

        // Module 30: the new fields' defaults (today's look for the R3 shapes; the floor and ceiling are visible changes).
        [Test]
        public void Defaults_Module30Fields_MatchThePlan()
        {
            Assert.AreEqual(0.5f, config.ProjectileMinWorldSize, Tolerance);
            Assert.AreEqual(4, config.CountMaxElementCells);
            Assert.AreEqual(0.5f, config.VanishPuffStartFraction, Tolerance);
            Assert.AreEqual(0.75f, config.LinkBoltReachFraction, Tolerance);
        }

        [TestCase("{\"projectileMinWorldSize\":-0.1}", "projectileMinWorldSize")]
        [TestCase("{\"countMaxElementCells\":0}", "countMaxElementCells")]
        [TestCase("{\"vanishPuffStartFraction\":1.5}", "vanishPuffStartFraction")]
        [TestCase("{\"linkBoltReachFraction\":-1}", "linkBoltReachFraction")]
        public void Validate_Module30FieldOutOfRange_ReportsIt(string json, string field)
        {
            JsonUtility.FromJsonOverwrite(json, config);

            var errors = config.Validate();

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains(field, errors[0]);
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

        // Module 28 values named in the spec, with the owner's count floor (plan answer A: 0.45, under Bot Ammo).
        [Test]
        public void Defaults_ReadableElements_MatchTheSpec()
        {
            Assert.AreEqual(0.7f, config.CountBoxWidthFraction, Tolerance);
            Assert.AreEqual(0.3f, config.CountBoxHeightFraction, Tolerance);
            Assert.AreEqual(0.3f, config.CountMinWorldHeight, Tolerance);
            Assert.AreEqual(0.6f, config.HardPixelCountWidthFraction, Tolerance);
            Assert.AreEqual(0.35f, config.HardPixelCountHeightFraction, Tolerance);
            Assert.AreEqual(0.3f, config.CountOutlineWidth, Tolerance);
            Assert.AreEqual((Color)new Color32(0x10, 0x10, 0x18, 0xFF), config.CountOutlineColor);
            Assert.AreEqual(1.5f, config.KeyCellScale, Tolerance);
            Assert.AreEqual(1f, config.KeyMinWorldSize, Tolerance);
            Assert.AreEqual(1f, config.SurpriseCellScale, Tolerance);
            Assert.AreEqual(0.6f, config.SurpriseMinWorldSize, Tolerance);
            Assert.AreEqual(0.8f, config.SnakeMarkMinWorldSize, Tolerance);
            Assert.AreEqual(1.6f, config.DoorHousingBarScale, Tolerance);
            Assert.AreEqual(1.2f, config.DoorBarCellFraction, Tolerance);
            Assert.AreEqual(0.35f, config.DoorBarMinWorldThickness, Tolerance);
        }

        // Module 28 follow-up: the Door edge and the housing's count face.
        [Test]
        public void Defaults_DoorEdgeAndHousingFace_MatchThePlan()
        {
            Assert.AreEqual(0.12f, config.DoorEdgeWidthFraction, Tolerance);
            Assert.AreEqual(0.45f, config.DoorEdgeDarkness, Tolerance);
            Assert.AreEqual(0.5f, config.DoorHousingCountFraction, Tolerance);
        }

        // Module 28 third follow-up: the Hard Pixel warning threshold (answer A) and its edge (answer B).
        [Test]
        public void Defaults_HardPixelWarningAndEdge_MatchThePlan()
        {
            Assert.AreEqual(0.2f, config.HardPixelCountWarnMinWorldHeight, Tolerance);
            Assert.AreEqual(0.1f, config.HardPixelEdgeWidthFraction, Tolerance);
            Assert.AreEqual(0.45f, config.HardPixelEdgeDarkness, Tolerance);
        }

        // Module 28: each new value that would break the drawing is reported by name.
        [TestCase("countBoxWidthFraction", "0")]
        [TestCase("countBoxWidthFraction", "1.5")]
        [TestCase("countBoxHeightFraction", "0")]
        [TestCase("countMinWorldHeight", "0")]
        [TestCase("countOutlineWidth", "1.5")]
        [TestCase("keyCellScale", "0")]
        [TestCase("keyMinWorldSize", "-1")]
        [TestCase("surpriseCellScale", "0")]
        [TestCase("surpriseMinWorldSize", "0")]
        [TestCase("snakeMarkMinWorldSize", "0")]
        [TestCase("doorHousingBarScale", "0")]
        [TestCase("doorBarCellFraction", "0")]
        [TestCase("hardPixelCountWidthFraction", "0")]
        [TestCase("hardPixelCountWidthFraction", "1.5")]
        [TestCase("hardPixelCountHeightFraction", "0")]
        [TestCase("hardPixelCountWarnMinWorldHeight", "0")]
        [TestCase("hardPixelEdgeWidthFraction", "-0.1")]
        [TestCase("hardPixelEdgeWidthFraction", "0.5")]
        [TestCase("hardPixelEdgeDarkness", "-0.1")]
        [TestCase("hardPixelEdgeDarkness", "1.5")]
        [TestCase("doorBarMinWorldThickness", "0")]
        [TestCase("doorEdgeWidthFraction", "-0.1")]
        [TestCase("doorEdgeWidthFraction", "1.5")]
        [TestCase("doorEdgeDarkness", "-0.1")]
        [TestCase("doorEdgeDarkness", "1.5")]
        [TestCase("doorHousingCountFraction", "0")]
        [TestCase("doorHousingCountFraction", "1.2")]
        public void Validate_BadReadableElementValue_ReportsIt(string field, string value)
        {
            JsonUtility.FromJsonOverwrite("{\"" + field + "\":" + value + "}", config);

            var errors = config.Validate();

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains(field, errors[0]);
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
