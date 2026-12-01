using UnityEditor;

namespace LoopBlast.EditorTools.Art
{
    /// <summary>
    /// Loop Blast > Config > Apply UI Kit Import Defaults (Module 40): creates <see cref="UiKitImportConfig.AssetPath"/>
    /// with the defaults when it is missing, otherwise lists the fields that differ and, after asking, resets them
    /// (<see cref="ConfigAssetDefaults"/>). Safe to run any number of times.
    /// </summary>
    public static class UiKitImportConfigDefaults
    {
        private const string CommandName = "Apply UI Kit Import Defaults";

        [MenuItem("Loop Blast/Config/Apply UI Kit Import Defaults")]
        private static void Run() => ConfigAssetDefaults.Apply<UiKitImportConfig>(CommandName, UiKitImportConfig.AssetPath);

        /// <summary>The config asset, created with the defaults when missing. Null only when it could not be created.</summary>
        public static UiKitImportConfig LoadOrCreate(out bool isCreated) =>
            ConfigAssetDefaults.LoadOrCreate<UiKitImportConfig>(UiKitImportConfig.AssetPath, out isCreated);
    }
}
