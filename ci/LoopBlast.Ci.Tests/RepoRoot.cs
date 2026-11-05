using System.IO;
using System.Runtime.CompilerServices;
using NUnit.Framework;

namespace LoopBlast.Ci.Tests
{
    /// <summary>The repository root, found from this source file's location.</summary>
    public static class RepoRoot
    {
        /// <summary>Absolute path of the repository root (the folder holding Assets).</summary>
        public static string Path { get; } = Find();

        /// <summary>Absolute path of Assets/Resources/Levels.</summary>
        public static string LevelsFolder => System.IO.Path.Combine(Path, "Assets", "Resources", "Levels");

        private static string Find([CallerFilePath] string file = "") =>
            System.IO.Path.GetFullPath(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(file), "..", ".."));
    }
}

/// <summary>
/// Runs once for the whole assembly (no namespace): makes the repository root
/// the working directory, as it is in the Unity Editor, so tests that open
/// "Assets/..." by relative path find their files.
/// </summary>
[SetUpFixture]
public sealed class CiWorkingDirectory
{
    [OneTimeSetUp]
    public void UseRepositoryRoot() => Directory.SetCurrentDirectory(LoopBlast.Ci.Tests.RepoRoot.Path);
}
