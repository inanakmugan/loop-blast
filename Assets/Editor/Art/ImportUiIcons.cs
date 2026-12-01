using System;
using System.Collections.Generic;
using System.Linq;
using LoopBlast.Runtime;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.EditorTools.Art
{
    /// <summary>
    /// Loop Blast > Art > Import UI Icons (Module 39, D73): asks for the folder holding the nine icon sources (kept
    /// outside the repository; the last choice is remembered in EditorPrefs), runs <see cref="UiIconRecipe"/> on each,
    /// writes the icons to Assets/Art/UI/Icons, sets their importers, packs them into one sprite atlas and fills the
    /// <see cref="UiIconSet"/> asset. Every file, importer value, atlas entry and asset field is compared before it is
    /// written, so a second run changes nothing. A missing or unreadable source stops the run before anything is
    /// written, naming the file. The steps are shared with Import UI Kit (<see cref="UiSpriteImport"/>).
    /// </summary>
    public static class ImportUiIcons
    {
        /// <summary>Where the icon PNGs go.</summary>
        public const string OutputFolder = "Assets/Art/UI/Icons";

        /// <summary>The icon set the scenes reference.</summary>
        public const string IconSetPath = "Assets/Art/UI/UiIcons.asset";

        /// <summary>The sprite atlas (V2) holding the nine icons, so they batch with each other.</summary>
        public const string AtlasPath = "Assets/Art/UI/UiIcons.spriteatlasv2";

        /// <summary>The EditorPrefs key of the last source folder.</summary>
        public const string SourceFolderPref = "LoopBlast.UiIconSourceFolder";

        private const string CommandName = "Import UI Icons";

        // Source file -> serialized field of UiIconSet.
        private static readonly Dictionary<string, string> Fields = new Dictionary<string, string>
        {
            { UiIconRecipe.Files.Coin, "coin" },
            { UiIconRecipe.Files.Heart, "heart" },
            { UiIconRecipe.Files.Chest, "chest" },
            { UiIconRecipe.Files.Star, "star" },
            { UiIconRecipe.Files.Streak, "streak" },
            { UiIconRecipe.Files.Gift, "gift" },
            { UiIconRecipe.Files.TabShop, "tabShop" },
            { UiIconRecipe.Files.TabMap, "tabMap" },
            { UiIconRecipe.Files.TabLeaderboard, "tabLeaderboard" }
        };

        [MenuItem("Loop Blast/Art/Import UI Icons")]
        private static void RunFromMenu()
        {
            UiSpriteImport.RunFromMenu(CommandName, SourceFolderPref, "Folder with the nine UI icon sources", folder =>
            {
                var config = UiIconImportConfigDefaults.LoadOrCreate(out var isCreated);
                if (config == null)
                {
                    return UiImportResult.Failure($"{UiIconImportConfig.AssetPath} could not be created.");
                }

                if (isCreated)
                {
                    Debug.Log($"{CommandName}: created {UiIconImportConfig.AssetPath} with the defaults.");
                }

                return Run(folder, OutputFolder, IconSetPath, AtlasPath, config);
            });
        }

        /// <summary>
        /// Imports the nine icons from <paramref name="sourceFolder"/> (a folder anywhere on disk) into
        /// <paramref name="outputFolder"/>, packs them into <paramref name="atlasPath"/> and fills the icon set at
        /// <paramref name="iconSetPath"/> (all under Assets/). Every source is read and processed before anything is
        /// written; any error stops the run with nothing changed. Compares before every write.
        /// </summary>
        public static UiImportResult Run(string sourceFolder, string outputFolder, string iconSetPath, string atlasPath, UiIconImportConfig config)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            var configErrors = config.Validate();
            if (configErrors.Count > 0)
            {
                return UiImportResult.Failure(configErrors.Select(error => $"{UiIconImportConfig.AssetPath}: {error}").ToArray());
            }

            var errors = UiSpriteImport.Load(sourceFolder, UiIconRecipe.FileNames,
                (name, source) => UiIconRecipe.Process(source, config.OutputSize, config.AlphaThreshold), out var icons);
            if (errors.Count > 0)
            {
                return new UiImportResult(null, errors);
            }

            var changes = new List<string>();
            var paths = icons.Select(icon => UiSpriteImport.OutputPath(outputFolder, icon.Name)).ToList();
            UiSpriteImport.EnsureFolder(outputFolder, changes);
            for (var i = 0; i < paths.Count; i++)
            {
                UiSpriteImport.WritePng(paths[i], icons[i].Image, false, changes);
            }

            // The sources stay uncompressed so packing loses no detail; the atlas carries the compression.
            var settings = new UiSpriteSettings(config.OutputSize, Vector4.zero, config.OutputSize, config.FilterMode,
                TextureImporterCompression.Uncompressed, false);
            foreach (var path in paths)
            {
                UiSpriteImport.ApplyImporter(path, settings, changes);
            }

            var sprites = UiSpriteImport.LoadSprites(paths, out var error);
            if (error != null)
            {
                return new UiImportResult(changes, new[] { error });
            }

            UiSpriteImport.EnsureFolder(UiSpriteImport.ParentFolder(atlasPath), changes);
            UiSpriteImport.EnsureAtlas(atlasPath, paths, config.AtlasPadding, config.AtlasMaxSize, config.FilterMode, config.AtlasCompression,
                config.AtlasCrunchedCompression, changes);
            UiSpriteImport.EnsureReferences<UiIconSet>(iconSetPath,
                sprites.ToDictionary(pair => Fields[pair.Key], pair => (UnityEngine.Object)pair.Value), changes);
            UiSpriteImport.Finish(changes);
            return new UiImportResult(changes, null);
        }
    }
}
