using System.Collections.Generic;
using System.Linq;
using LoopBlast.EditorTools.Release;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 54 (D93): every engine module the game's code needs is still in the project after the unused ones went. What
    /// is needed comes from the compiled code, what a module depends on from the Web player's own list, and what the
    /// project has from the packages Unity resolved.
    /// </summary>
    public sealed class EngineModulesTests
    {
        private const string Modules =
            "PlatformModuleSetup:\n  modules:\n" +
            "  - name: Core\n    dependencies: []\n    strippable: 1\n    controlledByBuiltinPackage: 0\n" +
            "  - name: Physics\n    dependencies:\n      - Core\n    strippable: 1\n    controlledByBuiltinPackage: 1\n" +
            "  - name: Vehicles\n    dependencies:\n      - Core\n      - Physics\n    strippable: 1\n    controlledByBuiltinPackage: 1\n";

        private static IReadOnlyList<EngineModule> WebModules()
        {
            var text = EngineModules.ReadModuleList();
            if (text == null)
            {
                Assert.Ignore("Web Build Support is not installed");
            }

            return EngineModules.ParseModules(text);
        }

        private static IReadOnlyList<string> MissingFromProject(IEnumerable<string> needed) =>
            EngineModules.Missing(WebModules(), EngineModules.ParseResolved(EngineModules.ReadLock()), needed);

        [Test]
        public void ParseModules_NamesDependenciesAndPackageFlag()
        {
            var modules = EngineModules.ParseModules(Modules);

            CollectionAssert.AreEqual(new[] { "Core", "Physics", "Vehicles" }, modules.Select(module => module.Name));
            CollectionAssert.IsEmpty(modules[0].Dependencies);
            CollectionAssert.AreEqual(new[] { "Core", "Physics" }, modules[2].Dependencies);
            Assert.IsFalse(modules[0].IsPackage);
            Assert.IsTrue(modules[2].IsPackage);
        }

        [Test]
        public void ParseResolved_LockFile_OnlyResolvedModules()
        {
            const string text = "{\n  \"dependencies\": {\n    \"com.unity.modules.audio\": {\n      \"dependencies\": {\n" +
                                "        \"com.unity.modules.video\": \"1.0.0\"\n      }\n    },\n    \"com.unity.timeline\": {\n    }\n  }\n}\n";

            CollectionAssert.AreEquivalent(new[] { "audio" }, EngineModules.ParseResolved(text));
        }

        [Test]
        public void MissingModule_Dependency_IsNamed()
        {
            var missing = EngineModules.Missing(EngineModules.ParseModules(Modules), new HashSet<string> { "Vehicles" }, new[] { "Vehicles" });

            CollectionAssert.AreEqual(new[] { "com.unity.modules.physics: Vehicles depends on it" }, missing);
        }

        [Test]
        public void CodeMadeClasses_EveryModule_IsInTheProject()
        {
            var made = CodeMadeClasses.Find(CodeMadeClasses.RuntimeAssemblies());
            var names = made.Select(entry => entry.ClassName).ToList();

            // Known makers, so a reader that finds nothing cannot pass: a sprite, a text's own renderer, a sound source.
            CollectionAssert.IsSubsetOf(new[] { "SpriteRenderer", "MeshRenderer", "SortingGroup", "AudioSource" }, names);
            CollectionAssert.IsEmpty(MissingFromProject(made.Select(entry => entry.Module)));
        }

        [Test]
        public void RuntimeReferences_EveryModule_IsInTheProject()
        {
            var used = CodeMadeClasses.RuntimeAssemblies().SelectMany(assembly => assembly.GetReferencedAssemblies()).Select(EngineModules.ModuleOf)
                .Where(module => module != null).Distinct().ToList();

            CollectionAssert.IsNotEmpty(used);
            CollectionAssert.IsEmpty(MissingFromProject(used));
        }

        [Test]
        public void ParseRegistered_BuildList_LastNamePart()
        {
            const string text = "\tRegisterUnityClass<SpriteRenderer>(\"Core\");\n\tRegisterUnityClass<UI::RectTransform>(\"Core\");\n\t//Skipping Object\n";

            var registered = CodeMadeClasses.ParseRegistered(text);

            CollectionAssert.AreEquivalent(new[] { "SpriteRenderer", "RectTransform" }, registered);
            var made = new[] { new CodeMadeClass("SpriteRenderer", "Core", "A.B"), new CodeMadeClass("AudioSource", "Audio", "C.D") };
            CollectionAssert.AreEqual(new[] { "AudioSource" }, CodeMadeClasses.Missing(made, registered).Select(entry => entry.ClassName));
        }
    }
}
