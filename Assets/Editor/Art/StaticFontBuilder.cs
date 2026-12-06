using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace LoopBlast.EditorTools.Art
{
    /// <summary>One static TMP font: its source file, where the asset goes, what it must hold and its atlas settings.</summary>
    internal sealed class StaticFontSpec
    {
        private const char FirstPrintable = ' ';
        private const char LastPrintable = '~';

        /// <summary>Creates the spec; <paramref name="optionalCharacters"/> the source lacks are left to TMP's fallback font.</summary>
        public StaticFontSpec(string label, string sourcePath, string path, string characters, string optionalCharacters, int samplingSize,
            int padding, int atlasSize)
        {
            Label = label;
            SourcePath = sourcePath;
            Path = path;
            Characters = characters;
            OptionalCharacters = optionalCharacters;
            SamplingSize = samplingSize;
            Padding = padding;
            AtlasSize = atlasSize;
        }

        /// <summary>How messages name the font.</summary>
        public string Label { get; }

        /// <summary>The owner's font file; never written.</summary>
        public string SourcePath { get; }

        /// <summary>The TMP font asset.</summary>
        public string Path { get; }

        /// <summary>Every character the font must hold.</summary>
        public string Characters { get; }

        /// <summary>Characters added only when the source has them.</summary>
        public string OptionalCharacters { get; }

        /// <summary>Sampling point size.</summary>
        public int SamplingSize { get; }

        /// <summary>Pixels around each glyph for the distance field.</summary>
        public int Padding { get; }

        /// <summary>Side of the one atlas texture.</summary>
        public int AtlasSize { get; }

        /// <summary>Space to tilde, every character a menu string can use.</summary>
        public static string PrintableAscii() => Range(FirstPrintable, LastPrintable, string.Empty);

        /// <summary>
        /// Every character from <paramref name="first"/> to <paramref name="last"/>, both included, except those in
        /// <paramref name="skipped"/> (Module 47: the Latin blocks of player names, less what a source font lacks).
        /// </summary>
        public static string Range(char first, char last, string skipped)
        {
            var characters = new System.Text.StringBuilder(last - first + 1);
            for (var c = first; c <= last; c++)
            {
                if (skipped.IndexOf(c) < 0)
                {
                    characters.Append(c);
                }

                if (c == char.MaxValue)
                {
                    break;
                }
            }

            return characters.ToString();
        }
    }

    /// <summary>
    /// The Latin characters of player names (Module 47, D82): what each source font holds of Latin-1 Supplement and
    /// Latin Extended-A, as read from the fonts' character maps. Module 47 follow-up: Loop Blast Display (Lilita One
    /// patched) and Fredoka Bold carry the five Turkish letters they lacked (İ, Ş, ş, Ğ, ğ, made from their own glyphs by
    /// Tools/Fonts/patch_turkish.py), so every Turkish name draws in the game's own faces and no fallback font is used.
    /// Explicit lists, so a font build asks only for characters its source has and a second run changes nothing; every one
    /// is required. Second follow-up: only letters. The Latin-1 symbols and punctuation (U+00A0 to U+00BF, and the
    /// multiplication and division signs) are not built: the name rules keep only letters, digits and spaces, and no UI
    /// string, data file or the Credits text uses them, while at 1024 they left no room in the display font's atlas.
    /// </summary>
    public static class NameCharacters
    {
        /// <summary>The first Latin-1 Supplement letter (U+00C0, À).</summary>
        public const char LatinLettersFirst = 'À';

        /// <summary>The last Latin-1 Supplement letter (U+00FF, ÿ).</summary>
        public const char LatinLettersLast = 'ÿ';

        /// <summary>The two signs among the Latin-1 letters, not letters: the multiplication sign (U+00D7) and the division sign (U+00F7).</summary>
        public const string LatinLetterGapSigns = "×÷";

        /// <summary>The Extended-A letters both sources held before the patch: ı Ł ł Œ œ Š š Ÿ Ž ž.</summary>
        public const string SourceExtendedA = "ıŁłŒœŠšŸŽž";

        /// <summary>The five Turkish letters the patch added to both sources: İ Ş ş Ğ ğ.</summary>
        public const string TurkishPatch = "İŞşĞğ";

        /// <summary>
        /// The Turkish alphabet, upper and lower case (29 letters each, with the dotted and dotless i), and the
        /// circumflex vowels â î û of Turkish spelling: every letter the name rules keep from a Turkish name.
        /// </summary>
        public const string TurkishAlphabet =
            "ABCÇDEFGĞHIİJKLMNOÖPRSŞTUÜVYZ" + "abcçdefgğhıijklmnoöprsştuüvyz"
            + "ÂâÎîÛû";

        /// <summary>The display font's name characters: the Latin-1 letters, its ten Extended-A letters and the Turkish patch.</summary>
        public static string DisplayFont() => Letters();

        /// <summary>The UI (cream text) font's name characters: the same letters (both sources hold exactly these).</summary>
        public static string UiFont() => Letters();

        // U+00C0 to U+00FF less the two signs, then the Extended-A letters and the Turkish patch: 62 + 10 + 5 = 77.
        private static string Letters() => StaticFontSpec.Range(LatinLettersFirst, LatinLettersLast, LatinLetterGapSigns) + SourceExtendedA + TurkishPatch;
    }

    /// <summary>
    /// Builds static TMP font assets (Modules 21, 30 and 40), so WebGL never generates glyphs at runtime. L5 (Module
    /// 30): a new font is built in memory first and swapped into the existing asset file only once it is complete, so
    /// the asset keeps its GUID and a failure leaves the old font in place.
    /// </summary>
    internal static class StaticFontBuilder
    {
        /// <summary>
        /// The font of <paramref name="spec"/>: rebuilt when it is missing, was made from another source file or with
        /// other settings, or lacks a character, or always with <paramref name="isForced"/>. After a failure
        /// <paramref name="error"/> says why and the old font (null when there is none) is returned.
        /// </summary>
        public static TMP_FontAsset Ensure(StaticFontSpec spec, string commandName, List<string> changes, bool isForced, out string error)
        {
            error = null;
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(spec.Path);
            var font = AssetDatabase.LoadAssetAtPath<Font>(spec.SourcePath);
            if (font == null)
            {
                error = $"Font not found: {spec.SourcePath}. The {spec.Label} was not built.";
                return null;
            }

            var sourceGuid = AssetDatabase.AssetPathToGUID(spec.SourcePath);
            if (!isForced && existing != null && IsUpToDate(existing, sourceGuid, spec))
            {
                return existing;
            }

            TMP_FontAsset candidate;
            try
            {
                candidate = Build(font, sourceGuid, spec, commandName);
            }
            catch (Exception exception)
            {
                error = Failure(spec, "could not be built", exception, existing != null);
                return existing;
            }

            if (existing == null)
            {
                Create(candidate, spec.Path);
                changes.Add($"created {spec.Path} from {spec.SourcePath}");
                return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(spec.Path);
            }

            var guid = AssetDatabase.AssetPathToGUID(spec.Path);
            try
            {
                Swap(existing, candidate);
            }
            catch (Exception exception)
            {
                error = Failure(spec, "could not be swapped in", exception, true);
                return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(spec.Path);
            }

            var rebuilt = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(spec.Path);
            if (rebuilt == null || AssetDatabase.AssetPathToGUID(spec.Path) != guid || !rebuilt.HasCharacters(spec.Characters))
            {
                error = $"After rebuilding, {spec.Path} is missing characters or changed its GUID.";
                return rebuilt;
            }

            changes.Add($"rebuilt {spec.Path} from {spec.SourcePath} in place (GUID {guid} kept)");
            return rebuilt;
        }

        /// <summary>
        /// Empties <paramref name="font"/>'s fallback list (Module 47 follow-up: our fonts carry every name character
        /// themselves; this also drops the LiberationSans name fallback an earlier build attached). Writes only when the
        /// list is not already empty.
        /// </summary>
        public static void EnsureNoFallbacks(TMP_FontAsset font, List<string> changes)
        {
            var table = font.fallbackFontAssetTable;
            if (table == null || table.Count == 0)
            {
                return;
            }

            font.fallbackFontAssetTable = new List<TMP_FontAsset>();
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssetIfDirty(font);
            changes.Add($"{AssetDatabase.GetAssetPath(font)}: fallback list emptied");
        }

        private static bool IsUpToDate(TMP_FontAsset existing, string sourceGuid, StaticFontSpec spec) =>
            existing.creationSettings.sourceFontFileGUID == sourceGuid
            && Mathf.RoundToInt(existing.faceInfo.pointSize) == spec.SamplingSize
            && existing.atlasPadding == spec.Padding
            && existing.atlasWidth == spec.AtlasSize
            && existing.atlasHeight == spec.AtlasSize
            && existing.HasCharacters(spec.Characters);

        // A complete static font in memory, not yet an asset; destroyed again when any step fails.
        private static TMP_FontAsset Build(Font font, string sourceGuid, StaticFontSpec spec, string commandName)
        {
            var asset = TMP_FontAsset.CreateFontAsset(
                font, spec.SamplingSize, spec.Padding, GlyphRenderMode.SDFAA, spec.AtlasSize, spec.AtlasSize,
                AtlasPopulationMode.Dynamic, false);
            if (asset == null)
            {
                throw new InvalidOperationException($"TMP could not create a font asset from {spec.SourcePath}.");
            }

            try
            {
                if (!asset.TryAddCharacters(spec.Characters, out var missing) || !string.IsNullOrEmpty(missing))
                {
                    throw new InvalidOperationException($"{spec.SourcePath} could not supply every {spec.Label} character (missing '{missing}').");
                }

                if (spec.OptionalCharacters.Length > 0 && !asset.TryAddCharacters(spec.OptionalCharacters, out var optionalMissing))
                {
                    Debug.Log($"{commandName}: {spec.SourcePath} has no '{optionalMissing}'; the {spec.Label} takes it from TMP's default font.");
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
                DestroyObjects(asset);
                throw;
            }
        }

        // A new font asset file; the atlas texture and material live inside it.
        private static void Create(TMP_FontAsset asset, string path)
        {
            UiSpriteImport.EnsureFolder(UiSpriteImport.ParentFolder(path), new List<string>());
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
        }

        // Moves the candidate's content into the existing font asset, which keeps its file, GUID and main object (so
        // every reference to it stays valid): its atlas and material become sub-assets first, then the font data is
        // copied over, and only then is everything else in the file removed. A failure up to the copy restores the old
        // data and removes the new sub-assets again, so the old font stays as it was.
        private static void Swap(TMP_FontAsset existing, TMP_FontAsset candidate)
        {
            var backup = EditorJsonUtility.ToJson(existing);
            var newAtlas = candidate.atlasTextures[0];
            var newMaterial = candidate.material;
            try
            {
                AssetDatabase.AddObjectToAsset(newAtlas, existing);
                AssetDatabase.AddObjectToAsset(newMaterial, existing);
                var name = existing.name;
                EditorUtility.CopySerialized(candidate, existing);
                existing.name = name;
                existing.ReadFontAssetDefinition();
            }
            catch
            {
                EditorJsonUtility.FromJsonOverwrite(backup, existing);
                existing.ReadFontAssetDefinition();
                RemoveIfSaved(newAtlas);
                RemoveIfSaved(newMaterial);
                DestroyObjects(candidate);
                throw;
            }

            // From here the existing asset is the complete new font.
            DestroyKeepingParts(candidate);
            try
            {
                RemoveOtherParts(existing, newAtlas, newMaterial);
            }
            finally
            {
                EditorUtility.SetDirty(existing);
                AssetDatabase.SaveAssets();
            }
        }

        // TMP_FontAsset.OnDestroy destroys the atlas textures and material the object still references. After a swap
        // those belong to the saved asset, so the references are dropped before the object goes.
        private static void DestroyKeepingParts(TMP_FontAsset candidate)
        {
            candidate.atlasTextures = new Texture2D[0];
            candidate.material = null;
            UnityEngine.Object.DestroyImmediate(candidate);
        }

        // Removes every texture and material of the font's file but the two it now uses: the old ones, and any orphan.
        private static void RemoveOtherParts(TMP_FontAsset font, Texture2D atlas, Material material)
        {
            foreach (var part in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(font)))
            {
                if ((part is Texture2D || part is Material) && part != atlas && part != material)
                {
                    AssetDatabase.RemoveObjectFromAsset(part);
                    UnityEngine.Object.DestroyImmediate(part, true);
                }
            }
        }

        private static void RemoveIfSaved(UnityEngine.Object part)
        {
            if (AssetDatabase.Contains(part))
            {
                AssetDatabase.RemoveObjectFromAsset(part);
            }
        }

        // Destroys a font asset that never became an asset file, with its atlas texture and material.
        private static void DestroyObjects(TMP_FontAsset asset)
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

        private static string Failure(StaticFontSpec spec, string what, Exception exception, bool hasOldFont)
        {
            var kept = hasOldFont ? "The old font stays in place." : $"There is no {spec.Label} yet.";
            return $"The {spec.Label} {what}: {exception.Message} {kept}";
        }
    }
}
