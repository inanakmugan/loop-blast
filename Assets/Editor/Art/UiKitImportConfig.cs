using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.EditorTools.Art
{
    /// <summary>One kit sprite's output: its longer side and its slice border, in output pixels.</summary>
    [Serializable]
    public sealed class UiKitSpriteEntry
    {
        [SerializeField] private string file;
        [SerializeField] private int longestSide;
        [SerializeField] private int left;
        [SerializeField] private int bottom;
        [SerializeField] private int right;
        [SerializeField] private int top;
        [SerializeField] private bool isBorderCut;

        // For Unity's serializer only.
        private UiKitSpriteEntry()
        {
        }

        /// <summary>
        /// Creates an entry; a border of 0 on every side is a sprite that is not sliced, and with
        /// <paramref name="isBorderCut"/> the border is cut off instead of sliced.
        /// </summary>
        public UiKitSpriteEntry(string file, int longestSide, int left = 0, int bottom = 0, int right = 0, int top = 0, bool isBorderCut = false)
        {
            this.isBorderCut = isBorderCut;
            this.file = file;
            this.longestSide = longestSide;
            this.left = left;
            this.bottom = bottom;
            this.right = right;
            this.top = top;
        }

        /// <summary>The source and output file name.</summary>
        public string File => file;

        /// <summary>The output's longer side in pixels (before the border is cut).</summary>
        public int LongestSide => longestSide;

        /// <summary>Whether the border is cut off the output instead of sliced.</summary>
        public bool IsBorderCut => isBorderCut;

        /// <summary>Sprite.border: left, bottom, right, top; zero when the border is cut.</summary>
        public Vector4 Border => isBorderCut ? Vector4.zero : new Vector4(left, bottom, right, top);

        /// <summary><paramref name="image"/> as it is written: without its border when that is cut.</summary>
        public RgbaImage Finish(RgbaImage image) => isBorderCut ? UiKitRecipe.CutBorder(image, left, bottom, right, top) : image;

        /// <summary>Why the border does not fit an output of this size, or null.</summary>
        public string BorderError(int width, int height) => UiKitRecipe.BorderError(width, height, left, bottom, right, top);
    }

    /// <summary>One tier image (Module 41): the kit sprite it is made from and the colour it takes.</summary>
    [Serializable]
    public sealed class UiKitTierEntry
    {
        [SerializeField] private string file;
        [SerializeField] private string source;
        [SerializeField] private float hue;
        [SerializeField] private float saturationFactor;
        [SerializeField] private float valueFactor;

        // For Unity's serializer only.
        private UiKitTierEntry()
        {
        }

        /// <summary>Creates an entry.</summary>
        public UiKitTierEntry(string file, string source, float hue, float saturationFactor, float valueFactor)
        {
            this.file = file;
            this.source = source;
            this.hue = hue;
            this.saturationFactor = saturationFactor;
            this.valueFactor = valueFactor;
        }

        /// <summary>The output file name.</summary>
        public string File => file;

        /// <summary>The kit sprite it is made from; its size and slice border are that sprite's.</summary>
        public string Source => source;

        /// <summary>The hue its main colour takes, in degrees.</summary>
        public float Hue => hue;

        /// <summary>Factor on the saturation.</summary>
        public float SaturationFactor => saturationFactor;

        /// <summary>Factor on the brightness.</summary>
        public float ValueFactor => valueFactor;
    }

    /// <summary>
    /// The settings of Loop Blast > Art > Import UI Kit (Module 40, D74) as an Editor-only asset, outside Resources so
    /// it never ships. The field initialisers are the defaults that Loop Blast > Config > Apply UI Kit Import Defaults
    /// restores; the import creates the asset with them when it is missing. Borders were measured on the sources: a
    /// horizontal part keeps its round ends (and the wide button's gloss) and stretches only its plain middle; the
    /// path keeps nothing but a short plain middle, which the map repeats along its curve.
    /// </summary>
    public sealed class UiKitImportConfig : ScriptableObject
    {
        /// <summary>Where the asset lives.</summary>
        public const string AssetPath = "Assets/Editor/Art/UiKitImportConfig.asset";

        [SerializeField] private int alphaThreshold = 16;
        [SerializeField] private float pixelsPerUnit = 128f;
        [SerializeField] private FilterMode filterMode = FilterMode.Bilinear;
        [SerializeField] private TextureImporterCompression atlasCompression = TextureImporterCompression.Compressed;
        [SerializeField] private bool atlasCrunchedCompression = false;
        [SerializeField] private int atlasPadding = 4;
        [SerializeField] private int atlasMaxSize = 2048;
        [SerializeField] private TextureImporterCompression backgroundCompression = TextureImporterCompression.Compressed;
        [SerializeField] private int backgroundMaxSize = 2048;
        [SerializeField] private UiKitSpriteEntry[] sprites =
        {
            new UiKitSpriteEntry(UiKitRecipe.Files.NodeCurrent, 256),
            new UiKitSpriteEntry(UiKitRecipe.Files.NodeWon, 256),
            new UiKitSpriteEntry(UiKitRecipe.Files.NodeLocked, 256),
            new UiKitSpriteEntry(UiKitRecipe.Files.NodeHard, 256),
            new UiKitSpriteEntry(UiKitRecipe.Files.NodeVeryHard, 256),
            new UiKitSpriteEntry(UiKitRecipe.Files.Path, 480, 0, 200, 0, 200, true),
            new UiKitSpriteEntry(UiKitRecipe.Files.ButtonPlay, 690, 168, 0, 104, 0),
            new UiKitSpriteEntry(UiKitRecipe.Files.ButtonGreen, 690, 168, 0, 104, 0),
            new UiKitSpriteEntry(UiKitRecipe.Files.TopbarPill, 527, 72, 0, 72, 0),
            new UiKitSpriteEntry(UiKitRecipe.Files.ButtonRound, 128),
            new UiKitSpriteEntry(UiKitRecipe.Files.MedallionDisc, 192),
            new UiKitSpriteEntry(UiKitRecipe.Files.BadgeAlert, 96),
            new UiKitSpriteEntry(UiKitRecipe.Files.TabbarBg, 768, 42, 0, 42, 46),
            new UiKitSpriteEntry(UiKitRecipe.Files.TabSelected, 384, 96, 16, 96, 88),
            new UiKitSpriteEntry(UiKitRecipe.Files.IconGear, 96),
            new UiKitSpriteEntry(UiKitRecipe.Files.IconPlus, 96),
            new UiKitSpriteEntry(UiKitRecipe.Files.IconCheck, 160),
            new UiKitSpriteEntry(UiKitRecipe.Files.DialogPanel, 670, 125, 125, 125, 125),
            new UiKitSpriteEntry(UiKitRecipe.Files.DialogTitle, 733, 165, 0, 154, 0),
            new UiKitSpriteEntry(UiKitRecipe.Files.CardInner, 640, 62, 44, 50, 50),
            new UiKitSpriteEntry(UiKitRecipe.Files.ProgressTrack, 768, 48, 0, 48, 0),
            new UiKitSpriteEntry(UiKitRecipe.Files.ProgressFill, 768, 36, 0, 36, 0),
            new UiKitSpriteEntry(UiKitRecipe.Files.SliderKnob, 128),
            new UiKitSpriteEntry(UiKitRecipe.Files.ButtonBlue, 690, 168, 0, 104, 0),
            new UiKitSpriteEntry(UiKitRecipe.Files.ButtonRed, 690, 168, 0, 104, 0),
            new UiKitSpriteEntry(UiKitRecipe.Files.ButtonGrey, 690, 168, 0, 104, 0),
            new UiKitSpriteEntry(UiKitRecipe.Files.ButtonRoundRed, 128),
            new UiKitSpriteEntry(UiKitRecipe.Files.IconClose, 128),
            new UiKitSpriteEntry(UiKitRecipe.Files.IconResume, 128),
            new UiKitSpriteEntry(UiKitRecipe.Files.IconRestart, 128),
            new UiKitSpriteEntry(UiKitRecipe.Files.IconHome, 128),
            new UiKitSpriteEntry(UiKitRecipe.Files.IconSound, 128),
            new UiKitSpriteEntry(UiKitRecipe.Files.IconSoundOff, 128),
            new UiKitSpriteEntry(UiKitRecipe.Files.IconMusic, 128),
            new UiKitSpriteEntry(UiKitRecipe.Files.IconVibration, 128),

            // Module 42 (D76): the shop's pack art, the leaderboard medals, the pause and effects icons, the booster badges.
            new UiKitSpriteEntry(UiKitRecipe.Files.CoinPack1, 256),
            new UiKitSpriteEntry(UiKitRecipe.Files.CoinPack2, 256),
            new UiKitSpriteEntry(UiKitRecipe.Files.CoinPack3, 256),
            new UiKitSpriteEntry(UiKitRecipe.Files.CoinPack4, 256),
            new UiKitSpriteEntry(UiKitRecipe.Files.CoinPack5, 256),
            new UiKitSpriteEntry(UiKitRecipe.Files.CoinPack6, 256),
            new UiKitSpriteEntry(UiKitRecipe.Files.MedalGold, 192),
            new UiKitSpriteEntry(UiKitRecipe.Files.MedalSilver, 192),
            new UiKitSpriteEntry(UiKitRecipe.Files.MedalBronze, 192),
            new UiKitSpriteEntry(UiKitRecipe.Files.IconPause, 128),
            new UiKitSpriteEntry(UiKitRecipe.Files.IconEffects, 128),
            new UiKitSpriteEntry(UiKitRecipe.Files.BadgeBlue, 96),
            new UiKitSpriteEntry(UiKitRecipe.Files.BadgeGreen, 96)
        };

        // Module 41 (D67, D74): the tier images, Hard in the red and Very Hard in the magenta of the map nodes.
        [SerializeField] private float tierKeptSaturation = 0.2f;
        [SerializeField] private float tierFullSaturation = 0.35f;
        [SerializeField] private UiKitTierEntry[] tiers =
        {
            new UiKitTierEntry(UiKitRecipe.Files.DialogPanelHard, UiKitRecipe.Files.DialogPanel, 356f, 0.95f, 0.88f),
            new UiKitTierEntry(UiKitRecipe.Files.DialogPanelVeryHard, UiKitRecipe.Files.DialogPanel, 316f, 0.92f, 0.82f),
            new UiKitTierEntry(UiKitRecipe.Files.DialogTitleHard, UiKitRecipe.Files.DialogTitle, 10f, 0.92f, 1f),
            new UiKitTierEntry(UiKitRecipe.Files.DialogTitleVeryHard, UiKitRecipe.Files.DialogTitle, 332f, 0.85f, 1f)
        };

        /// <summary>Source and output pixels with alpha below this become fully transparent (the generator's haze).</summary>
        public int AlphaThreshold => alphaThreshold;

        /// <summary>Pixels per world unit of every kit sprite; the views scale to their own sizes.</summary>
        public float PixelsPerUnit => pixelsPerUnit;

        /// <summary>Filter of the kit textures and the atlas.</summary>
        public FilterMode FilterMode => filterMode;

        /// <summary>The atlas's compression on the default platform.</summary>
        public TextureImporterCompression AtlasCompression => atlasCompression;

        /// <summary>Whether the atlas uses crunch compression.</summary>
        public bool AtlasCrunchedCompression => atlasCrunchedCompression;

        /// <summary>Pixels between packed sprites.</summary>
        public int AtlasPadding => atlasPadding;

        /// <summary>The atlas's max size.</summary>
        public int AtlasMaxSize => atlasMaxSize;

        /// <summary>The background texture's own compression.</summary>
        public TextureImporterCompression BackgroundCompression => backgroundCompression;

        /// <summary>The background's importer max size; a larger source is refused rather than shrunk.</summary>
        public int BackgroundMaxSize => backgroundMaxSize;

        /// <summary>Every atlas sprite's size and border.</summary>
        public IReadOnlyList<UiKitSpriteEntry> Sprites => sprites;

        /// <summary>Every tier image (Module 41).</summary>
        public IReadOnlyList<UiKitTierEntry> Tiers => tiers;

        /// <summary>Pixels up to this saturation keep their colour in a tier image (the light face, white highlights).</summary>
        public float TierKeptSaturation => tierKeptSaturation;

        /// <summary>Pixels from this saturation on take the tier colour completely.</summary>
        public float TierFullSaturation => tierFullSaturation;

        /// <summary>The entry of <paramref name="file"/>; throws when there is none.</summary>
        public UiKitSpriteEntry EntryOf(string file)
        {
            foreach (var entry in sprites)
            {
                if (entry != null && entry.File == file)
                {
                    return entry;
                }
            }

            throw new ArgumentException($"{nameof(sprites)} has no entry for {file}.", nameof(file));
        }

        /// <summary>Every invalid value, named; empty when the config is usable. Borders are checked against the outputs by the import.</summary>
        public IReadOnlyList<string> Validate()
        {
            var errors = new List<string>();
            if (alphaThreshold < 0 || alphaThreshold > UiIconImportConfig.MaxAlpha)
            {
                errors.Add($"{nameof(alphaThreshold)} must be within 0..{UiIconImportConfig.MaxAlpha} (is {alphaThreshold}).");
            }

            if (!(pixelsPerUnit > 0f))
            {
                errors.Add($"{nameof(pixelsPerUnit)} must be above 0 (is {pixelsPerUnit}).");
            }

            if (atlasPadding < 0)
            {
                errors.Add($"{nameof(atlasPadding)} cannot be negative (is {atlasPadding}).");
            }

            UiIconImportConfig.PowerOfTwo(errors, nameof(atlasMaxSize), atlasMaxSize);
            UiIconImportConfig.PowerOfTwo(errors, nameof(backgroundMaxSize), backgroundMaxSize);
            var seen = new HashSet<string>();
            foreach (var entry in sprites)
            {
                var name = entry?.File ?? string.Empty;
                if (!IsKnown(name, UiKitRecipe.SpriteFiles) || !seen.Add(name))
                {
                    errors.Add($"{nameof(sprites)} names '{name}', which is unknown or repeated.");
                    continue;
                }

                if (entry.LongestSide < 1 || entry.LongestSide + 2 * atlasPadding > atlasMaxSize)
                {
                    errors.Add($"{nameof(sprites)}: {name} of {entry.LongestSide} px does not fit an atlas of {atlasMaxSize}.");
                }
            }

            foreach (var file in UiKitRecipe.SpriteFiles)
            {
                if (!seen.Contains(file))
                {
                    // An asset saved before a kit file was added (Module 40 follow-up).
                    errors.Add($"{nameof(sprites)} has no entry for {file}; run Loop Blast > Config > Apply UI Kit Import Defaults.");
                }
            }

            ValidateTiers(errors);
            return errors;
        }

        // Module 41: one entry per tier image, made from a kit sprite, in a usable colour.
        private void ValidateTiers(List<string> errors)
        {
            if (!(tierKeptSaturation >= 0f && tierFullSaturation > tierKeptSaturation && tierFullSaturation <= 1f))
            {
                errors.Add($"{nameof(tierKeptSaturation)} {tierKeptSaturation} must be at least 0 and below {nameof(tierFullSaturation)} {tierFullSaturation}, which is at most 1.");
            }

            var seen = new HashSet<string>();
            foreach (var entry in tiers)
            {
                var name = entry?.File ?? string.Empty;
                if (!IsKnown(name, UiKitRecipe.TierFiles) || !seen.Add(name))
                {
                    errors.Add($"{nameof(tiers)} names '{name}', which is unknown or repeated.");
                    continue;
                }

                if (!IsKnown(entry.Source, UiKitRecipe.SpriteFiles))
                {
                    errors.Add($"{nameof(tiers)}: {name} is made from '{entry.Source}', which is not a kit sprite.");
                }

                if (!(entry.Hue >= 0f && entry.Hue < 360f && entry.SaturationFactor > 0f && entry.ValueFactor > 0f))
                {
                    errors.Add($"{nameof(tiers)}: {name} needs a hue within 0..360 and factors above 0.");
                }
            }

            foreach (var file in UiKitRecipe.TierFiles)
            {
                if (!seen.Contains(file))
                {
                    errors.Add($"{nameof(tiers)} has no entry for {file}; run Loop Blast > Config > Apply UI Kit Import Defaults.");
                }
            }
        }

        private static bool IsKnown(string name, IReadOnlyList<string> files)
        {
            foreach (var file in files)
            {
                if (file == name)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
