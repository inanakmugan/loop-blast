using LoopBlast.Core;
using TMPro;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The one look and sizing rule of every element count (Module 28): Hard
    /// Pixel, Ice, Plank, Pipe and Door housing. It holds the shared outlined
    /// number material, built once from EffectsConfig and owned by
    /// <see cref="SpriteLibrary"/>, and the count fit as a
    /// <see cref="CountFitRule"/> built from EffectsConfig and the number font's
    /// metrics, read once, so sizing a count is arithmetic and allocates
    /// nothing. The Level Editor builds the same rule through <see cref="RuleFor"/>.
    /// </summary>
    public sealed class CountStyle
    {
        // TMP draws a non-UI TextMeshPro at fontSize / pointSize x faceInfo.scale x 0.1 world units per font unit
        // (TMP_Text.GenerateTextMesh, orthographicMultiplier 0.1 when not orthographic).
        private const float WorldUnitsPerFontPoint = 0.1f;
        private const string Digits = "0123456789";

        // Used when the font has no digit glyphs, so a broken font still gives a usable rule.
        private const float FallbackDigitAdvance = 0.6f;

        /// <summary>Builds the style from <paramref name="font"/>'s metrics and <paramref name="material"/>, sized by <paramref name="config"/>.</summary>
        public CountStyle(TMP_FontAsset font, Material material, EffectsConfig config)
        {
            if (config == null)
            {
                throw new System.ArgumentNullException(nameof(config));
            }

            Material = material;
            var face = font.faceInfo;
            DigitHeightPerFontSize = face.capLine * face.scale / face.pointSize * WorldUnitsPerFontPoint;
            Rule = RuleFor(font, config);
        }

        /// <summary>The shared outlined material every count uses.</summary>
        public Material Material { get; }

        /// <summary>World height of a digit per unit of TMP font size, at scale 1.</summary>
        public float DigitHeightPerFontSize { get; }

        /// <summary>The count fit the views size counts with.</summary>
        public CountFitRule Rule { get; }

        /// <summary>The widest digit's advance as a multiple of the digit height.</summary>
        public float DigitAdvancePerHeight => Rule.DigitAdvancePerHeight;

        /// <summary>
        /// The count fit and Door sizes for <paramref name="font"/> and <paramref name="config"/> on the game's
        /// Board (<see cref="Layout.BoardInnerSize"/>, Hard Pixels and Pipes inset by 1 - <see cref="Layout.CubeFillFraction"/>):
        /// the game and the Level Editor's warnings share it.
        /// </summary>
        public static CountFitRule RuleFor(TMP_FontAsset font, EffectsConfig config) =>
            new CountFitRule(
                config.CountBoxWidthFraction, config.CountBoxHeightFraction,
                config.HardPixelCountWidthFraction, config.HardPixelCountHeightFraction,
                config.CountMinWorldHeight, config.HardPixelCountWarnMinWorldHeight,
                WidestDigitAdvance(font), DigitInkHeight(font), OutlineReach(font, config.CountOutlineWidth),
                Layout.BoardInnerSize, 1f - Layout.CubeFillFraction,
                config.DoorBarCellFraction, config.DoorBarMinWorldThickness, config.DoorHousingBarScale,
                config.DoorHousingCountFraction, config.CountMaxElementCells);

        /// <summary>
        /// The digits' drawn height in <paramref name="font"/>, from the highest top to the lowest bottom of any
        /// digit (round digits overshoot the cap line and the baseline), as a multiple of the digit height.
        /// </summary>
        public static float DigitInkHeight(TMP_FontAsset font)
        {
            var face = font.faceInfo;
            var top = float.MinValue;
            var bottom = float.MaxValue;
            var table = font.characterLookupTable;
            for (var i = 0; i < Digits.Length; i++)
            {
                if (table.TryGetValue(Digits[i], out var character) && character.glyph != null)
                {
                    var metrics = character.glyph.metrics;
                    top = Mathf.Max(top, metrics.horizontalBearingY);
                    bottom = Mathf.Min(bottom, metrics.horizontalBearingY - metrics.height);
                }
            }

            return face.capLine > 0f && top > bottom ? Mathf.Max(1f, (top - bottom) / face.capLine) : 1f;
        }

        /// <summary>
        /// How far a count outline of <paramref name="outlineWidth"/> reaches past the digits on each side, as a
        /// multiple of the digit height, from <paramref name="font"/>'s material (<see cref="ElementMarks.OutlineReach"/>).
        /// </summary>
        public static float OutlineReach(TMP_FontAsset font, float outlineWidth)
        {
            var material = font.material;
            var capLine = font.faceInfo.capLine;
            if (material == null || capLine <= 0f || !material.HasProperty(ShaderUtilities.ID_GradientScale))
            {
                return 0f;
            }

            var weight = Mathf.Max(Get(material, ShaderUtilities.ID_WeightNormal), Get(material, ShaderUtilities.ID_WeightBold)) / 4f;
            var otherDilation = weight + Get(material, ShaderUtilities.ID_FaceDilate) + Get(material, ShaderUtilities.ID_OutlineSoftness);
            return ElementMarks.OutlineReach(outlineWidth, material.GetFloat(ShaderUtilities.ID_GradientScale), otherDilation) / capLine;
        }

        private static float Get(Material material, int id) => material.HasProperty(id) ? material.GetFloat(id) : 0f;

        /// <summary>The widest digit's advance in <paramref name="font"/> as a multiple of its digit height.</summary>
        public static float WidestDigitAdvance(TMP_FontAsset font)
        {
            var face = font.faceInfo;
            var widest = 0f;
            var table = font.characterLookupTable;
            for (var i = 0; i < Digits.Length; i++)
            {
                if (table.TryGetValue(Digits[i], out var character) && character.glyph != null)
                {
                    widest = Mathf.Max(widest, character.glyph.metrics.horizontalAdvance);
                }
            }

            return face.capLine > 0f && widest > 0f ? widest / face.capLine : FallbackDigitAdvance;
        }

        /// <summary>
        /// Sizes <paramref name="label"/>, which sits under a root scaled to one Cell of
        /// <paramref name="cellSize"/>, for a count of <paramref name="digits"/> digits on a
        /// <paramref name="type"/> of <paramref name="widthCells"/> x <paramref name="heightCells"/> Cells
        /// (that type's count box, never below the floor), and gives it the shared material.
        /// </summary>
        public void Fit(TextMeshPro label, ElementType type, int widthCells, int heightCells, int digits, float cellSize) =>
            FitHeight(label, Rule.Height(type, widthCells, heightCells, digits, cellSize), cellSize);

        /// <summary>
        /// Sizes <paramref name="label"/>, under a root scaled by <paramref name="rootScale"/>, to digits
        /// <paramref name="worldHeight"/> world units tall, and gives it the shared material.
        /// </summary>
        public void FitHeight(TextMeshPro label, float worldHeight, float rootScale)
        {
            if (label.fontSharedMaterial != Material)
            {
                label.fontSharedMaterial = Material;
            }

            var fontSize = worldHeight / DigitHeightPerFontSize / rootScale;
            if (!Mathf.Approximately(label.fontSize, fontSize))
            {
                label.fontSize = fontSize;
            }
        }
    }
}
