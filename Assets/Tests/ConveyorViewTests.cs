using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class ConveyorViewTests
    {
        [TestCase(60f, 1.2f, 50)]
        [TestCase(59.9f, 1.2f, 50)]
        [TestCase(61f, 1.2f, 51)]
        [TestCase(0.5f, 1.2f, 1)]
        public void ChevronCount_LapLength_RoundsToAnEvenSpacingOfAtLeastOne(float lapLength, float spacing, int expected)
        {
            Assert.AreEqual(expected, ConveyorView.ChevronCount(lapLength, spacing));
        }
    }
}
