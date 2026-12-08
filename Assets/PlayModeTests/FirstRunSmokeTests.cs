using System.Collections;
using System.Collections.Generic;
using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LoopBlast.PlayModeTests
{
    /// <summary>
    /// The Module 50 first-run smoke test: from an empty save, as in a private browser window, the Menu starts a new
    /// player (level 1, "Player" with the name's avatar, 500 coins, 5 hearts) and the map's Play button loads level 1
    /// with its tutorial holding on the first step. Any logged error fails the test. The saved data keys are put aside
    /// and restored as in <see cref="MenuSmokeTests"/>. Unity only; not in the CI list.
    /// </summary>
    public sealed class FirstRunSmokeTests
    {
        private const string MenuSceneName = "Menu";
        private const string EmptySceneName = "LoopBlastFirstRunSmokeTestEmpty";
        private const int MaxFrames = 4000;
        private const int StartingCoins = 500;
        private const int StartingHearts = 5;
        private const string DefaultName = "Player";
        private const int DefaultNameAvatar = 4;

        private readonly PlayerPrefsTextStorage storage = new PlayerPrefsTextStorage();
        private Dictionary<string, string> savedKeys;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SetSaveAside();
            var load = SceneManager.LoadSceneAsync(MenuSceneName, LoadSceneMode.Single);
            Assert.IsNotNull(load, "the Menu scene is in the build list (Loop Blast > Setup Menu Scene)");
            while (!load.isDone)
            {
                yield return null;
            }

            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            var empty = SceneManager.CreateScene(EmptySceneName);
            SceneManager.SetActiveScene(empty);
            foreach (var name in new[] { AppRoot.GameSceneName, MenuSceneName })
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

            RestoreSaved();
        }

        [OneTimeTearDown]
        public void OneTimeTearDown() => RestoreSaved();

        [UnityTest]
        public IEnumerator FirstRun_EmptySave_PlayStartsLevel1WithItsTutorial()
        {
            var appRoot = Object.FindAnyObjectByType<AppRoot>();
            Assert.IsNotNull(appRoot, "the Menu scene has its AppRoot");
            var session = appRoot.Session;
            Assert.AreEqual(1, session.CurrentLevel, "a new player starts on level 1");
            Assert.AreEqual(StartingCoins, session.State.Wallet.Coins);
            Assert.AreEqual(StartingHearts, session.HeartCount);
            Assert.AreEqual(DefaultName, session.State.Profile.Name);
            Assert.AreEqual(DefaultNameAvatar, appRoot.PlayerAvatarIndex, "the default name's avatar");
            Assert.IsTrue(storage.HasKey(SaveKeys.MetaState), "the first run saved the new player");
            Assert.IsFalse(storage.HasKey(SaveKeys.Settings), "settings are written only when one changes");
            Assert.IsTrue(appRoot.Map.IsPlayButtonShown);

            appRoot.PressPlayButton();
            GameBootstrap bootstrap = null;
            var frames = 0;
            while ((bootstrap == null || bootstrap.Driver == null) && frames < MaxFrames)
            {
                frames++;
                yield return null;
                bootstrap = Object.FindAnyObjectByType<GameBootstrap>();
            }

            Assert.IsNotNull(bootstrap?.Driver, "Play loaded the Game scene and started a level");
            Assert.AreEqual("level_001", bootstrap.Level.Id);
            var tutorial = bootstrap.Tutorial;
            Assert.IsNotNull(tutorial, "a campaign level has its tutorial");
            Assert.IsTrue(tutorial.HasTutorial);
            Assert.AreEqual(0, tutorial.StepIndex, "the first step");
            Assert.IsTrue(tutorial.IsHoldingSim, "step 1 waits for its tap");
            yield return null;
            Assert.IsTrue(bootstrap.IsTutorialDimmed, "the dim shows");
        }

        private void SetSaveAside()
        {
            if (savedKeys != null)
            {
                return;
            }

            savedKeys = new Dictionary<string, string>();
            foreach (var key in SaveKeys.All())
            {
                savedKeys[key] = storage.HasKey(key) ? storage.GetString(key) : null;
                storage.DeleteKey(key);
            }

            storage.Flush();
        }

        private void RestoreSaved()
        {
            if (savedKeys == null)
            {
                return;
            }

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
            savedKeys = null;
        }
    }
}
