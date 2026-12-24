using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LoopBlast.EditorTools
{
    /// <summary>
    /// Loop Blast > Config > Turn Off SRP Batcher (Module 54, D93): with URP's SRP Batcher on, every sprite is a draw call
    /// of its own; with it off, sprites that share a material and an atlas are joined into one. The first measurement showed
    /// about a tenth of the draw calls and no slower frame. Turn On SRP Batcher is the way back. Both compare first and save
    /// only when the value differs, so they can be run any number of times.
    /// </summary>
    public static class BatcherSettings
    {
        /// <summary>The menu path that turns the batcher off: the project's setting.</summary>
        public const string OffMenuPath = "Loop Blast/Config/Turn Off SRP Batcher";

        /// <summary>The menu path that turns it on again, to compare or to go back.</summary>
        public const string OnMenuPath = "Loop Blast/Config/Turn On SRP Batcher";

        /// <summary>The project's render pipeline asset.</summary>
        public const string AssetPath = HdrSettings.AssetPath;

        /// <summary>The serialized name of URP's switch (UniversalRenderPipelineAsset).</summary>
        public const string BatcherProperty = "m_UseSRPBatcher";

        [MenuItem(OffMenuPath)]
        private static void TurnOff() => Run("Turn Off SRP Batcher", false);

        [MenuItem(OnMenuPath)]
        private static void TurnOn() => Run("Turn On SRP Batcher", true);

        private static void Run(string commandName, bool isOn)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(commandName, "Exit Play mode first.", "OK");
                return;
            }

            var asset = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(AssetPath);
            if (asset == null)
            {
                var message = $"{AssetPath} not found. Nothing was changed.";
                Debug.LogError($"{commandName}: {message}");
                EditorUtility.DisplayDialog(commandName, message, "OK");
                return;
            }

            var changes = Apply(asset, isOn);
            if (changes.Count == 0)
            {
                Debug.Log($"{commandName}: the SRP Batcher is already {OnOff(isOn)} in {AssetPath}.");
                return;
            }

            AssetDatabase.SaveAssets();
            foreach (var change in changes)
            {
                Debug.Log($"{commandName}: {change} in {AssetPath}.");
            }
        }

        /// <summary>
        /// Sets the SRP Batcher of <paramref name="asset"/>, marking it dirty when the value changed (the caller saves).
        /// Returns one line per change; empty when it already had the value.
        /// </summary>
        public static IReadOnlyList<string> Apply(RenderPipelineAsset asset, bool isOn)
        {
            if (asset == null)
            {
                throw new ArgumentNullException(nameof(asset));
            }

            var changes = new List<string>();
            var serialized = new SerializedObject(asset);
            var batcher = serialized.FindProperty(BatcherProperty) ??
                          throw new InvalidOperationException($"{asset.GetType().Name} has no serialized field '{BatcherProperty}'.");
            if (batcher.boolValue != isOn)
            {
                batcher.boolValue = isOn;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
                changes.Add($"SRP Batcher turned {OnOff(isOn)}");
            }

            return changes;
        }

        private static string OnOff(bool isOn) => isOn ? "on" : "off";
    }
}
