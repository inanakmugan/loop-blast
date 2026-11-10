using System.Collections.Generic;
using LoopBlast.Runtime;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.EditorTools
{
    /// <summary>
    /// Loop Blast > Build > Use Page Template (Module 32, D66): selects the
    /// full-window page template in Assets/WebGLTemplates/LoopBlast for WebGL
    /// builds and writes its two colour variables: PAGE_COLOR from
    /// Layout.BackgroundColor (the camera's clear colour, so no other edge
    /// shows) and BAR_COLOR from UiConfig's button green (the loading bar).
    /// Compares every value first and saves only when one changed, so a second
    /// run saves nothing. Touches no other Player Setting.
    /// </summary>
    public static class WebGLTemplateSetup
    {
        /// <summary>The template folder under Assets/WebGLTemplates.</summary>
        public const string TemplateFolder = "Assets/WebGLTemplates/LoopBlast";

        /// <summary>PlayerSettings.WebGL.template value of a project template.</summary>
        public const string TemplateSetting = "PROJECT:LoopBlast";

        /// <summary>Custom template variable: the page background.</summary>
        public const string PageColorVariable = "PAGE_COLOR";

        /// <summary>Custom template variable: the loading bar fill.</summary>
        public const string BarColorVariable = "BAR_COLOR";

        private const string CommandName = "Use Page Template";

        [MenuItem("Loop Blast/Build/Use Page Template")]
        private static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(CommandName, "Exit Play mode first.", "OK");
                return;
            }

            if (!AssetDatabase.IsValidFolder(TemplateFolder))
            {
                FailLoudly($"{TemplateFolder} not found. Nothing was changed.");
                return;
            }

            var uiConfig = AssetDatabase.LoadAssetAtPath<UiConfig>(SceneSetup.UiConfigPath);
            if (uiConfig == null)
            {
                FailLoudly($"{SceneSetup.UiConfigPath} not found; run Loop Blast > Setup Menu Scene first. Nothing was changed.");
                return;
            }

            var changes = new List<string>();
            if (PlayerSettings.WebGL.template != TemplateSetting)
            {
                changes.Add($"WebGL template {PlayerSettings.WebGL.template} -> {TemplateSetting}");
                PlayerSettings.WebGL.template = TemplateSetting;
            }

            var page = Hex(Layout.BackgroundColor);
            var bar = Hex(uiConfig.ButtonColor);
            SetVariable(PageColorVariable, page, changes);
            SetVariable(BarColorVariable, bar, changes);

            if (changes.Count == 0)
            {
                Debug.Log($"{CommandName}: already up to date ({TemplateSetting}, {PageColorVariable} {page}, {BarColorVariable} {bar}).");
                return;
            }

            AssetDatabase.SaveAssets();
            if (PlayerSettings.WebGL.template != TemplateSetting
                || PlayerSettings.GetTemplateCustomValue(PageColorVariable) != page
                || PlayerSettings.GetTemplateCustomValue(BarColorVariable) != bar)
            {
                FailLoudly("After saving, the Player Settings do not hold the template and its colours; check Player Settings > Resolution and Presentation.");
                return;
            }

            foreach (var change in changes)
            {
                Debug.Log($"{CommandName}: {change}");
            }
        }

        private static void SetVariable(string name, string value, List<string> changes)
        {
            var current = PlayerSettings.GetTemplateCustomValue(name);
            if (current == value)
            {
                return;
            }

            PlayerSettings.SetTemplateCustomValue(name, value);
            changes.Add($"{name} '{current}' -> '{value}'");
        }

        // "#RRGGBB": CSS reads it as is.
        private static string Hex(Color color) => "#" + ColorUtility.ToHtmlStringRGB(color);

        private static void FailLoudly(string message)
        {
            Debug.LogError($"{CommandName}: {message}");
            EditorUtility.DisplayDialog(CommandName, message, "OK");
        }
    }
}
