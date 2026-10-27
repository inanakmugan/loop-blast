using LoopBlast.Core;
using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>The Level Editor's element value (Module 10).</summary>
    public sealed class DraftElementTests
    {
        private static readonly DraftElement Sample = new DraftElement(ElementType.HardPixel, 1, 2, 3, 3, 1, 6);

        [Test]
        public void Contains_InsideAndOutsideTheRectangle()
        {
            Assert.IsTrue(Sample.Contains(4, 3));
            Assert.IsFalse(Sample.Contains(5, 3));
            Assert.IsFalse(Sample.Contains(2, 4));
        }

        [Test]
        public void WithCopies_ChangeOneFieldOnly()
        {
            Assert.IsTrue(Sample.WithColor(2).ContentEquals(new DraftElement(ElementType.HardPixel, 2, 2, 3, 3, 1, 6)));
            Assert.IsTrue(Sample.WithHitCount(9).ContentEquals(new DraftElement(ElementType.HardPixel, 1, 2, 3, 3, 1, 9)));
            Assert.IsTrue(Sample.WithPosition(0, 0).ContentEquals(new DraftElement(ElementType.HardPixel, 1, 0, 0, 3, 1, 6)));
        }

        // Module 13: every copy keeps a Door's housing end; only WithHousingFlipped changes it.
        [Test]
        public void WithCopies_Door_KeepHousingEnd()
        {
            var door = new DraftElement(ElementType.Door, 1, 2, 3, 4, 1, 8, true);

            Assert.IsTrue(door.WithColor(2).HousingAtStart);
            Assert.IsTrue(door.WithHitCount(5).HousingAtStart);
            Assert.IsTrue(door.WithPosition(0, 0).HousingAtStart);
            Assert.IsFalse(door.WithHousingFlipped().HousingAtStart);
            Assert.IsFalse(door.ContentEquals(door.WithHousingFlipped()));
            Assert.IsTrue(door.WithHousingFlipped().WithHousingFlipped().ContentEquals(door));
        }

        [Test]
        public void ContentEquals_DifferentSize_False()
        {
            Assert.IsFalse(Sample.ContentEquals(new DraftElement(ElementType.HardPixel, 1, 2, 3, 2, 1, 6)));
            Assert.IsFalse(Sample.ContentEquals(null));
        }
    }
}
