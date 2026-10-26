using System;
using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class DeferredCommandTests
    {
        [Test]
        public void Take_AfterSet_ReturnsTheCommandOnceThenNothing()
        {
            var runs = 0;
            var pending = new DeferredCommand();
            pending.Set(() => runs++);

            pending.Take()?.Invoke();
            pending.Take()?.Invoke();

            Assert.AreEqual(1, runs);
            Assert.IsFalse(pending.IsPending);
        }

        [Test]
        public void Set_Twice_OnlyTheLastRuns()
        {
            var ran = string.Empty;
            var pending = new DeferredCommand();
            pending.Set(() => ran += "first");
            pending.Set(() => ran += "second");

            pending.Take()?.Invoke();

            Assert.AreEqual("second", ran);
        }

        // What the window does before a domain reload, on enable and on a Play mode change: a queued Play is dropped.
        [Test]
        public void Clear_QueuedCommand_NeverRuns()
        {
            var runs = 0;
            var pending = new DeferredCommand();
            pending.Set(() => runs++);

            pending.Clear();

            Assert.IsFalse(pending.IsPending);
            Assert.IsNull(pending.Take());
            Assert.AreEqual(0, runs);
        }

        [Test]
        public void Set_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new DeferredCommand().Set(null));
        }
    }
}
