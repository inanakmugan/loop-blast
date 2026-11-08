using System;
using LoopBlast.Core;
using LoopBlast.Simulation;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>SimInput value semantics with the second argument (Module 09).</summary>
    public sealed class SimInputTests
    {
        [Test]
        public void UseHand_SameColumnDifferentRow_NotEqual()
        {
            Assert.AreNotEqual(SimInput.UseHand(1, 2), SimInput.UseHand(1, 3));
            Assert.AreEqual(SimInput.UseHand(1, 2), SimInput.UseHand(1, 2));
            Assert.AreEqual(SimInput.UseHand(1, 2).GetHashCode(), SimInput.UseHand(1, 2).GetHashCode());
        }

        [Test]
        public void Factories_SetKindAndArguments()
        {
            Assert.AreEqual(new SimInput(InputKind.UseAddTray, 0, 0), SimInput.UseAddTray());
            Assert.AreEqual(new SimInput(InputKind.UseShuffle, 0, 0), SimInput.UseShuffle());
            Assert.AreEqual(new SimInput(InputKind.UseSuperShooter, 3, 0), SimInput.UseSuperShooter(new ColorId(3)));
            Assert.AreEqual(new SimInput(InputKind.LaunchFromQueue, 2, 0), SimInput.LaunchFromQueue(2));
        }

        [Test]
        public void ToString_ShowsBothArguments()
        {
            Assert.AreEqual("UseHand(1, 2)", SimInput.UseHand(1, 2).ToString());
        }

        // Module 29: Sim's input switch has an explicit case per InputKind (its default throws), so every
        // defined kind is applied or rejected, never thrown at; the Super Shooter is no longer the fallback.
        [Test]
        public void Step_EveryDefinedInputKind_AppliedOrRejectedWithoutThrowing()
        {
            foreach (InputKind kind in Enum.GetValues(typeof(InputKind)))
            {
                var sim = new Sim(SimTestHelpers.TwoColorLevel(), SimTestHelpers.Config);

                Assert.DoesNotThrow(() => sim.Step(new[] { new SimInput(kind, 0) }), kind.ToString());
            }
        }

        [Test]
        public void Constructor_UndefinedKind_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SimInput((InputKind)99, 0));
        }
    }
}
