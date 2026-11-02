using System.IO;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace LoopBlast.Ci.Tests
{
    /// <summary>
    /// Guards the CI-only LevelJson shim: its FormatVersion must match the
    /// constant declared in the real Assets/Scripts/Serialization/LevelJson.cs.
    /// </summary>
    public class FormatVersionShimTests
    {
        [Test]
        public void FormatVersion_ShimAndRealLevelJson_AreEqual()
        {
            var path = Path.Combine(ThisDirectory(), "..", "..", "Assets", "Scripts", "Serialization", "LevelJson.cs");
            var source = File.ReadAllText(path);
            var match = Regex.Match(source, @"const\s+int\s+FormatVersion\s*=\s*(\d+)\s*;");

            Assert.IsTrue(match.Success, "FormatVersion constant not found in " + path);
            Assert.AreEqual(Serialization.LevelJson.FormatVersion, int.Parse(match.Groups[1].Value));
        }

        private static string ThisDirectory([CallerFilePath] string file = "") => Path.GetDirectoryName(file);
    }
}
