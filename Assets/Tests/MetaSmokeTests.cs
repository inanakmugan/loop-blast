using LoopBlast.Meta;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class MetaSmokeTests
    {
        [Test]
        public void MetaAssembly_IsReachableFromTests()
        {
            var assemblyName = typeof(MetaAssemblyInfo).Assembly.GetName().Name;

            Assert.AreEqual("LoopBlast.Meta", MetaAssemblyInfo.Name);
            Assert.AreEqual(MetaAssemblyInfo.Name, assemblyName);
        }
    }
}
