using System;
using LoopBlast.Simulation;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class SimulationSmokeTests
    {
        // Expected values are the MEASURED defaults in MECHANICS section 11, except the
        // park delay: 0, owner verified that a parked Shooter can be relaunched at once.
        // Written out here so a change to the constants fails this test.
        [Test]
        public void SimConfigData_Default_HasMeasuredValues()
        {
            var config = SimConfigData.Default;

            Assert.AreEqual(60, config.TicksPerSecond);
            Assert.AreEqual(5.5, config.LapDurationSeconds);
            Assert.AreEqual(2.0, config.FinaleSpeedMultiplier);
            Assert.AreEqual(0.0, config.ParkDelaySeconds);
            Assert.AreEqual(5, config.TrayCount);
            Assert.AreEqual(5, config.SlotCount);
            Assert.AreEqual(FinaleTriggerRule.RemainingAtMostSlots, config.FinaleTrigger, "D19");
        }

        [Test]
        public void SimConfigData_Constructor_RejectsNonPositiveLap()
        {
            var defaults = SimConfigData.Default;

            var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new SimConfigData(
                defaults.TicksPerSecond,
                0,
                defaults.FinaleSpeedMultiplier,
                defaults.ParkDelaySeconds,
                defaults.TrayCount,
                defaults.SlotCount,
                defaults.FinaleTrigger,
                defaults.CornerWeightCells,
                defaults.GateWeightCells,
                defaults.TrayGapUnits,
                defaults.StallCheckLaps));

            Assert.AreEqual("lapDurationSeconds", exception.ParamName);
            StringAssert.Contains(nameof(SimConfigData.LapDurationSeconds), exception.Message);
        }
    }
}
