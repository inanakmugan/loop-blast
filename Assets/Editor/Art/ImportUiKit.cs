using System;
using System.Collections.Generic;
using System.Linq;
using LoopBlast.Runtime;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.EditorTools.Art
{
    /// <summary>
    /// Loop Blast > Art > Import UI Kit (Module 40, D74): asks for the folder holding the kit sources (kept outside
    /// the repository; the last choice is remembered in EditorPrefs), runs <see cref="UiKitRecipe"/> on each, writes
    /// them to Assets/Art/UI/Kit, sets their importers (slice borders included), packs the sprites into their own
    /// atlas, leaves the opaque background outside any atlas, and fills the sprite fields of the
    /// <see cref="UiKitSet"/> asset. Follows Import UI Icons: every source is checked before anything is written and
    /// every write is compared first, so a second run changes nothing.
    /// </summary>
    public static class ImportUiKit
    {
        /// <summary>Where the kit PNGs go.</summary>
        public const string OutputFolder = "Assets/Art/UI/Kit";

        /// <summary>The kit set the Menu scene references; Build Display Font fills its font fields.</summary>
        public const string KitSetPath = "Assets/Art/UI/UiKit.asset";

        /// <summary>The sprite atlas (V2) of the kit; the UI icon atlas would outgrow its maximum size.</summary>
        public const string AtlasPath = "Assets/Art/UI/UiKit.spriteatlasv2";

        /// <summary>The EditorPrefs key of the last source folder.</summary>
        public const string SourceFolderPref = "LoopBlast.UiKitSourceFolder";

        private const string CommandName = "Import UI Kit";

        // Source file -> serialized field of UiKitSet.
        private static readonly Dictionary<string, string> Fields = new Dictionary<string, string>
        {
            { UiKitRecipe.Files.Background, "background" },
            { UiKitRecipe.Files.NodeCurrent, "nodeCurrent" },
            { UiKitRecipe.Files.NodeWon, "nodeWon" },
            { UiKitRecipe.Files.NodeLocked, "nodeLocked" },
            { UiKitRecipe.Files.NodeHard, "nodeHard" },
            { UiKitRecipe.Files.NodeVeryHard, "nodeVeryHard" },
            { UiKitRecipe.Files.Path, "path" },
            { UiKitRecipe.Files.ButtonPlay, "buttonPlay" },
            { UiKitRecipe.Files.ButtonGreen, "buttonGreen" },
            { UiKitRecipe.Files.TopbarPill, "pill" },
            { UiKitRecipe.Files.ButtonRound, "buttonRound" },
            { UiKitRecipe.Files.MedallionDisc, "medallionDisc" },
            { UiKitRecipe.Files.BadgeAlert, "badgeAlert" },
            { UiKitRecipe.Files.TabbarBg, "tabBar" },
            { UiKitRecipe.Files.TabSelected, "tabSelected" },
            { UiKitRecipe.Files.IconGear, "iconGear" },
            { UiKitRecipe.Files.IconPlus, "iconPlus" },
            { UiKitRecipe.Files.IconCheck, "iconCheck" }
        };

        [MenuItem("Loop Blast/Art/Import UI Kit")]
        private static void RunFromMenu()
        {
            UiSpriteImport.RunFromMenu(CommandName, SourceFolderPref, "Folder with the UI kit sources", folder =>
            {
                var config = UiKitImportConfigDefaults.LoadOrCreate(out var isCreated);
                if (config == null)
                {
                    return UiImportResult.Failure($"{UiKitImportConfig.AssetPath} could not be created.");
                }

                if (isCreated)
                {
                    Debug.Log($"{CommandName}: created {UiKitImportConfig.AssetPath} with the defaults.");
                }

                return Run(folder, OutputFolder, KitSetPath, AtlasPath, config);
            });
        }

        /// <summary>
        /// Imports the kit from <paramref name="sourceFolder"/> (a folder anywhere on disk) into
        /// <paramref name="outputFolder"/>, packs the sprites into <paramref name="atlasPath"/> and fills the kit set at
        /// <paramref name="kitSetPath"/> (all under Assets/). Every source is read, processed and checked against its
        /// border before anything is written; any error stops the run with nothing changed.
        /// </summary>
        public static UiImportResult Run(string sourceFolder, string outputFolder, string kitSetPath, string atlasPath, UiKitImportConfig config)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            var configErrors = config.Validate();
            if (configErrors.Count > 0)
            {
                return UiImportResult.Failure(configErrors.Select(error => $"{UiKitImportConfig.AssetPath}: {error}").ToArray());
            }

            var errors = UiSpriteImport.Load(sourceFolder, UiKitRecipe.FileNames, (name, source) => Process(name, source, config), out var images);
            if (errors.Count > 0)
            {
                return new UiImportResult(null, errors);
            }

            var changes = new List<string>();
            var paths = images.Select(image => UiSpriteImport.OutputPath(outputFolder, image.Name)).ToList();
            UiSpriteImport.EnsureFolder(outputFolder, changes);
            for (var i = 0; i < paths.Count; i++)
            {
                UiSpriteImport.WritePng(paths[i], images[i].Image, IsBackground(images[i].Name), changes);
            }

            for (var i = 0; i < paths.Count; i++)
            {
                UiSpriteImport.ApplyImporter(paths[i], SettingsOf(images[i].Name, images[i].Image, config), changes);
            }

            var sprites = UiSpriteImport.LoadSprites(paths, out var error);
            if (error != null)
            {
                return new UiImportResult(changes, new[] { error });
            }

            var atlasPaths = UiKitRecipe.SpriteFiles.Select(name => UiSpriteImport.OutputPath(outputFolder, name)).ToList();
            UiSpriteImport.EnsureFolder(UiSpriteImport.ParentFolder(atlasPath), changes);
            UiSpriteImport.EnsureAtlas(atlasPath, atlasPaths, config.AtlasPadding, config.AtlasMaxSize, config.FilterMode, config.AtlasCompression,
                config.AtlasCrunchedCompression, changes);
            UiSpriteImport.EnsureReferences<UiKitSet>(kitSetPath,
                sprites.ToDictionary(pair => Fields[pair.Key], pair => (UnityEngine.Object)pair.Value), changes);
            UiSpriteImport.Finish(changes);
            return new UiImportResult(changes, null);
        }

        private static bool IsBackground(string name) => name == UiKitRecipe.Files.Background;

        // The processed image; a border that leaves nothing to stretch is refused here, before any write.
        private static RgbaImage Process(string name, RgbaImage source, UiKitImportConfig config)
        {
            if (IsBackground(name))
            {
                return UiKitRecipe.ProcessBackground(source, config.BackgroundMaxSize);
            }

            var entry = config.EntryOf(name);
            var image = UiKitRecipe.Process(source, entry.LongestSide, config.AlphaThreshold);
            var borderError = entry.BorderError(image.Width, image.Height);
            if (borderError != null)
            {
                throw new ArgumentException(borderError);
            }

            return entry.Finish(image);
        }

        // Atlas sprites stay uncompressed (the atlas compresses); the background carries its own compression.
        private static UiSpriteSettings SettingsOf(string name, RgbaImage image, UiKitImportConfig config)
        {
            if (IsBackground(name))
            {
                return new UiSpriteSettings(config.PixelsPerUnit, Vector4.zero, config.BackgroundMaxSize, config.FilterMode,
                    config.BackgroundCompression, true);
            }

            var maxSize = UiKitRecipe.PowerOfTwoFor(Math.Max(image.Width, image.Height), UiIconImportConfig.MinTextureSize);
            return new UiSpriteSettings(config.PixelsPerUnit, config.EntryOf(name).Border, maxSize, config.FilterMode,
                TextureImporterCompression.Uncompressed, false);
        }
    }
}
