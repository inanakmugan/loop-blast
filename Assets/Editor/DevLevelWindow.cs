using System;
using System.Collections.Generic;
using LoopBlast.Runtime;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.EditorTools
{
    /// <summary>
    /// Plays any level from Resources/Levels without editing the Game scene. The
    /// choice is a SessionState override, so it disappears when Unity restarts
    /// and never reaches a player build.
    /// </summary>
    public sealed class DevLevelWindow : EditorWindow
    {
        private const string WindowTitle = "Play Level";
        private const string NoOverrideText = "No override (scene value)";

        private IReadOnlyList<string> levels = Array.Empty<string>();
        private Vector2 scroll;

        // Play is deferred to Update: opening a scene or entering Play mode inside OnGUI breaks the layout pass.
        private string pendingLevel;

        [MenuItem("Loop Blast/Dev/Play Level...")]
        private static void Open() => GetWindow<DevLevelWindow>(WindowTitle);

        private void OnEnable() => Refresh();

        private void Refresh() => levels = LevelCatalog.List(LevelCatalog.DefaultFolder);

        private void OnGUI()
        {
            var current = SessionState.GetString(LevelSelection.EditorOverrideKey, string.Empty);
            var hasOverride = !string.IsNullOrWhiteSpace(current);
            EditorGUILayout.LabelField(hasOverride ? $"Override: {current}" : NoOverrideText);

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(!hasOverride))
                {
                    if (GUILayout.Button("Clear override"))
                    {
                        SessionState.EraseString(LevelSelection.EditorOverrideKey);
                    }
                }

                if (GUILayout.Button("Refresh"))
                {
                    Refresh();
                }
            }

            EditorGUILayout.Space();
            if (levels.Count == 0)
            {
                EditorGUILayout.HelpBox($"No level files in {LevelCatalog.DefaultFolder}.", MessageType.Info);
                return;
            }

            using (var scope = new EditorGUILayout.ScrollViewScope(scroll))
            {
                scroll = scope.scrollPosition;
                foreach (var level in levels)
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.LabelField(level);
                        if (GUILayout.Button("Play"))
                        {
                            pendingLevel = level;
                        }
                    }
                }
            }
        }

        private void Update()
        {
            if (pendingLevel == null)
            {
                return;
            }

            var level = pendingLevel;
            pendingLevel = null;
            Play(level);
        }

        private static void Play(string level)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(WindowTitle, "Exit Play mode first.", "OK");
                return;
            }

            if (!SceneSetup.OpenGameSceneIfNotActive())
            {
                return;
            }

            SessionState.SetString(LevelSelection.EditorOverrideKey, level);
            EditorApplication.EnterPlaymode();
        }
    }
}
