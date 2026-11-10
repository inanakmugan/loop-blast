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

        [Test]
        public void ToJson_LongFields_WrittenAsUnityDoes()
        {
            // Unity writes a long as a plain JSON number, both extremes included (Module 31 save ticks).
            var json = UnityEngine.JsonUtility.ToJson(new LongHolder { small = long.MinValue, big = 638_000_000_000_000_000L });

            Assert.AreEqual("{\"small\":-9223372036854775808,\"big\":638000000000000000}", json);
        }

        [Test]
        public void FromJson_LongFields_RoundTripAndMissingKeyKeepsInitializer()
        {
            var read = UnityEngine.JsonUtility.FromJson<LongHolder>("{\"big\":638000000000000000}");

            Assert.AreEqual(638_000_000_000_000_000L, read.big);
            Assert.AreEqual(LongHolder.Initial, read.small);
        }

        [System.Serializable]
        public sealed class LongHolder
        {
            public const long Initial = 7;
            public long small = Initial;
            public long big;
        }
    }
}
