using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class CentreSplitTests
    {
        private const float Splitter = 5f;
        private const float MinTop = 200f;
        private const float MinBottom = 150f;

        [Test]
        public void Heights_DefaultSixtyPercent_SplitsTheHeightAfterTheSplitter()
        {
            var (top, bottom) = CentreSplit.Heights(1005f, 0.6f, Splitter, MinTop, MinBottom);

            Assert.AreEqual(600f, top, 0.001f);
            Assert.AreEqual(400f, bottom, 0.001f);
        }

        [Test]
        public void Heights_FractionBelowTopMinimum_TopKeepsItsMinimum()
        {
            var (top, bottom) = CentreSplit.Heights(1005f, 0.05f, Splitter, MinTop, MinBottom);

            Assert.AreEqual(MinTop, top);
            Assert.AreEqual(1000f - MinTop, bottom, 0.001f);
        }

        [Test]
        public void Heights_FractionAboveBottomLimit_BottomKeepsItsMinimum()
        {
            var (top, bottom) = CentreSplit.Heights(1005f, 0.99f, Splitter, MinTop, MinBottom);

            Assert.AreEqual(MinBottom, bottom, 0.001f);
            Assert.AreEqual(1000f - MinBottom, top, 0.001f);
        }

        [Test]
        public void Heights_ColumnShorterThanBothMinimums_TopMinimumBottomTheRest()
        {
            var (top, bottom) = CentreSplit.Heights(305f, 0.6f, Splitter, MinTop, MinBottom);

            Assert.AreEqual(MinTop, top);
            Assert.AreEqual(100f, bottom, 0.001f);
        }

        [Test]
        public void FractionFor_DraggedTopHeight_RoundTripsThroughHeights()
        {
            var fraction = CentreSplit.FractionFor(450f, 1005f, Splitter, MinTop, MinBottom);

            Assert.AreEqual(0.45f, fraction, 0.0001f);
            Assert.AreEqual(450f, CentreSplit.Heights(1005f, fraction, Splitter, MinTop, MinBottom).Top, 0.01f);
        }

        [Test]
        public void FractionFor_DraggedPastEitherLimit_Clamped()
        {
            Assert.AreEqual(MinTop / 1000f, CentreSplit.FractionFor(-50f, 1005f, Splitter, MinTop, MinBottom), 0.0001f);
            Assert.AreEqual((1000f - MinBottom) / 1000f, CentreSplit.FractionFor(5000f, 1005f, Splitter, MinTop, MinBottom), 0.0001f);
        }

        [Test]
        public void FractionFor_NoUsableHeight_Zero()
        {
            Assert.AreEqual(0f, CentreSplit.FractionFor(100f, Splitter, Splitter, MinTop, MinBottom));
        }
    }
}
