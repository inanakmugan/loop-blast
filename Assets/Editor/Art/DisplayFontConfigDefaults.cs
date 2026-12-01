using UnityEditor;

namespace LoopBlast.EditorTools.Art
{
    /// <summary>
    /// Loop Blast > Config > Apply Display Font Defaults (Module 40): creates <see cref="DisplayFontConfig.AssetPath"/>
    /// with the defaults when it is missing, otherwise lists the fields that differ and, after asking, resets them
    /// (<see cref="ConfigAssetDefaults"/>). Run Build Display Font afterwards. Safe to run any number of times.
    /// </summary>
    public static class DisplayFontConfigDefaults
    {
        private const string CommandName = "Apply Display Font Defaults";

        [MenuItem("Loop Blast/Config/Apply Display Font Defaults")]
        private static void Run() => ConfigAssetDefaults.Apply<DisplayFontConfig>(CommandName, DisplayFontConfig.AssetPath);

        /// <summary>The config asset, created with the defaults when missing. Null only when it could not be created.</summary>
        public static DisplayFontConfig LoadOrCreate(out bool isCreated) =>
            ConfigAssetDefaults.LoadOrCreate<DisplayFontConfig>(DisplayFontConfig.AssetPath, out isCreated);
    }
}
