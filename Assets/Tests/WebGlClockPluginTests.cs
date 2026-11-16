using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEditor;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 36: the browser time zone plugin is imported for WebGL players, so SystemClock's DllImport resolves
    /// in a Web build, and the clock reads .NET's offset everywhere else (the Editor). Unity only; not in the CI list.
    /// </summary>
    public sealed class WebGlClockPluginTests
    {
        private const string PluginPath = "Assets/Plugins/WebGL/LoopBlastClock.jslib";

        [Test]
        public void Plugin_ImportedForWebGL()
        {
            var importer = AssetImporter.GetAtPath(PluginPath) as PluginImporter;

            Assert.IsNotNull(importer, $"{PluginPath} is imported as a plugin");
            Assert.IsTrue(importer.GetCompatibleWithPlatform(BuildTarget.WebGL), "compatible with WebGL");
        }

        [Test]
        public void SystemClock_InTheEditor_ReadsDotNet()
        {
            var clock = new SystemClock();

            Assert.IsFalse(clock.IsBrowserOffsetUsed);
            Assert.AreEqual(SystemClock.DotNetSource, clock.Source);
            Assert.AreEqual(clock.DotNetOffset, clock.LocalUtcOffset);
        }
    }
}
