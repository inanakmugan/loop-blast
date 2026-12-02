using LoopBlast.EditorTools.Art;
using UnityEditor;

namespace LoopBlast.EditorTools.Capture
{
    /// <summary>
    /// Loop Blast > Config > Apply Dialog Capture Defaults (Module 41 review tooling): creates
    /// <see cref="DialogCaptureConfig.AssetPath"/> with the defaults when it is missing, otherwise lists the fields that
    /// differ and, after asking, resets them (<see cref="ConfigAssetDefaults"/>). Safe to run any number of times.
    /// </summary>
    public static class DialogCaptureConfigDefaults
    {
        /// <summary>The command's menu path, also named by Capture All Dialogs when the asset is missing.</summary>
        public const string MenuPath = "Loop Blast/Config/Apply Dialog Capture Defaults";

        private const string CommandName = "Apply Dialog Capture Defaults";

        [MenuItem(MenuPath)]
        private static void Run() => ConfigAssetDefaults.Apply<DialogCaptureConfig>(CommandName, DialogCaptureConfig.AssetPath);
    }
}
