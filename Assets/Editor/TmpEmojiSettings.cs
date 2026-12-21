using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.EditorTools
{
    /// <summary>
    /// Loop Blast > Config > Turn Off TMP Emoji (Module 52): no text in the game uses TMP sprite tags or emoji (player
    /// names refuse emoji, PlayerName), so TMP Settings needs no default sprite asset and no emoji support. With both
    /// off, nothing references TextMesh Pro's EmojiOne sample, the owner can delete it and it needs no credit. Compares
    /// first and saves only when a value differs, so it can be run any number of times.
    /// </summary>
    public static class TmpEmojiSettings
    {
        /// <summary>The menu path.</summary>
        public const string MenuPath = "Loop Blast/Config/Turn Off TMP Emoji";

        /// <summary>TextMesh Pro's settings asset (under Resources, so it ships).</summary>
        public const string SettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

        /// <summary>The EmojiOne sprite asset's folder, for the owner to delete in the Project window once nothing references it.</summary>
        public const string EmojiOneAssetFolder = "Assets/TextMesh Pro/Resources/Sprite Assets";

        /// <summary>The EmojiOne sheet's folder (texture, JSON, attribution), deleted with the asset's folder.</summary>
        public const string EmojiOneSheetFolder = "Assets/TextMesh Pro/Sprites";

        internal const string DefaultSpriteAssetProperty = "m_defaultSpriteAsset";
        internal const string EmojiSupportProperty = "m_enableEmojiSupport";
        private const string CommandName = "Turn Off TMP Emoji";

        [MenuItem(MenuPath)]
        private static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(CommandName, "Exit Play mode first.", "OK");
                return;
            }

            var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(SettingsPath);
            if (settings == null)
            {
                var message = $"{SettingsPath} not found. Nothing was changed.";
                Debug.LogError($"{CommandName}: {message}");
                EditorUtility.DisplayDialog(CommandName, message, "OK");
                return;
            }

            var changes = Apply(settings);
            if (changes.Count == 0)
            {
                Debug.Log($"{CommandName}: {SettingsPath} already has no default sprite asset and emoji support off.");
            }
            else
            {
                AssetDatabase.SaveAssets();
                foreach (var change in changes)
                {
                    Debug.Log($"{CommandName}: {change}");
                }
            }

            Debug.Log($"{CommandName}: nothing references the EmojiOne sample any more; delete these folders in the Project window: " +
                      $"{EmojiOneAssetFolder} and {EmojiOneSheetFolder}.");
        }

        /// <summary>
        /// Clears the default sprite asset and turns emoji support off on <paramref name="settings"/>, marking it dirty
        /// when a value changed (the caller saves). Returns one line per change; empty when both were already so.
        /// </summary>
        public static IReadOnlyList<string> Apply(TMP_Settings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            var changes = new List<string>();
            var serialized = new SerializedObject(settings);
            var sprite = Property(serialized, DefaultSpriteAssetProperty);
            var emoji = Property(serialized, EmojiSupportProperty);
            if (sprite.objectReferenceValue != null)
            {
                changes.Add($"default sprite asset {sprite.objectReferenceValue.name} set to none");
                sprite.objectReferenceValue = null;
            }

            if (emoji.boolValue)
            {
                changes.Add("emoji support turned off");
                emoji.boolValue = false;
            }

            if (changes.Count > 0)
            {
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(settings);
            }

            return changes;
        }

        private static SerializedProperty Property(SerializedObject serialized, string name) =>
            serialized.FindProperty(name) ?? throw new InvalidOperationException($"TMP_Settings has no serialized field '{name}'.");
    }
}
