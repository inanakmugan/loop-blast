using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.EditorTools.Art
{
    /// <summary>
    /// The shared body of the art configs' Apply Defaults commands (Modules 39 and 40): creates the asset with its
    /// code defaults when it is missing, otherwise lists the fields that differ and, after asking, resets them.
    /// Compares first: when every field already matches it saves nothing.
    /// </summary>
    internal static class ConfigAssetDefaults
    {
        private const string ScriptProperty = "m_Script";

        /// <summary>Runs the command <paramref name="commandName"/> on the <typeparamref name="T"/> at <paramref name="assetPath"/>.</summary>
        public static void Apply<T>(string commandName, string assetPath) where T : ScriptableObject
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(commandName, "Exit Play mode first.", "OK");
                return;
            }

            var asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (asset == null)
            {
                if (LoadOrCreate<T>(assetPath, out _) == null)
                {
                    Debug.LogError($"{commandName}: {assetPath} could not be created.");
                    return;
                }

                Debug.Log($"{commandName}: created {assetPath} with the defaults.");
                return;
            }

            var defaults = ScriptableObject.CreateInstance<T>();
            try
            {
                var differing = Differences(asset, defaults);
                if (differing.Count == 0)
                {
                    Debug.Log($"{commandName}: {assetPath} already holds the defaults.");
                    return;
                }

                var question = $"These fields of {assetPath} differ from the code defaults and will be overwritten:\n\n" +
                               string.Join("\n", differing);
                if (!EditorUtility.DisplayDialog(commandName, question, "Apply defaults", "Cancel"))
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
                    Debug.LogError($"{commandName}: {message}");
                    EditorUtility.DisplayDialog(commandName, message, "OK");
                    return;
                }

                foreach (var path in differing)
                {
                    Debug.Log($"{commandName}: {path} set to its default");
                }
            }
            finally
            {
                Object.DestroyImmediate(defaults);
            }
        }

        /// <summary>
        /// The asset, created with the defaults when it is missing (<paramref name="isCreated"/> then true). Null only
        /// when it could not be created.
        /// </summary>
        public static T LoadOrCreate<T>(string assetPath, out bool isCreated) where T : ScriptableObject
        {
            isCreated = false;
            var asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (asset != null)
            {
                return asset;
            }

            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<T>(), assetPath);
            AssetDatabase.SaveAssets();
            isCreated = true;
            return AssetDatabase.LoadAssetAtPath<T>(assetPath);
        }

        // Property paths of the top-level serialized fields whose values differ between the two objects.
        private static List<string> Differences(Object asset, Object defaults)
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
