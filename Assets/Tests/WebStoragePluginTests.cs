using System.IO;
using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEditor;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 53 (D88): the localStorage plugin is imported for WebGL players and defines the three functions
    /// WebLocalStorage imports, so its DllImports resolve in a Web build; the Editor keeps using PlayerPrefs. Unity only;
    /// not in the CI list.
    /// </summary>
    public sealed class WebStoragePluginTests
    {
        private const string PluginPath = "Assets/Plugins/WebGL/LoopBlastStorage.jslib";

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

            StringAssert.Contains("LoopBlast_StorageRead:", text);
            StringAssert.Contains("LoopBlast_StorageWrite:", text);
            StringAssert.Contains("LoopBlast_StorageRemove:", text);
        }

        [Test]
        public void GameTextStorage_InTheEditor_IsPlayerPrefs()
        {
            Assert.IsInstanceOf<PlayerPrefsTextStorage>(GameTextStorage.Create());
        }
    }
}
