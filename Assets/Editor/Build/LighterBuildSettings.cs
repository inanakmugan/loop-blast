using System;
using System.Collections.Generic;
using LoopBlast.EditorTools.Art;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace LoopBlast.EditorTools.Release
{
    /// <summary>
    /// Loop Blast > Config > Apply Lighter Build Settings (Module 54, D93): the project settings that make the download
    /// smaller. The 2D renderer drops its post process data (no effect runs, and the data brings large textures and shaders
    /// along), TextMesh Pro's default font becomes one of the game's own, managed stripping for the Web goes to Medium, and
    /// the Unity logo's switch goes off with the splash screen it belongs to. Compares first and saves only when a value
    /// differs, so it can be run any number of times.
    /// </summary>
    public static class LighterBuildSettings
    {
        /// <summary>The menu path.</summary>
        public const string MenuPath = "Loop Blast/Config/Apply Lighter Build Settings";

        /// <summary>The project's 2D renderer asset.</summary>
        public const string RendererPath = "Assets/Settings/Renderer2D.asset";

        /// <summary>The serialized name of the renderer's post process data (Renderer2DData).</summary>
        public const string PostProcessProperty = "m_PostProcessData";

        /// <summary>The font asset TextMesh Pro uses when a text names none.</summary>
        public const string DefaultFontPath = BuildGameplaySprites.UiFontPath;

        /// <summary>The serialized name of the default font (TMP_Settings).</summary>
        public const string DefaultFontProperty = "m_defaultFontAsset";

        private const string CommandName = "Apply Lighter Build Settings";

        [MenuItem(MenuPath)]
        private static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(CommandName, "Exit Play mode first.", "OK");
                return;
            }

            var renderer = AssetDatabase.LoadAssetAtPath<ScriptableObject>(RendererPath);
            var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpEmojiSettings.SettingsPath);
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DefaultFontPath);
            var missing = renderer == null ? RendererPath : settings == null ? TmpEmojiSettings.SettingsPath : font == null ? DefaultFontPath : null;
            if (missing != null)
            {
                var message = $"{missing} not found. Nothing was changed.";
                Debug.LogError($"{CommandName}: {message}");
                EditorUtility.DisplayDialog(CommandName, message, "OK");
                return;
            }

            var changes = new List<string>();
            changes.AddRange(RemovePostProcessData(renderer));
            changes.AddRange(SetDefaultFont(settings, font));
            changes.AddRange(ApplyPlayerSettings());
            if (changes.Count == 0)
            {
                Debug.Log($"{CommandName}: every setting already has its value.");
                return;
            }

            AssetDatabase.SaveAssets();
            foreach (var change in changes)
            {
                Debug.Log($"{CommandName}: {change}.");
            }
        }

        /// <summary>
        /// Clears the post process data of <paramref name="renderer"/>, marking it dirty when it had one (the caller saves).
        /// Returns one line per change.
        /// </summary>
        public static IReadOnlyList<string> RemovePostProcessData(ScriptableObject renderer) =>
            SetReference(renderer, PostProcessProperty, null, "post process data");

        /// <summary>
        /// Makes <paramref name="font"/> the default font of <paramref name="settings"/>, marking them dirty when it was
        /// another (the caller saves). Returns one line per change.
        /// </summary>
        public static IReadOnlyList<string> SetDefaultFont(TMP_Settings settings, TMP_FontAsset font)
        {
            if (font == null)
            {
                throw new ArgumentNullException(nameof(font));
            }

            return SetReference(settings, DefaultFontProperty, font, "default font");
        }

        // The player settings of this command; the stripping level is also part of both build commands' own settings.
        private static IReadOnlyList<string> ApplyPlayerSettings()
        {
            var changes = new List<string>();
            var stripping = PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.WebGL);
            if (stripping != ReleaseBuildSettings.Stripping)
            {
                PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ReleaseBuildSettings.Stripping);
                changes.Add($"Managed Stripping Level (Web) {stripping} -> {ReleaseBuildSettings.Stripping}");
            }

            if (PlayerSettings.SplashScreen.showUnityLogo)
            {
                PlayerSettings.SplashScreen.showUnityLogo = false;
                changes.Add("Show Unity Logo on -> off");
            }

            return changes;
        }

        private static IReadOnlyList<string> SetReference(ScriptableObject asset, string propertyName, UnityEngine.Object value, string label)
        {
            if (asset == null)
            {
                throw new ArgumentNullException(nameof(asset));
            }

            var changes = new List<string>();
            var serialized = new SerializedObject(asset);
            var property = serialized.FindProperty(propertyName) ??
                           throw new InvalidOperationException($"{asset.GetType().Name} has no serialized field '{propertyName}'.");
            var current = property.objectReferenceValue;
            if (current != value)
            {
                property.objectReferenceValue = value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
                changes.Add($"{asset.name}: {label} {NameOf(current)} -> {NameOf(value)}");
            }

            return changes;
        }

        private static string NameOf(UnityEngine.Object value) => value != null ? value.name : "none";
    }
}
