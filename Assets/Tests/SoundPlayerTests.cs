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
                sound.StartJet();
                sound.SetJetLevel(1f);
                sound.StopJet();
                sound.Dispose();
            });
        }

        // Module 50 device fixes: the jet has its own source, made with the pool; a flight adds nothing, and the volume is
        // the cue's volume times the effects volume times the envelope's level.
        [Test]
        public void Jet_OwnSourceMadeOnceVolumeFollowsTheLevel()
        {
            const int SampleRate = 44100;
            var clip = AudioClip.Create("JetTestClip", SampleRate, 1, SampleRate, false);
            try
            {
                var serialized = new UnityEditor.SerializedObject(config);
                serialized.FindProperty("cues").GetArrayElementAtIndex((int)SoundCue.SuperShooter).FindPropertyRelative("clip").objectReferenceValue = clip;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                var sound = new SoundPlayer(owner.transform, config, false);
                var sources = owner.GetComponentsInChildren<AudioSource>().Length;
                Assert.AreEqual(config.VoiceCount + 2, sources, "the voices, the music and the jet");
                sound.SetVolumes(1f, 0.5f);
                var cueVolume = config.Cue(SoundCue.SuperShooter).Volume;

                sound.StartJet();
                var jet = JetSource(clip);
                Assert.IsNotNull(jet, "one source holds the jet's clip");
                Assert.IsTrue(jet.loop, "the jet loops under a flight of any length");
                Assert.AreEqual(0f, jet.volume, "it starts silent and fades in");
                sound.SetJetLevel(0.5f);
                Assert.AreEqual(cueVolume * 0.5f * 0.5f, jet.volume, 1e-5f);
                sound.SetJetLevel(2f);
                Assert.AreEqual(cueVolume * 0.5f, jet.volume, 1e-5f, "the level is clamped to 1");
                sound.StopJet();

                Assert.AreEqual(0f, jet.volume);
                Assert.IsFalse(jet.isPlaying);
                Assert.AreEqual(sources, owner.GetComponentsInChildren<AudioSource>().Length, "nothing created by a flight");
            }
            finally
            {
                Object.DestroyImmediate(clip);
            }
        }

        private AudioSource JetSource(AudioClip clip)
        {
            foreach (var source in owner.GetComponentsInChildren<AudioSource>())
            {
                if (source.clip == clip)
                {
                    return source;
                }
            }

            return null;
        }
    }
}
