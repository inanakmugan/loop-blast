using LoopBlast.ImageToLevel;
using UnityEngine;

namespace LoopBlast.EditorTools.ImageToLevel
{
    /// <summary>
    /// Every threshold and limit of the image-to-level pipeline (Module 34) as
    /// an Editor-only asset, outside Resources so it never ships. The values
    /// are the pure <see cref="ImageToLevelSettingsValues"/>; their field
    /// initialisers are the defaults that Loop Blast > Config > Apply Image To
    /// Level Defaults restores. Created by that command, not by hand.
    /// </summary>
    public sealed class ImageToLevelConfig : ScriptableObject
    {
        /// <summary>Where the asset lives.</summary>
        public const string AssetPath = "Assets/Editor/ImageToLevel/ImageToLevelConfig.asset";

        [SerializeField] private ImageToLevelSettingsValues values = new ImageToLevelSettingsValues();

        /// <summary>The serialized values, for the defaults command.</summary>
        internal ImageToLevelSettingsValues Values => values ?? (values = new ImageToLevelSettingsValues());

        /// <summary>Replaces the values with the defaults.</summary>
        internal void ResetToDefaults() => values = new ImageToLevelSettingsValues();

        /// <summary>A validated snapshot of the values.</summary>
        public ImageToLevelSettings ToSettings() => new ImageToLevelSettings(Values);
    }
}
