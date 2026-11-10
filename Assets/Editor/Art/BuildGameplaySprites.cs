using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LoopBlast.EditorTools.LevelEditing;
using LoopBlast.Runtime;
using TMPro;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.U2D;

namespace LoopBlast.EditorTools.Art
{
    /// <summary>
    /// Loop Blast > Art > Build Gameplay Sprites: turns the untouched images in
    /// Assets/Art/Source into game sprites (D49). Runs <see cref="GameplaySpriteRecipe"/>,
    /// writes each processed PNG to Assets/Art/Sprites, sets its importer
    /// through the AssetImporter API, packs the sprites into one Sprite Atlas
    /// and fills Assets/Art/GameplaySprites.asset. Every file, importer value,
    /// atlas entry and asset field is compared before it is written, so a
    /// second run changes nothing.
    /// </summary>
    public static class BuildGameplaySprites
    {
        /// <summary>The untouched source images; never written.</summary>
        public const string SourceFolder = "Assets/Art/Source";

        /// <summary>Where the processed PNGs go.</summary>
        public const string OutputFolder = "Assets/Art/Sprites";

        /// <summary>The asset GameBootstrap reads, assigned by Setup Game Scene.</summary>
        public const string AssetPath = "Assets/Art/GameplaySprites.asset";

        /// <summary>The Sprite Atlas (V2, the project's packer mode) holding every atlas sprite.</summary>
        public const string AtlasPath = "Assets/Art/GameplaySprites.spriteatlasv2";

        /// <summary>The tinted sprite shader (shade map x tint, mixed toward white by the gloss mask).</summary>
        public const string TintedShaderPath = "Assets/Shaders/TintedSprite.shader";

        /// <summary>The one material every tinted sprite uses, so the Board batches.</summary>
        public const string TintedMaterialPath = "Assets/Art/TintedSprite.mat";

        /// <summary>The owner's number font; never written.</summary>
        public const string NumberFontSource = "Assets/Fonts/Fredoka-Bold.ttf";

        /// <summary>The static TMP font asset made from it, used for every number on a Bot, element, Tube and booster.</summary>
        public const string NumberFontPath = "Assets/Art/Fonts/Fredoka-Bold SDF.asset";

        /// <summary>The static TMP font asset for words (Module 31, D51): menus, buttons, dialogs; from the same Fredoka file.</summary>
        public const string UiFontPath = "Assets/Art/Fonts/Fredoka-Bold UI SDF.asset";

        // Every character the numbers draw: digits, "?", the Tube's "x", the gate counter's "/", and "+" and "Lv " for the
        // Meta phase's booster states.
        private const string NumberCharacters = "0123456789?x/+Lv ";
        private const int NumberFontSamplingSize = 90;
        private const int NumberFontPadding = 9;
        private const int NumberFontAtlasSize = 512;

        // The UI font: printable ASCII (space to tilde), a smaller sampling so it fits one 1024 atlas; the infinity sign
        // of unlimited hearts is added when the source has it, else TMP's default font supplies it as a fallback.
        private const char FirstPrintable = ' ';
        private const char LastPrintable = '~';
        private const string UiOptionalCharacters = "∞";
        private const int UiFontSamplingSize = 64;
        private const int UiFontPadding = 6;
        private const int UiFontAtlasSize = 1024;

        private static readonly FontSpec NumberFontSpec =
            new FontSpec("number font", NumberFontPath, NumberCharacters, string.Empty, NumberFontSamplingSize, NumberFontPadding, NumberFontAtlasSize);

        private static readonly FontSpec UiFontSpec =
            new FontSpec("UI font", UiFontPath, PrintableAscii(), UiOptionalCharacters, UiFontSamplingSize, UiFontPadding, UiFontAtlasSize);

        private const string CommandName = "Build Gameplay Sprites";
        private const string DefaultPlatform = "DefaultTexturePlatform";
        private const int AtlasPadding = 4;
        private const int AtlasMaxSize = 2048;

        // Processed file name -> serialized field of GameplaySprites.
        private static readonly Dictionary<string, string> Fields = new Dictionary<string, string>
        {
            { GameplaySpriteRecipe.Sources.BotBody, "botBody" },
            { GameplaySpriteRecipe.Sources.BotHidden, "botHidden" },
            { GameplaySpriteRecipe.Sources.BotSuper, "botSuper" },
            { GameplaySpriteRecipe.BotSilhouetteFile, "botSilhouette" },
            { GameplaySpriteRecipe.Generated.Cube, "cube" },
            { GameplaySpriteRecipe.Generated.HardPixel, "hardPixel" },
            { GameplaySpriteRecipe.Sources.Wall, "wall" },
            { GameplaySpriteRecipe.Sources.Ice, "ice" },
            { GameplaySpriteRecipe.Sources.Plank, "plank" },
            { GameplaySpriteRecipe.Sources.Hammer, "hammer" },
            { GameplaySpriteRecipe.Generated.Pipe, "pipe" },
            { GameplaySpriteRecipe.Sources.DoorBar, "doorBar" },
            { GameplaySpriteRecipe.Sources.DoorHousing, "doorHousing" },
            { GameplaySpriteRecipe.Sources.SnakeHead, "snakeHead" },
            { GameplaySpriteRecipe.Sources.SnakeNest, "snakeNest" },
            { GameplaySpriteRecipe.Sources.Key, "key" },
            { GameplaySpriteRecipe.Sources.Lock, "lockSprite" },
            { GameplaySpriteRecipe.Sources.Tray, "tray" },
            { GameplaySpriteRecipe.Generated.Slot, "slot" },
            { GameplaySpriteRecipe.Sources.BoosterAddTray, "boosterAddTray" },
            { GameplaySpriteRecipe.Sources.BoosterHand, "boosterHand" },
            { GameplaySpriteRecipe.Sources.BoosterShuffle, "boosterShuffle" },
            { GameplaySpriteRecipe.Sources.BoosterSuper, "boosterSuper" },
            { GameplaySpriteRecipe.Sources.SnakeBody, "snakeBody" }
        };

        [MenuItem("Loop Blast/Art/Build Gameplay Sprites")]
        private static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(CommandName, "Exit Play mode first.", "OK");
                return;
            }

            var measurements = new RecipeMeasurements();
            IReadOnlyList<ProcessedImage> images;
            try
            {
                images = GameplaySpriteRecipe.Run(Load, Layout.SnakeHeadBlendCells / Layout.SnakeHeadLengthCells, measurements);
            }
            catch (Exception exception) when (exception is InvalidOperationException || exception is ArgumentException)
            {
                EditorUtility.DisplayDialog(CommandName, $"{exception.Message}\n\nNothing was changed.", "OK");
                return;
            }

            var changes = new List<string>();
            EnsureFolder(changes);
            foreach (var image in images)
            {
                WritePng(image, changes);
            }

            foreach (var image in images)
            {
                ApplyImporter(image, changes);
            }

            EnsureAtlas(images, changes);
            var numberFont = EnsureFont(NumberFontSpec, changes, false);
            if (numberFont == null)
            {
                return;
            }

            var uiFont = EnsureFont(UiFontSpec, changes, false);
            if (uiFont == null)
            {
                return;
            }

            var tintedMaterial = EnsureTintedMaterial(changes);
            if (tintedMaterial == null)
            {
                return;
            }

            EnsureAsset(images, measurements, numberFont, uiFont, tintedMaterial, changes);

            // After the atlas no longer lists them, so it never points at a deleted texture.
            DeleteStaleOutputs(images, changes);

            // Leaves the AssetDatabase and the Project window in step with the files just written.
            if (changes.Count > 0)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }

            Debug.Log(
                $"{CommandName}: snake period {measurements.SnakePeriodSource} px x {measurements.SnakePeriodCount}, " +
                $"bot body width {measurements.BotBodyWidthFraction:F3}, " +
                $"pipe hole ({measurements.PipeHoleCenter.X:F3}, {measurements.PipeHoleCenter.Y:F3}), " +
                $"snake head back edge {measurements.SnakeHeadBackFraction:F3}, " +
                $"nest hole ({measurements.SnakeNestHoleCenter.X:F3}, {measurements.SnakeNestHoleCenter.Y:F3}), " +
                $"housing slot ({measurements.DoorHousingSlotCenter.X:F3}, {measurements.DoorHousingSlotCenter.Y:F3}).");

            if (changes.Count == 0)
            {
                Debug.Log($"{CommandName}: already up to date.");
                return;
            }

            foreach (var change in changes)
            {
                Debug.Log($"{CommandName}: {change}");
            }
        }

        // Deletes the PNGs in the output folder that the recipe no longer produces (only there; sources are never touched).
        private static void DeleteStaleOutputs(IReadOnlyList<ProcessedImage> images, List<string> changes)
        {
            var produced = new HashSet<string>(images.Select(image => OutputPath(image)));
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { OutputFolder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var isDirectChild = Path.GetDirectoryName(path)?.Replace('\\', '/') == OutputFolder;
                if (!isDirectChild || !path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) || produced.Contains(path))
                {
                    continue;
                }

                if (!AssetDatabase.DeleteAsset(path))
                {
                    throw new InvalidOperationException($"Could not delete the stale output {path}.");
                }

                changes.Add($"deleted {path}: no longer produced");
            }
        }

        private static RgbaImage Load(string fileName)
        {
            var png = PngReader.Read(Path.Combine(SourceFolder, fileName));
            if (!png.Succeeded)
            {
                throw new InvalidOperationException(png.Error);
            }

            return new RgbaImage(png.Width, png.Height, png.Rgba);
        }

        private static string OutputPath(ProcessedImage image) => OutputFolder + "/" + image.FileName;

        private static void EnsureFolder(List<string> changes)
        {
            if (AssetDatabase.IsValidFolder(OutputFolder))
            {
                return;
            }

            var parent = Path.GetDirectoryName(OutputFolder)?.Replace('\\', '/');
            AssetDatabase.CreateFolder(parent, Path.GetFileName(OutputFolder));
            changes.Add($"created {OutputFolder}");
        }

        // Encodes the image (texture rows start at the bottom) and writes it only when its bytes differ.
        private static void WritePng(ProcessedImage image, List<string> changes)
        {
            var pixels = image.Image.Pixels;
            var width = image.Image.Width;
            var height = image.Image.Height;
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

            var path = OutputPath(image);
            if (File.Exists(path) && File.ReadAllBytes(path).SequenceEqual(encoded))
            {
                return;
            }

            var isNew = !File.Exists(path);
            File.WriteAllBytes(path, encoded);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            changes.Add($"{(isNew ? "wrote" : "updated")} {path} ({width} x {height})");
        }

        private static void ApplyImporter(ProcessedImage image, List<string> changes)
        {
            var path = OutputPath(image);
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
            {
                throw new InvalidOperationException($"{path} has no TextureImporter after import.");
            }

            var isSprite = image.Kind == ProcessedKind.AtlasSprite;
            var isDirty = false;

            void Set<T>(string label, T current, T wanted, Action<T> apply)
            {
                if (EqualityComparer<T>.Default.Equals(current, wanted))
                {
                    return;
                }

                apply(wanted);
                isDirty = true;
                changes.Add($"{image.FileName}: {label} set to {wanted}");
            }

            Set("texture type", importer.textureType, isSprite ? TextureImporterType.Sprite : TextureImporterType.Default, v => importer.textureType = v);
            if (isSprite)
            {
                var border = image.Border;
                Set("sprite mode", importer.spriteImportMode, SpriteImportMode.Single, v => importer.spriteImportMode = v);
                Set("pixels per unit", importer.spritePixelsPerUnit, image.PixelsPerUnit, v => importer.spritePixelsPerUnit = v);
                Set("pivot", importer.spritePivot, new Vector2(0.5f, 0.5f), v => importer.spritePivot = v);
                Set("border", importer.spriteBorder, new Vector4(border.Left, border.Bottom, border.Right, border.Top), v => importer.spriteBorder = v);

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                var isSettingsDirty = false;
                if (settings.spriteMeshType != SpriteMeshType.FullRect)
                {
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    isSettingsDirty = true;
                    changes.Add($"{image.FileName}: mesh type set to FullRect");
                }

                if (settings.spriteAlignment != (int)SpriteAlignment.Center)
                {
                    settings.spriteAlignment = (int)SpriteAlignment.Center;
                    isSettingsDirty = true;
                    changes.Add($"{image.FileName}: alignment set to Center");
                }

                if (isSettingsDirty)
                {
                    importer.SetTextureSettings(settings);
                    isDirty = true;
                }
            }
            else
            {
                // A Repeat texture keeps its exact size so whole periods still tile.
                Set("non-power-of-two scale", importer.npotScale, TextureImporterNPOTScale.None, v => importer.npotScale = v);
            }

            // Atlas sources stay uncompressed so packing loses no detail (the atlas compresses); the
            // Repeat textures are small and NPOT, so they stay uncompressed too.
            Set("compression", importer.textureCompression, TextureImporterCompression.Uncompressed, v => importer.textureCompression = v);

            Set("mipmaps", importer.mipmapEnabled, false, v => importer.mipmapEnabled = v);
            Set("alpha is transparency", importer.alphaIsTransparency, true, v => importer.alphaIsTransparency = v);
            Set("wrap mode", importer.wrapMode, isSprite ? TextureWrapMode.Clamp : TextureWrapMode.Repeat, v => importer.wrapMode = v);
            Set("filter mode", importer.filterMode, FilterMode.Bilinear, v => importer.filterMode = v);
            Set("max size", importer.maxTextureSize, image.MaxSize, v => importer.maxTextureSize = v);
            Set("read/write", importer.isReadable, false, v => importer.isReadable = v);

            if (isDirty)
            {
                importer.SaveAndReimport();
            }
        }

        private static void EnsureAtlas(IReadOnlyList<ProcessedImage> images, List<string> changes)
        {
            var wanted = new List<UnityEngine.Object>();
            foreach (var image in images)
            {
                if (image.Kind != ProcessedKind.AtlasSprite)
                {
                    continue;
                }

                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(OutputPath(image));
                if (texture == null)
                {
                    throw new InvalidOperationException($"{OutputPath(image)} did not import as a texture.");
                }

                wanted.Add(texture);
            }

            if (!File.Exists(AtlasPath))
            {
                var created = new SpriteAtlasAsset();
                created.Add(wanted.ToArray());
                SpriteAtlasAsset.Save(created, AtlasPath);
                AssetDatabase.ImportAsset(AtlasPath, ImportAssetOptions.ForceSynchronousImport);
                changes.Add($"created {AtlasPath} with {wanted.Count} sprites");
            }
            else
            {
                var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(AtlasPath);
                if (atlas == null)
                {
                    throw new InvalidOperationException($"{AtlasPath} exists but is not a Sprite Atlas.");
                }

                var current = atlas.GetPackables();
                var extra = current.Where(p => !wanted.Contains(p)).ToArray();
                var missing = wanted.Where(p => !current.Contains(p)).ToArray();
                if (extra.Length > 0 || missing.Length > 0)
                {
                    var asset = SpriteAtlasAsset.Load(AtlasPath);
                    if (extra.Length > 0)
                    {
                        asset.Remove(extra);
                    }

                    if (missing.Length > 0)
                    {
                        asset.Add(missing);
                    }

                    SpriteAtlasAsset.Save(asset, AtlasPath);
                    AssetDatabase.ImportAsset(AtlasPath, ImportAssetOptions.ForceSynchronousImport);
                    changes.Add($"{AtlasPath}: added {missing.Length}, removed {extra.Length} entries");
                }
            }

            if (!(AssetImporter.GetAtPath(AtlasPath) is SpriteAtlasImporter importer))
            {
                throw new InvalidOperationException($"{AtlasPath} has no SpriteAtlasImporter.");
            }

            var isDirty = false;
            var packing = importer.packingSettings;
            if (packing.enableRotation || packing.enableTightPacking || packing.padding != AtlasPadding)
            {
                // A sliced sprite needs its full rectangle, so no rotation and no tight packing.
                packing.enableRotation = false;
                packing.enableTightPacking = false;
                packing.padding = AtlasPadding;
                importer.packingSettings = packing;
                isDirty = true;
                changes.Add($"{AtlasPath}: packing set to no rotation, no tight packing, padding {AtlasPadding}");
            }

            var textureSettings = importer.textureSettings;
            if (textureSettings.generateMipMaps || textureSettings.filterMode != FilterMode.Bilinear || !textureSettings.sRGB)
            {
                textureSettings.generateMipMaps = false;
                textureSettings.filterMode = FilterMode.Bilinear;
                textureSettings.sRGB = true;
                importer.textureSettings = textureSettings;
                isDirty = true;
                changes.Add($"{AtlasPath}: texture set to no mipmaps, bilinear, sRGB");
            }

            var platform = importer.GetPlatformSettings(DefaultPlatform);
            if (platform.maxTextureSize != AtlasMaxSize)
            {
                platform.maxTextureSize = AtlasMaxSize;
                importer.SetPlatformSettings(platform);
                isDirty = true;
                changes.Add($"{AtlasPath}: max size set to {AtlasMaxSize}");
            }

            if (!importer.includeInBuild)
            {
                importer.includeInBuild = true;
                isDirty = true;
                changes.Add($"{AtlasPath}: include in build set");
            }

            if (isDirty)
            {
                importer.SaveAndReimport();
            }
        }

        /// <summary>
        /// Loop Blast > Art > Rebuild Number Font (Module 30): builds the number font again from its source even
        /// when it is up to date, through the same build-then-swap path as Build Gameplay Sprites, so the swap can
        /// be checked. A failure leaves the old font in place and logs the reason; the asset keeps its GUID.
        /// </summary>
        [MenuItem("Loop Blast/Art/Rebuild Number Font")]
        private static void RebuildNumberFont()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(CommandName, "Exit Play mode first.", "OK");
                return;
            }

            var changes = new List<string>();
            EnsureFont(NumberFontSpec, changes, true);
            foreach (var change in changes)
            {
                Debug.Log($"{CommandName}: {change}");
            }
        }

        // The number font: a static TMP font asset from the owner's Fredoka file, holding every character the
        // numbers need, so WebGL never generates glyphs at runtime. Rebuilt when it is missing, was made from
        // another source file or lacks a character, or always with isForced. L5 (Module 30): the new font is built in
        // memory first and swapped into the existing asset file only once it is complete, so the asset keeps its GUID
        // and a failure leaves the old font in place, logged. Returns null (after a dialog) when the source font is
        // missing, or when there is no font at all after a failure.
        private static TMP_FontAsset EnsureFont(FontSpec spec, List<string> changes, bool isForced)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(NumberFontSource);
            if (font == null)
            {
                EditorUtility.DisplayDialog(CommandName, $"Font not found: {NumberFontSource}. The sprites were built; the fonts and the asset were not.", "OK");
                return null;
            }

            var sourceGuid = AssetDatabase.AssetPathToGUID(NumberFontSource);
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(spec.Path);
            if (!isForced && existing != null && existing.creationSettings.sourceFontFileGUID == sourceGuid && existing.HasCharacters(spec.Characters))
            {
                return existing;
            }

            TMP_FontAsset candidate;
            try
            {
                candidate = BuildFont(font, sourceGuid, spec);
            }
            catch (Exception exception)
            {
                ReportFontFailure(spec, "could not be built", exception, existing != null);
                return existing;
            }

            if (existing == null)
            {
                CreateFont(candidate, spec.Path);
                changes.Add($"created {spec.Path} from {NumberFontSource}");
                return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(spec.Path);
            }

            var guid = AssetDatabase.AssetPathToGUID(spec.Path);
            try
            {
                SwapNumberFont(existing, candidate);
            }
            catch (Exception exception)
            {
                ReportFontFailure(spec, "could not be swapped in", exception, true);
                return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(spec.Path);
            }

            var rebuilt = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(spec.Path);
            if (rebuilt == null || AssetDatabase.AssetPathToGUID(spec.Path) != guid || !rebuilt.HasCharacters(spec.Characters))
            {
                Debug.LogError($"{CommandName}: after rebuilding, {spec.Path} is missing characters or changed its GUID.");
                return rebuilt;
            }

            changes.Add($"rebuilt {spec.Path} from {NumberFontSource} in place (GUID {guid} kept)");
            return rebuilt;
        }

        // A complete static font in memory, not yet an asset; destroyed again when any step fails. Optional characters
        // the source lacks are left to TMP's fallback font.
        private static TMP_FontAsset BuildFont(Font font, string sourceGuid, FontSpec spec)
        {
            var asset = TMP_FontAsset.CreateFontAsset(
                font, spec.SamplingSize, spec.Padding, GlyphRenderMode.SDFAA, spec.AtlasSize, spec.AtlasSize,
                AtlasPopulationMode.Dynamic, false);
            if (asset == null)
            {
                throw new InvalidOperationException($"TMP could not create a font asset from {NumberFontSource}.");
            }

            try
            {
                if (!asset.TryAddCharacters(spec.Characters, out var missing) || !string.IsNullOrEmpty(missing))
                {
                    throw new InvalidOperationException($"{NumberFontSource} could not supply every {spec.Label} character (missing '{missing}').");
                }

                if (spec.OptionalCharacters.Length > 0 && !asset.TryAddCharacters(spec.OptionalCharacters, out var optionalMissing))
                {
                    Debug.Log($"{CommandName}: {NumberFontSource} has no '{optionalMissing}'; the {spec.Label} takes it from TMP's default font.");
                }

                var settings = asset.creationSettings;
                settings.sourceFontFileGUID = sourceGuid;
                settings.sourceFontFileName = font.name;
                asset.creationSettings = settings;
                asset.atlasPopulationMode = AtlasPopulationMode.Static;
                asset.name = Path.GetFileNameWithoutExtension(spec.Path);
                asset.atlasTextures[0].name = asset.name + " Atlas";
                asset.material.name = asset.name + " Material";
                return asset;
            }
            catch
            {
                DestroyFontObjects(asset);
                throw;
            }
        }

        // A new font asset file; the atlas texture and material live inside it.
        private static void CreateFont(TMP_FontAsset asset, string path)
        {
            var folder = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.CreateFolder(Path.GetDirectoryName(folder)?.Replace('\\', '/'), Path.GetFileName(folder));
            }

            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
        }

        // Moves the candidate's content into the existing font asset, which keeps its file, GUID and main object (so
        // every reference to it stays valid): its atlas and material become sub-assets first, then the font data is
        // copied over, and only then are the old atlas and material removed. A failure before the copy removes the new
        // sub-assets again, so the old font stays as it was.
        private static void SwapNumberFont(TMP_FontAsset existing, TMP_FontAsset candidate)
        {
            var oldAtlases = existing.atlasTextures != null ? (Texture2D[])existing.atlasTextures.Clone() : new Texture2D[0];
            var oldMaterial = existing.material;
            var newAtlas = candidate.atlasTextures[0];
            var newMaterial = candidate.material;
            AssetDatabase.AddObjectToAsset(newAtlas, existing);
            AssetDatabase.AddObjectToAsset(newMaterial, existing);
            try
            {
                var name = existing.name;
                EditorUtility.CopySerialized(candidate, existing);
                existing.name = name;
            }
            catch
            {
                AssetDatabase.RemoveObjectFromAsset(newAtlas);
                AssetDatabase.RemoveObjectFromAsset(newMaterial);
                DestroyFontObjects(candidate);
                throw;
            }

            foreach (var oldAtlas in oldAtlases)
            {
                if (oldAtlas != null && oldAtlas != newAtlas)
                {
                    AssetDatabase.RemoveObjectFromAsset(oldAtlas);
                    UnityEngine.Object.DestroyImmediate(oldAtlas, true);
                }
            }

            if (oldMaterial != null && oldMaterial != newMaterial)
            {
                AssetDatabase.RemoveObjectFromAsset(oldMaterial);
                UnityEngine.Object.DestroyImmediate(oldMaterial, true);
            }

            existing.ReadFontAssetDefinition();
            EditorUtility.SetDirty(existing);
            AssetDatabase.SaveAssets();

            // The candidate's atlas and material now belong to the existing asset; only its main object goes.
            UnityEngine.Object.DestroyImmediate(candidate);
        }

        // Destroys a font asset that never became an asset file, with its atlas texture and material.
        private static void DestroyFontObjects(TMP_FontAsset asset)
        {
            if (asset == null)
            {
                return;
            }

            if (asset.material != null)
            {
                UnityEngine.Object.DestroyImmediate(asset.material);
            }

            if (asset.atlasTextures != null)
            {
                foreach (var atlas in asset.atlasTextures)
                {
                    if (atlas != null)
                    {
                        UnityEngine.Object.DestroyImmediate(atlas);
                    }
                }
            }

            UnityEngine.Object.DestroyImmediate(asset);
        }

        private static void ReportFontFailure(FontSpec spec, string what, Exception exception, bool hasOldFont)
        {
            var kept = hasOldFont ? "The old font stays in place." : $"There is no {spec.Label} yet.";
            Debug.LogError($"{CommandName}: the {spec.Label} {what}: {exception.Message} {kept}");
            EditorUtility.DisplayDialog(CommandName, $"The {spec.Label} {what}:\n{exception.Message}\n\n{kept}", "OK");
        }

        // Space to tilde, every character a menu string can use.
        private static string PrintableAscii()
        {
            var characters = new char[LastPrintable - FirstPrintable + 1];
            for (var i = 0; i < characters.Length; i++)
            {
                characters[i] = (char)(FirstPrintable + i);
            }

            return new string(characters);
        }

        // One static TMP font built from the Fredoka source: where it goes, what it must hold and its atlas settings.
        private sealed class FontSpec
        {
            public FontSpec(string label, string path, string characters, string optionalCharacters, int samplingSize, int padding, int atlasSize)
            {
                Label = label;
                Path = path;
                Characters = characters;
                OptionalCharacters = optionalCharacters;
                SamplingSize = samplingSize;
                Padding = padding;
                AtlasSize = atlasSize;
            }

            public string Label { get; }

            public string Path { get; }

            public string Characters { get; }

            public string OptionalCharacters { get; }

            public int SamplingSize { get; }

            public int Padding { get; }

            public int AtlasSize { get; }
        }

        // The one material every tinted sprite and the Snake body use: LoopBlast/Tinted Sprite. Created once and
        // compared on every run; returns null (after a dialog) when the shader is missing.
        private static Material EnsureTintedMaterial(List<string> changes)
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(TintedShaderPath);
            if (shader == null)
            {
                EditorUtility.DisplayDialog(CommandName, $"Shader not found: {TintedShaderPath}. The sprites were built; the asset was not.", "OK");
                return null;
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(TintedMaterialPath);
            if (material == null)
            {
                material = new Material(shader) { name = Path.GetFileNameWithoutExtension(TintedMaterialPath) };
                AssetDatabase.CreateAsset(material, TintedMaterialPath);
                changes.Add($"created {TintedMaterialPath}");
                return material;
            }

            if (material.shader != shader)
            {
                material.shader = shader;
                EditorUtility.SetDirty(material);
                changes.Add($"{TintedMaterialPath}: shader set to {shader.name}");
            }

            return material;
        }

        private static void EnsureAsset(
            IReadOnlyList<ProcessedImage> images, RecipeMeasurements measurements, TMP_FontAsset numberFont, TMP_FontAsset uiFont,
            Material tintedMaterial, List<string> changes)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameplaySprites>(AssetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<GameplaySprites>();
                AssetDatabase.CreateAsset(asset, AssetPath);
                changes.Add($"created {AssetPath}");
            }

            var serialized = new SerializedObject(asset);
            foreach (var image in images)
            {
                if (!Fields.TryGetValue(image.FileName, out var field))
                {
                    throw new InvalidOperationException($"No GameplaySprites field for {image.FileName}.");
                }

                var path = OutputPath(image);
                UnityEngine.Object value = image.Kind == ProcessedKind.AtlasSprite
                    ? AssetDatabase.LoadAssetAtPath<Sprite>(path)
                    : (UnityEngine.Object)AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (value == null)
                {
                    throw new InvalidOperationException($"{path} did not import as a {(image.Kind == ProcessedKind.AtlasSprite ? "sprite" : "texture")}.");
                }

                var property = RequireProperty(serialized, field);
                if (property.objectReferenceValue != value)
                {
                    property.objectReferenceValue = value;
                    changes.Add($"GameplaySprites.{field} set to {path}");
                }
            }

            var hole = new Vector2((float)measurements.PipeHoleCenter.X, (float)measurements.PipeHoleCenter.Y);
            SetVector(serialized, "pipeHoleCenter", hole, changes);
            SetVector(serialized, "snakeNestHoleCenter", ToVector(measurements.SnakeNestHoleCenter), changes);
            SetVector(serialized, "doorHousingSlotCenter", ToVector(measurements.DoorHousingSlotCenter), changes);

            var materialProperty = RequireProperty(serialized, "tintedMaterial");
            if (materialProperty.objectReferenceValue != tintedMaterial)
            {
                materialProperty.objectReferenceValue = tintedMaterial;
                changes.Add($"GameplaySprites.tintedMaterial set to {TintedMaterialPath}");
            }
            SetFloat(serialized, "snakeHeadBackFraction", (float)measurements.SnakeHeadBackFraction, changes);
            SetFloat(serialized, "botBodyWidthFraction", (float)measurements.BotBodyWidthFraction, changes);

            var fontProperty = RequireProperty(serialized, "numberFont");
            if (fontProperty.objectReferenceValue != numberFont)
            {
                fontProperty.objectReferenceValue = numberFont;
                changes.Add($"GameplaySprites.numberFont set to {NumberFontPath}");
            }

            var uiFontProperty = RequireProperty(serialized, "uiFont");
            if (uiFontProperty.objectReferenceValue != uiFont)
            {
                uiFontProperty.objectReferenceValue = uiFont;
                changes.Add($"GameplaySprites.uiFont set to {UiFontPath}");
            }

            if (serialized.hasModifiedProperties)
            {
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssets();
            }
        }

        private static Vector2 ToVector((double X, double Y) value) => new Vector2((float)value.X, (float)value.Y);

        private static void SetVector(SerializedObject serialized, string field, Vector2 value, List<string> changes)
        {
            var property = RequireProperty(serialized, field);
            if (property.vector2Value != value)
            {
                property.vector2Value = value;
                changes.Add($"GameplaySprites.{field} set to {value}");
            }
        }

        private static void SetFloat(SerializedObject serialized, string field, float value, List<string> changes)
        {
            var property = RequireProperty(serialized, field);
            if (!property.floatValue.Equals(value))
            {
                property.floatValue = value;
                changes.Add($"GameplaySprites.{field} set to {value}");
            }
        }

        private static SerializedProperty RequireProperty(SerializedObject serialized, string field) =>
            serialized.FindProperty(field) ?? throw new InvalidOperationException($"GameplaySprites has no serialized field '{field}'.");
    }
}
