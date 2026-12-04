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

        // Module 42 (D76): the fps readout shows only while the map's Dev panel option is on, which is off by default;
        // a release build never shows it.
        [Test]
        public void IsFpsShown_HiddenByDefault_OnlyWithTheDevPanelOption()
        {
            Assert.IsFalse(PerfTools.IsFpsShown(true, false), "a development player hides it until the option is on");
            Assert.IsTrue(PerfTools.IsFpsShown(true, true));
            Assert.IsFalse(PerfTools.IsFpsShown(false, true), "never in a release build");
        }

        // Module 42: a level started without the Menu scene follows Show Perf Tools, in the Editor only.
        [Test]
        public void IsFpsShownDirect_EditorMenuFlagOnly()
        {
            Assert.IsFalse(PerfTools.IsFpsShownDirect(true, true, false), "hidden by default in the Editor");
            Assert.IsTrue(PerfTools.IsFpsShownDirect(true, true, true));
            Assert.IsFalse(PerfTools.IsFpsShownDirect(false, true, true), "a development player never shows it this way");
            Assert.IsFalse(PerfTools.IsFpsShownDirect(false, false, true));
        }
    }
}
