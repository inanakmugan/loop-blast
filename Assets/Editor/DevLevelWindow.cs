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
        private const string OverrideMark = "  (override)";

        private IReadOnlyList<string> levels = Array.Empty<string>();
        private Vector2 scroll;

        // Play and Edit are deferred to Update: opening a scene, entering Play mode or showing a dialog inside OnGUI
        // breaks the layout pass. Unity keeps an EditorWindow's private strings across a domain reload, so these are
        // [NonSerialized] and cleared on enable, on disable (which runs before a reload) and on every Play mode
        // change: a Play clicked before a recompile must never run after it.
        [NonSerialized] private string pendingLevel;
        [NonSerialized] private string pendingEdit;
        [NonSerialized] private bool isListPending;

        [MenuItem("Loop Blast/Dev/Play Level...")]
        private static void Open() => GetWindow<DevLevelWindow>(WindowTitle);

        private void OnEnable()
        {
            ClearPending();
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            Refresh();
        }

        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            ClearPending();
        }

        private void OnPlayModeStateChanged(PlayModeStateChange change) => ClearPending();

        private void ClearPending()
        {
            pendingLevel = null;
            pendingEdit = null;
            isListPending = false;
        }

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

                        // Play starts from the Menu scene again at once.
                        PlayStartScene.Refresh();
                    }
                }

                if (GUILayout.Button("Refresh"))
                {
                    Refresh();
                }
            }

            // Plays the Game scene starting on the development level list, as a Development Build does; one Play only.
            if (GUILayout.Button("Start with level list"))
            {
                isListPending = true;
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
                        // The active override is shown in bold, so it is visible at a glance.
                        var isOverride = hasOverride && level == current;
                        EditorGUILayout.LabelField(isOverride ? level + OverrideMark : level, isOverride ? EditorStyles.boldLabel : EditorStyles.label);
                        if (GUILayout.Button("Play"))
                        {
                            pendingLevel = level;
                        }

                        using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                        {
                            if (GUILayout.Button("Edit"))
                            {
                                pendingEdit = level;
                            }
                        }
                    }
                }
            }
        }

        private void Update()
        {
            if (pendingEdit != null)
            {
                var edit = pendingEdit;
                pendingEdit = null;
                if (!EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    LevelEditing.LevelEditorWindow.OpenLevel(edit);
                }
            }

            if (isListPending)
            {
                isListPending = false;
                if (PrepareGamePlay())
                {
                    // Erased by GameBootstrap when it reads it, so the next Play starts the scene's level again.
                    SessionState.SetBool(LevelSelection.EditorPickerKey, true);
                    PlayStartScene.Refresh();
                    EditorApplication.EnterPlaymode();
                }

                return;
            }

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
            if (!PrepareGamePlay())
            {
                return;
            }

            SessionState.SetString(LevelSelection.EditorOverrideKey, level);

            // The override plays the open Game scene, not the Menu start scene.
            PlayStartScene.Refresh();
            EditorApplication.EnterPlaymode();
        }

        // True when Play mode can be entered now with Game.unity active; otherwise tells the owner why and returns false.
        private static bool PrepareGamePlay()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(WindowTitle, "Exit Play mode first.", "OK");
                return false;
            }

            // Unity holds a Play request made during compilation and enters Play mode after the reload.
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorUtility.DisplayDialog(WindowTitle, "Scripts are compiling or assets are importing; press Play again when Unity is idle.", "OK");
                return false;
            }

            return SceneSetup.OpenGameSceneIfNotActive();
        }
    }
}
