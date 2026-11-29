using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LoopBlast.EditorTools.LevelEditing;
using LoopBlast.Runtime;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace LoopBlast.EditorTools.Art
{
    /// <summary>What one run of the UI icon import did: the changes made, or the errors that stopped it.</summary>
    public sealed class UiIconImportResult
    {
        /// <summary>Creates a result.</summary>
        public UiIconImportResult(IReadOnlyList<string> changes, IReadOnlyList<string> errors)
        {
            Changes = changes ?? Array.Empty<string>();
            Errors = errors ?? Array.Empty<string>();
        }

        /// <summary>Every file, importer value, atlas entry and asset field written; empty when already up to date.</summary>
        public IReadOnlyList<string> Changes { get; }

        /// <summary>Why nothing was written; empty on success.</summary>
        public IReadOnlyList<string> Errors { get; }

        /// <summary>True when there are no errors.</summary>
        public bool Succeeded => Errors.Count == 0;
    }

    /// <summary>
    /// Loop Blast > Art > Import UI Icons (Module 39, D73): asks for the folder holding the nine icon sources (kept
    /// outside the repository; the last choice is remembered in EditorPrefs), runs <see cref="UiIconRecipe"/> on each,
    /// writes the icons to Assets/Art/UI/Icons, sets their importers, packs them into one sprite atlas and fills the
    /// <see cref="UiIconSet"/> asset. Every file, importer value, atlas entry and asset field is compared before it is
    /// written, so a second run changes nothing. A missing or unreadable source stops the run before anything is
    /// written, naming the file.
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
        private const string DefaultPlatform = "DefaultTexturePlatform";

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
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(CommandName, "Exit Play mode first.", "OK");
                return;
            }

            var remembered = EditorPrefs.GetString(SourceFolderPref, string.Empty);
            var folder = EditorUtility.OpenFolderPanel("Folder with the nine UI icon sources", remembered, string.Empty);
            if (string.IsNullOrEmpty(folder))
            {
                return;
            }

            if (folder != remembered)
            {
                EditorPrefs.SetString(SourceFolderPref, folder);
            }

            var config = UiIconImportConfigDefaults.LoadOrCreate(out var isCreated);
            if (config == null)
            {
                EditorUtility.DisplayDialog(CommandName, $"{UiIconImportConfig.AssetPath} could not be created. Nothing was changed.", "OK");
                return;
            }

            if (isCreated)
            {
                Debug.Log($"{CommandName}: created {UiIconImportConfig.AssetPath} with the defaults.");
            }

            var result = Run(folder, OutputFolder, IconSetPath, AtlasPath, config);
            if (!result.Succeeded)
            {
                var message = string.Join("\n", result.Errors);
                Debug.LogError($"{CommandName}: {message}");
                EditorUtility.DisplayDialog(CommandName, $"{message}\n\nNothing was changed.", "OK");
                return;
            }

            if (result.Changes.Count == 0)
            {
                Debug.Log($"{CommandName}: already up to date.");
                return;
            }

            foreach (var change in result.Changes)
            {
                Debug.Log($"{CommandName}: {change}");
            }
        }

        /// <summary>
        /// Imports the nine icons from <paramref name="sourceFolder"/> (a folder anywhere on disk) into
        /// <paramref name="outputFolder"/>, packs them into <paramref name="atlasPath"/> and fills the icon set at
        /// <paramref name="iconSetPath"/> (all under Assets/). Every source is read and processed before anything is
        /// written; any error stops the run with nothing changed. Compares before every write.
        /// </summary>
        public static UiIconImportResult Run(string sourceFolder, string outputFolder, string iconSetPath, string atlasPath, UiIconImportConfig config)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            var configErrors = config.Validate();
            if (configErrors.Count > 0)
            {
                return Failure(configErrors.Select(error => $"{UiIconImportConfig.AssetPath}: {error}"));
            }

            if (string.IsNullOrEmpty(sourceFolder) || !Directory.Exists(sourceFolder))
            {
                return Failure(new[] { $"The source folder '{sourceFolder}' does not exist." });
            }

            var missing = UiIconRecipe.MissingFiles(name => File.Exists(Path.Combine(sourceFolder, name)));
            if (missing.Count > 0)
            {
                return Failure(new[] { $"Missing in '{sourceFolder}': {string.Join(", ", missing)}." });
            }

            var icons = new List<(string Name, RgbaImage Image)>();
            var errors = new List<string>();
            foreach (var name in UiIconRecipe.FileNames)
            {
                var png = PngReader.Read(Path.Combine(sourceFolder, name));
                if (!png.Succeeded)
                {
                    errors.Add($"{name}: {png.Error}");
                    continue;
                }

                try
                {
                    var source = new RgbaImage(png.Width, png.Height, png.Rgba);
                    icons.Add((name, UiIconRecipe.Process(source, config.OutputSize, config.AlphaThreshold)));
                }
                catch (ArgumentException exception)
                {
                    errors.Add($"{name}: {exception.Message}");
                }
            }

            if (errors.Count > 0)
            {
                return Failure(errors);
            }

            var changes = new List<string>();
            EnsureFolder(outputFolder, changes);
            foreach (var icon in icons)
            {
                WritePng(OutputPath(outputFolder, icon.Name), icon.Image, changes);
            }

            foreach (var icon in icons)
            {
                ApplyImporter(OutputPath(outputFolder, icon.Name), config, changes);
            }

            var sprites = new Dictionary<string, Sprite>();
            foreach (var icon in icons)
            {
                var path = OutputPath(outputFolder, icon.Name);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null)
                {
                    return new UiIconImportResult(changes, new[] { $"{path} did not import as a sprite." });
                }

                sprites.Add(icon.Name, sprite);
            }

            EnsureFolder(Path.GetDirectoryName(atlasPath)?.Replace('\\', '/'), changes);
            EnsureAtlas(atlasPath, icons.Select(icon => OutputPath(outputFolder, icon.Name)).ToList(), config, changes);
            EnsureIconSet(iconSetPath, sprites, changes);

            if (changes.Count > 0)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }

            return new UiIconImportResult(changes, null);
        }

        private static UiIconImportResult Failure(IEnumerable<string> errors) => new UiIconImportResult(null, errors.ToList());

        private static string OutputPath(string folder, string name) => folder + "/" + name;

        // Creates the folder and any missing parent under Assets/.
        private static void EnsureFolder(string folder, List<string> changes)
        {
            if (string.IsNullOrEmpty(folder) || AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            var parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            EnsureFolder(parent, changes);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
            changes.Add($"created {folder}");
        }

        // Encodes the image (texture rows start at the bottom) and writes it only when its bytes differ.
        private static void WritePng(string path, RgbaImage image, List<string> changes)
        {
            var width = image.Width;
            var height = image.Height;
            var pixels = image.Pixels;
            var colors = new Color32[width * height];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var p = (y * width + x) * RgbaImage.BytesPerPixel;
                    colors[(height - 1 - y) * width + x] = new Color32(pixels[p], pixels[p + 1], pixels[p + 2], pixels[p + 3]);
                }
            }

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            byte[] encoded;
            try
            {
                texture.SetPixels32(colors);
                texture.Apply(false);
                encoded = texture.EncodeToPNG();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }

            if (File.Exists(path) && File.ReadAllBytes(path).SequenceEqual(encoded))
            {
                return;
            }

            var isNew = !File.Exists(path);
            File.WriteAllBytes(path, encoded);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            changes.Add($"{(isNew ? "wrote" : "updated")} {path} ({width} x {height})");
        }

        private static void ApplyImporter(string path, UiIconImportConfig config, List<string> changes)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
            {
                throw new InvalidOperationException($"{path} has no TextureImporter after import.");
            }

            var name = Path.GetFileName(path);
            var isDirty = false;

            void Set<T>(string label, T current, T wanted, Action<T> apply)
            {
                if (EqualityComparer<T>.Default.Equals(current, wanted))
                {
                    return;
                }

                apply(wanted);
                isDirty = true;
                changes.Add($"{name}: {label} set to {wanted}");
            }

            Set("texture type", importer.textureType, TextureImporterType.Sprite, v => importer.textureType = v);
            Set("sprite mode", importer.spriteImportMode, SpriteImportMode.Single, v => importer.spriteImportMode = v);
            Set("pixels per unit", importer.spritePixelsPerUnit, (float)config.OutputSize, v => importer.spritePixelsPerUnit = v);
            Set("pivot", importer.spritePivot, new Vector2(0.5f, 0.5f), v => importer.spritePivot = v);

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            var isSettingsDirty = false;
            if (settings.spriteMeshType != SpriteMeshType.FullRect)
            {
                settings.spriteMeshType = SpriteMeshType.FullRect;
                isSettingsDirty = true;
                changes.Add($"{name}: mesh type set to FullRect");
            }

            if (settings.spriteAlignment != (int)SpriteAlignment.Center)
            {
                settings.spriteAlignment = (int)SpriteAlignment.Center;
                isSettingsDirty = true;
                changes.Add($"{name}: alignment set to Center");
            }

            if (isSettingsDirty)
            {
                importer.SetTextureSettings(settings);
                isDirty = true;
            }

            // The source stays uncompressed so packing loses no detail; the atlas carries the compression.
            Set("compression", importer.textureCompression, TextureImporterCompression.Uncompressed, v => importer.textureCompression = v);
            Set("mipmaps", importer.mipmapEnabled, false, v => importer.mipmapEnabled = v);
            Set("alpha is transparency", importer.alphaIsTransparency, true, v => importer.alphaIsTransparency = v);
            Set("wrap mode", importer.wrapMode, TextureWrapMode.Clamp, v => importer.wrapMode = v);
            Set("filter mode", importer.filterMode, config.FilterMode, v => importer.filterMode = v);
            Set("max size", importer.maxTextureSize, config.OutputSize, v => importer.maxTextureSize = v);
            Set("read/write", importer.isReadable, false, v => importer.isReadable = v);

            if (isDirty)
            {
                importer.SaveAndReimport();
            }
        }

        private static void EnsureAtlas(string atlasPath, IReadOnlyList<string> texturePaths, UiIconImportConfig config, List<string> changes)
        {
            var wanted = new List<UnityEngine.Object>();
            foreach (var path in texturePaths)
            {
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (texture == null)
                {
                    throw new InvalidOperationException($"{path} did not import as a texture.");
                }

                wanted.Add(texture);
            }

            if (!File.Exists(atlasPath))
            {
                var created = new SpriteAtlasAsset();
                created.Add(wanted.ToArray());
                SpriteAtlasAsset.Save(created, atlasPath);
                AssetDatabase.ImportAsset(atlasPath, ImportAssetOptions.ForceSynchronousImport);
                changes.Add($"created {atlasPath} with {wanted.Count} sprites");
            }
            else
            {
                var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(atlasPath);
                if (atlas == null)
                {
                    throw new InvalidOperationException($"{atlasPath} exists but is not a Sprite Atlas.");
                }

                var current = atlas.GetPackables();
                var extra = current.Where(p => !wanted.Contains(p)).ToArray();
                var missing = wanted.Where(p => !current.Contains(p)).ToArray();
                if (extra.Length > 0 || missing.Length > 0)
                {
                    var asset = SpriteAtlasAsset.Load(atlasPath);
                    if (extra.Length > 0)
                    {
                        asset.Remove(extra);
                    }

                    if (missing.Length > 0)
                    {
                        asset.Add(missing);
                    }

                    SpriteAtlasAsset.Save(asset, atlasPath);
                    AssetDatabase.ImportAsset(atlasPath, ImportAssetOptions.ForceSynchronousImport);
                    changes.Add($"{atlasPath}: added {missing.Length}, removed {extra.Length} entries");
                }
            }

            if (!(AssetImporter.GetAtPath(atlasPath) is SpriteAtlasImporter importer))
            {
                throw new InvalidOperationException($"{atlasPath} has no SpriteAtlasImporter.");
            }

            var isDirty = false;
            var packing = importer.packingSettings;
            if (packing.enableRotation || packing.enableTightPacking || packing.padding != config.AtlasPadding)
            {
                // Full rectangles: the icons are drawn with FitInside on their whole square.
                packing.enableRotation = false;
                packing.enableTightPacking = false;
                packing.padding = config.AtlasPadding;
                importer.packingSettings = packing;
                isDirty = true;
                changes.Add($"{atlasPath}: packing set to no rotation, no tight packing, padding {config.AtlasPadding}");
            }

            var textureSettings = importer.textureSettings;
            if (textureSettings.generateMipMaps || textureSettings.filterMode != config.FilterMode || !textureSettings.sRGB)
            {
                textureSettings.generateMipMaps = false;
                textureSettings.filterMode = config.FilterMode;
                textureSettings.sRGB = true;
                importer.textureSettings = textureSettings;
                isDirty = true;
                changes.Add($"{atlasPath}: texture set to no mipmaps, {config.FilterMode}, sRGB");
            }

            var platform = importer.GetPlatformSettings(DefaultPlatform);
            if (platform.maxTextureSize != config.AtlasMaxSize || platform.textureCompression != config.AtlasCompression
                || platform.crunchedCompression != config.AtlasCrunchedCompression)
            {
                platform.maxTextureSize = config.AtlasMaxSize;
                platform.textureCompression = config.AtlasCompression;
                platform.crunchedCompression = config.AtlasCrunchedCompression;
                importer.SetPlatformSettings(platform);
                isDirty = true;
                changes.Add($"{atlasPath}: max size {config.AtlasMaxSize}, compression {config.AtlasCompression}, crunch {config.AtlasCrunchedCompression}");
            }

            if (!importer.includeInBuild)
            {
                importer.includeInBuild = true;
                isDirty = true;
                changes.Add($"{atlasPath}: include in build set");
            }

            if (isDirty)
            {
                importer.SaveAndReimport();
            }
        }

        private static void EnsureIconSet(string iconSetPath, IReadOnlyDictionary<string, Sprite> sprites, List<string> changes)
        {
            var asset = AssetDatabase.LoadAssetAtPath<UiIconSet>(iconSetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<UiIconSet>();
                AssetDatabase.CreateAsset(asset, iconSetPath);
                changes.Add($"created {iconSetPath}");
            }

            var serialized = new SerializedObject(asset);
            foreach (var pair in sprites)
            {
                if (!Fields.TryGetValue(pair.Key, out var field))
                {
                    throw new InvalidOperationException($"No UiIconSet field for {pair.Key}.");
                }

                var property = serialized.FindProperty(field) ?? throw new InvalidOperationException($"UiIconSet has no serialized field '{field}'.");
                if (property.objectReferenceValue != pair.Value)
                {
                    property.objectReferenceValue = pair.Value;
                    changes.Add($"UiIconSet.{field} set to {AssetDatabase.GetAssetPath(pair.Value)}");
                }
            }

            if (serialized.hasModifiedProperties)
            {
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssets();
            }
        }
    }
}
