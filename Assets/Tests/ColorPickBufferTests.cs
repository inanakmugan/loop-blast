using System;
using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class ColorPickBufferTests
    {
        private const double Delay = ColorPickBuffer.CommitDelaySeconds;

        [Test]
        public void IsDue_ValueStillChanging_FalseUntilItRestsForTheDelay()
        {
            var buffer = new ColorPickBuffer();
            buffer.Change(1, "#102030", 7, 10);
            buffer.Change(1, "#112233", 7, 10 + Delay * 0.5);

            Assert.IsFalse(buffer.IsDue(10 + Delay * 1.2));
            Assert.IsTrue(buffer.IsDue(10 + Delay * 2.0));
        }

        [Test]
        public void Take_AfterSeveralChanges_LastValueOnceThenEmpty()
        {
            var buffer = new ColorPickBuffer();
            buffer.Change(2, "#000000", 3, 0);
            buffer.Change(2, "#ABCDEF", 3, 0.1);

            var pick = buffer.Take();

            Assert.AreEqual((2, "#ABCDEF", 3), pick);
            Assert.IsFalse(buffer.HasPending);
            Assert.IsFalse(buffer.IsDue(100));
            Assert.Throws<InvalidOperationException>(() => buffer.Take());
        }

        [Test]
        public void IsPendingFor_OtherEntryOrVersion_False()
        {
            var buffer = new ColorPickBuffer();
            buffer.Change(1, "#102030", 7, 0);

            Assert.IsTrue(buffer.IsPendingFor(1, 7));
            Assert.IsFalse(buffer.IsPendingFor(2, 7));
            Assert.IsFalse(buffer.IsPendingFor(1, 8));
        }

        [Test]
        public void Change_WhileAnotherEntryIsPending_Throws()
        {
            var buffer = new ColorPickBuffer();
            buffer.Change(1, "#102030", 7, 0);

            Assert.Throws<InvalidOperationException>(() => buffer.Change(2, "#102030", 7, 0.1));
        }

        [Test]
        public void Clear_Pending_NothingLeftToCommit()
        {
            var buffer = new ColorPickBuffer();
            buffer.Change(1, "#102030", 7, 0);

            buffer.Clear();

            Assert.IsFalse(buffer.HasPending);
            Assert.IsFalse(buffer.IsDue(Delay * 10));
        }
    }
}
