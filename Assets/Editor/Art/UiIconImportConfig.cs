using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.EditorTools.Art
{
    /// <summary>
    /// The settings of Loop Blast > Art > Import UI Icons (Module 39, D73) as an Editor-only asset, outside Resources
    /// so it never ships. The field initialisers are the defaults that Loop Blast > Config > Apply UI Icon Import
    /// Defaults restores; the import command creates the asset with them when it is missing. The icon PNGs are
    /// imported uncompressed (no detail lost before packing) and the icon atlas carries the compression, as for the
    /// gameplay sprites; pixels per unit is the icon's side, so an icon is one world unit across.
    /// </summary>
    public sealed class UiIconImportConfig : ScriptableObject
    {
        /// <summary>Where the asset lives.</summary>
        public const string AssetPath = "Assets/Editor/Art/UiIconImportConfig.asset";

        /// <summary>Smallest allowed icon and atlas side.</summary>
        public const int MinTextureSize = 32;

        /// <summary>Largest allowed icon and atlas side.</summary>
        public const int MaxTextureSize = 4096;

        /// <summary>Largest alpha value.</summary>
        public const int MaxAlpha = 255;

        [SerializeField] private int outputSize = 256;
        [SerializeField] private int alphaThreshold = 8;
        [SerializeField] private FilterMode filterMode = FilterMode.Bilinear;
        [SerializeField] private TextureImporterCompression atlasCompression = TextureImporterCompression.Compressed;
        [SerializeField] private bool atlasCrunchedCompression = false;
        [SerializeField] private int atlasPadding = 4;
        [SerializeField] private int atlasMaxSize = 1024;

        /// <summary>Side of every icon in pixels; also its pixels per unit and importer max size.</summary>
        public int OutputSize => outputSize;

        /// <summary>Source and output pixels with alpha below this become fully transparent (the generator's haze).</summary>
        public int AlphaThreshold => alphaThreshold;

        /// <summary>Filter of the icon textures and the atlas.</summary>
        public FilterMode FilterMode => filterMode;

        /// <summary>The atlas's compression on the default platform (WebGL picks its format from the build's texture subtarget).</summary>
        public TextureImporterCompression AtlasCompression => atlasCompression;

        /// <summary>Whether the atlas uses crunch compression.</summary>
        public bool AtlasCrunchedCompression => atlasCrunchedCompression;

        /// <summary>Pixels between packed icons.</summary>
        public int AtlasPadding => atlasPadding;

        /// <summary>The atlas's max size; nine icons with padding must fit.</summary>
        public int AtlasMaxSize => atlasMaxSize;

        /// <summary>Every invalid value, named; empty when the config is usable.</summary>
        public IReadOnlyList<string> Validate()
        {
            var errors = new List<string>();
            PowerOfTwo(errors, nameof(outputSize), outputSize);
            PowerOfTwo(errors, nameof(atlasMaxSize), atlasMaxSize);
            if (alphaThreshold < 0 || alphaThreshold > MaxAlpha)
            {
                errors.Add($"{nameof(alphaThreshold)} must be within 0..{MaxAlpha} (is {alphaThreshold}).");
            }

            if (atlasPadding < 0)
            {
                errors.Add($"{nameof(atlasPadding)} cannot be negative (is {atlasPadding}).");
            }

            // The icons pack in a square grid; it must fit the atlas.
            var perRow = (int)System.Math.Ceiling(System.Math.Sqrt(UiIconRecipe.FileNames.Count));
            var needed = perRow * (outputSize + 2 * atlasPadding);
            if (needed > atlasMaxSize)
            {
                errors.Add($"{nameof(atlasMaxSize)} {atlasMaxSize} cannot hold {UiIconRecipe.FileNames.Count} icons of {outputSize} px with padding {atlasPadding}.");
            }

            return errors;
        }

        // Shared with UiKitImportConfig.
        internal static void PowerOfTwo(List<string> errors, string name, int value)
        {
            if (value < MinTextureSize || value > MaxTextureSize || (value & (value - 1)) != 0)
            {
                errors.Add($"{name} must be a power of two within {MinTextureSize}..{MaxTextureSize} (is {value}).");
            }
        }
    }
}
