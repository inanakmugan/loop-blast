using LoopBlast.Core;
using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    public sealed class DebrisPatternTests
    {
        private const float Tolerance = 1e-4f;

        [Test]
        public void Direction_AnyPiece_IsAUnitVector()
        {
            for (var i = 0; i < 4; i++)
            {
                Assert.AreEqual(1f, DebrisPattern.Direction(new Coord(3, 7), i, 4).magnitude, Tolerance);
            }
        }

        [Test]
        public void Direction_FourPieces_AreAQuarterTurnApart()
        {
            var cell = new Coord(5, 2);
            for (var i = 0; i < 4; i++)
            {
                var angle = Vector2.Angle(DebrisPattern.Direction(cell, i, 4), DebrisPattern.Direction(cell, (i + 1) % 4, 4));
                Assert.AreEqual(90f, angle, 1e-2f);
            }
        }

        [Test]
        public void Direction_TwoPieces_FlyOppositeWays()
        {
            var cell = new Coord(1, 1);

            var sum = DebrisPattern.Direction(cell, 0, 2) + DebrisPattern.Direction(cell, 1, 2);

            Assert.AreEqual(0f, sum.magnitude, Tolerance);
        }

        // No random source: the same Cell always throws the same pattern.
        [Test]
        public void Direction_SameCell_IsRepeatable()
        {
            Assert.AreEqual(DebrisPattern.Direction(new Coord(9, 4), 1, 4), DebrisPattern.Direction(new Coord(9, 4), 1, 4));
        }

        [Test]
        public void BaseAngle_NeighbouringCells_Differ()
        {
            Assert.AreNotEqual(DebrisPattern.BaseAngle(new Coord(4, 4)), DebrisPattern.BaseAngle(new Coord(5, 4)));
        }

        [Test]
        public void BaseAngle_AnyCell_IsWithinOneTurn()
        {
            for (var x = -3; x < 30; x++)
            {
                var angle = DebrisPattern.BaseAngle(new Coord(x, 30 - x));
                Assert.GreaterOrEqual(angle, 0f);
                Assert.Less(angle, 2f * Mathf.PI);
            }
        }
    }
}
