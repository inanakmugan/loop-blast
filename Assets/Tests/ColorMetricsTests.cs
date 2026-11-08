using LoopBlast.Core;
using LoopBlast.Solver;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>
    /// ColorMetrics values on boards small enough to count by hand (ARCHITECTURE
    /// 4, MECHANICS 13). StaticMetrics does not validate, so the boards need not
    /// balance Ammo.
    /// </summary>
    public sealed class ColorMetricsTests
    {
        // 3x3: a ring of 8 A around one B. Column A10, column B10.
        private static StaticMetrics Ring() =>
            StaticMetrics.Compute(Level(new[] { "AAA", "ABA", "AAA" }, new[] { "A10", "B10" }));

        [Test]
        public void Compute_RingColor_EveryCubeExposedAndFree()
        {
            var a = Ring().Colors[0];

            Assert.AreEqual(new ColorId(0), a.Color);
            Assert.AreEqual(8, a.CubeCount);
            Assert.AreEqual(10, a.AmmoTotal);
            Assert.AreEqual(1, a.ShooterCount);
            Assert.AreEqual(8, a.ExposedAtStart);
            Assert.AreEqual(8, a.FreeCubes);
            Assert.AreEqual(0, a.LayerDepth);
            Assert.AreEqual(0, a.MaxLayerDepth);
            Assert.AreEqual(10, a.FrontAmmo);
            Assert.AreEqual(2, a.TrappedRemainder, "10 Ammo, 8 free Cubes");
            Assert.AreEqual(0, a.TrappedDepth);
        }

        [Test]
        public void Compute_HiddenColor_OneLayerDeepAndFullyTrapped()
        {
            var b = Ring().Colors[1];

            Assert.AreEqual(1, b.CubeCount);
            Assert.AreEqual(0, b.ExposedAtStart);
            Assert.AreEqual(0, b.FreeCubes);
            Assert.AreEqual(1, b.LayerDepth);
            Assert.AreEqual(1, b.MaxLayerDepth);
            Assert.AreEqual(10, b.FrontAmmo);
            Assert.AreEqual(10, b.TrappedRemainder);
            Assert.AreEqual(1, b.TrappedDepth);
        }

        // FrontAmmo is the first Shooter of the Color by row, then column.
        [Test]
        public void Compute_TwoShootersOfOneColor_FrontAmmoFromTheLowerRow()
        {
            var metrics = StaticMetrics.Compute(Level(new[] { "AAA", "ABA", "AAA" }, new[] { "B10 A20", "A10" }));

            Assert.AreEqual(10, metrics.Colors[0].FrontAmmo);
            Assert.AreEqual(30, metrics.Colors[0].AmmoTotal);
            Assert.AreEqual(2, metrics.Colors[0].ShooterCount);
        }
    }
}
