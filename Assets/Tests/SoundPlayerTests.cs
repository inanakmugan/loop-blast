using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 33 follow-up, regression: leaving Play mode destroys every scene in no fixed order, so the Game scene's
    /// GameBootstrap could stop the app root's sound after its AudioSources were destroyed (MissingReferenceException
    /// in SoundPlayer.StopEffects). Every SoundPlayer method must be safe on destroyed sources.
    /// </summary>
    public sealed class SoundPlayerTests
    {
        private SoundConfig config;
        private GameObject owner;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<SoundConfig>();
            owner = new GameObject("SoundPlayerTestsOwner");
        }

        [TearDown]
        public void TearDown()
        {
            if (owner != null)
            {
                Object.DestroyImmediate(owner);
            }

            Object.DestroyImmediate(config);
            AudioListener.volume = 1f;
            AudioListener.pause = false;
        }

        [Test]
        public void IsAlive_UntilItsObjectIsDestroyed()
        {
            var sound = new SoundPlayer(owner.transform, config, false);
            Assert.IsTrue(sound.IsAlive);

            Object.DestroyImmediate(owner);

            Assert.IsFalse(sound.IsAlive);
        }

        [Test]
        public void EveryMethod_AfterTheSourcesWereDestroyed_DoesNotThrow()
        {
            var sound = new SoundPlayer(owner.transform, config, false);
            Object.DestroyImmediate(owner);

            Assert.DoesNotThrow(() =>
            {
                sound.Play(SoundCue.UiTap);
                sound.StopEffects();
                sound.StartMusic();
                sound.OnUserGesture();
                sound.DuckMusic();
                sound.RestoreMusic();
                sound.Update(0.1f);
                sound.SetVolumes(0.5f, 0.5f);
                sound.SetMuted(true);
                sound.Dispose();
            });
        }
    }
}
