using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LoopBlast.EditorTools
{
    /// <summary>
    /// Loop Blast > Config > Turn Off HDR (Module 53, D91): no colour in the game goes above 1 and no post effect runs, so
    /// the HDR render target only costs memory and bandwidth on phones. Turns it off on the one URP asset every quality
    /// level uses. Compares first and saves only when the value differs, so it can be run any number of times.
    /// </summary>
    public static class HdrSettings
    {
        /// <summary>The menu path.</summary>
        public const string MenuPath = "Loop Blast/Config/Turn Off HDR";

        /// <summary>The project's render pipeline asset.</summary>
        public const string AssetPath = "Assets/Settings/UniversalRP.asset";

        /// <summary>The serialized name of URP's HDR switch (UniversalRenderPipelineAsset).</summary>
        public const string HdrProperty = "m_SupportsHDR";

        private const string CommandName = "Turn Off HDR";

        [MenuItem(MenuPath)]
        private static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(CommandName, "Exit Play mode first.", "OK");
                return;
            }

            var asset = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(AssetPath);
            if (asset == null)
            {
                var message = $"{AssetPath} not found. Nothing was changed.";
                Debug.LogError($"{CommandName}: {message}");
                EditorUtility.DisplayDialog(CommandName, message, "OK");
                return;
            }

            var changes = Apply(asset);
            if (changes.Count == 0)
            {
                Debug.Log($"{CommandName}: HDR is already off in {AssetPath}.");
                return;
            }

            AssetDatabase.SaveAssets();
            foreach (var change in changes)
            {
                Debug.Log($"{CommandName}: {change} in {AssetPath}.");
            }
        }

        /// <summary>
        /// Turns HDR off on <paramref name="asset"/>, marking it dirty when the value changed (the caller saves). Returns
        /// one line per change; empty when it was already off.
        /// </summary>
        public static IReadOnlyList<string> Apply(RenderPipelineAsset asset)
        {
            if (asset == null)
            {
                throw new ArgumentNullException(nameof(asset));
            }

            var changes = new List<string>();
            var serialized = new SerializedObject(asset);
            var hdr = serialized.FindProperty(HdrProperty) ??
                      throw new InvalidOperationException($"{asset.GetType().Name} has no serialized field '{HdrProperty}'.");
            if (hdr.boolValue)
            {
                hdr.boolValue = false;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
                changes.Add("HDR turned off");
            }

            return changes;
        }
    }
}
