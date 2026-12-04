using System;
using System.IO;
using System.Linq;
using LoopBlast.EditorTools.Art;
using LoopBlast.EditorTools.LevelEditing;
using LoopBlast.Meta;
using LoopBlast.Runtime;
using LoopBlast.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 40 (D74): Loop Blast > Art > Import UI Kit on a fixture folder. Synthetic sources (an opaque box in a
    /// hazy image; an opaque background) go to a temporary folder outside the project; the output goes to a temporary
    /// folder under Assets that TearDown deletes.
    /// </summary>
    public sealed class ImportUiKitTests
    {
        private const string OutputRoot = "Assets/Tests/TempUiKitImport";
        private const string OutputFolder = OutputRoot + "/Kit";
        private const string KitSetPath = OutputRoot + "/UiKit.asset";
        private const string AtlasPath = OutputRoot + "/UiKit.spriteatlasv2";
        private const string TierAtlasPath = OutputRoot + "/UiKitTiers.spriteatlasv2";
        private const int Margin = 6;
        private const byte HazeAlpha = 10;

        private string sourceFolder;
        private UiKitImportConfig config;

        [SetUp]
        public void SetUp()
        {
            sourceFolder = Path.Combine(Path.GetTempPath(), "LoopBlastUiKitFixture" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(sourceFolder);
            foreach (var name in UiKitRecipe.SpriteFiles)
            {
                // The path stands upright, everything else lies: the default borders fit both shapes.
                var isPath = name == UiKitRecipe.Files.Path;
                Write(name, BoxPng(isPath ? 20 : 80, isPath ? 80 : 40));
            }

            Write(UiKitRecipe.Files.Background, OpaquePng(32, 48));
            config = ScriptableObject.CreateInstance<UiKitImportConfig>();
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(config);
            if (AssetDatabase.IsValidFolder(OutputRoot))
            {
                AssetDatabase.DeleteAsset(OutputRoot);
            }

            if (Directory.Exists(sourceFolder))
            {
                Directory.Delete(sourceFolder, true);
            }
        }

        [Test]
        public void Run_WritesEverySpriteCroppedAtItsSize()
        {
            var result = Run();

            Assert.IsTrue(result.Succeeded, string.Join("\n", result.Errors));
            foreach (var name in UiKitRecipe.SpriteFiles)
            {
                var png = PngReader.Read(Path.Combine(OutputFolder, name));
                Assert.IsTrue(png.Succeeded, name);
                if (config.EntryOf(name).IsBorderCut)
                {
                    Assert.Less(png.Height, config.EntryOf(name).LongestSide, name + ": its ends are cut off");
                }
                else
                {
                    Assert.AreEqual(config.EntryOf(name).LongestSide, Math.Max(png.Width, png.Height), name);
                }

                Assert.IsTrue(Enumerable.Range(0, png.Width * png.Height).All(i => png.Rgba[i * 4 + 3] == 255), name + ": cropped to the box");
            }
        }

        [Test]
        public void Run_SetsBordersFullRectAndTheAtlas()
        {
            var result = Run();

            Assert.IsTrue(result.Succeeded, string.Join("\n", result.Errors));
            foreach (var name in UiKitRecipe.SpriteFiles)
            {
                var path = OutputFolder + "/" + name;
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                Assert.AreEqual(config.EntryOf(name).Border, importer.spriteBorder, name);
                Assert.AreEqual(config.EntryOf(name).Border, AssetDatabase.LoadAssetAtPath<Sprite>(path).border, name + ": the sprite's border");
                Assert.AreEqual(SpriteMeshType.FullRect, settings.spriteMeshType, name);
                Assert.AreEqual(config.PixelsPerUnit, importer.spritePixelsPerUnit, name);
                Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression, name + ": the atlas compresses");
                Assert.IsFalse(importer.mipmapEnabled, name);
            }

            var packed = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(AtlasPath).GetPackables().Select(AssetDatabase.GetAssetPath).ToArray();
            Assert.AreEqual(UiKitRecipe.SpriteFiles.Count, packed.Length);
            CollectionAssert.DoesNotContain(packed, OutputFolder + "/" + UiKitRecipe.Files.Background);
        }

        // Module 41: the tier images are made from their sources, sized and sliced like them, in their own atlas.
        [Test]
        public void Run_MakesTheTierImages_InTheirOwnAtlas()
        {
            var result = Run();

            Assert.IsTrue(result.Succeeded, string.Join("\n", result.Errors));
            foreach (var tier in config.Tiers)
            {
                var png = PngReader.Read(Path.Combine(OutputFolder, tier.File));
                var source = PngReader.Read(Path.Combine(OutputFolder, tier.Source));
                Assert.IsTrue(png.Succeeded, tier.File);
                Assert.AreEqual((source.Width, source.Height), (png.Width, png.Height), tier.File);
                CollectionAssert.AreNotEqual(source.Rgba, png.Rgba, tier.File + ": another colour");
                Assert.AreEqual(config.EntryOf(tier.Source).Border, AssetDatabase.LoadAssetAtPath<Sprite>(OutputFolder + "/" + tier.File).border, tier.File);
            }

            var packed = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(TierAtlasPath).GetPackables().Select(AssetDatabase.GetAssetPath).ToArray();
            CollectionAssert.AreEquivalent(UiKitRecipe.TierFiles.Select(name => OutputFolder + "/" + name), packed);
        }

        // Module 41: the kit set's tier lookups.
        [Test]
        public void Run_FillsTheDialogSprites_PerTier()
        {
            Run();

            var kit = AssetDatabase.LoadAssetAtPath<UiKitSet>(KitSetPath);
            AssertSprite(UiKitRecipe.Files.DialogPanel, kit.DialogPanelOf(DifficultyTier.Normal));
            AssertSprite(UiKitRecipe.Files.DialogPanelHard, kit.DialogPanelOf(DifficultyTier.Hard));
            AssertSprite(UiKitRecipe.Files.DialogPanelVeryHard, kit.DialogPanelOf(DifficultyTier.VeryHard));
            AssertSprite(UiKitRecipe.Files.DialogTitle, kit.DialogTitleOf(DifficultyTier.Normal));
            AssertSprite(UiKitRecipe.Files.DialogTitleHard, kit.DialogTitleOf(DifficultyTier.Hard));
            AssertSprite(UiKitRecipe.Files.DialogTitleVeryHard, kit.DialogTitleOf(DifficultyTier.VeryHard));
            AssertSprite(UiKitRecipe.Files.ButtonBlue, kit.ButtonOf(UiButtonKind.Second));
            AssertSprite(UiKitRecipe.Files.ButtonRed, kit.ButtonOf(UiButtonKind.Leave));
            AssertSprite(UiKitRecipe.Files.ButtonGrey, kit.ButtonGrey);
            AssertSprite(UiKitRecipe.Files.CardInner, kit.CardInner);
            AssertSprite(UiKitRecipe.Files.IconSoundOff, kit.IconSoundOff);
        }

        // Module 41: a source without any colour has no tier image; named, nothing written.
        [Test]
        public void Run_ColourlessPanel_ErrorNamesTheFileAndWritesNothing()
        {
            Write(UiKitRecipe.Files.DialogPanel, Png(80, 40, (x, y) => 255, TextureFormat.RGB24, new Color32(120, 120, 120, 255)));

            AssertRefused(Run(), UiKitRecipe.Files.DialogPanel);
        }

        private static void AssertSprite(string file, Sprite sprite) =>
            Assert.AreEqual(OutputFolder + "/" + file, AssetDatabase.GetAssetPath(sprite));

        // The background keeps its size, has no alpha and no border, and carries its own compression.
        [Test]
        public void Run_BackgroundOpaqueUncroppedOutsideTheAtlas()
        {
            Run();

            var path = OutputFolder + "/" + UiKitRecipe.Files.Background;
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var png = PngReader.Read(path);
            Assert.AreEqual(32, png.Width);
            Assert.AreEqual(48, png.Height);
            Assert.IsFalse(importer.DoesSourceTextureHaveAlpha());
            Assert.AreEqual(Vector4.zero, importer.spriteBorder);
            Assert.AreEqual(config.BackgroundCompression, importer.textureCompression);
        }

        [Test]
        public void Run_FillsTheSprites_OnlyTheFontMissing()
        {
            Run();

            var kit = AssetDatabase.LoadAssetAtPath<UiKitSet>(KitSetPath);
            Assert.IsNotNull(kit);
            CollectionAssert.AreEquivalent(new[] { "displayFont", "displayMaterial" }, kit.MissingEntries());
            AssertNode(kit, UiKitRecipe.Files.NodeWon, MapNodeState.Won, DifficultyTier.Normal);
            AssertNode(kit, UiKitRecipe.Files.NodeLocked, MapNodeState.Locked, DifficultyTier.Normal);
            AssertNode(kit, UiKitRecipe.Files.NodeCurrent, MapNodeState.Current, DifficultyTier.Normal);
            AssertNode(kit, UiKitRecipe.Files.NodeHard, MapNodeState.Locked, DifficultyTier.Hard);
            AssertNode(kit, UiKitRecipe.Files.NodeVeryHard, MapNodeState.Current, DifficultyTier.VeryHard);
            AssertNode(kit, UiKitRecipe.Files.NodeHard, MapNodeState.Won, DifficultyTier.Hard);
            AssertNode(kit, UiKitRecipe.Files.NodeVeryHard, MapNodeState.Won, DifficultyTier.VeryHard);
            Assert.AreEqual(OutputFolder + "/" + UiKitRecipe.Files.TopbarPill, AssetDatabase.GetAssetPath(kit.Pill));
        }

        // Module 42 (D76): the pack pictures by amount, the medals by place, the icons and badges.
        [Test]
        public void Run_FillsTheModule42Sprites()
        {
            Run();

            var kit = AssetDatabase.LoadAssetAtPath<UiKitSet>(KitSetPath);
            var packs = new[]
            {
                UiKitRecipe.Files.CoinPack1, UiKitRecipe.Files.CoinPack2, UiKitRecipe.Files.CoinPack3, UiKitRecipe.Files.CoinPack4,
                UiKitRecipe.Files.CoinPack5, UiKitRecipe.Files.CoinPack6
            };
            Assert.AreEqual(packs.Length, UiKitSet.CoinPackArtCount);
            for (var i = 0; i < packs.Length; i++)
            {
                Assert.AreEqual(OutputFolder + "/" + packs[i], AssetDatabase.GetAssetPath(kit.CoinPackArt(i)), packs[i]);
            }

            Assert.IsNull(kit.CoinPackArt(packs.Length));
            Assert.AreEqual(OutputFolder + "/" + UiKitRecipe.Files.MedalGold, AssetDatabase.GetAssetPath(kit.MedalOf(1)));
            Assert.AreEqual(OutputFolder + "/" + UiKitRecipe.Files.MedalSilver, AssetDatabase.GetAssetPath(kit.MedalOf(2)));
            Assert.AreEqual(OutputFolder + "/" + UiKitRecipe.Files.MedalBronze, AssetDatabase.GetAssetPath(kit.MedalOf(3)));
            Assert.IsNull(kit.MedalOf(4));
            Assert.AreEqual(OutputFolder + "/" + UiKitRecipe.Files.IconPause, AssetDatabase.GetAssetPath(kit.IconPause));
            Assert.AreEqual(OutputFolder + "/" + UiKitRecipe.Files.IconEffects, AssetDatabase.GetAssetPath(kit.IconEffects));
            Assert.AreEqual(OutputFolder + "/" + UiKitRecipe.Files.BadgeBlue, AssetDatabase.GetAssetPath(kit.BadgeBlue));
            Assert.AreEqual(OutputFolder + "/" + UiKitRecipe.Files.BadgeGreen, AssetDatabase.GetAssetPath(kit.BadgeGreen));
        }

        // Compare before save: a second run writes nothing and reports nothing.
        [Test]
        public void Run_Twice_SecondRunChangesNothing()
        {
            var first = Run();
            var second = Run();

            CollectionAssert.IsNotEmpty(first.Changes);
            Assert.IsTrue(second.Succeeded);
            CollectionAssert.IsEmpty(second.Changes, string.Join("\n", second.Changes));
        }

        [Test]
        public void Run_MissingSource_ErrorNamesTheFileAndWritesNothing()
        {
            File.Delete(Path.Combine(sourceFolder, UiKitRecipe.Files.IconPlus));

            AssertRefused(Run(), UiKitRecipe.Files.IconPlus);
        }

        // A source whose shape leaves nothing between its borders is refused before anything is written.
        [Test]
        public void Run_BorderDoesNotFit_ErrorNamesTheFileAndWritesNothing()
        {
            Write(UiKitRecipe.Files.TopbarPill, BoxPng(10, 80));

            AssertRefused(Run(), UiKitRecipe.Files.TopbarPill);
        }

        [Test]
        public void Run_TransparentBackground_ErrorNamesTheFileAndWritesNothing()
        {
            Write(UiKitRecipe.Files.Background, BoxPng(32, 48));

            AssertRefused(Run(), UiKitRecipe.Files.Background);
        }

        private UiImportResult Run() => ImportUiKit.Run(sourceFolder, OutputFolder, KitSetPath, AtlasPath, TierAtlasPath, config);

        private static void AssertNode(UiKitSet kit, string file, MapNodeState state, DifficultyTier tier) =>
            Assert.AreEqual(OutputFolder + "/" + file, AssetDatabase.GetAssetPath(kit.NodeOf(state, tier)), $"{state} {tier}");

        private static void AssertRefused(UiImportResult result, string file)
        {
            Assert.IsFalse(result.Succeeded);
            StringAssert.Contains(file, string.Join(" ", result.Errors));
            CollectionAssert.IsEmpty(result.Changes);
            Assert.IsFalse(AssetDatabase.IsValidFolder(OutputFolder), "nothing written");
            Assert.IsNull(AssetDatabase.LoadAssetAtPath<UiKitSet>(KitSetPath));
        }

        private void Write(string name, byte[] png) => File.WriteAllBytes(Path.Combine(sourceFolder, name), png);

        // An opaque box in an image of haze.
        private static byte[] BoxPng(int width, int height) => Png(width + 2 * Margin, height + 2 * Margin, (x, y) =>
            x >= Margin && x < Margin + width && y >= Margin && y < Margin + height ? (byte)255 : HazeAlpha, TextureFormat.RGBA32);

        private static byte[] OpaquePng(int width, int height) => Png(width, height, (x, y) => 255, TextureFormat.RGB24);

        private static byte[] Png(int width, int height, Func<int, int, byte> alpha, TextureFormat format) =>
            Png(width, height, alpha, format, new Color32(40, 120, 220, 255));

        private static byte[] Png(int width, int height, Func<int, int, byte> alpha, TextureFormat format, Color32 color)
        {
            var texture = new Texture2D(width, height, format, false);
            try
            {
                var colors = new Color32[width * height];
                for (var y = 0; y < height; y++)
                {
                    for (var x = 0; x < width; x++)
                    {
                        colors[y * width + x] = new Color32(color.r, color.g, color.b, alpha(x, y));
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
