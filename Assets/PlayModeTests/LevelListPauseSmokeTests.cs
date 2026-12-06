using System.Collections;
using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace LoopBlast.PlayModeTests
{
    /// <summary>
    /// Module 47 third follow-up: the Game scene started with the Dev level list (Loop Blast > Dev > Play Level... >
    /// Start with level list sets the same one-shot flag). A level started from the list, paused, then Levels on the pause
    /// panel: the level ends, the pause panel finishes closing and no dialog or backdrop stays over the list. Before the
    /// fix the panel stayed frozen on screen, because dialogs were not animated while only the list was up. The flag is
    /// restored. Unity only; not in the CI list.
    /// </summary>
    public sealed class LevelListPauseSmokeTests
    {
        private const string SceneName = "Game";
        private const string EmptySceneName = "LoopBlastLevelListSmokeTestEmpty";
        private const int MaxFrames = 600;

#if UNITY_EDITOR
        private bool savedPicker;
#endif

        [UnitySetUp]
        public IEnumerator SetUp()
        {
#if UNITY_EDITOR
            savedPicker = SessionState.GetBool(LevelSelection.EditorPickerKey, false);
            SessionState.SetBool(LevelSelection.EditorPickerKey, true);
#endif
            var load = SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            while (!load.isDone)
            {
                yield return null;
            }

            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
#if UNITY_EDITOR
            if (savedPicker)
            {
                SessionState.SetBool(LevelSelection.EditorPickerKey, true);
            }
            else
            {
                SessionState.EraseBool(LevelSelection.EditorPickerKey);
            }
#endif
            var game = SceneManager.GetSceneByName(SceneName);
            if (game.IsValid() && game.isLoaded)
            {
                var empty = SceneManager.CreateScene(EmptySceneName);
                SceneManager.SetActiveScene(empty);
                var unload = SceneManager.UnloadSceneAsync(game);
                while (unload != null && !unload.isDone)
                {
                    yield return null;
                }
            }
        }

        [UnityTest]
        public IEnumerator FromList_PauseThenLevels_ListAloneNoDialog()
        {
            var bootstrap = Object.FindAnyObjectByType<GameBootstrap>();
            Assert.IsNotNull(bootstrap, "the Game scene has its GameBootstrap");
            Assert.IsTrue(bootstrap.IsLevelListShown, "the scene starts on the Dev level list");

            Assert.IsTrue(bootstrap.StartFromLevelList(0), "the first level of the list starts");
            Assert.IsFalse(bootstrap.IsLevelListShown, "the list hides while the level runs");
            yield return WaitFor(() => !bootstrap.IsDialogOpen);

            Assert.IsTrue(bootstrap.PressPause(), "the pause panel opens");
            yield return WaitFor(() => !bootstrap.PauseView.IsBusy);
            bootstrap.PressPauseReturn();

            yield return WaitFor(() => !bootstrap.PauseView.IsShown);
            Assert.IsFalse(bootstrap.IsDialogOpen, "no dialog is open");
            Assert.IsFalse(bootstrap.PauseView.IsShown, "the pause panel finished closing");
            Assert.IsTrue(bootstrap.IsLevelListShown, "the list shows alone");
            Assert.IsNull(bootstrap.Driver, "the level ended");
        }

        private static IEnumerator WaitFor(System.Func<bool> condition)
        {
            var frames = 0;
            while (!condition() && frames < MaxFrames)
            {
                frames++;
                yield return null;
            }
        }
    }
}
