using System.IO;
using LoopBlast.ImageToLevel;
using NUnit.Framework;

namespace LoopBlast.Tests.ImageToLevel
{
    public sealed class OutputPathsTests
    {
        private static readonly string Root = Path.Combine(Path.GetTempPath(), "LoopBlastOutputPathsTests", "project");

        [Test]
        public void IsSafeOutput_UnderAssets_Refused()
        {
            Assert.IsFalse(OutputPaths.IsSafeOutput(Root, Path.Combine(Root, "Assets", "Resources", "Levels", "img_cat.json")));
            Assert.IsFalse(OutputPaths.IsSafeOutput(Root, Path.Combine(Root, "Assets")));
            Assert.IsFalse(OutputPaths.IsSafeOutput(Root, Path.Combine(Root, "assets", "x.png")));
        }

        [Test]
        public void IsSafeOutput_ClaudeOutputs_Accepted()
        {
            Assert.IsTrue(OutputPaths.IsSafeOutput(Root, OutputPaths.RunFolder(Root, "/somewhere/Showcase")));
            Assert.IsTrue(OutputPaths.IsSafeOutput(Root, Path.Combine(Root, "AssetsBackup", "x.png")));
        }

        [Test]
        public void IsSafeOutput_Empty_Refused()
        {
            Assert.IsFalse(OutputPaths.IsSafeOutput(Root, string.Empty));
        }

        [Test]
        public void RunFolder_IsOutputRootPlusFolderName()
        {
            var folder = OutputPaths.RunFolder(Root, Path.Combine(Path.GetTempPath(), "Loop Blast Showcase") + Path.DirectorySeparatorChar);
            Assert.AreEqual(Path.GetFullPath(Path.Combine(Root, "Claude outputs", "image-levels", "Loop Blast Showcase")), folder);
        }
    }
}
