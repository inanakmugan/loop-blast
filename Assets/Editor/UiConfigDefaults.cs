using System.Collections.Generic;
using LoopBlast.Runtime;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.EditorTools
{
    /// <summary>
    /// Loop Blast > UI > Apply UI Config Defaults (Module 31): brings
    /// Assets/Resources/UiConfig.asset to the defaults written in UiConfig's code,
    /// after a spec or playtest change moves them. Setup Menu Scene and Setup
    /// Game Scene only create the asset when it is missing, so they never
    /// overwrite tuned values; this command does, field by field, after listing
    /// what differs and asking. Compares first: when every field already
    /// matches it changes and saves nothing.
    /// </summary>
    public static class UiConfigDefaults
    {
        private const string CommandName = "Apply UI Config Defaults";
        private const string ScriptProperty = "m_Script";

        [MenuItem("Loop Blast/UI/Apply UI Config Defaults")]
        private static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(CommandName, "Exit Play mode first.", "OK");
                return;
            }

            var asset = AssetDatabase.LoadAssetAtPath<UiConfig>(SceneSetup.UiConfigPath);
            if (asset == null)
            {
                EditorUtility.DisplayDialog(
                    CommandName, $"{SceneSetup.UiConfigPath} not found. Run Loop Blast > Setup Menu Scene first; it creates the asset with the defaults.", "OK");
                return;
            }

            var defaults = ScriptableObject.CreateInstance<UiConfig>();
            try
            {
                var differing = Differences(asset, defaults);
                if (differing.Count == 0)
                {
                    Debug.Log($"{CommandName}: {SceneSetup.UiConfigPath} already holds the defaults.");
                    return;
                }

                var question = $"These fields of {SceneSetup.UiConfigPath} differ from the code defaults and will be overwritten:\n\n" +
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

        // Property paths of the top-level serialized fields whose values differ between the two objects.
        private static List<string> Differences(UiConfig asset, UiConfig defaults)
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
