using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LoopBlast.EditorTools.LevelEditing;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace LoopBlast.EditorTools.Art
{
    /// <summary>What one run of a UI art command did: the changes made, or the errors that stopped it.</summary>
    public sealed class UiImportResult
    {
        /// <summary>Creates a result.</summary>
        public UiImportResult(IReadOnlyList<string> changes, IReadOnlyList<string> errors)
        {
            Changes = changes ?? Array.Empty<string>();
            Errors = errors ?? Array.Empty<string>();
        }

        /// <summary>Every file, importer value, atlas entry and asset field written; empty when already up to date.</summary>
        public IReadOnlyList<string> Changes { get; }

        /// <summary>Why the run stopped; empty on success.</summary>
        public IReadOnlyList<string> Errors { get; }

        /// <summary>True when there are no errors.</summary>
        public bool Succeeded => Errors.Count == 0;

        /// <summary>A run that stopped before it changed anything.</summary>
        internal static UiImportResult Failure(params string[] errors) => new UiImportResult(null, errors);
    }

    /// <summary>The importer values of one UI sprite.</summary>
    internal sealed class UiSpriteSettings
    {
        /// <summary>Creates the settings.</summary>
        public UiSpriteSettings(float pixelsPerUnit, Vector4 border, int maxSize, FilterMode filterMode, TextureImporterCompression compression, bool isOpaque)
        {
            PixelsPerUnit = pixelsPerUnit;
            Border = border;
            MaxSize = maxSize;
            FilterMode = filterMode;
            Compression = compression;
            IsOpaque = isOpaque;
        }

        /// <summary>Pixels per world unit.</summary>
        public float PixelsPerUnit { get; }

        /// <summary>Sprite.border: left, bottom, right, top in pixels; zero when the sprite is not sliced.</summary>
        public Vector4 Border { get; }

        /// <summary>The importer's max size.</summary>
        public int MaxSize { get; }

        /// <summary>The texture's filter.</summary>
        public FilterMode FilterMode { get; }

        /// <summary>Uncompressed for atlas sources (the atlas compresses).</summary>
        public TextureImporterCompression Compression { get; }

        /// <summary>No alpha channel: the PNG is written as RGB.</summary>
        public bool IsOpaque { get; }
    }

    /// <summary>
    /// The steps Import UI Icons (Module 39) and Import UI Kit (Module 40) share: reading every source before anything
    /// is written, writing PNGs, setting importers, packing a sprite atlas and filling the asset the scenes reference.
    /// Every step compares before it writes and adds one line per change.
    /// </summary>
    internal static class UiSpriteImport
    {
        private const string DefaultPlatform = "DefaultTexturePlatform";

        /// <summary>
        /// The menu side of an import: asks for the source folder (remembered under <paramref name="folderPref"/>),
        /// runs <paramref name="run"/> on it and reports.
        /// </summary>
        public static void RunFromMenu(string commandName, string folderPref, string panelTitle, Func<string, UiImportResult> run)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(commandName, "Exit Play mode first.", "OK");
                return;
            }

            var remembered = EditorPrefs.GetString(folderPref, string.Empty);
            var folder = EditorUtility.OpenFolderPanel(panelTitle, remembered, string.Empty);
            if (string.IsNullOrEmpty(folder))
            {
                return;
            }

            if (folder != remembered)
            {
                EditorPrefs.SetString(folderPref, folder);
            }

            Report(commandName, run(folder));
        }

        /// <summary>Logs a result: every change, "already up to date", or the errors with a dialog.</summary>
        public static void Report(string commandName, UiImportResult result)
        {
            foreach (var change in result.Changes)
            {
                Debug.Log($"{commandName}: {change}");
            }

            if (!result.Succeeded)
            {
                var message = string.Join("\n", result.Errors);
                Debug.LogError($"{commandName}: {message}");
                var outcome = result.Changes.Count == 0 ? "Nothing was changed." : "The run stopped after the changes in the Console.";
                EditorUtility.DisplayDialog(commandName, $"{message}\n\n{outcome}", "OK");
                return;
            }

            if (result.Changes.Count == 0)
            {
                Debug.Log($"{commandName}: already up to date.");
            }
        }

        /// <summary>
        /// Reads and processes every one of <paramref name="names"/> from <paramref name="sourceFolder"/>, writing
        /// nothing. Returns the errors (a missing folder, missing files, unreadable or refused images); the processed
        /// images are complete only when there are none.
        /// </summary>
        public static IReadOnlyList<string> Load(string sourceFolder, IReadOnlyList<string> names, Func<string, RgbaImage, RgbaImage> process,
            out IReadOnlyList<(string Name, RgbaImage Image)> images)
        {
            var loaded = new List<(string Name, RgbaImage Image)>();
            images = loaded;
            if (string.IsNullOrEmpty(sourceFolder) || !Directory.Exists(sourceFolder))
            {
                return new[] { $"The source folder '{sourceFolder}' does not exist." };
            }

            var missing = UiIconRecipe.MissingFiles(names, name => File.Exists(Path.Combine(sourceFolder, name)));
            if (missing.Count > 0)
            {
                return new[] { $"Missing in '{sourceFolder}': {string.Join(", ", missing)}." };
            }

            var errors = new List<string>();
            foreach (var name in names)
            {
                var png = PngReader.Read(Path.Combine(sourceFolder, name));
                if (!png.Succeeded)
                {
                    errors.Add($"{name}: {png.Error}");
                    continue;
                }

                try
                {
                    loaded.Add((name, process(name, new RgbaImage(png.Width, png.Height, png.Rgba))));
                }
                catch (ArgumentException exception)
                {
                    errors.Add($"{name}: {exception.Message}");
                }
            }

            return errors;
        }

        /// <summary>The path of <paramref name="name"/> in an output folder.</summary>
        public static string OutputPath(string folder, string name) => folder + "/" + name;

        /// <summary>Creates <paramref name="folder"/> and any missing parent under Assets/.</summary>
        public static void EnsureFolder(string folder, List<string> changes)
        {
            if (string.IsNullOrEmpty(folder) || AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            var parent = ParentFolder(folder);
            EnsureFolder(parent, changes);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
            changes.Add($"created {folder}");
        }

        /// <summary>The folder of an asset path, with forward slashes.</summary>
        public static string ParentFolder(string path) => Path.GetDirectoryName(path)?.Replace('\\', '/');

        /// <summary>
        /// Encodes the image (texture rows start at the bottom), as RGB when <paramref name="isOpaque"/>, and writes it
        /// only when its bytes differ.
        /// </summary>
        public static void WritePng(string path, RgbaImage image, bool isOpaque, List<string> changes)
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

            var texture = new Texture2D(width, height, isOpaque ? TextureFormat.RGB24 : TextureFormat.RGBA32, false);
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

        /// <summary>Sets the sprite importer of <paramref name="path"/> to <paramref name="wanted"/>; reimports only when a value differs.</summary>
        public static void ApplyImporter(string path, UiSpriteSettings wanted, List<string> changes)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
            {
                throw new InvalidOperationException($"{path} has no TextureImporter after import.");
            }

            var name = Path.GetFileName(path);
            var isDirty = false;

            void Set<T>(string label, T current, T value, Action<T> apply)
            {
                if (EqualityComparer<T>.Default.Equals(current, value))
                {
                    return;
                }

                apply(value);
                isDirty = true;
                changes.Add($"{name}: {label} set to {value}");
            }

            Set("texture type", importer.textureType, TextureImporterType.Sprite, v => importer.textureType = v);
            Set("sprite mode", importer.spriteImportMode, SpriteImportMode.Single, v => importer.spriteImportMode = v);
            Set("pixels per unit", importer.spritePixelsPerUnit, wanted.PixelsPerUnit, v => importer.spritePixelsPerUnit = v);
            Set("pivot", importer.spritePivot, new Vector2(0.5f, 0.5f), v => importer.spritePivot = v);
            Set("border", importer.spriteBorder, wanted.Border, v => importer.spriteBorder = v);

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

            Set("non-power-of-two scale", importer.npotScale, TextureImporterNPOTScale.None, v => importer.npotScale = v);
            Set("compression", importer.textureCompression, wanted.Compression, v => importer.textureCompression = v);
            Set("mipmaps", importer.mipmapEnabled, false, v => importer.mipmapEnabled = v);
            Set("alpha is transparency", importer.alphaIsTransparency, !wanted.IsOpaque, v => importer.alphaIsTransparency = v);
            Set("wrap mode", importer.wrapMode, TextureWrapMode.Clamp, v => importer.wrapMode = v);
            Set("filter mode", importer.filterMode, wanted.FilterMode, v => importer.filterMode = v);
            Set("max size", importer.maxTextureSize, wanted.MaxSize, v => importer.maxTextureSize = v);
            Set("read/write", importer.isReadable, false, v => importer.isReadable = v);

            if (isDirty)
            {
                importer.SaveAndReimport();
            }
        }

        /// <summary>The sprite at each path, by file name. Names the first path that is not a sprite in <paramref name="error"/>.</summary>
        public static Dictionary<string, Sprite> LoadSprites(IEnumerable<string> paths, out string error)
        {
            error = null;
            var sprites = new Dictionary<string, Sprite>();
            foreach (var path in paths)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null)
                {
                    error = $"{path} did not import as a sprite.";
                    return sprites;
                }

                sprites.Add(Path.GetFileName(path), sprite);
            }

            return sprites;
        }

        /// <summary>Makes the atlas hold exactly <paramref name="texturePaths"/>, packed as full rectangles with the given settings.</summary>
        public static void EnsureAtlas(string atlasPath, IReadOnlyList<string> texturePaths, int padding, int maxSize, FilterMode filterMode,
            TextureImporterCompression compression, bool isCrunched, List<string> changes)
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
            if (packing.enableRotation || packing.enableTightPacking || packing.padding != padding)
            {
                // Full rectangles: the sprites are drawn on their whole rectangle, and sliced ones need it.
                packing.enableRotation = false;
                packing.enableTightPacking = false;
                packing.padding = padding;
                importer.packingSettings = packing;
                isDirty = true;
                changes.Add($"{atlasPath}: packing set to no rotation, no tight packing, padding {padding}");
            }

            var textureSettings = importer.textureSettings;
            if (textureSettings.generateMipMaps || textureSettings.filterMode != filterMode || !textureSettings.sRGB)
            {
                textureSettings.generateMipMaps = false;
                textureSettings.filterMode = filterMode;
                textureSettings.sRGB = true;
                importer.textureSettings = textureSettings;
                isDirty = true;
                changes.Add($"{atlasPath}: texture set to no mipmaps, {filterMode}, sRGB");
            }

            var platform = importer.GetPlatformSettings(DefaultPlatform);
            if (platform.maxTextureSize != maxSize || platform.textureCompression != compression || platform.crunchedCompression != isCrunched)
            {
                platform.maxTextureSize = maxSize;
                platform.textureCompression = compression;
                platform.crunchedCompression = isCrunched;
                importer.SetPlatformSettings(platform);
                isDirty = true;
                changes.Add($"{atlasPath}: max size {maxSize}, compression {compression}, crunch {isCrunched}");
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

        /// <summary>
        /// Fills object fields of the <typeparamref name="T"/> asset at <paramref name="assetPath"/> (created when
        /// missing), from serialized field name to value; saves only when one differs.
        /// </summary>
        public static void EnsureReferences<T>(string assetPath, IReadOnlyDictionary<string, UnityEngine.Object> values, List<string> changes)
            where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (asset == null)
            {
                EnsureFolder(ParentFolder(assetPath), changes);
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, assetPath);
                changes.Add($"created {assetPath}");
            }

            var serialized = new SerializedObject(asset);
            foreach (var pair in values)
            {
                var property = serialized.FindProperty(pair.Key)
                    ?? throw new InvalidOperationException($"{typeof(T).Name} has no serialized field '{pair.Key}'.");
                if (property.objectReferenceValue != pair.Value)
                {
                    property.objectReferenceValue = pair.Value;
                    changes.Add($"{typeof(T).Name}.{pair.Key} set to {AssetDatabase.GetAssetPath(pair.Value)}");
                }
            }

            if (serialized.hasModifiedProperties)
            {
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssets();
            }
        }

        /// <summary>
        /// Sets int fields (property paths, nested ones included) of the <typeparamref name="T"/> asset at
        /// <paramref name="assetPath"/>, which must exist; saves only when one differs (Module 43: a toy part's room and lip).
        /// </summary>
        public static void EnsureInts<T>(string assetPath, IReadOnlyDictionary<string, int> values, List<string> changes)
            where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(assetPath)
                ?? throw new InvalidOperationException($"{assetPath} does not exist.");
            var serialized = new SerializedObject(asset);
            foreach (var pair in values)
            {
                var property = serialized.FindProperty(pair.Key)
                    ?? throw new InvalidOperationException($"{typeof(T).Name} has no serialized field '{pair.Key}'.");
                if (property.intValue != pair.Value)
                {
                    property.intValue = pair.Value;
                    changes.Add($"{typeof(T).Name}.{pair.Key} set to {pair.Value}");
                }
            }

            if (serialized.hasModifiedProperties)
            {
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssets();
            }
        }

        /// <summary>Saves and refreshes once when anything changed.</summary>
        public static void Finish(List<string> changes)
        {
            if (changes.Count > 0)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }
        }
    }
}
