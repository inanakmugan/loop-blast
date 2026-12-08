using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    // Module 50 (D85): with the development flag forced off, as in the release build, the map has no Dev panel, campaign
    // levels never use the development booster counts and no startup diagnostics are logged; with it on (the Editor and a
    // Development Build) everything stays as before.
    public sealed class DevGateTests
    {
        [Test]
        public void HasDevPanel_ReleaseBuild_False()
        {
            Assert.IsFalse(DevGate.HasDevPanel(false));
            Assert.IsTrue(DevGate.HasDevPanel(true));
        }

        [Test]
        public void IsDevBoostersOn_ReleaseBuild_FalseEvenWithTheOptionOn()
        {
            Assert.IsFalse(DevGate.IsDevBoostersOn(false, true), "never in a release build");
            Assert.IsFalse(DevGate.IsDevBoostersOn(false, false));
            Assert.IsFalse(DevGate.IsDevBoostersOn(true, false), "off until the Dev panel option is on");
            Assert.IsTrue(DevGate.IsDevBoostersOn(true, true));
        }

        [Test]
        public void IsStartupDiagnosticsLogged_ReleaseBuild_False()
        {
            Assert.IsFalse(DevGate.IsStartupDiagnosticsLogged(false));
            Assert.IsTrue(DevGate.IsStartupDiagnosticsLogged(true));
        }
    }
}
