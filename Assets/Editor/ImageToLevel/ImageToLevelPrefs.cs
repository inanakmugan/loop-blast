using System;
using LoopBlast.ImageToLevel;
using UnityEditor;

namespace LoopBlast.EditorTools.ImageToLevel
{
    /// <summary>
    /// The Image to Level panel's choices, kept in EditorPrefs (a per-user
    /// Editor convenience, like window state) so the batch command converts
    /// with the panel's settings. Missing keys fall back to the config defaults.
    /// </summary>
    public static class ImageToLevelPrefs
    {
        private const string Prefix = "LoopBlast.ImageToLevel.";
        private const string LongSideKey = Prefix + "LongSide";
        private const string OverrideKey = Prefix + "OverrideSize";
        private const string WidthKey = Prefix + "Width";
        private const string HeightKey = Prefix + "Height";
        private const string ColorMinKey = Prefix + "ColorMin";
        private const string ColorMaxKey = Prefix + "ColorMax";
        private const string TierKey = Prefix + "Tier";
        private const string MasterKey = Prefix + "UseMasterPalette";
        private const string BackgroundKey = Prefix + "RemoveBackground";
        private const string OutlinesKey = Prefix + "KeepOutlines";
        private const string ImagePathKey = Prefix + "LastImagePath";
        private const string FolderKey = Prefix + "LastFolder";

        /// <summary>The saved options, each missing value from <paramref name="settings"/>' defaults.</summary>
        public static ConversionOptions Load(ImageToLevelSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            var tier = EditorPrefs.GetInt(TierKey, (int)TargetTier.Normal);
            return new ConversionOptions(
                EditorPrefs.GetInt(LongSideKey, settings.DefaultLongSide),
                EditorPrefs.GetInt(ColorMinKey, settings.DefaultColorMin),
                EditorPrefs.GetInt(ColorMaxKey, settings.DefaultColorMax),
                Enum.IsDefined(typeof(TargetTier), tier) ? (TargetTier)tier : TargetTier.Normal,
                EditorPrefs.GetBool(MasterKey, true),
                EditorPrefs.GetBool(BackgroundKey, true),
                EditorPrefs.GetBool(OverrideKey, false),
                EditorPrefs.GetInt(WidthKey, settings.DefaultLongSide),
                EditorPrefs.GetInt(HeightKey, settings.DefaultLongSide),
                EditorPrefs.GetBool(OutlinesKey, false));
        }

        /// <summary>Saves <paramref name="options"/>.</summary>
        public static void Save(ConversionOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            EditorPrefs.SetInt(LongSideKey, options.LongSide);
            EditorPrefs.SetBool(OverrideKey, options.OverrideSize);
            EditorPrefs.SetInt(WidthKey, options.Width);
            EditorPrefs.SetInt(HeightKey, options.Height);
            EditorPrefs.SetInt(ColorMinKey, options.ColorMin);
            EditorPrefs.SetInt(ColorMaxKey, options.ColorMax);
            EditorPrefs.SetInt(TierKey, (int)options.Tier);
            EditorPrefs.SetBool(MasterKey, options.UseMasterPalette);
            EditorPrefs.SetBool(BackgroundKey, options.RemoveBackground);
            EditorPrefs.SetBool(OutlinesKey, options.KeepOutlines);
        }

        /// <summary>The image last chosen in the panel; empty when none.</summary>
        public static string LastImagePath
        {
            get => EditorPrefs.GetString(ImagePathKey, string.Empty);
            set => EditorPrefs.SetString(ImagePathKey, value ?? string.Empty);
        }

        /// <summary>The folder last chosen for the batch command; empty when none.</summary>
        public static string LastFolder
        {
            get => EditorPrefs.GetString(FolderKey, string.Empty);
            set => EditorPrefs.SetString(FolderKey, value ?? string.Empty);
        }
    }
}
