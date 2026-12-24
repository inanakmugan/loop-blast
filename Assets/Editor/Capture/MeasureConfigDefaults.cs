using LoopBlast.EditorTools.Art;
using UnityEditor;

namespace LoopBlast.EditorTools.Capture
{
    /// <summary>
    /// Loop Blast > Config > Apply Measure Defaults (Module 54): creates <see cref="MeasureConfig.AssetPath"/> with the
    /// defaults when it is missing, otherwise lists the fields that differ and, after asking, resets them
    /// (<see cref="ConfigAssetDefaults"/>). Safe to run any number of times.
    /// </summary>
    public static class MeasureConfigDefaults
    {
        /// <summary>The command's menu path, also named by Measure Performance when the asset is missing.</summary>
        public const string MenuPath = "Loop Blast/Config/Apply Measure Defaults";

        private const string CommandName = "Apply Measure Defaults";

        [MenuItem(MenuPath)]
        private static void Run() => ConfigAssetDefaults.Apply<MeasureConfig>(CommandName, MeasureConfig.AssetPath);
    }
}
