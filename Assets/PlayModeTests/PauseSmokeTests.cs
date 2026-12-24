using System.Collections;
using System.Collections.Generic;
using LoopBlast.Runtime;
using LoopBlast.Serialization;
using LoopBlast.Simulation;
using LoopBlast.UI;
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
    /// Module 53, D66: what the pause panel must not lose or let through. A Hand-mode press held while the panel opens
    /// picks nothing when it lifts after Resume, and a volume still being dragged is saved whichever way the panel closes,
    /// in a level and on the map. The saved data keys are set aside and put back. Unity only; not in the CI list.
    /// </summary>
    public sealed class PauseSmokeTests
    {
        private const string GameSceneName = "Game";
        private const string MenuSceneName = "Menu";
        private const string EmptySceneName = "LoopBlastPauseSmokeTestEmpty";
        private const int MaxFrames = 600;

        // Between two slider steps, so writing back what the panel shows would change it.
        private const float OffStepVolume = 0.42f;

        private readonly PlayerPrefsTextStorage storage = new PlayerPrefsTextStorage();
        private Dictionary<string, string> savedKeys;
#if UNITY_EDITOR
        private string savedOverride;
        private bool savedPicker;
#endif

        [SetUp]
        public void SetUp()
        {
            savedKeys = new Dictionary<string, string>();
            foreach (var key in SaveKeys.All())
            {
                savedKeys[key] = storage.HasKey(key) ? storage.GetString(key) : null;
                storage.DeleteKey(key);
            }

            storage.Flush();
#if UNITY_EDITOR
            // Loop Blast > Dev > Play Level... may have left an override or the level list flag: the Game scene must start
            // its own level.
            savedOverride = SessionState.GetString(LevelSelection.EditorOverrideKey, string.Empty);
            savedPicker = SessionState.GetBool(LevelSelection.EditorPickerKey, false);
            SessionState.EraseString(LevelSelection.EditorOverrideKey);
            SessionState.EraseBool(LevelSelection.EditorPickerKey);
#endif
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(savedOverride))
            {
                SessionState.SetString(LevelSelection.EditorOverrideKey, savedOverride);
            }

            if (savedPicker)
            {
                SessionState.SetBool(LevelSelection.EditorPickerKey, true);
            }
#endif
            var empty = SceneManager.CreateScene(EmptySceneName);
            SceneManager.SetActiveScene(empty);
            foreach (var name in new[] { GameSceneName, MenuSceneName })
            {
                var scene = SceneManager.GetSceneByName(name);
                if (scene.IsValid() && scene.isLoaded)
                {
                    var unload = SceneManager.UnloadSceneAsync(scene);
                    while (unload != null && !unload.isDone)
                    {
                        yield return null;
                    }
                }
            }

            // After the scenes are gone, so nothing saves over the restored keys.
            foreach (var pair in savedKeys)
            {
                if (pair.Value == null)
                {
                    storage.DeleteKey(pair.Key);
                }
                else
                {
                    storage.SetString(pair.Key, pair.Value);
                }
            }

            storage.Flush();
        }

        [UnityTest]
        public IEnumerator HandPress_ReleasedWithoutAPause_PicksTheEntry()
        {
            yield return Load(GameSceneName);
            var bootstrap = Bootstrap();
            var entry = EnterHandMode(bootstrap);

            bootstrap.FeedHandPress(entry, true, true);
            var tap = bootstrap.FeedHandPress(entry, false, false);

            Assert.AreEqual(TapKind.HandEntry, tap.Kind, "a press and release on an entry picks it");
        }

        [UnityTest]
        public IEnumerator HandPress_HeldAcrossAPause_PicksNothingAfterResume()
        {
            yield return Load(GameSceneName);
            var bootstrap = Bootstrap();
            var entry = EnterHandMode(bootstrap);

            // Pressed and paused in one frame: the level polls the real pointer again only after the panel has closed.
            bootstrap.FeedHandPress(entry, true, true);
            Assert.IsTrue(bootstrap.PressPause(), "the pause panel opens");
            yield return null;
            yield return null;
            Assert.IsTrue(bootstrap.IsPaused);
            bootstrap.PressResume();
            var tap = bootstrap.FeedHandPress(entry, false, false);

            Assert.AreEqual(TapKind.None, tap.Kind, "the finger lifted after Resume picks nothing");
            Assert.AreEqual(BoosterMode.Hand, bootstrap.View.Mode, "Hand mode is still open");
        }

        [UnityTest]
        public IEnumerator PausePanel_ClosedDuringADrag_SavesTheVolume()
        {
            yield return Load(GameSceneName);
            var bootstrap = Bootstrap();
            Assert.IsTrue(bootstrap.PressPause(), "the pause panel opens");
            Assert.IsTrue(bootstrap.PausePanel.SetMusic(0f), "the slider moved and was not let go");
            Assert.IsTrue(bootstrap.PausePanel.SetEffects(0f));

            bootstrap.PressResume();

            var saved = SavedSettings();
            Assert.AreEqual(0f, saved.MusicVolume);
            Assert.AreEqual(0f, saved.EffectsVolume);
        }

        [UnityTest]
        public IEnumerator PausePanel_ClosedUnchanged_WritesNothing()
        {
            new SettingsStore(storage, SaveKeys.Settings, Debug.LogWarning).Save(new GameSettings(false, OffStepVolume, 1f));
            var text = storage.GetString(SaveKeys.Settings);
            yield return Load(GameSceneName);
            var bootstrap = Bootstrap();

            Assert.IsTrue(bootstrap.PressPause(), "the pause panel opens");
            yield return null;
            bootstrap.PressResume();

            Assert.AreEqual(text, storage.GetString(SaveKeys.Settings), "a volume between two steps is kept as it was");
        }

        [UnityTest]
        public IEnumerator MapSettings_ClosedDuringADrag_SavesTheVolume()
        {
            yield return Load(MenuSceneName);
            var appRoot = Object.FindAnyObjectByType<AppRoot>();
            Assert.IsNotNull(appRoot, "the Menu scene has its AppRoot");
            var frames = 0;
            while (appRoot.SettingsPanel == null && frames < MaxFrames)
            {
                // A map arrival (an intro card, the calendar) may be on top first: Back closes it.
                appRoot.PressSettings();
                if (appRoot.SettingsPanel == null)
                {
                    appRoot.PressBack();
                }

                frames++;
                yield return null;
            }

            Assert.IsNotNull(appRoot.SettingsPanel, "the settings panel opened");
            Assert.IsTrue(appRoot.SettingsPanel.SetMusic(0f), "the slider moved and was not let go");

            appRoot.PressBack();

            Assert.IsNull(appRoot.SettingsPanel, "Back closed the panel");
            Assert.AreEqual(0f, SavedSettings().MusicVolume);
        }

        private static IEnumerator Load(string sceneName)
        {
            var load = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            Assert.IsNotNull(load, $"the {sceneName} scene is in the build list");
            while (!load.isDone)
            {
                yield return null;
            }

            yield return null;
        }

        private static GameBootstrap Bootstrap()
        {
            var bootstrap = Object.FindAnyObjectByType<GameBootstrap>();
            Assert.IsNotNull(bootstrap, "the Game scene has its GameBootstrap");
            Assert.IsNotNull(bootstrap.Driver, "a level started");
            return bootstrap;
        }

        // Opens Hand mode and returns the centre of the first column's front cell there.
        private static Vector2 EnterHandMode(GameBootstrap bootstrap)
        {
            Assert.IsFalse(bootstrap.View.TryPressBooster(BoosterKind.Hand, out _), "Hand opens its mode and sends nothing yet");
            Assert.AreEqual(BoosterMode.Hand, bootstrap.View.Mode);
            return bootstrap.View.Queue.FrontCellCenter(0);
        }

        private GameSettings SavedSettings() => new SettingsStore(storage, SaveKeys.Settings, Debug.LogWarning).Load();
    }
}
