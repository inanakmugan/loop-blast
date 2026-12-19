using System.Collections;
using System.Collections.Generic;
using LoopBlast.Meta;
using LoopBlast.Runtime;
using LoopBlast.Simulation;
using LoopBlast.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LoopBlast.PlayModeTests
{
    /// <summary>
    /// The Module 35 smoke tests: from a fresh save, level 1 plays its forced steps (the simulation waits on
    /// a Tap step) and then on to the win; a tap away from the target closes them (D87);
    /// a restart in the middle of the tutorial repeats the unfinished chain; the
    /// first Door level opens its New Feature card once; the Hand level opens its
    /// booster card with the free booster and then the hand on the button. Any logged error fails a test. The
    /// saved data keys are put aside and restored as in <see cref="MenuSmokeTests"/>. Unity only; not in the CI list.
    /// </summary>
    public sealed class TutorialSmokeTests
    {
        private const string MenuSceneName = "Menu";
        private const string EmptySceneName = "LoopBlastTutorialSmokeTestEmpty";
        private const int MaxFrames = 4000;
        private const int HeldFrames = 20;
        private const int DoorLevel = 16;
        private const int HandLevel = 6;

        private readonly PlayerPrefsTextStorage storage = new PlayerPrefsTextStorage();
        private Dictionary<string, string> savedKeys;
        private float savedCaptureDeltaTime;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            savedCaptureDeltaTime = Time.captureDeltaTime;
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
            Time.captureDeltaTime = savedCaptureDeltaTime;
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
        public IEnumerator Tutorial_FreshSaveLevel001_StepsThenWon()
        {
            var appRoot = Object.FindAnyObjectByType<AppRoot>();
            Assert.IsNotNull(appRoot, "the Menu scene has its AppRoot");
            Assert.AreEqual(1, appRoot.Session.CurrentLevel, "a new player starts on level 1");
            appRoot.TapCurrentNode();
            var frames = 0;
            GameBootstrap bootstrap = null;
            while ((bootstrap == null || bootstrap.Driver == null) && frames < MaxFrames)
            {
                frames++;
                yield return null;
                bootstrap = Object.FindAnyObjectByType<GameBootstrap>();
            }

            Assert.IsNotNull(bootstrap?.Driver, "Play loaded the Game scene and started a level");
            var driver = bootstrap.Driver;
            Time.captureDeltaTime = (float)SimConfig.DefaultMaxStepsPerFrame / bootstrap.Config.TicksPerSecond;
            var tutorial = bootstrap.Tutorial;
            Assert.IsNotNull(tutorial, "a campaign level has its tutorial");
            Assert.AreEqual(0, tutorial.StepIndex);
            Assert.IsTrue(tutorial.IsHoldingSim, "step 1 waits for its tap");

            for (var i = 0; i < HeldFrames; i++)
            {
                frames++;
                yield return null;
            }

            Assert.AreEqual(0, driver.Sim.State.Tick, "no tick while the step waits");
            Assert.IsTrue(bootstrap.IsTutorialDimmed, "the dim shows");
            Assert.IsTrue(bootstrap.PressGameplayTap(TapKind.Column, 0), "the target column takes the tap");
            while (tutorial.StepIndex < 2 && frames < MaxFrames)
            {
                frames++;
                yield return null;
            }

            Assert.AreEqual(2, tutorial.StepIndex, "the wait ended when the Shooter parked");
            Assert.IsTrue(tutorial.IsHoldingSim);
            yield return null;
            var heldTick = driver.Sim.State.Tick;
            for (var i = 0; i < HeldFrames; i++)
            {
                frames++;
                yield return null;
            }

            Assert.AreEqual(heldTick, driver.Sim.State.Tick, "the Slot step holds the simulation");
            Assert.IsTrue(bootstrap.PressGameplayTap(TapKind.Slot, 0));
            Assert.IsTrue(tutorial.IsComplete);
            Assert.AreEqual(3, appRoot.Session.Tutorials.StepsDone(1), "every step saved");

            while (driver.IsRunning && frames < MaxFrames)
            {
                var input = PlayOn(driver.Sim.State);
                if (input.HasValue)
                {
                    driver.Enqueue(input.Value);
                }

                frames++;
                yield return null;
            }

            Assert.AreEqual(SimPhase.Won, driver.Sim.State.Phase);
            while (!bootstrap.IsResultShown && frames < MaxFrames)
            {
                frames++;
                yield return null;
            }

            Assert.AreEqual(ScreenId.WinResult, bootstrap.TopDialog);
            bootstrap.PressResultButton();
            while (appRoot.IsInLevel && frames < MaxFrames)
            {
                frames++;
                yield return null;
            }

            Assert.AreEqual(2, appRoot.Session.CurrentLevel);
        }

        // D87: one tap away from the target closes the first step with its chain, without acting, and the level goes on.
        [UnityTest]
        public IEnumerator Tutorial_TapAwayFromTheTarget_ClosesTheChainAndTheLevelGoesOn()
        {
            var appRoot = Object.FindAnyObjectByType<AppRoot>();
            Assert.IsNotNull(appRoot);
            var bootstrap = default(GameBootstrap);
            yield return Play(appRoot, b => bootstrap = b);
            var driver = bootstrap.Driver;
            var tutorial = bootstrap.Tutorial;
            Time.captureDeltaTime = (float)SimConfig.DefaultMaxStepsPerFrame / bootstrap.Config.TicksPerSecond;
            Assert.IsTrue(bootstrap.IsTutorialDimmed, "the first step shows");
            Assert.AreEqual(0, driver.Sim.State.Tick);

            Assert.IsFalse(bootstrap.PressGameplayTap(TapKind.Column, 1), "the tap only closes the step");
            for (var i = 0; i < HeldFrames; i++)
            {
                yield return null;
            }

            Assert.IsFalse(tutorial.IsShowing);
            Assert.IsFalse(bootstrap.IsTutorialDimmed, "the dim is gone");
            Assert.AreEqual(3, appRoot.Session.Tutorials.StepsDone(1), "the whole chain is saved as done");
            Assert.Greater(driver.Sim.State.Tick, 0, "the simulation runs");
            Assert.AreEqual(driver.Sim.State.TrayCount, driver.Sim.State.FreeTrays, "nothing was launched");

            Assert.IsTrue(bootstrap.PressGameplayTap(TapKind.Column, 0), "the next tap plays");
            var frames = 0;
            while (!driver.Sim.State.CanRelaunch(0) && frames < MaxFrames)
            {
                frames++;
                Assert.IsFalse(tutorial.IsShowing);
                yield return null;
            }

            Assert.IsTrue(driver.Sim.State.CanRelaunch(0), "the Shooter parked");
            yield return null;
            Assert.IsFalse(tutorial.IsShowing, "the Slot step was skipped with its chain");
            Assert.IsFalse(bootstrap.IsTutorialDimmed);
        }

        // D65: a forced step not finished repeats after a restart, from the start of its chain (plan review answer 3).
        [UnityTest]
        public IEnumerator Tutorial_RestartMidTutorial_RepeatsTheUnfinishedChain()
        {
            var appRoot = Object.FindAnyObjectByType<AppRoot>();
            Assert.IsNotNull(appRoot);
            appRoot.TapCurrentNode();
            var frames = 0;
            GameBootstrap bootstrap = null;
            while ((bootstrap == null || bootstrap.Driver == null) && frames < MaxFrames)
            {
                frames++;
                yield return null;
                bootstrap = Object.FindAnyObjectByType<GameBootstrap>();
            }

            Assert.IsNotNull(bootstrap?.Driver);
            Time.captureDeltaTime = (float)SimConfig.DefaultMaxStepsPerFrame / bootstrap.Config.TicksPerSecond;
            Assert.IsTrue(bootstrap.PressGameplayTap(TapKind.Column, 0));
            for (var i = 0; i < HeldFrames; i++)
            {
                frames++;
                yield return null;
            }

            Assert.AreEqual(1, bootstrap.Tutorial.StepIndex, "the wait step shows");
            Assert.Greater(bootstrap.Driver.Sim.State.Tick, 0, "and the simulation runs");
            Assert.IsTrue(bootstrap.PressPause(), "plan review answer 1: the pause button stays usable during a step");
            yield return null;
            Assert.IsTrue(bootstrap.PressPauseRestart(), "level 1 restarts for free, no warning");
            yield return null;

            var tutorial = bootstrap.Tutorial;
            Assert.IsNotNull(tutorial);
            Assert.AreEqual(0, tutorial.StepIndex, "the chain starts over");
            Assert.IsTrue(tutorial.IsHoldingSim);
            Assert.AreEqual(0, bootstrap.Driver.Sim.State.Tick);
            Assert.AreEqual(1, appRoot.Session.Tutorials.StepsDone(1), "the finished step stays saved");
        }

        [UnityTest]
        public IEnumerator Tutorial_DoorLevel_FeatureCardOnceThenPlay()
        {
            var appRoot = Object.FindAnyObjectByType<AppRoot>();
            appRoot.DevSetCurrentLevel(DoorLevel);

            // Module 36: past the daily rewards unlock the calendar would open over the map.
            appRoot.DismissMapArrivals();
            var bootstrap = default(GameBootstrap);
            yield return Play(appRoot, b => bootstrap = b);

            Assert.AreEqual(ScreenId.FeatureCard, bootstrap.TopDialog, "the New Feature card opens before play");
            Assert.IsTrue(bootstrap.IsPaused, "the card holds the level");
            Assert.Greater(bootstrap.IntroPartsShown, 0, "the picture is drawn from the game's sprites");
            Assert.IsTrue(bootstrap.PressIntroCard());
            yield return null;

            Assert.AreEqual(ScreenId.Level, bootstrap.TopDialog);
            Assert.IsTrue(appRoot.Session.Tutorials.IsFeatureCardSeen(Feature.Door, DoorLevel));
            bootstrap.Restart();
            yield return null;
            Assert.AreEqual(ScreenId.Level, bootstrap.TopDialog, "a retry shows nothing");
        }

        [UnityTest]
        public IEnumerator Tutorial_HandLevel_BoosterCardThenTheHand()
        {
            var appRoot = Object.FindAnyObjectByType<AppRoot>();
            appRoot.DevSetCurrentLevel(HandLevel);
            appRoot.DismissMapArrivals();
            var bootstrap = default(GameBootstrap);
            yield return Play(appRoot, b => bootstrap = b);

            Assert.AreEqual(ScreenId.BoosterCard, bootstrap.TopDialog);
            Assert.AreEqual(1, appRoot.Session.State.Boosters.Count(BoosterId.Hand), "the booster count is 1");
            Assert.IsTrue(bootstrap.PressIntroCard());
            yield return null;

            Assert.AreEqual(ScreenId.Level, bootstrap.TopDialog);
            Assert.IsTrue(bootstrap.IsBoosterHintShown, "the hand rests on the button");
            Assert.IsTrue(appRoot.Session.Tutorials.IsBoosterCardSeen(BoosterId.Hand, HandLevel));
        }

        private static IEnumerator Play(AppRoot appRoot, System.Action<GameBootstrap> found)
        {
            appRoot.TapCurrentNode();
            var frames = 0;
            GameBootstrap bootstrap = null;
            while ((bootstrap == null || bootstrap.Driver == null) && frames < MaxFrames)
            {
                frames++;
                yield return null;
                bootstrap = Object.FindAnyObjectByType<GameBootstrap>();
            }

            Assert.IsNotNull(bootstrap?.Driver, "Play loaded the Game scene and started a level");
            yield return null;
            found(bootstrap);
        }

        // Relaunch the lowest Slot that can go, else the next launchable front column; one tap per frame.
        private static SimInput? PlayOn(SimState state)
        {
            if (state.FreeTrays == 0)
            {
                return null;
            }

            for (var slot = 0; slot < state.SlotCount; slot++)
            {
                if (state.CanRelaunch(slot))
                {
                    return SimInput.LaunchFromSlot(slot);
                }
            }

            for (var column = 0; column < state.Queue.ColumnCount; column++)
            {
                if (state.Queue.IsFrontGroupLaunchable(column))
                {
                    return SimInput.LaunchFromQueue(column);
                }
            }

            return null;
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
