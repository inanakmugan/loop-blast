using LoopBlast.Platform;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class PlatformSmokeTests
    {
        [Test]
        public void PlatformAssembly_IsReachableFromTests()
        {
            var assemblyName = typeof(PlatformAssemblyInfo).Assembly.GetName().Name;

            Assert.AreEqual("LoopBlast.Platform", PlatformAssemblyInfo.Name);
            Assert.AreEqual(PlatformAssemblyInfo.Name, assemblyName);
        }
    }
}
