using System;
using System.Collections.Generic;
using LoopBlast.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace LoopBlast.EditorTools
{
    /// <summary>
    /// Makes the Editor's Play button start from Assets/Scenes/Menu.unity, the
    /// game's real entry, whichever scene is open (Module 31 follow-up), through
    /// EditorSceneManager.playModeStartScene. Play starts the open scene as before
    /// (playModeStartScene null) when Menu.unity does not exist, while a Play
    /// Level... or Level Editor override or the one-shot "Start with level list"
    /// flag is set in SessionState (those paths have opened Game.unity), and while
    /// the Test Runner's bootstrap scene is active, so Play Mode tests run in
    /// their own scene. Editor only; nothing reaches a player build.
    /// Event driven, no per-frame work: the decision is made again on domain
    /// load, a new scene (and once more on the next editor tick, after its creator
    /// filled it), an active scene change, a scene save, a project change (which
    /// also reloads the cached Menu asset), entering and leaving Play mode, and the
    /// explicit <see cref="Refresh"/> calls of the windows that set or clear the
    /// override.
    /// </summary>
    [InitializeOnLoad]
    public static class PlayStartScene
    {
        /// <summary>
        /// Name of the object the Test Runner puts in its Play Mode bootstrap scene
        /// (PlaymodeTestsController.kPlaymodeTestControllerName, internal in com.unity.test-framework).
        /// </summary>
        public const string TestRunnerObjectName = "Code-based tests runner";

        // Editor-only cache of the Menu scene asset (the owner's choice over a load per decision); reloaded on
        // projectChanged and when Setup Menu Scene writes the scene. Lives for one domain.
        private static SceneAsset menuScene;

        static PlayStartScene()
        {
            EditorSceneManager.newSceneCreated += OnNewSceneCreated;
            EditorSceneManager.activeSceneChangedInEditMode += OnActiveSceneChanged;
            EditorSceneManager.sceneSaved += OnSceneSaved;
            EditorApplication.projectChanged += ReloadMenuAndRefresh;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            AssemblyReloadEvents.beforeAssemblyReload += Unsubscribe;
            ReloadMenuAndRefresh();
        }

        /// <summary>
        /// Whether Play should start from the Menu scene: it exists, no level override (blank counts as none) and
        /// no level-list request is set, and the active scene is not the Test Runner's bootstrap scene.
        /// </summary>
        public static bool Choose(string levelOverride, bool hasPickerRequest, bool isTestRunScene, bool menuExists) =>
            menuExists && string.IsNullOrWhiteSpace(levelOverride) && !hasPickerRequest && !isTestRunScene;

        /// <summary>Whether any of <paramref name="rootObjectNames"/> is the Test Runner's controller object.</summary>
        public static bool ContainsTestRunner(IEnumerable<string> rootObjectNames)
        {
            foreach (var name in rootObjectNames)
            {
                if (string.Equals(name, TestRunnerObjectName, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Sets playModeStartScene for the current state; writes only on a change. Called by every event above and
        /// by the windows right after they set or clear the override, before they enter Play mode.
        /// </summary>
        public static void Refresh()
        {
            if (EditorApplication.isPlaying)
            {
                return;
            }

            var isMenu = Choose(
                SessionState.GetString(LevelSelection.EditorOverrideKey, string.Empty),
                SessionState.GetBool(LevelSelection.EditorPickerKey, false),
                IsTestRunScene(SceneManager.GetActiveScene()),
                menuScene != null);
            var wanted = isMenu ? menuScene : null;
            if (EditorSceneManager.playModeStartScene != wanted)
            {
                EditorSceneManager.playModeStartScene = wanted;
            }
        }

        /// <summary>Loads the Menu scene asset again (it was created, moved or deleted) and refreshes.</summary>
        public static void ReloadMenuAndRefresh()
        {
            menuScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(BuildSceneList.MenuScenePath);
            Refresh();
        }

        private static bool IsTestRunScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
            {
                return false;
            }

            var roots = scene.GetRootGameObjects();
            var names = new string[roots.Length];
            for (var i = 0; i < roots.Length; i++)
            {
                names[i] = roots[i].name;
            }

            return ContainsTestRunner(names);
        }

        // The Test Runner adds its controller after NewScene returns, so the scene is checked again on the next tick.
        private static void OnNewSceneCreated(Scene scene, NewSceneSetup setup, NewSceneMode mode)
        {
            Refresh();
            EditorApplication.delayCall -= Refresh;
            EditorApplication.delayCall += Refresh;
        }

        private static void OnActiveSceneChanged(Scene previous, Scene next) => Refresh();

        // The Test Runner saves its Play Mode bootstrap scene after adding the controller, before entering Play mode.
        private static void OnSceneSaved(Scene scene) => Refresh();

        // The last check before the switch, and again on return, after GameBootstrap erased the level-list flag.
        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode || change == PlayModeStateChange.EnteredEditMode)
            {
                Refresh();
            }
        }

        private static void Unsubscribe()
        {
            EditorSceneManager.newSceneCreated -= OnNewSceneCreated;
            EditorSceneManager.activeSceneChangedInEditMode -= OnActiveSceneChanged;
            EditorSceneManager.sceneSaved -= OnSceneSaved;
            EditorApplication.projectChanged -= ReloadMenuAndRefresh;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.delayCall -= Refresh;
            AssemblyReloadEvents.beforeAssemblyReload -= Unsubscribe;
        }
    }
}
