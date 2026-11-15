using LoopBlast.ImageToLevel;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.EditorTools.ImageToLevel
{
    /// <summary>
    /// Loop Blast > Config > Apply Image To Level Defaults (Module 34): creates
    /// <see cref="ImageToLevelConfig.AssetPath"/> with the defaults when it is
    /// missing, otherwise lists the fields that differ from the defaults and,
    /// after asking, resets them. Compares first: when every field already
    /// matches it saves nothing. Safe to run any number of times.
    /// </summary>
    public static class ImageToLevelConfigDefaults
    {
        private const string CommandName = "Apply Image To Level Defaults";

        [MenuItem("Loop Blast/Config/Apply Image To Level Defaults")]
        private static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(CommandName, "Exit Play mode first.", "OK");
                return;
            }

            var asset = AssetDatabase.LoadAssetAtPath<ImageToLevelConfig>(ImageToLevelConfig.AssetPath);
            if (asset == null)
            {
                var created = ScriptableObject.CreateInstance<ImageToLevelConfig>();
                AssetDatabase.CreateAsset(created, ImageToLevelConfig.AssetPath);
                AssetDatabase.SaveAssets();
                var reloaded = AssetDatabase.LoadAssetAtPath<ImageToLevelConfig>(ImageToLevelConfig.AssetPath);
                if (reloaded == null)
                {
                    Debug.LogError($"{CommandName}: {ImageToLevelConfig.AssetPath} could not be created.");
                    return;
                }

                Debug.Log($"{CommandName}: created {ImageToLevelConfig.AssetPath} with the defaults.");
                return;
            }

            var differing = ImageToLevelSettings.Differences(asset.Values, new ImageToLevelSettingsValues());
            if (differing.Count == 0)
            {
                Debug.Log($"{CommandName}: {ImageToLevelConfig.AssetPath} already holds the defaults.");
                return;
            }

            var question = $"These fields of {ImageToLevelConfig.AssetPath} differ from the code defaults and will be overwritten:\n\n" +
                           string.Join("\n", differing);
            if (!EditorUtility.DisplayDialog(CommandName, question, "Apply defaults", "Cancel"))
            {
                return;
            }

            asset.ResetToDefaults();
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);

            var left = ImageToLevelSettings.Differences(asset.Values, new ImageToLevelSettingsValues());
            if (left.Count > 0)
            {
                var message = $"After saving, these fields still differ: {string.Join(", ", left)}.";
                Debug.LogError($"{CommandName}: {message}");
                EditorUtility.DisplayDialog(CommandName, message, "OK");
                return;
            }

            foreach (var field in differing)
            {
                Debug.Log($"{CommandName}: {field} set to its default");
            }
        }
    }
}
