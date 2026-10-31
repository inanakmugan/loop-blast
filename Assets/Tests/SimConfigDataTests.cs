using System;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>The Phase 2 fields; the original fields stay covered by SimulationSmokeTests.</summary>
    public sealed class SimConfigDataTests
    {
        [Test]
        public void Default_NewFields_HaveSpecValues()
        {
            var config = SimConfigData.Default;

            Assert.AreEqual(1.5, config.CornerWeightCells);
            Assert.AreEqual(1.0, config.GateWeightCells);
            Assert.AreEqual(150, config.TrayGapUnits, "fifteen ticks at normal speed");
            Assert.AreEqual(1.0, config.StallCheckLaps);
        }

        [Test]
        public void Constructor_ZeroWeights_Accepted()
        {
            var config = ConfigWith(cornerWeightCells: 0, gateWeightCells: 0);

            Assert.AreEqual(0, config.CornerWeightCells);
            Assert.AreEqual(0, config.GateWeightCells);
        }

        [Test]
        public void Constructor_NegativeCornerWeight_Throws()
        {
            var exception = Assert.Throws<ArgumentOutOfRangeException>(() => ConfigWith(cornerWeightCells: -0.5));

            Assert.AreEqual("cornerWeightCells", exception.ParamName);
            StringAssert.Contains(nameof(SimConfigData.CornerWeightCells), exception.Message);
        }

        [Test]
        public void Constructor_NaNGateWeight_Throws()
        {
            var exception = Assert.Throws<ArgumentOutOfRangeException>(() => ConfigWith(gateWeightCells: double.NaN));

            Assert.AreEqual("gateWeightCells", exception.ParamName);
        }

        [Test]
        public void Constructor_InfiniteCornerWeight_Throws()
        {
            var exception = Assert.Throws<ArgumentOutOfRangeException>(() => ConfigWith(cornerWeightCells: double.PositiveInfinity));

            Assert.AreEqual("cornerWeightCells", exception.ParamName);
        }

        [Test]
        public void Constructor_ZeroParkDelay_Accepted()
        {
            Assert.AreEqual(0.0, ConfigWith(parkDelaySeconds: 0).ParkDelaySeconds);
        }

        [TestCase(-0.1)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void Constructor_NegativeNaNOrInfiniteParkDelay_Throws(double seconds)
        {
            var exception = Assert.Throws<ArgumentOutOfRangeException>(() => ConfigWith(parkDelaySeconds: seconds));

            Assert.AreEqual("parkDelaySeconds", exception.ParamName);
            StringAssert.Contains(nameof(SimConfigData.ParkDelaySeconds), exception.Message);
        }

        [Test]
        public void Constructor_ZeroTrayGap_Throws()
        {
            var exception = Assert.Throws<ArgumentOutOfRangeException>(() => ConfigWith(trayGapUnits: 0));

            Assert.AreEqual("trayGapUnits", exception.ParamName);
            StringAssert.Contains(nameof(SimConfigData.TrayGapUnits), exception.Message);
        }

        [Test]
        public void Constructor_ZeroStallCheckLaps_Throws()
        {
            var exception = Assert.Throws<ArgumentOutOfRangeException>(() => ConfigWith(stallCheckLaps: 0));

            Assert.AreEqual("stallCheckLaps", exception.ParamName);
            StringAssert.Contains(nameof(SimConfigData.StallCheckLaps), exception.Message);
        }

        // D35: the Key flight lasts 0.5 s, 30 ticks at 60 ticks per second.
        [Test]
        public void Default_KeyFlight_HalfSecondThirtyTicks()
        {
            Assert.AreEqual(0.5, SimConfigData.Default.KeyFlightSeconds);
            Assert.AreEqual(30, new Sim(TinyLevel(), SimConfigData.Default).KeyFlightTicks);
        }

        [TestCase(0.0)]
        [TestCase(-1.0)]
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        public void Constructor_InvalidKeyFlight_Throws(double seconds)
        {
            var exception = Assert.Throws<ArgumentOutOfRangeException>(() => ConfigWith(keyFlightSeconds: seconds));

            Assert.AreEqual("keyFlightSeconds", exception.ParamName);
            StringAssert.Contains(nameof(SimConfigData.KeyFlightSeconds), exception.Message);
        }

        // A flight shorter than a tick still takes one: the Lock never opens on its pairing tick.
        [Test]
        public void KeyFlightTicks_TinyFlight_AtLeastOne()
        {
            Assert.AreEqual(1, new Sim(TinyLevel(), ConfigWith(keyFlightSeconds: 0.001)).KeyFlightTicks);
        }
    }
}
