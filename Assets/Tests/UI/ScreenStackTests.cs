using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class ScreenStackTests
    {
        private static ScreenStack OnMap()
        {
            var stack = new ScreenStack();
            stack.ShowFull(ScreenId.Map);
            return stack;
        }

        // Module 41 follow-up: the entry under the top dialog, which is hidden while the dialog is open.
        [Test]
        public void Below_TheEntryUnderTheTopDialog()
        {
            var stack = new ScreenStack();
            stack.ShowFull(ScreenId.Level);
            Assert.AreEqual(ScreenId.None, stack.Below, "no dialog");

            stack.Push(ScreenId.Pause);
            Assert.AreEqual(ScreenId.Level, stack.Below, "the level under one dialog");

            stack.Push(ScreenId.LossWarning);
            Assert.AreEqual(ScreenId.Pause, stack.Below, "the pause panel under the warning");

            stack.Back();
            Assert.AreEqual(ScreenId.Level, stack.Below);
        }

        [Test]
        public void ShowFull_Map_IsTopAndTakesInput()
        {
            var stack = OnMap();

            Assert.AreEqual(ScreenId.Map, stack.Top);
            Assert.IsTrue(stack.AcceptsInput(ScreenId.Map));
            Assert.IsFalse(stack.IsDialogOpen);
        }

        [Test]
        public void Push_Dialog_BlocksInputBelowIt()
        {
            var stack = OnMap();

            Assert.IsTrue(stack.Push(ScreenId.HeartRefill));

            Assert.AreEqual(ScreenId.HeartRefill, stack.Top);
            Assert.IsTrue(stack.IsDialogOpen);
            Assert.IsTrue(stack.AcceptsInput(ScreenId.HeartRefill));
            Assert.IsFalse(stack.AcceptsInput(ScreenId.Map), "input below the top dialog is blocked");
        }

        [Test]
        public void Push_TwoDialogs_OnlyTheTopTakesInput()
        {
            var stack = OnMap();
            stack.Push(ScreenId.DevPanel);
            stack.Push(ScreenId.HeartRefill);

            Assert.IsFalse(stack.AcceptsInput(ScreenId.DevPanel));
            Assert.IsTrue(stack.AcceptsInput(ScreenId.HeartRefill));
            CollectionAssert.AreEqual(new[] { ScreenId.DevPanel, ScreenId.HeartRefill }, stack.Dialogs);
        }

        [Test]
        public void Push_SameDialogTwice_SecondRefused()
        {
            var stack = OnMap();
            stack.Push(ScreenId.HeartRefill);

            Assert.IsFalse(stack.Push(ScreenId.HeartRefill));
            Assert.AreEqual(1, stack.Dialogs.Count);
        }

        [Test]
        public void Push_BeforeAnyFullScreen_Refused()
        {
            Assert.IsFalse(new ScreenStack().Push(ScreenId.HeartRefill));
        }

        [Test]
        public void Back_ClosesTopDialogOnly()
        {
            var stack = OnMap();
            stack.Push(ScreenId.DevPanel);
            stack.Push(ScreenId.HeartRefill);

            Assert.IsTrue(stack.Back());

            Assert.AreEqual(ScreenId.DevPanel, stack.Top);
        }

        [Test]
        public void Back_OnlyFullScreen_FalseAndNoChange()
        {
            var stack = OnMap();
            var revision = stack.Revision;

            Assert.IsFalse(stack.Back());
            Assert.AreEqual(ScreenId.Map, stack.Top);
            Assert.AreEqual(revision, stack.Revision);
        }

        [Test]
        public void Close_NotTheTop_Refused()
        {
            var stack = OnMap();
            stack.Push(ScreenId.DevPanel);
            stack.Push(ScreenId.HeartRefill);

            Assert.IsFalse(stack.Close(ScreenId.DevPanel));
            Assert.IsTrue(stack.Close(ScreenId.HeartRefill));
            Assert.IsTrue(stack.Close(ScreenId.DevPanel));
            Assert.AreEqual(ScreenId.Map, stack.Top);
        }

        [Test]
        public void ShowFull_WithDialogsOpen_ClosesThem()
        {
            var stack = OnMap();
            stack.Push(ScreenId.HeartRefill);

            stack.ShowFull(ScreenId.Map);

            Assert.IsFalse(stack.IsDialogOpen);
            Assert.IsFalse(stack.IsOpen(ScreenId.HeartRefill));
        }

        [Test]
        public void Revision_CountsEveryChange()
        {
            var stack = OnMap();
            var before = stack.Revision;

            stack.Push(ScreenId.HeartRefill);
            stack.Back();

            Assert.AreEqual(before + 2, stack.Revision);
        }
    }
}
