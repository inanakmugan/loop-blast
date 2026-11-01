using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    // Module 24 plan answer 4: the readout and the Auto button exist only in development builds and the Editor;
    // development players always show them, the Editor only when Loop Blast > Dev > Show Perf Tools is checked.
    public sealed class PerfToolsTests
    {
        [Test]
        public void IsCreated_ReleaseBuild_False()
        {
            Assert.IsFalse(PerfTools.IsCreated(false));
            Assert.IsFalse(PerfTools.IsShown(false, false, true), "a release build shows nothing whatever the flag");
        }

        [Test]
        public void IsShown_DevelopmentPlayer_AlwaysShown()
        {
            Assert.IsTrue(PerfTools.IsCreated(true));
            Assert.IsTrue(PerfTools.IsShown(false, true, false));
        }

        [Test]
        public void IsShown_Editor_FollowsMenuFlag()
        {
            Assert.IsFalse(PerfTools.IsShown(true, true, false), "hidden by default for screenshots");
            Assert.IsTrue(PerfTools.IsShown(true, true, true));
        }
    }
}
