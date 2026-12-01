using System.Collections.Generic;
using UnityEngine;

namespace LoopBlast.EditorTools.Art
{
    /// <summary>
    /// The settings of Loop Blast > Art > Build Display Font (Module 40, D74) as an Editor-only asset: the Lilita One
    /// atlas and the outline and soft shadow of its material. The field initialisers are the defaults that Loop Blast >
    /// Config > Apply Display Font Defaults restores. Outline, dilate, offset and softness are TMP material values,
    /// fractions of the glyph padding.
    /// </summary>
    public sealed class DisplayFontConfig : ScriptableObject
    {
        /// <summary>Where the asset lives.</summary>
        public const string AssetPath = "Assets/Editor/Art/DisplayFontConfig.asset";

        [Header("Font atlas")]
        [SerializeField] private int samplingSize = 72;
        [SerializeField] private int padding = 12;
        [SerializeField] private int atlasSize = 1024;

        [Header("Face and outline")]
        [SerializeField] private float faceDilate = 0.14f;
        [SerializeField] private float outlineWidth = 0.28f;
        [SerializeField] private Color outlineColor = new Color32(0x0B, 0x1B, 0x45, 0xFF);

        [Header("Soft shadow")]
        [SerializeField] private Vector2 shadowOffset = new Vector2(0f, -0.5f);
        [SerializeField] private float shadowDilate = 0.1f;
        [SerializeField] private float shadowSoftness = 0.35f;
        [SerializeField] private Color shadowColor = new Color(0f, 0f, 0f, 0.5f);

        /// <summary>Sampling point size of the glyphs.</summary>
        public int SamplingSize => samplingSize;

        /// <summary>Pixels around each glyph for the distance field; room for the outline and shadow.</summary>
        public int Padding => padding;

        /// <summary>Side of the atlas texture.</summary>
        public int AtlasSize => atlasSize;

        /// <summary>How much the face grows, so the outline does not thin it.</summary>
        public float FaceDilate => faceDilate;

        /// <summary>Outline width.</summary>
        public float OutlineWidth => outlineWidth;

        /// <summary>Outline colour.</summary>
        public Color OutlineColor => outlineColor;

        /// <summary>Shadow offset.</summary>
        public Vector2 ShadowOffset => shadowOffset;

        /// <summary>Shadow growth.</summary>
        public float ShadowDilate => shadowDilate;

        /// <summary>Shadow softness.</summary>
        public float ShadowSoftness => shadowSoftness;

        /// <summary>Shadow colour with its alpha.</summary>
        public Color ShadowColor => shadowColor;

        /// <summary>Every invalid value, named; empty when the config is usable.</summary>
        public IReadOnlyList<string> Validate()
        {
            var errors = new List<string>();
            if (samplingSize < 1)
            {
                errors.Add($"{nameof(samplingSize)} must be above 0 (is {samplingSize}).");
            }

            if (padding < 1)
            {
                errors.Add($"{nameof(padding)} must be above 0 (is {padding}).");
            }

            UiIconImportConfig.PowerOfTwo(errors, nameof(atlasSize), atlasSize);
            Within(errors, nameof(faceDilate), faceDilate, -1f, 1f);
            Within(errors, nameof(outlineWidth), outlineWidth, 0f, 1f);
            Within(errors, nameof(shadowOffset) + ".x", shadowOffset.x, -1f, 1f);
            Within(errors, nameof(shadowOffset) + ".y", shadowOffset.y, -1f, 1f);
            Within(errors, nameof(shadowDilate), shadowDilate, -1f, 1f);
            Within(errors, nameof(shadowSoftness), shadowSoftness, 0f, 1f);
            if (outlineColor.a < 1f)
            {
                errors.Add($"{nameof(outlineColor)} must be opaque (alpha is {outlineColor.a}).");
            }

            return errors;
        }

        private static void Within(List<string> errors, string name, float value, float min, float max)
        {
            if (!(value >= min && value <= max))
            {
                errors.Add($"{name} must be within {min}..{max} (is {value}).");
            }
        }
    }
}
