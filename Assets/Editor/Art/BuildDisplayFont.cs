using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LoopBlast.Runtime;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LoopBlast.EditorTools.Art
{
    /// <summary>
    /// Loop Blast > Art > Build Display Font (Module 40, D74): the static TMP font asset of Lilita One (printable
    /// ASCII) and its outlined, shadowed material, then both into the <see cref="UiKitSet"/> asset. The material is an
    /// asset rather than made at runtime because TMP's shader compiles the outline and underlay as shader features: a
    /// build keeps only the combinations its materials use. Font, material and references are compared first, so a
    /// second run changes nothing. Module 47 (D82): the font also holds the Latin-1 Supplement and Latin Extended-A
    /// letters of player names (<see cref="NameCharacters.DisplayFont"/>). Module 47 follow-up: it is built from Loop
    /// Blast Display, Lilita One with the Turkish letters added, so every Turkish name draws in it, and its fallback list
    /// is kept empty.
    /// </summary>
    public static class BuildDisplayFont
    {
        /// <summary>
        /// The font file; never written. Module 47 follow-up: Loop Blast Display, Lilita One with the Turkish letters added
        /// (renamed because "Lilita" is a Reserved Font Name under the SIL OFL 1.1).
        /// </summary>
        public const string SourcePath = "Assets/Fonts/LoopBlastDisplay-Regular.ttf";

        /// <summary>The static TMP font asset (its name and GUID kept from the Lilita One build, so no reference changes).</summary>
        public const string FontPath = "Assets/Art/Fonts/LilitaOne SDF.asset";

        /// <summary>The outlined, shadowed material.</summary>
        public const string MaterialPath = "Assets/Art/Fonts/LilitaOne Display.mat";

        private const string CommandName = "Build Display Font";
        private const string FontLabel = "display font";
        private const float ValueTolerance = 1e-4f;

        [MenuItem("Loop Blast/Art/Build Display Font")]
        private static void RunFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(CommandName, "Exit Play mode first.", "OK");
                return;
            }

            var config = DisplayFontConfigDefaults.LoadOrCreate(out var isCreated);
            if (config == null)
            {
                EditorUtility.DisplayDialog(CommandName, $"{DisplayFontConfig.AssetPath} could not be created. Nothing was changed.", "OK");
                return;
            }

            if (isCreated)
            {
                Debug.Log($"{CommandName}: created {DisplayFontConfig.AssetPath} with the defaults.");
            }

            UiSpriteImport.Report(CommandName, Run(SourcePath, FontPath, MaterialPath, ImportUiKit.KitSetPath, config));
        }

        /// <summary>
        /// Builds the font from <paramref name="sourcePath"/> at <paramref name="fontPath"/>, its material at
        /// <paramref name="materialPath"/>, and assigns both to the kit set at <paramref name="kitSetPath"/> (created
        /// when missing). Compares before every write; the font keeps its GUID when it is rebuilt.
        /// </summary>
        public static UiImportResult Run(string sourcePath, string fontPath, string materialPath, string kitSetPath, DisplayFontConfig config)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            var configErrors = config.Validate();
            if (configErrors.Count > 0)
            {
                return UiImportResult.Failure(configErrors.Select(error => $"{DisplayFontConfig.AssetPath}: {error}").ToArray());
            }

            var changes = new List<string>();
            // Module 47: the Latin letters of player names, the Turkish ones included; no fallback font.
            var spec = new StaticFontSpec(FontLabel, sourcePath, fontPath, StaticFontSpec.PrintableAscii() + NameCharacters.DisplayFont(), string.Empty,
                config.SamplingSize, config.Padding, config.AtlasSize);
            var font = StaticFontBuilder.Ensure(spec, CommandName, changes, false, out var fontError);
            if (fontError != null || font == null)
            {
                return new UiImportResult(changes, new[] { fontError ?? $"{fontPath} could not be built." });
            }

            StaticFontBuilder.EnsureNoFallbacks(font, changes);

            var material = EnsureMaterial(font, materialPath, config, changes);
            UiSpriteImport.EnsureReferences<UiKitSet>(kitSetPath, new Dictionary<string, UnityEngine.Object>
            {
                { "displayFont", font },
                { "displayMaterial", material }
            }, changes);
            UiSpriteImport.Finish(changes);
            return new UiImportResult(changes, null);
        }

        // The material asset, made equal to one built fresh from the font's own material and the config.
        private static Material EnsureMaterial(TMP_FontAsset font, string path, DisplayFontConfig config, List<string> changes)
        {
            var wanted = Wanted(font, Path.GetFileNameWithoutExtension(path), config);
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing == null)
            {
                UiSpriteImport.EnsureFolder(UiSpriteImport.ParentFolder(path), changes);
                AssetDatabase.CreateAsset(wanted, path);
                changes.Add($"created {path}");
                return AssetDatabase.LoadAssetAtPath<Material>(path);
            }

            try
            {
                var differing = Differences(existing, wanted);
                if (differing.Count > 0)
                {
                    existing.shader = wanted.shader;
                    existing.CopyPropertiesFromMaterial(wanted);
                    EditorUtility.SetDirty(existing);
                    AssetDatabase.SaveAssetIfDirty(existing);
                    changes.Add($"{path}: set {string.Join(", ", differing)}");
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(wanted);
            }

            return existing;
        }

        private static Material Wanted(TMP_FontAsset font, string name, DisplayFontConfig config)
        {
            var material = new Material(font.material) { name = name };
            material.EnableKeyword(ShaderUtilities.Keyword_Outline);
            material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            material.SetFloat(ShaderUtilities.ID_FaceDilate, config.FaceDilate);
            material.SetFloat(ShaderUtilities.ID_OutlineWidth, config.OutlineWidth);
            material.SetColor(ShaderUtilities.ID_OutlineColor, config.OutlineColor);
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, config.ShadowOffset.x);
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, config.ShadowOffset.y);
            material.SetFloat(ShaderUtilities.ID_UnderlayDilate, config.ShadowDilate);
            material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, config.ShadowSoftness);
            material.SetColor(ShaderUtilities.ID_UnderlayColor, config.ShadowColor);

            // The scale ratios TMP derives from the values above; it would write the same ones itself when a text draws.
            ShaderUtilities.UpdateShaderRatios(material);
            return material;
        }

        // Names of everything that differs: the shader, the keywords and every shader property.
        private static List<string> Differences(Material current, Material wanted)
        {
            var differing = new List<string>();
            if (current.shader != wanted.shader)
            {
                differing.Add("shader");
                return differing;
            }

            if (!new HashSet<string>(current.shaderKeywords).SetEquals(wanted.shaderKeywords))
            {
                differing.Add("keywords");
            }

            var shader = wanted.shader;
            for (var i = 0; i < shader.GetPropertyCount(); i++)
            {
                var id = shader.GetPropertyNameId(i);
                if (!IsSame(current, wanted, id, shader.GetPropertyType(i)))
                {
                    differing.Add(shader.GetPropertyName(i));
                }
            }

            return differing;
        }

        private static bool IsSame(Material current, Material wanted, int id, ShaderPropertyType type)
        {
            switch (type)
            {
                case ShaderPropertyType.Color:
                    return IsNear(current.GetColor(id), wanted.GetColor(id));
                case ShaderPropertyType.Vector:
                    return IsNear(current.GetVector(id), wanted.GetVector(id));
                case ShaderPropertyType.Texture:
                    return current.GetTexture(id) == wanted.GetTexture(id);
                case ShaderPropertyType.Int:
                    return current.GetInteger(id) == wanted.GetInteger(id);
                default:
                    return Mathf.Abs(current.GetFloat(id) - wanted.GetFloat(id)) <= ValueTolerance;
            }
        }

        private static bool IsNear(Vector4 a, Vector4 b)
        {
            for (var i = 0; i < 4; i++)
            {
                if (Mathf.Abs(a[i] - b[i]) > ValueTolerance)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
