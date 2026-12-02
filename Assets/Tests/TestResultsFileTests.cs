using System;
using System.IO;
using LoopBlast.EditorTools.Testing;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>Module 41 review tooling: the two files of Run Tests And Save Results, in a temporary folder only.</summary>
    public sealed class TestResultsFileTests
    {
        private string temp;
        private string folder;

        [SetUp]
        public void SetUp()
        {
            temp = Path.Combine(Path.GetTempPath(), "LoopBlastTestResultsFileTests", Guid.NewGuid().ToString("N"));
            folder = Path.Combine(temp, "Claude outputs");
            Directory.CreateDirectory(folder);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(temp))
            {
                Directory.Delete(temp, true);
            }
        }

        [Test]
        public void TryRotate_BothPresent_LatestBecomesPreviousOlderReplaced()
        {
            File.WriteAllText(Path.Combine(folder, TestResultsFile.LatestName), "latest");
            File.WriteAllText(Path.Combine(folder, TestResultsFile.PreviousName), "older");

            Assert.IsTrue(TestResultsFile.TryRotate(folder, out var error), error);

            Assert.IsFalse(File.Exists(Path.Combine(folder, TestResultsFile.LatestName)));
            Assert.AreEqual("latest", File.ReadAllText(Path.Combine(folder, TestResultsFile.PreviousName)));
        }

        [Test]
        public void TryRotate_NoLatest_NothingChanged()
        {
            File.WriteAllText(Path.Combine(folder, TestResultsFile.PreviousName), "older");

            Assert.IsTrue(TestResultsFile.TryRotate(folder, out var error), error);

            Assert.AreEqual("older", File.ReadAllText(Path.Combine(folder, TestResultsFile.PreviousName)));
        }

        [Test]
        public void TryRotate_OtherFiles_Untouched()
        {
            File.WriteAllText(Path.Combine(folder, "prompt.md"), "keep");
            File.WriteAllText(Path.Combine(folder, TestResultsFile.LatestName), "latest");

            Assert.IsTrue(TestResultsFile.TryRotate(folder, out _));

            Assert.AreEqual("keep", File.ReadAllText(Path.Combine(folder, "prompt.md")));
        }

        [Test]
        public void TryWrite_WritesTheLines()
        {
            Assert.IsTrue(TestResultsFile.TryWrite(folder, new[] { "a", "b" }, out var error), error);

            CollectionAssert.AreEqual(new[] { "a", "b" }, File.ReadAllLines(Path.Combine(folder, TestResultsFile.LatestName)));
        }

        [Test]
        public void Guard_DotDotOrRelativeFolder_Refused()
        {
            var dotted = Path.Combine(folder, "..", "elsewhere");
            File.WriteAllText(Path.Combine(folder, TestResultsFile.LatestName), "latest");

            Assert.IsFalse(TestResultsFile.TryRotate(dotted, out var error));
            Assert.IsNotEmpty(error);
            Assert.IsFalse(TestResultsFile.TryWrite(dotted, new[] { "x" }, out _));
            Assert.IsFalse(TestResultsFile.TryWrite("Claude outputs", new[] { "x" }, out _));
            Assert.IsFalse(Directory.Exists(Path.Combine(temp, "elsewhere")), "nothing created outside");
            Assert.IsTrue(File.Exists(Path.Combine(folder, TestResultsFile.LatestName)));
        }
    }
}
