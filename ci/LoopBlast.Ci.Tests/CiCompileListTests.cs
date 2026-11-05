using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using NUnit.Framework;

namespace LoopBlast.Ci.Tests
{
    /// <summary>
    /// Fails when an engine-free file in Assets/Tests (a test or a helper that
    /// mentions none of UnityEngine, UnityEditor, LoopBlast.Runtime or
    /// LoopBlast.Editor) is missing from this project's compile list, so a new
    /// test cannot silently skip CI. The LoopBlast.Editor assembly's namespaces
    /// are LoopBlast.EditorTools.*, so any LoopBlast.Editor* name counts.
    /// </summary>
    public sealed class CiCompileListTests
    {
        private const string TestsPrefix = "$(AssetsDir)Tests/";

        private static readonly Regex EngineReference =
            new Regex(@"\b(UnityEngine|UnityEditor|LoopBlast\.Runtime|LoopBlast\.Editor\w*)\b", RegexOptions.Compiled);

        [Test]
        public void CompileList_EveryEngineFreeTestFile_IsIncluded()
        {
            var testsFolder = Path.Combine(RepoRoot.Path, "Assets", "Tests");
            var projectFile = Path.Combine(RepoRoot.Path, "ci", "LoopBlast.Ci.Tests", "LoopBlast.Ci.Tests.csproj");

            var included = XDocument.Load(projectFile).Descendants("Compile")
                .Select(item => (string)item.Attribute("Include"))
                .Where(include => include != null && include.StartsWith(TestsPrefix, StringComparison.Ordinal))
                .Select(include => include.Substring(TestsPrefix.Length))
                .ToHashSet(StringComparer.Ordinal);

            var missing = Directory.GetFiles(testsFolder, "*.cs", SearchOption.AllDirectories)
                .Where(file => !EngineReference.IsMatch(File.ReadAllText(file)))
                .Select(file => Path.GetRelativePath(testsFolder, file).Replace('\\', '/'))
                .Where(relative => !included.Contains(relative))
                .OrderBy(relative => relative, StringComparer.Ordinal)
                .ToList();

            Assert.IsEmpty(missing,
                "Engine-free files in Assets/Tests missing from ci/LoopBlast.Ci.Tests/LoopBlast.Ci.Tests.csproj; add a "
                + "<Compile Include=\"$(AssetsDir)Tests/...\" /> line for each:\n" + string.Join("\n", missing));
        }
    }
}
