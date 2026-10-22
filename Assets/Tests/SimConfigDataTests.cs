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
            Assert.AreEqual(10, config.TraySpacingTicks);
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
        public void Constructor_ZeroTraySpacing_Throws()
        {
            var exception = Assert.Throws<ArgumentOutOfRangeException>(() => ConfigWith(traySpacingTicks: 0));

            Assert.AreEqual("traySpacingTicks", exception.ParamName);
            StringAssert.Contains(nameof(SimConfigData.TraySpacingTicks), exception.Message);
        }

        [Test]
        public void Constructor_ZeroStallCheckLaps_Throws()
        {
            var exception = Assert.Throws<ArgumentOutOfRangeException>(() => ConfigWith(stallCheckLaps: 0));

            Assert.AreEqual("stallCheckLaps", exception.ParamName);
            StringAssert.Contains(nameof(SimConfigData.StallCheckLaps), exception.Message);
        }
    }
}
