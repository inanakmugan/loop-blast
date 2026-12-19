using System.IO;
using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEditor;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 50 device fixes: the page visibility plugin is imported for WebGL players and defines the two functions
    /// WebPage imports, so its DllImports resolve in a Web build; in the Editor there is no page, so Watch does nothing and
    /// the hide count stays 0. Unity only; not in the CI list.
    /// </summary>
    public sealed class WebPagePluginTests
    {
        private const string PluginPath = "Assets/Plugins/WebGL/LoopBlastPage.jslib";

        [Test]
        public void Plugin_ImportedForWebGL()
        {
            var importer = AssetImporter.GetAtPath(PluginPath) as PluginImporter;

            Assert.IsNotNull(importer, $"{PluginPath} is imported as a plugin");
            Assert.IsTrue(importer.GetCompatibleWithPlatform(BuildTarget.WebGL), "compatible with WebGL");
        }

        [Test]
        public void Plugin_DefinesTheImportedFunctions()
        {
            var text = File.ReadAllText(PluginPath);

            StringAssert.Contains("LoopBlast_WatchPage:", text);
            StringAssert.Contains("LoopBlast_PageHideCount:", text);
            StringAssert.Contains("visibilitychange", text);
            StringAssert.Contains("'$WEBAudio'", text, "the listener reaches Unity's AudioContext through its library dependency");
        }

        [Test]
        public void WebPage_InTheEditor_NoPageNoHides()
        {
            WebPage.Watch();

            Assert.AreEqual(0, WebPage.HideCount);
        }
    }
}
