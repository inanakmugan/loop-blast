using LoopBlast.Solver;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class SolverSmokeTests
    {
        [Test]
        public void SolverAssembly_IsReachableFromTests()
        {
            var assemblyName = typeof(SolverAssemblyInfo).Assembly.GetName().Name;

            Assert.AreEqual("LoopBlast.Solver", SolverAssemblyInfo.Name);
            Assert.AreEqual(SolverAssemblyInfo.Name, assemblyName);
        }
    }
}
