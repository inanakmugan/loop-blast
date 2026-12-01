using UnityEditor;

namespace LoopBlast.EditorTools.Art
{
    /// <summary>
    /// Loop Blast > Config > Apply UI Icon Import Defaults (Module 39): creates <see cref="UiIconImportConfig.AssetPath"/>
    /// with the defaults when it is missing, otherwise lists the fields that differ from the defaults and, after
    /// asking, resets them (<see cref="ConfigAssetDefaults"/>). Safe to run any number of times.
    /// </summary>
    public static class UiIconImportConfigDefaults
    {
        private const string CommandName = "Apply UI Icon Import Defaults";

        [MenuItem("Loop Blast/Config/Apply UI Icon Import Defaults")]
        private static void Run() => ConfigAssetDefaults.Apply<UiIconImportConfig>(CommandName, UiIconImportConfig.AssetPath);

        /// <summary>
        /// The config asset, created with the defaults when it is missing (<paramref name="isCreated"/> then true).
        /// Null only when it could not be created.
        /// </summary>
        public static UiIconImportConfig LoadOrCreate(out bool isCreated) =>
            ConfigAssetDefaults.LoadOrCreate<UiIconImportConfig>(UiIconImportConfig.AssetPath, out isCreated);
    }
}
