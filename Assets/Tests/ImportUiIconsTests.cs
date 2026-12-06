using System;
using System.IO;
using System.Linq;
using LoopBlast.EditorTools.Art;
using LoopBlast.EditorTools.LevelEditing;
using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 39 (D73): Loop Blast > Art > Import UI Icons on a fixture folder. Synthetic sources (an opaque disc in a
    /// ring of near-transparent haze) go to a temporary folder outside the project; the output goes to a temporary
    /// folder under Assets that TearDown deletes.
    /// </summary>
    public sealed class ImportUiIconsTests
    {
        // Module 47 fifth follow-up: each case writes into its own folder, Assets/Tests/TempUiIconImport_<guid>, never reused
        // (TempAssetFolder), so no case writes a .meta path another case has just deleted.
        private const string FolderPrefix = "TempUiIconImport";
        private string outputRoot;

        private string OutputRoot => outputRoot;
        private string OutputFolder => OutputRoot + "/Icons";
        private string IconSetPath => OutputRoot + "/UiIcons.asset";
        private string AtlasPath => OutputRoot + "/UiIcons.spriteatlasv2";
        private const int SourceSize = 64;
        private const byte HazeAlpha = 4;
        private const byte BodyAlpha = 220;

        private string sourceFolder;
        private UiIconImportConfig config;

        // Folders an earlier or aborted run left behind.
        [OneTimeSetUp]
        public void DeleteLeftovers() => TempAssetFolder.DeleteLeftovers(FolderPrefix);

        [SetUp]
        public void SetUp()
        {
            outputRoot = TempAssetFolder.NewPath(FolderPrefix);
            sourceFolder =Path.Combine(Path.GetTempPath(), "LoopBlastUiIconFixture" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(sourceFolder);
            foreach (var name in UiIconRecipe.FileNames)
            {
                File.WriteAllBytes(Path.Combine(sourceFolder, name), FixturePng());
            }

            config = ScriptableObject.CreateInstance<UiIconImportConfig>();
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(config);
            TempAssetFolder.Delete(OutputRoot);

            if (Directory.Exists(sourceFolder))
            {
                Directory.Delete(sourceFolder, true);
            }
        }

        [Test]
        public void Run_WritesNineIconsAtTheSizeWithTheHazeCleared()
        {
            var result = ImportUiIcons.Run(sourceFolder, OutputFolder, IconSetPath, AtlasPath, config);

            Assert.IsTrue(result.Succeeded, string.Join("\n", result.Errors));
            foreach (var name in UiIconRecipe.FileNames)
            {
                var png = PngReader.Read(Path.Combine(OutputFolder, name));
                Assert.IsTrue(png.Succeeded, name);
                Assert.AreEqual(config.OutputSize, png.Width, name);
                Assert.AreEqual(config.OutputSize, png.Height, name);
                var alphas = Enumerable.Range(0, png.Width * png.Height).Select(i => png.Rgba[i * 4 + 3]).ToList();
                Assert.IsFalse(alphas.Any(a => a > 0 && a < config.AlphaThreshold), $"{name}: no haze left");
                Assert.IsTrue(alphas.Any(a => a >= BodyAlpha - 1), $"{name}: the body kept");
                Assert.AreEqual(0, png.Rgba[3], $"{name}: the corner is clear");
            }
        }

        [Test]
        public void Run_SetsTheSpriteImportSettings()
        {
            ImportUiIcons.Run(sourceFolder, OutputFolder, IconSetPath, AtlasPath, config);

            foreach (var name in UiIconRecipe.FileNames)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(OutputFolder + "/" + name);
                Assert.AreEqual(TextureImporterType.Sprite, importer.textureType, name);
                Assert.AreEqual(SpriteImportMode.Single, importer.spriteImportMode, name);
                Assert.AreEqual(config.OutputSize, importer.spritePixelsPerUnit, name);
                Assert.IsFalse(importer.mipmapEnabled, name);
                Assert.AreEqual(FilterMode.Bilinear, importer.filterMode, name);
                Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression, name + ": the atlas compresses");
                Assert.IsFalse(importer.isReadable, name);
            }

            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(AtlasPath);
            Assert.IsNotNull(atlas);
            Assert.AreEqual(UiIconRecipe.FileNames.Count, atlas.GetPackables().Length);
            var atlasImporter = (SpriteAtlasImporter)AssetImporter.GetAtPath(AtlasPath);
            var platform = atlasImporter.GetPlatformSettings("DefaultTexturePlatform");
            Assert.AreEqual(config.AtlasCompression, platform.textureCompression);
            Assert.AreEqual(config.AtlasMaxSize, platform.maxTextureSize);
            Assert.IsTrue(atlasImporter.includeInBuild);

            var set = AssetDatabase.LoadAssetAtPath<UiIconSet>(IconSetPath);
            Assert.IsNotNull(set);
            CollectionAssert.IsEmpty(set.MissingEntries());
            Assert.AreEqual(OutputFolder + "/" + UiIconRecipe.Files.Coin, AssetDatabase.GetAssetPath(set.Coin));
        }

        // Compare before save: a second run writes nothing and reports nothing.
        [Test]
        public void Run_Twice_SecondRunChangesNothing()
        {
            var first = ImportUiIcons.Run(sourceFolder, OutputFolder, IconSetPath, AtlasPath, config);
            var bytes = File.ReadAllBytes(Path.Combine(OutputFolder, UiIconRecipe.Files.Coin));

            var second = ImportUiIcons.Run(sourceFolder, OutputFolder, IconSetPath, AtlasPath, config);

            CollectionAssert.IsNotEmpty(first.Changes);
            Assert.IsTrue(second.Succeeded);
            CollectionAssert.IsEmpty(second.Changes, string.Join("\n", second.Changes));
            CollectionAssert.AreEqual(bytes, File.ReadAllBytes(Path.Combine(OutputFolder, UiIconRecipe.Files.Coin)));
        }

        // A missing source stops the run before anything is written and names the file.
        [Test]
        public void Run_MissingSource_ErrorNamesTheFileAndWritesNothing()
        {
            File.Delete(Path.Combine(sourceFolder, UiIconRecipe.Files.Gift));

            var result = ImportUiIcons.Run(sourceFolder, OutputFolder, IconSetPath, AtlasPath, config);

            Assert.IsFalse(result.Succeeded);
            StringAssert.Contains(UiIconRecipe.Files.Gift, string.Join(" ", result.Errors));
            CollectionAssert.IsEmpty(result.Changes);
            Assert.IsFalse(AssetDatabase.IsValidFolder(OutputFolder), "nothing written");
            Assert.IsNull(AssetDatabase.LoadAssetAtPath<UiIconSet>(IconSetPath));
        }

        // A disc of BodyAlpha in a 2-pixel ring of HazeAlpha, on a clear SourceSize square.
        private static byte[] FixturePng()
        {
            var texture = new Texture2D(SourceSize, SourceSize, TextureFormat.RGBA32, false);
            try
            {
                var colors = new Color32[SourceSize * SourceSize];
                var center = (SourceSize - 1) / 2f;
                var radius = SourceSize / 4f;
                for (var y = 0; y < SourceSize; y++)
                {
                    for (var x = 0; x < SourceSize; x++)
                    {
                        var distance = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center));
                        var alpha = distance <= radius ? BodyAlpha : distance <= radius + 2f ? HazeAlpha : (byte)0;
                        colors[y * SourceSize + x] = new Color32(255, 200, 40, alpha);
                    }
                }

                texture.SetPixels32(colors);
                texture.Apply(false);
                return texture.EncodeToPNG();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }
    }
}
