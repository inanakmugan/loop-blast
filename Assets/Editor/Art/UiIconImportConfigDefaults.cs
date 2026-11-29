using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.EditorTools.Art
{
    /// <summary>
    /// Loop Blast > Config > Apply UI Icon Import Defaults (Module 39): creates <see cref="UiIconImportConfig.AssetPath"/>
    /// with the defaults when it is missing, otherwise lists the fields that differ from the defaults and, after
    /// asking, resets them. Compares first: when every field already matches it saves nothing. Safe to run any
    /// number of times.
    /// </summary>
    public static class UiIconImportConfigDefaults
    {
        private const string CommandName = "Apply UI Icon Import Defaults";
        private const string ScriptProperty = "m_Script";

        [MenuItem("Loop Blast/Config/Apply UI Icon Import Defaults")]
        private static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(CommandName, "Exit Play mode first.", "OK");
                return;
            }

            var asset = AssetDatabase.LoadAssetAtPath<UiIconImportConfig>(UiIconImportConfig.AssetPath);
            if (asset == null)
            {
                if (LoadOrCreate(out _) == null)
                {
                    Debug.LogError($"{CommandName}: {UiIconImportConfig.AssetPath} could not be created.");
                    return;
                }

                Debug.Log($"{CommandName}: created {UiIconImportConfig.AssetPath} with the defaults.");
                return;
            }

            var defaults = ScriptableObject.CreateInstance<UiIconImportConfig>();
            try
            {
                var differing = Differences(asset, defaults);
                if (differing.Count == 0)
                {
                    Debug.Log($"{CommandName}: {UiIconImportConfig.AssetPath} already holds the defaults.");
                    return;
                }

                var question = $"These fields of {UiIconImportConfig.AssetPath} differ from the code defaults and will be overwritten:\n\n" +
                               string.Join("\n", differing);
                if (!EditorUtility.DisplayDialog(CommandName, question, "Apply defaults", "Cancel"))
                {
                    return;
                }

                var target = new SerializedObject(asset);
                var source = new SerializedObject(defaults);
                foreach (var path in differing)
                {
                    target.CopyFromSerializedProperty(source.FindProperty(path));
                }

                target.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssetIfDirty(asset);

                var left = Differences(asset, defaults);
                if (left.Count > 0)
                {
                    var message = $"After saving, these fields still differ: {string.Join(", ", left)}.";
                    Debug.LogError($"{CommandName}: {message}");
                    EditorUtility.DisplayDialog(CommandName, message, "OK");
                    return;
                }

                foreach (var path in differing)
                {
                    Debug.Log($"{CommandName}: {path} set to its default");
                }
            }
            finally
            {
                Object.DestroyImmediate(defaults);
            }
        }

        /// <summary>
        /// The config asset, created with the defaults when it is missing (<paramref name="isCreated"/> then true).
        /// Null only when it could not be created.
        /// </summary>
        public static UiIconImportConfig LoadOrCreate(out bool isCreated)
        {
            isCreated = false;
            var asset = AssetDatabase.LoadAssetAtPath<UiIconImportConfig>(UiIconImportConfig.AssetPath);
            if (asset != null)
            {
                return asset;
            }

            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<UiIconImportConfig>(), UiIconImportConfig.AssetPath);
            AssetDatabase.SaveAssets();
            isCreated = true;
            return AssetDatabase.LoadAssetAtPath<UiIconImportConfig>(UiIconImportConfig.AssetPath);
        }

        // Property paths of the top-level serialized fields whose values differ between the two objects.
        private static List<string> Differences(UiIconImportConfig asset, UiIconImportConfig defaults)
        {
            var differing = new List<string>();
            var target = new SerializedObject(asset);
            var source = new SerializedObject(defaults);
            var property = source.GetIterator();
            var enterChildren = true;
            while (property.NextVisible(enterChildren))
            {
                enterChildren = false;
                if (property.propertyPath == ScriptProperty)
                {
                    continue;
                }

                var current = target.FindProperty(property.propertyPath);
                if (current == null || !SerializedProperty.DataEquals(current, property))
                {
                    differing.Add(property.propertyPath);
                }
            }

            return differing;
        }
    }
}
