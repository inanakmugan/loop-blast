using LoopBlast.Core;
using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class PendingCubeHitsTests
    {
        private static readonly Coord Cell = new Coord(2, 3);

        private static PendingCubeHits Board()
        {
            var pending = new PendingCubeHits();
            pending.Resize(4, 5);
            return pending;
        }

        // D52: the Cube stays drawn while its projectile flies, whatever the simulation holds.
        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void IsCubeShown_ProjectileInFlight_IsShown(bool hasCube, bool isRefillFlying)
        {
            Assert.IsTrue(PendingCubeHits.IsCubeShown(1, hasCube, isRefillFlying));
        }

        [Test]
        public void IsCubeShown_LandedAndCellEmpty_IsHidden()
        {
            Assert.IsFalse(PendingCubeHits.IsCubeShown(0, false, false));
        }

        // A Pipe refilled the Cell and its Cube has already arrived.
        [Test]
        public void IsCubeShown_LandedAndRefillArrived_IsShown()
        {
            Assert.IsTrue(PendingCubeHits.IsCubeShown(0, true, false));
        }

        // The refill is still flying from its Pipe; it shows when it lands.
        [Test]
        public void IsCubeShown_LandedAndRefillFlying_IsHidden()
        {
            Assert.IsFalse(PendingCubeHits.IsCubeShown(0, true, true));
        }

        [Test]
        public void Land_TwoHitsOnOneCell_CountsDownToZero()
        {
            var pending = Board();
            pending.Add(Cell);
            pending.Add(Cell);

            Assert.AreEqual(1, pending.Land(Cell));
            Assert.AreEqual(0, pending.Land(Cell));
        }

        // Two projectiles to one Cell: the first landing pops over a Cube that stays drawn; only the last hides it.
        [Test]
        public void LandingSequence_TwoProjectiles_CubeHiddenOnlyAfterTheLast()
        {
            var pending = Board();
            pending.Add(Cell);
            pending.Add(Cell);

            var afterFirst = pending.Land(Cell);
            Assert.IsTrue(PendingCubeHits.IsCubeShown(afterFirst, false, false));

            var afterLast = pending.Land(Cell);
            Assert.IsFalse(PendingCubeHits.IsCubeShown(afterLast, false, false));
        }

        // The usual case: one projectile; the Cube is hidden the moment its pop starts.
        [Test]
        public void LandingSequence_OneProjectile_CubeHiddenWhenItLands()
        {
            var pending = Board();
            pending.Add(Cell);

            Assert.IsTrue(PendingCubeHits.IsCubeShown(pending.Count(Cell), false, false));
            Assert.IsFalse(PendingCubeHits.IsCubeShown(pending.Land(Cell), false, false));
        }

        [Test]
        public void Land_WithoutAHit_StaysAtZero()
        {
            Assert.AreEqual(0, Board().Land(Cell));
        }

        [Test]
        public void Clear_AfterHits_ForgetsThem()
        {
            var pending = Board();
            pending.Add(Cell);

            pending.Clear();

            Assert.AreEqual(0, pending.Count(Cell));
        }

        [Test]
        public void AddAndCount_OutsideTheBoard_AreIgnored()
        {
            var pending = Board();
            var outside = new Coord(4, 0);

            pending.Add(outside);

            Assert.AreEqual(0, pending.Count(outside));
            Assert.AreEqual(0, pending.Land(new Coord(-1, 2)));
        }

        [Test]
        public void Count_OtherCell_IsUntouched()
        {
            var pending = Board();
            pending.Add(Cell);

            Assert.AreEqual(0, pending.Count(new Coord(0, 0)));
        }
    }
}
