using LoopBlast.Core;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>The element rule table, MECHANICS 3.1 and D21 (Module 10).</summary>
    public sealed class ElementRulesTests
    {
        private static readonly BoardElement PinkHardPixel = new BoardElement(0, ElementType.HardPixel, new ColorId(0), 0, 0, 3, 1, 6);

        // MECHANICS 3.1: a Hard Pixel blocks every ray like a Cube.
        [Test]
        public void BlocksRay_HardPixel_True()
        {
            Assert.IsTrue(ElementRules.BlocksRay(ElementType.HardPixel));
        }

        // MECHANICS 3.1: accepts only its own Color.
        [Test]
        public void Accepts_HardPixel_OwnColorOnly()
        {
            Assert.IsTrue(ElementRules.Accepts(PinkHardPixel, new ColorId(0)));
            Assert.IsFalse(ElementRules.Accepts(PinkHardPixel, new ColorId(1)));
        }

        // D21: Hit Demand N, independent of the Cells covered.
        [Test]
        public void HitDemand_HardPixel_IsHitCount()
        {
            Assert.AreEqual(6, ElementRules.HitDemand(PinkHardPixel));
        }

        [Test]
        public void BlocksRay_UnknownType_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => ElementRules.BlocksRay((ElementType)99));
        }
    }
}
