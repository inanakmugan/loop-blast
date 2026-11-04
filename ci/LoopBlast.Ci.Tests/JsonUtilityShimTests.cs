using System.Collections.Generic;
using System.IO;
using System.Linq;
using LoopBlast.Serialization;
using NUnit.Framework;

namespace LoopBlast.Ci.Tests
{
    /// <summary>
    /// Proves the CI JsonUtility stand-in against Unity's own output: every
    /// level file in Assets/Resources/Levels was written by Unity's JsonUtility
    /// through LevelJson.Write, so reading it and writing it again must give
    /// the file text byte for byte (the Level Editor only adds a final newline).
    /// </summary>
    public sealed class JsonUtilityShimTests
    {
        private static IEnumerable<string> LevelFiles() =>
            Directory.GetFiles(RepoRoot.LevelsFolder, "*.json").OrderBy(path => path).Select(Path.GetFileName);

        [Test]
        public void LevelFiles_FolderHasFiles_AtLeastOne()
        {
            CollectionAssert.IsNotEmpty(LevelFiles());
        }

        [TestCaseSource(nameof(LevelFiles))]
        public void Write_ReadOfLevelFile_ByteIdenticalToFile(string fileName)
        {
            var fileText = File.ReadAllText(Path.Combine(RepoRoot.LevelsFolder, fileName));
            var expected = fileText.EndsWith("\n") ? fileText.Substring(0, fileText.Length - 1) : fileText;

            var written = LevelJson.Write(LevelJson.Read(fileText));

            Assert.AreEqual(expected, written);
        }
    }
}
