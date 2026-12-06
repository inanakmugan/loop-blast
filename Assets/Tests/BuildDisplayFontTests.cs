using System.Linq;
using LoopBlast.EditorTools.Art;
using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 40 (D74): Loop Blast > Art > Build Display Font, from the repository's display font source (Loop Blast
    /// Display since Module 47) into a temporary folder
    /// under Assets that TearDown deletes, and its config. The font is checked through its asset path: the test
    /// assembly has no TMP reference.
    /// </summary>
    public sealed class BuildDisplayFontTests
    {
        // Module 47 fifth follow-up: each case writes into its own folder, Assets/Tests/TempDisplayFont_<guid>, never reused
        // (TempAssetFolder), so no case writes a .meta path another case has just deleted.
        private const string FolderPrefix = "TempDisplayFont";
        private string outputRoot;
        private DisplayFontConfig config;

        private string OutputRoot => outputRoot;
        private string FontPath => OutputRoot + "/Display SDF.asset";
        private string MaterialPath => OutputRoot + "/Display.mat";
        private string KitSetPath => OutputRoot + "/UiKit.asset";

        // Folders an earlier or aborted run left behind.
        [OneTimeSetUp]
        public void DeleteLeftovers() => TempAssetFolder.DeleteLeftovers(FolderPrefix);

        [SetUp]
        public void SetUp()
        {
            outputRoot = TempAssetFolder.NewPath(FolderPrefix);
            config = ScriptableObject.CreateInstance<DisplayFontConfig>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(config);
            TempAssetFolder.Delete(OutputRoot);
        }

        [Test]
        public void Defaults_NoErrors()
        {
            CollectionAssert.IsEmpty(config.Validate());
            Assert.AreEqual(0.28f, config.OutlineWidth);
            Assert.AreEqual(1024, config.AtlasSize);
        }

        [Test]
        public void Validate_BrokenValues_NamesTheFields()
        {
            Set("samplingSize", p => p.intValue = 0);
            Set("atlasSize", p => p.intValue = 1000);
            Set("outlineWidth", p => p.floatValue = 2f);
            Set("outlineColor", p => p.colorValue = new Color(0f, 0f, 0f, 0.5f));

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("samplingSize", errors);
            StringAssert.Contains("atlasSize", errors);
            StringAssert.Contains("outlineWidth", errors);
            StringAssert.Contains("outlineColor", errors);
        }

        [Test]
        public void Run_CreatesFontAndOutlinedMaterial_FillsTheKit()
        {
            var result = Run();

            Assert.IsTrue(result.Succeeded, string.Join("\n", result.Errors));
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            Assert.IsNotNull(material);
            CollectionAssert.Contains(material.shaderKeywords, "OUTLINE_ON");
            CollectionAssert.Contains(material.shaderKeywords, "UNDERLAY_ON");
            Assert.AreEqual(config.OutlineWidth, material.GetFloat("_OutlineWidth"), 1e-4f);
            var atlas = AssetDatabase.LoadAllAssetsAtPath(FontPath).OfType<Texture2D>().Single();
            Assert.AreSame(atlas, material.mainTexture, "the material draws the font's atlas");
            var missing = AssetDatabase.LoadAssetAtPath<UiKitSet>(KitSetPath).MissingEntries();
            CollectionAssert.DoesNotContain(missing, "displayFont");
            CollectionAssert.DoesNotContain(missing, "displayMaterial");
        }

        [Test]
        public void Run_Twice_SecondRunChangesNothing()
        {
            var first = Run();
            var second = Run();

            CollectionAssert.IsNotEmpty(first.Changes);
            Assert.IsTrue(second.Succeeded);
            CollectionAssert.IsEmpty(second.Changes, string.Join("\n", second.Changes));
        }

        // A changed outline touches only the material.
        [Test]
        public void Run_ChangedOutline_OnlyTheMaterialChanges()
        {
            Run();
            Set("outlineWidth", p => p.floatValue = 0.2f);

            var result = Run();

            Assert.AreEqual(1, result.Changes.Count, string.Join("\n", result.Changes));
            StringAssert.Contains(MaterialPath, result.Changes[0]);
            Assert.AreEqual(0.2f, AssetDatabase.LoadAssetAtPath<Material>(MaterialPath).GetFloat("_OutlineWidth"), 1e-4f);
        }

        // A changed atlas setting rebuilds the font in place; the GUID stays and the material follows the new atlas.
        // Regression: destroying the temporary font tried to destroy the saved atlas and material (an error log fails
        // the test), and the file holds exactly the font, one atlas and one material afterwards, also after two rebuilds.
        [Test]
        public void Run_ChangedPadding_RebuildsInPlaceKeepingTheGuid()
        {
            Run();
            var guid = AssetDatabase.AssetPathToGUID(FontPath);
            Set("padding", p => p.intValue = 10);

            var result = Run();

            Assert.IsTrue(result.Succeeded, string.Join("\n", result.Errors));
            Assert.AreEqual(guid, AssetDatabase.AssetPathToGUID(FontPath));
            AssertOnlyTheFontAndItsParts();

            Set("padding", p => p.intValue = 11);
            result = Run();

            Assert.IsTrue(result.Succeeded, string.Join("\n", result.Errors));
            Assert.AreEqual(guid, AssetDatabase.AssetPathToGUID(FontPath));
            AssertOnlyTheFontAndItsParts();
            CollectionAssert.IsEmpty(Run().Changes, "a further run changes nothing");
        }

        // In memory and, after a fresh import, from the file on disk.
        private void AssertOnlyTheFontAndItsParts()
        {
            for (var pass = 0; pass < 2; pass++)
            {
                var parts = AssetDatabase.LoadAllAssetsAtPath(FontPath);
                Assert.AreEqual(3, parts.Length, "the font, its atlas and its material");
                var atlas = parts.OfType<Texture2D>().Single();
                Assert.AreSame(atlas, parts.OfType<Material>().Single().mainTexture, "the font's own material");
                Assert.AreSame(atlas, AssetDatabase.LoadAssetAtPath<Material>(MaterialPath).mainTexture, "the display material");
                AssetDatabase.ImportAsset(FontPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            }
        }

        [Test]
        public void Run_MissingSource_ErrorAndNothingWritten()
        {
            var result = BuildDisplayFont.Run(OutputRoot + "/None.ttf", FontPath, MaterialPath, KitSetPath, config);

            Assert.IsFalse(result.Succeeded);
            CollectionAssert.IsEmpty(result.Changes);
            Assert.IsFalse(AssetDatabase.IsValidFolder(OutputRoot));
        }

        private UiImportResult Run() => BuildDisplayFont.Run(BuildDisplayFont.SourcePath, FontPath, MaterialPath, KitSetPath, config);

        private void Set(string field, System.Action<SerializedProperty> apply)
        {
            var serialized = new SerializedObject(config);
            apply(serialized.FindProperty(field));
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
