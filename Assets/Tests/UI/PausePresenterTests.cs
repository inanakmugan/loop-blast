using LoopBlast.Platform;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    // Module 32: the pause panel of a level and the settings panel of the map, and the level loop's Restart and
    // Return behind the pause panel (free on levels 1 to 3, D65 and the plan answer; a lost attempt elsewhere).
    public sealed class PausePresenterTests
    {
        private const float Step = 0.05f;
        private const float Tolerance = 1e-5f;

        [Test]
        public void ForLevel_Campaign_ResumeRestartAndMapNoCredits()
        {
            var presenter = PausePresenter.ForLevel(LevelRun.Campaign, "1.0", Step);

            Assert.AreEqual(PausePresenter.PauseTitle, presenter.Title);
            Assert.IsTrue(presenter.HasResume);
            Assert.IsTrue(presenter.HasRestart);
            Assert.IsTrue(presenter.HasReturn);
            Assert.AreEqual(PausePresenter.MapLabel, presenter.ReturnLabel);
            Assert.IsFalse(presenter.HasCredits);
            Assert.AreEqual("Version 1.0", presenter.VersionText);
        }

        [Test]
        public void ForLevel_LevelList_ReturnGoesToTheList()
        {
            var presenter = PausePresenter.ForLevel(LevelRun.LevelList, "1.0", Step);

            Assert.IsTrue(presenter.HasReturn);
            Assert.AreEqual(PausePresenter.LevelsLabel, presenter.ReturnLabel);
        }

        [Test]
        public void ForLevel_Direct_ReturnHidden()
        {
            var presenter = PausePresenter.ForLevel(LevelRun.Direct, "1.0", Step);

            Assert.IsTrue(presenter.HasRestart);
            Assert.IsFalse(presenter.HasReturn, "a Game scene started alone has no map");
        }

        [Test]
        public void ForMap_SettingsWithoutRestartAndReturnPlusCredits()
        {
            var presenter = PausePresenter.ForMap("2.3", Step);

            Assert.AreEqual(PausePresenter.SettingsTitle, presenter.Title);
            Assert.IsFalse(presenter.HasResume);
            Assert.IsFalse(presenter.HasRestart);
            Assert.IsFalse(presenter.HasReturn);
            Assert.IsTrue(presenter.HasCredits);
            Assert.AreEqual("Version 2.3", presenter.VersionText);
        }

        // Module 50: the map's settings panel offers Level Select in every build; a level's pause panel never does.
        [Test]
        public void HasLevelSelect_MapOnly()
        {
            Assert.IsTrue(PausePresenter.ForMap("1.0", Step).HasLevelSelect);
            Assert.IsFalse(PausePresenter.ForLevel(LevelRun.Campaign, "1.0", Step).HasLevelSelect);
            Assert.IsFalse(PausePresenter.ForLevel(LevelRun.FreePlay, "1.0", Step).HasLevelSelect);
            Assert.AreEqual("Level Select", PausePresenter.LevelSelectLabel);
        }

        // Module 50: a free play level's pause panel: Resume, Restart, and Return to Level Select.
        [Test]
        public void ForLevel_FreePlay_ReturnGoesToLevelSelect()
        {
            var presenter = PausePresenter.ForLevel(LevelRun.FreePlay, "1.0", Step);

            Assert.IsTrue(presenter.HasResume);
            Assert.IsTrue(presenter.HasRestart);
            Assert.IsTrue(presenter.HasReturn);
            Assert.AreEqual(PausePresenter.LevelSelectLabel, presenter.ReturnLabel);
            Assert.IsFalse(presenter.HasCredits);
        }

        [TestCase(0f, 0f)]
        [TestCase(0.024f, 0f)]
        [TestCase(0.025f, 0.05f)]
        [TestCase(0.26f, 0.25f)]
        [TestCase(0.5f, 0.5f)]
        [TestCase(0.974f, 0.95f)]
        [TestCase(0.98f, 1f)]
        [TestCase(1f, 1f)]
        [TestCase(-3f, 0f)]
        [TestCase(7f, 1f)]
        [TestCase(float.NaN, 0f)]
        public void Snap_RoundsToTheSliderStepAndClamps(float raw, float expected)
        {
            Assert.That(PausePresenter.ForMap("1", Step).Snap(raw), Is.EqualTo(expected).Within(Tolerance));
        }

        [Test]
        public void SetMusic_ChangedOnlyWhenTheSnappedValueMoves()
        {
            var presenter = PausePresenter.ForMap("1", Step);
            presenter.Load(false, 0.5f, 1f);

            Assert.IsFalse(presenter.SetMusic(0.51f), "0.51 snaps to 0.5, as shown");
            Assert.IsTrue(presenter.SetMusic(0.53f));
            Assert.That(presenter.MusicVolume, Is.EqualTo(0.55f).Within(Tolerance));
            Assert.That(presenter.EffectsVolume, Is.EqualTo(1f).Within(Tolerance), "effects untouched");
        }

        [Test]
        public void SetEffects_SnapsAndKeepsMusic()
        {
            var presenter = PausePresenter.ForMap("1", Step);
            presenter.Load(false, 0.3f, 1f);

            Assert.IsTrue(presenter.SetEffects(0.11f));

            Assert.That(presenter.EffectsVolume, Is.EqualTo(0.1f).Within(Tolerance));
            Assert.That(presenter.MusicVolume, Is.EqualTo(0.3f).Within(Tolerance));
        }

        [Test]
        public void Load_SnapsSavedValues()
        {
            var presenter = PausePresenter.ForMap("1", Step);

            presenter.Load(true, 0.333f, 0.666f);

            Assert.IsTrue(presenter.IsMuted);
            Assert.That(presenter.MusicVolume, Is.EqualTo(0.35f).Within(Tolerance));
            Assert.That(presenter.EffectsVolume, Is.EqualTo(0.65f).Within(Tolerance));
        }

        [Test]
        public void ToggleSound_FlipsAndLabels()
        {
            var presenter = PausePresenter.ForLevel(LevelRun.Direct, "1", Step);
            presenter.Load(false, 1f, 1f);
            Assert.AreEqual(PausePresenter.OnText, presenter.SoundText);

            Assert.IsTrue(presenter.ToggleSound());
            Assert.AreEqual(PausePresenter.OffText, presenter.SoundText);
            Assert.IsFalse(presenter.ToggleSound());
        }

        [TestCase(0f)]
        [TestCase(-0.1f)]
        [TestCase(1.5f)]
        public void Constructor_InvalidStep_Throws(float step)
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => PausePresenter.ForMap("1", step));
        }

        // D65: Restart on levels 1 to 3 is free: no heart, the attempt stays pending.
        [Test]
        public void Restart_Level2_FreeAndInPlace()
        {
            var t = new UiTestSession();
            t.WinLevels(1);
            var loop = new LevelLoopPresenter(t.Session);
            Assert.AreEqual(PlayOutcome.Started, loop.Play(2));

            Assert.AreEqual(AfterLevel.RestartInPlace, loop.Restart());

            Assert.AreEqual(5, t.Session.HeartCount);
            Assert.AreEqual(2, t.Session.State.PendingAttempt);
        }

        [Test]
        public void Restart_Level4_CostsAHeartAndStartsAgain()
        {
            var t = new UiTestSession();
            t.WinLevels(3);
            var loop = new LevelLoopPresenter(t.Session);
            Assert.AreEqual(PlayOutcome.Started, loop.Play(4));

            Assert.AreEqual(AfterLevel.RestartInPlace, loop.Restart());

            Assert.AreEqual(4, t.Session.HeartCount, "a lost attempt");
            Assert.AreEqual(4, t.Session.State.PendingAttempt, "the new attempt is pending");
        }

        // Plan answer 4: Return to map is free on levels 1 to 3 like Restart; the attempt is cleared without a heart.
        [Test]
        public void LeaveToMap_Level2_FreeAndAttemptCleared()
        {
            var t = new UiTestSession();
            t.WinLevels(1);
            var loop = new LevelLoopPresenter(t.Session);
            loop.Play(2);

            Assert.AreEqual(AfterLevel.ShowMap, loop.LeaveToMap());

            Assert.AreEqual(5, t.Session.HeartCount);
            Assert.AreEqual(MetaState.NoPendingAttempt, t.Session.State.PendingAttempt);
            Assert.AreEqual(0, loop.ActiveLevel);
        }

        [Test]
        public void LeaveToMap_Level4_RecordsTheLossOnce()
        {
            var t = new UiTestSession();
            t.WinLevels(3);
            var loop = new LevelLoopPresenter(t.Session);
            loop.Play(4);

            loop.LeaveToMap();
            loop.LeaveToMap();

            Assert.AreEqual(4, t.Session.HeartCount, "one heart, once");
            Assert.AreEqual(MetaState.NoPendingAttempt, t.Session.State.PendingAttempt);
        }

        [Test]
        public void LeaveToMap_AfterAFreeRestart_StillFree()
        {
            var t = new UiTestSession();
            var loop = new LevelLoopPresenter(t.Session);
            loop.Play(1);
            loop.Restart();

            loop.LeaveToMap();

            Assert.AreEqual(5, t.Session.HeartCount);
            Assert.AreEqual(MetaState.NoPendingAttempt, t.Session.State.PendingAttempt);
        }

        [Test]
        public void LeaveToMap_Level4_NextSessionCountsNoSecondLoss()
        {
            var t = new UiTestSession();
            t.WinLevels(3);
            var loop = new LevelLoopPresenter(t.Session);
            loop.Play(4);
            loop.LeaveToMap();

            var reloaded = t.NewSession();

            Assert.AreEqual(MetaState.NoPendingAttempt, reloaded.RecoveredLossLevel);
            Assert.AreEqual(4, reloaded.HeartCount);
        }
    }
}
