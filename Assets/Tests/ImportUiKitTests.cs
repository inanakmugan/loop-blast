using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using LoopBlast.EditorTools.Art;
using LoopBlast.EditorTools.LevelEditing;
using LoopBlast.Meta;
using LoopBlast.Runtime;
using LoopBlast.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.U2D;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 40 (D74): Loop Blast > Art > Import UI Kit on a fixture folder. Synthetic sources (an opaque box in a
    /// hazy image; an opaque background) go to a temporary folder outside the project; the output goes to a temporary
    /// folder under Assets that TearDown deletes. Module 43: the toy parts at their configured sizes, framed in faint
    /// shadow pixels, with the background's configured size shrunk so the fixture stays small.
    /// </summary>
    public sealed class ImportUiKitTests
    {
        // Module 47 fifth follow-up: each case writes into its own folder, Assets/Tests/TempUiKitImport_<guid>, never reused
        // (TempAssetFolder); a fixed folder recreated per case hit a Windows file lock on a just-deleted .meta.
        private const string FolderPrefix = "TempUiKitImport";
        private string outputRoot;

        private string OutputRoot => outputRoot;
        private string OutputFolder => OutputRoot + "/Kit";
        private string KitSetPath => OutputRoot + "/UiKit.asset";
        private string AtlasPath => OutputRoot + "/UiKit.spriteatlasv2";
        private string TierAtlasPath => OutputRoot + "/UiKitTiers.spriteatlasv2";
        private string ToyAtlasPath => OutputRoot + "/UiKitToy.spriteatlasv2";
        private const int Margin = 6;
        private const byte HazeAlpha = 10;

        // Module 46: an old kit source left in the folder.
        private const string OldKitSource = "menu_bg.png";

        // Module 43: the toy background's size in the fixture, so the test stays small.
        private const int ToyBackgroundWidth = 36;
        private const int ToyBackgroundHeight = 64;

        private string sourceFolder;
        private UiKitImportConfig config;

        // Folders an earlier or aborted run left behind.
        [OneTimeSetUp]
        public void DeleteLeftovers() => TempAssetFolder.DeleteLeftovers(FolderPrefix);

        [SetUp]
        public void SetUp()
        {
            outputRoot = TempAssetFolder.NewPath(FolderPrefix);
            sourceFolder = Path.Combine(Path.GetTempPath(), "LoopBlastUiKitFixture" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(sourceFolder);
            foreach (var name in UiKitRecipe.SpriteFiles)
            {
                Write(name, BoxPng(80, 40));
            }

            // Module 46 (D81): an old kit source left in the folder is not listed by the config, so it is never imported.
            Write(OldKitSource, OpaquePng(32, 48));
            config = ScriptableObject.CreateInstance<UiKitImportConfig>();

            // Module 43: the toy parts at their configured sizes, the background shrunk for speed.
            var serialized = new SerializedObject(config);
            var background = serialized.FindProperty("toyParts").GetArrayElementAtIndex(0);
            Assert.AreEqual(UiKitRecipe.Files.ToyMenuBg, background.FindPropertyRelative("file").stringValue);
            background.FindPropertyRelative("width").intValue = ToyBackgroundWidth;
            background.FindPropertyRelative("height").intValue = ToyBackgroundHeight;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            foreach (var entry in config.ToyParts)
            {
                Write(entry.File, entry.File == UiKitRecipe.Files.ToyMenuBg ? OpaquePng(entry.Width, entry.Height) : ShadowedPng(entry.Width, entry.Height));
            }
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
        public void Run_WritesEverySpriteCroppedAtItsSize()
        {
            var result = Run();

            Assert.IsTrue(result.Succeeded, string.Join("\n", result.Errors));
            foreach (var name in UiKitRecipe.SpriteFiles)
            {
                var png = PngReader.Read(Path.Combine(OutputFolder, name));
                Assert.IsTrue(png.Succeeded, name);
                Assert.AreEqual(config.EntryOf(name).LongestSide, Math.Max(png.Width, png.Height), name);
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
        }

        // Module 46 (D81): only the names the config lists are imported; an old kit source in the folder is left alone,
        // and no tier atlas is made any more.
        [Test]
        public void Run_OldKitSourceInTheFolder_NotImported_NoTierAtlas()
        {
            var result = Run();

            Assert.IsTrue(result.Succeeded, string.Join("\n", result.Errors));
            Assert.IsFalse(File.Exists(Path.Combine(OutputFolder, OldKitSource)), "an unlisted source is not written");
            Assert.IsFalse(File.Exists(TierAtlasPath), "the tier atlas is gone");
            // The folder separator before the name, so toy_menu_bg.png does not match.
            StringAssert.DoesNotContain(OutputFolder + "/" + OldKitSource, string.Join("\n", result.Changes));
        }

        private void AssertSprite(string file, Sprite sprite) =>
            Assert.AreEqual(OutputFolder + "/" + file, AssetDatabase.GetAssetPath(sprite));

        [Test]
        public void Run_FillsTheSprites_OnlyTheFontMissing()
        {
            Run();

            var kit = AssetDatabase.LoadAssetAtPath<UiKitSet>(KitSetPath);
            Assert.IsNotNull(kit);
            CollectionAssert.AreEquivalent(new[] { "displayFont", "displayMaterial" }, kit.MissingEntries());
            AssertSprite(UiKitRecipe.Files.IconSoundOff, kit.IconSoundOff);
            AssertSprite(UiKitRecipe.Files.IconGear, kit.IconGear);
            AssertSprite(UiKitRecipe.Files.IconCheck, kit.IconCheck);
        }

        // Module 47 (D82): the 12 avatars reach the kit set in order, as kit sprites packed into the kit atlas.
        [Test]
        public void Run_FillsTheAvatars_InTheKitAtlas()
        {
            Run();

            var kit = AssetDatabase.LoadAssetAtPath<UiKitSet>(KitSetPath);
            var packed = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(AtlasPath).GetPackables().Select(AssetDatabase.GetAssetPath).ToArray();
            Assert.AreEqual(UiKitSet.AvatarCount, UiKitRecipe.AvatarFiles.Count);
            for (var i = 0; i < UiKitSet.AvatarCount; i++)
            {
                AssertSprite(UiKitRecipe.AvatarFiles[i], kit.AvatarOf(i));
                CollectionAssert.Contains(packed, OutputFolder + "/" + UiKitRecipe.AvatarFiles[i]);
            }

            Assert.IsNull(kit.AvatarOf(-1));
            Assert.IsNull(kit.AvatarOf(UiKitSet.AvatarCount));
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
            Assert.AreEqual(OutputFolder + "/" + UiKitRecipe.Files.IconGear, AssetDatabase.GetAssetPath(kit.IconGear));
            Assert.AreEqual(OutputFolder + "/" + UiKitRecipe.Files.IconEffects, AssetDatabase.GetAssetPath(kit.IconEffects));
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
            var serialized = new SerializedObject(config);
            var entry = serialized.FindProperty("sprites").GetArrayElementAtIndex(0);
            Assert.AreEqual(UiKitRecipe.Files.IconGear, entry.FindPropertyRelative("file").stringValue);
            entry.FindPropertyRelative("left").intValue = 60;
            entry.FindPropertyRelative("right").intValue = 60;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            AssertRefused(Run(), UiKitRecipe.Files.IconGear);
        }

        [Test]
        public void Run_TransparentBackground_ErrorNamesTheFileAndWritesNothing()
        {
            Write(UiKitRecipe.Files.ToyMenuBg, ShadowedPng(ToyBackgroundWidth, ToyBackgroundHeight));

            AssertRefused(Run(), UiKitRecipe.Files.ToyMenuBg);
        }

        // Module 43 (D78): toy parts come out exactly as drawn: same size, same pixels, the faint shadow pixels included.
        [Test]
        public void Run_ToyParts_WrittenAsDrawn()
        {
            var result = Run();

            Assert.IsTrue(result.Succeeded, string.Join("\n", result.Errors));
            foreach (var name in UiKitRecipe.ToyFiles)
            {
                var source = PngReader.Read(Path.Combine(sourceFolder, name));
                var output = PngReader.Read(Path.Combine(OutputFolder, name));
                Assert.IsTrue(output.Succeeded, name);
                Assert.AreEqual((source.Width, source.Height), (output.Width, output.Height), name + ": no crop or resample");
                CollectionAssert.AreEqual(source.Rgba, output.Rgba, name + ": the pixels as drawn");
            }

            var shadowed = PngReader.Read(Path.Combine(OutputFolder, UiKitRecipe.Files.ToyNodeCurrent));
            Assert.AreEqual(HazeAlpha, shadowed.Rgba[3], "no haze clearing: the shadow's faint pixels stay");
        }

        // Module 43: the toy parts' borders, their own pixels per unit, their own atlas; the background in none.
        [Test]
        public void Run_ToyParts_BordersPixelsPerUnitAndTheirAtlas()
        {
            var result = Run();

            Assert.IsTrue(result.Succeeded, string.Join("\n", result.Errors));
            foreach (var entry in config.ToyParts)
            {
                var path = OutputFolder + "/" + entry.File;
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                Assert.AreEqual(config.ToyPixelsPerUnit, importer.spritePixelsPerUnit, entry.File);
                Assert.AreEqual(entry.Border, AssetDatabase.LoadAssetAtPath<Sprite>(path).border, entry.File);
            }

            var toyPacked = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(ToyAtlasPath).GetPackables().Select(AssetDatabase.GetAssetPath).ToArray();
            CollectionAssert.AreEquivalent(UiKitRecipe.ToySpriteFiles.Select(name => OutputFolder + "/" + name), toyPacked);
            var kitPacked = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(AtlasPath).GetPackables().Select(AssetDatabase.GetAssetPath).ToArray();
            CollectionAssert.DoesNotContain(kitPacked, OutputFolder + "/" + UiKitRecipe.Files.ToyMenuBg);
            CollectionAssert.DoesNotContain(toyPacked, OutputFolder + "/" + UiKitRecipe.Files.ToyMenuBg);
            var background = (TextureImporter)AssetImporter.GetAtPath(OutputFolder + "/" + UiKitRecipe.Files.ToyMenuBg);
            Assert.IsFalse(background.DoesSourceTextureHaveAlpha());
            Assert.AreEqual(config.BackgroundCompression, background.textureCompression);
        }

        // Module 43: the kit set takes every toy part with the room and lip of its config entry.
        [Test]
        public void Run_FillsTheToySprites_WithRoomAndLip()
        {
            Run();

            var kit = AssetDatabase.LoadAssetAtPath<UiKitSet>(KitSetPath);
            AssertToy(kit.ToyBackground, UiKitRecipe.Files.ToyMenuBg);
            AssertToy(kit.ToyPill, UiKitRecipe.Files.ToyPillNavy);
            AssertToy(kit.ToyButtonSquareOrange, UiKitRecipe.Files.ToyButtonSquareOrange);
            AssertToy(kit.ToyButtonRoundNavy, UiKitRecipe.Files.ToyButtonRoundNavy);
            AssertToy(kit.ToyButtonRoundBlue, UiKitRecipe.Files.ToyButtonRoundBlue);
            AssertToy(kit.ToyPlate, UiKitRecipe.Files.ToyPlateNavy);
            AssertToy(kit.ToyBadge, UiKitRecipe.Files.ToyBadgeRed);
            AssertToy(kit.ToyButtonYellow, UiKitRecipe.Files.ToyButtonYellow);
            AssertToy(kit.ToyPathGold, UiKitRecipe.Files.ToyPathGold);
            AssertToy(kit.ToyPathCream, UiKitRecipe.Files.ToyPathCream);
            AssertToy(kit.ToyTabBar, UiKitRecipe.Files.ToyTabbar);
            AssertToy(kit.ToyTabSelected, UiKitRecipe.Files.ToyTabSelected);
            AssertToy(kit.ToyGlow, UiKitRecipe.Files.ToyGlow);
            AssertToy(kit.ToyNodeOf(MapNodeState.Current, DifficultyTier.Normal), UiKitRecipe.Files.ToyNodeCurrent);
            AssertToy(kit.ToyNodeOf(MapNodeState.Won, DifficultyTier.Normal), UiKitRecipe.Files.ToyNodeWon);
            AssertToy(kit.ToyNodeOf(MapNodeState.Locked, DifficultyTier.Normal), UiKitRecipe.Files.ToyNodeLocked);
            AssertToy(kit.ToyNodeOf(MapNodeState.Won, DifficultyTier.Hard), UiKitRecipe.Files.ToyNodeHard);
            AssertToy(kit.ToyNodeOf(MapNodeState.Current, DifficultyTier.VeryHard), UiKitRecipe.Files.ToyNodeVeryHard);
            Assert.AreEqual(new Rect(28f, 40f, 200f, 188f), kit.ToyNodeOf(MapNodeState.Locked, DifficultyTier.Normal).Face.Rect,
                "the face found from the sprite and its room and lip");
        }

        // Module 44 (D79 as updated): the level parts reach the kit set with their room and lip, by tier and by badge state.
        [Test]
        public void Run_FillsTheLevelToySprites_ByTierAndBadge()
        {
            Run();

            var kit = AssetDatabase.LoadAssetAtPath<UiKitSet>(KitSetPath);
            AssertToy(kit.ToyButtonPause, UiKitRecipe.Files.ToyButtonPause);
            AssertToy(kit.ToyTitlePlateOf(DifficultyTier.Normal), UiKitRecipe.Files.ToyPlatePurple);
            AssertToy(kit.ToyTitlePlateOf(DifficultyTier.Hard), UiKitRecipe.Files.ToyPlateRed);
            AssertToy(kit.ToyTitlePlateOf(DifficultyTier.VeryHard), UiKitRecipe.Files.ToyPlateMagenta);
            AssertToy(kit.ToySlot, UiKitRecipe.Files.ToySlot);
            AssertToy(kit.ToyDisc, UiKitRecipe.Files.ToyDisc);
            AssertToy(kit.ToyBadgeCount(false), UiKitRecipe.Files.ToyBadgeCountNavy);
            AssertToy(kit.ToyBadgeCount(true), UiKitRecipe.Files.ToyBadgeCountGreen);
            Assert.AreEqual(new Rect(6f, 6f, 150f, 150f), kit.ToySlot.Face.Rect, "the well is the Slot");
            Assert.AreEqual(new Rect(14f, 14f, 144f, 144f), kit.ToyDisc.Face.Rect, "the disc's face inside its shadow room");
            Assert.IsEmpty(kit.MissingEntries().Where(name => name.StartsWith("toy", StringComparison.Ordinal)).ToArray());
        }

        // Module 45 (D80): the dialog parts reach the kit set with their room and lip, by tier and by button kind.
        [Test]
        public void Run_FillsTheDialogToySprites_ByTierAndKind()
        {
            Run();

            var kit = AssetDatabase.LoadAssetAtPath<UiKitSet>(KitSetPath);
            AssertToy(kit.ToyPanelOf(DifficultyTier.Normal), UiKitRecipe.Files.ToyPanelBlue);
            AssertToy(kit.ToyPanelOf(DifficultyTier.Hard), UiKitRecipe.Files.ToyPanelRed);
            AssertToy(kit.ToyPanelOf(DifficultyTier.VeryHard), UiKitRecipe.Files.ToyPanelMagenta);
            AssertToy(kit.ToyCardCream, UiKitRecipe.Files.ToyCardCream);
            AssertToy(kit.ToyButtonOf(UiButtonKind.Main, true), UiKitRecipe.Files.ToyButtonYellow);
            AssertToy(kit.ToyButtonOf(UiButtonKind.Special, true), UiKitRecipe.Files.ToyButtonYellow);
            AssertToy(kit.ToyButtonOf(UiButtonKind.Second, true), UiKitRecipe.Files.ToyButtonBlue);
            AssertToy(kit.ToyButtonOf(UiButtonKind.Leave, true), UiKitRecipe.Files.ToyButtonRed);
            AssertToy(kit.ToyButtonOf(UiButtonKind.Main, false), UiKitRecipe.Files.ToyButtonGrey);
            AssertToy(kit.ToyButtonClose, UiKitRecipe.Files.ToyButtonClose);
            AssertToy(kit.ToyTrack, UiKitRecipe.Files.ToyTrack);
            AssertToy(kit.ToyFill, UiKitRecipe.Files.ToyFill);
            AssertToy(kit.ToyKnob, UiKitRecipe.Files.ToyKnob);
            Assert.AreEqual(new Rect(28f, 42f, 440f, 400f), kit.ToyPanelOf(DifficultyTier.Normal).Face.Rect, "the panel's face inside its room, above its lip");
            Assert.AreEqual(new Rect(7f, 13f, 300f, 200f), kit.ToyCardCream.Face.Rect, "the card's face");
            Assert.AreEqual(new Vector4(86f, 100f, 86f, 86f), kit.ToyPanelOf(DifficultyTier.Hard).Sprite.border, "sliced both ways");
            Assert.IsEmpty(kit.MissingEntries().Where(name => name.StartsWith("toy", StringComparison.Ordinal)).ToArray());
        }

        // Module 46 (D81): the yellow card and the avatar disc reach the kit set with their room and lip.
        [Test]
        public void Run_FillsThePageToySprites_CardYellowAndAvatarDisc()
        {
            Run();

            var kit = AssetDatabase.LoadAssetAtPath<UiKitSet>(KitSetPath);
            AssertToy(kit.ToyCardOf(ToyCardImage.Yellow), UiKitRecipe.Files.ToyCardYellow);
            AssertToy(kit.ToyCardOf(ToyCardImage.Cream), UiKitRecipe.Files.ToyCardCream);
            AssertToy(kit.ToyAvatarDisc, UiKitRecipe.Files.ToyAvatarDisc);
            Assert.AreEqual(new Rect(7f, 13f, 300f, 200f), kit.ToyCardOf(ToyCardImage.Yellow).Face.Rect, "the cream card's face");
            Assert.AreEqual(new Vector4(44f, 50f, 44f, 44f), kit.ToyCardOf(ToyCardImage.Yellow).Sprite.border, "sliced both ways");
            Assert.AreEqual(new Rect(7f, 12f, 84f, 84f), kit.ToyAvatarDisc.Face.Rect, "the disc's face");
            var toyPacked = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(ToyAtlasPath).GetPackables().Select(AssetDatabase.GetAssetPath).ToArray();
            CollectionAssert.Contains(toyPacked, OutputFolder + "/" + UiKitRecipe.Files.ToyCardYellow);
            CollectionAssert.Contains(toyPacked, OutputFolder + "/" + UiKitRecipe.Files.ToyAvatarDisc);
        }

        [Test]
        public void Run_MissingPageToyPart_ErrorNamesItAndWritesNothing()
        {
            File.Delete(Path.Combine(sourceFolder, UiKitRecipe.Files.ToyAvatarDisc));

            AssertRefused(Run(), UiKitRecipe.Files.ToyAvatarDisc);
        }

        [Test]
        public void Run_MissingLevelToyPart_ErrorNamesItAndWritesNothing()
        {
            File.Delete(Path.Combine(sourceFolder, UiKitRecipe.Files.ToyDisc));

            AssertRefused(Run(), UiKitRecipe.Files.ToyDisc);
        }

        [Test]
        public void Run_MissingToyPart_ErrorNamesItAndWritesNothing()
        {
            File.Delete(Path.Combine(sourceFolder, UiKitRecipe.Files.ToyButtonYellow));

            AssertRefused(Run(), UiKitRecipe.Files.ToyButtonYellow);
        }

        [Test]
        public void Run_ToyPartOfAnotherSize_ErrorNamesItAndWritesNothing()
        {
            Write(UiKitRecipe.Files.ToyPlateNavy, ShadowedPng(140, 62));

            AssertRefused(Run(), UiKitRecipe.Files.ToyPlateNavy);
        }

        // The manifest the script writes beside the parts is never read.
        [Test]
        public void Run_ManifestBesideTheParts_Ignored()
        {
            File.WriteAllText(Path.Combine(sourceFolder, "toy_kit_manifest.txt"), "# name width height");

            var result = Run();

            Assert.IsTrue(result.Succeeded, string.Join("\n", result.Errors));
            Assert.IsFalse(File.Exists(Path.Combine(OutputFolder, "toy_kit_manifest.txt")));
        }

        private void AssertToy(ToySprite part, string file)
        {
            Assert.AreEqual(OutputFolder + "/" + file, AssetDatabase.GetAssetPath(part.Sprite), file);
            Assert.AreEqual(config.ToyEntryOf(file).Room, part.Room, file + ": room");
            Assert.AreEqual(config.ToyEntryOf(file).Lip, part.Lip, file + ": lip");
        }

        // A toy part as the script draws it: an opaque face in a frame of faint shadow pixels.
        private static byte[] ShadowedPng(int width, int height) => Png(width, height, (x, y) =>
            x >= 2 && x < width - 2 && y >= 2 && y < height - 2 ? (byte)255 : HazeAlpha, TextureFormat.RGBA32);

        // Module 52: the import writes each new PNG's .meta on ImportAsset and again a moment later on SaveAndReimport; on
        // Windows a scanner (antivirus, indexer) can still hold the fresh .meta, and Unity logs "Cannot open file '...meta'
        // for write", sometimes followed by "Failed to write meta file '...meta'" for the same lock (Module 53). The run
        // compares before it saves, so running it again is what the owner would do with the menu command: when the only
        // errors logged are these two lines on this case's own folder, wait and run again. Any other error logged fails the
        // case. The changes of every attempt are returned together, so the first run still reports them.
        private const int MaxRunAttempts = 3;
        private const int LockedMetaRetryMilliseconds = 500;
        private const string LockedMetaOpenStart = "Cannot open file '";
        private const string LockedMetaOpenEnd = ".meta' for write";
        private const string LockedMetaWriteStart = "Failed to write meta file '";
        private const string LockedMetaWriteEnd = ".meta'";

        private UiImportResult Run()
        {
            var changes = new List<string>();
            for (var attempt = 1; ; attempt++)
            {
                var result = RunCollectingErrorLogs(out var loggedErrors);
                changes.AddRange(result.Changes);
                if (loggedErrors.Count == 0)
                {
                    return new UiImportResult(changes, result.Errors);
                }

                var log = string.Join("\n", loggedErrors);
                if (!loggedErrors.All(IsLockedMetaInThisCase))
                {
                    Assert.Fail($"The import logged errors (attempt {attempt}):\n{log}");
                }

                if (attempt == MaxRunAttempts)
                {
                    Assert.Fail($"A .meta in {OutputRoot} stayed locked for {MaxRunAttempts} runs:\n{log}");
                }

                Thread.Sleep(LockedMetaRetryMilliseconds);
            }
        }

        // The run with the test framework's failing-log check off, so this helper decides which logged errors fail the case.
        private UiImportResult RunCollectingErrorLogs(out IReadOnlyList<string> loggedErrors)
        {
            var errors = new List<string>();
            var gate = new object();

            void Collect(string message, string stackTrace, LogType type)
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                {
                    lock (gate)
                    {
                        errors.Add(message);
                    }
                }
            }

            LogAssert.ignoreFailingMessages = true;
            Application.logMessageReceivedThreaded += Collect;
            try
            {
                return ImportUiKit.Run(sourceFolder, OutputFolder, KitSetPath, AtlasPath, ToyAtlasPath, config);
            }
            finally
            {
                Application.logMessageReceivedThreaded -= Collect;
                LogAssert.ignoreFailingMessages = false;
                lock (gate)
                {
                    loggedErrors = errors.ToArray();
                }
            }
        }

        private bool IsLockedMetaInThisCase(string message) =>
            IsMetaMessageInThisCase(message, LockedMetaOpenStart, LockedMetaOpenEnd)
            || IsMetaMessageInThisCase(message, LockedMetaWriteStart, LockedMetaWriteEnd);

        private bool IsMetaMessageInThisCase(string message, string start, string end) =>
            message.StartsWith(start + OutputRoot + "/", StringComparison.Ordinal) && message.Contains(end);

        private void AssertRefused(UiImportResult result, string file)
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
