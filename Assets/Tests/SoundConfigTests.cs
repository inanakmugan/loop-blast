using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.Tests
{
    public sealed class SoundConfigTests
    {
        private const float Tolerance = 1e-6f;
        private const string ShippedConfigResource = "SoundConfig";
        private SoundConfig config;

        [SetUp]
        public void SetUp() => config = ScriptableObject.CreateInstance<SoundConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        [Test]
        public void DefaultCues_EveryCueInOrder()
        {
            var table = SoundConfig.DefaultCues();
            Assert.AreEqual(SoundCues.Count, table.Length);
            for (var i = 0; i < table.Length; i++)
            {
                Assert.AreEqual((SoundCue)i, table[i].Cue);
            }
        }

        // Module 23 spec defaults.
        [Test]
        public void Defaults_FrequentCues_MatchTheSpec()
        {
            AssertCue(SoundCue.Shot, 0.5f, 0.06f, 0.045f, 3, SoundConfig.ShotPriority);
            AssertCue(SoundCue.CubePop, 0.6f, 0.08f, 0.04f, 3, SoundConfig.ImpactPriority);
            AssertCue(SoundCue.Refill, 0.5f, 0.06f, 0.05f, 2, SoundConfig.ImpactPriority);
            AssertCue(SoundCue.ElementHit, 0.6f, 0.06f, 0.05f, 2, SoundConfig.ImpactPriority);
        }

        [Test]
        public void Defaults_Jingles_LoudNoSpreadOneVoiceTopPriority()
        {
            AssertCue(SoundCue.Win, 0.9f, 0f, 0.05f, 1, SoundConfig.ResultPriority);
            AssertCue(SoundCue.Loss, 0.9f, 0f, 0.05f, 1, SoundConfig.ResultPriority);
        }

        [Test]
        public void Defaults_EveryOtherCue_MatchTheSpec()
        {
            var others = new[]
            {
                SoundCue.Launch, SoundCue.Park, SoundCue.Vanish, SoundCue.IceBreak, SoundCue.KeyFly, SoundCue.Unlock, SoundCue.SurpriseFlip,
                SoundCue.TubeAdvance, SoundCue.SlotsFull, SoundCue.TrayAdded, SoundCue.Booster, SoundCue.UiTap
            };
            foreach (var cue in others)
            {
                AssertCue(cue, 0.7f, 0.04f, 0.05f, 2, SoundConfig.DefaultPriority);
            }
        }

        // Module 50 device fixes: super_shooter is the Super bot's jet loop, under the shots, at its own pitch.
        [Test]
        public void Defaults_SuperShooterJet_UnderTheShotsNoSpread()
        {
            AssertCue(SoundCue.SuperShooter, 0.3f, 0f, 0.05f, 1, SoundConfig.DefaultPriority);
            Assert.Less(SoundConfig.DefaultFor(SoundCue.SuperShooter).Volume, SoundConfig.DefaultFor(SoundCue.Shot).Volume);
        }

        [Test]
        public void Defaults_GeneratedSoundFades_FromConfig()
        {
            Assert.AreEqual(0.005f, config.GeneratedFadeInSeconds, Tolerance);
            Assert.AreEqual(0.02f, config.GeneratedFadeOutSeconds, Tolerance);
        }

        [Test]
        public void Validate_FadeNotAboveZero_Named()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("generatedFadeInSeconds").floatValue = 0f;
            serialized.FindProperty("generatedFadeOutSeconds").floatValue = -1f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var errors = string.Join(" ", config.Validate());

            StringAssert.Contains("generatedFadeInSeconds", errors);
            StringAssert.Contains("generatedFadeOutSeconds", errors);
        }

        [Test]
        public void Defaults_VoicesAndMusic_MatchTheSpec()
        {
            Assert.AreEqual(8, config.VoiceCount);
            Assert.AreEqual(0.35f, config.MusicVolume, Tolerance);
            Assert.AreEqual(0.1f, config.MusicDuckVolume, Tolerance);
            Assert.AreEqual(0.2f, config.MusicDuckSeconds, Tolerance);
            Assert.AreEqual(0.5f, config.MusicRestoreSeconds, Tolerance);
        }

        [Test]
        public void Priorities_JinglesAboveEveryOtherCue_ShotLowest()
        {
            for (var i = 0; i < SoundCues.Count; i++)
            {
                var cue = (SoundCue)i;
                var priority = SoundConfig.DefaultFor(cue).Priority;
                if (cue != SoundCue.Win && cue != SoundCue.Loss)
                {
                    Assert.Less(priority, SoundConfig.ResultPriority, cue.ToString());
                }

                if (cue != SoundCue.Shot)
                {
                    Assert.Greater(priority, SoundConfig.ShotPriority, cue.ToString());
                }
            }
        }

        [Test]
        public void Validate_DefaultsWithoutClips_ReportsOnlyTheMissingClips()
        {
            var errors = config.Validate();
            Assert.AreEqual(SoundCues.Count + 1, errors.Count, string.Join("\n", errors));
            foreach (var error in errors)
            {
                StringAssert.Contains("clip", error.ToLowerInvariant());
            }
        }

        [Test]
        public void Validate_VolumeAboveOne_IsReported()
        {
            SetCueValue(SoundCue.Launch, "volume", 1.5f);
            AssertHasError("cues[3] (launch).volume");
        }

        [Test]
        public void Validate_ZeroInterval_IsReported()
        {
            SetCueValue(SoundCue.Shot, "minIntervalSeconds", 0f);
            AssertHasError("cues[0] (shot).minIntervalSeconds");
        }

        [Test]
        public void Validate_ZeroCap_IsReported()
        {
            var serialized = new SerializedObject(config);
            serialized.FindProperty("cues").GetArrayElementAtIndex((int)SoundCue.CubePop).FindPropertyRelative("maxVoices").intValue = 0;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssertHasError("cues[1] (cube_pop).maxVoices");
        }

        [Test]
        public void Validate_PitchSpreadOfOne_IsReported()
        {
            SetCueValue(SoundCue.Park, "pitchSpread", 1f);
            AssertHasError("cues[4] (park).pitchSpread");
        }

        [Test]
        public void Validate_MissingCue_IsReported()
        {
            var serialized = new SerializedObject(config);
            serialized.FindProperty("cues").arraySize = SoundCues.Count - 1;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssertHasError("cues must hold");
        }

        [Test]
        public void Validate_CueOutOfOrder_IsReported()
        {
            var serialized = new SerializedObject(config);
            serialized.FindProperty("cues").GetArrayElementAtIndex(0).FindPropertyRelative("cue").intValue = (int)SoundCue.Win;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssertHasError("SoundCue order");
        }

        [Test]
        public void Validate_ZeroVoiceCount_IsReported()
        {
            var serialized = new SerializedObject(config);
            serialized.FindProperty("voiceCount").intValue = 0;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssertHasError("voiceCount");
        }

        // Exit check 2: after Loop Blast > Setup Game Scene the shipped asset has every clip and is valid.
        [Test]
        public void ShippedConfig_AfterSetupGameScene_HasEveryClipAndIsValid()
        {
            var shipped = Resources.Load<SoundConfig>(ShippedConfigResource);
            Assert.IsNotNull(shipped, "Assets/Resources/SoundConfig.asset is missing; run Loop Blast > Setup Game Scene.");
            for (var i = 0; i < SoundCues.Count; i++)
            {
                var cue = (SoundCue)i;
                var clip = shipped.Cue(cue).Clip;
                Assert.IsNotNull(clip, cue.ToString());
                Assert.AreEqual(SoundCues.FileName(cue), clip.name);
            }

            Assert.IsNotNull(shipped.MusicClip);
            CollectionAssert.IsEmpty(shipped.Validate());
        }

        private void AssertCue(SoundCue cue, float volume, float spread, float interval, int cap, int priority)
        {
            var settings = config.Cue(cue);
            Assert.AreEqual(cue, settings.Cue);
            Assert.AreEqual(volume, settings.Volume, Tolerance, cue + " volume");
            Assert.AreEqual(spread, settings.PitchSpread, Tolerance, cue + " spread");
            Assert.AreEqual(interval, settings.MinIntervalSeconds, Tolerance, cue + " interval");
            Assert.AreEqual(cap, settings.MaxVoices, cue + " cap");
            Assert.AreEqual(priority, settings.Priority, cue + " priority");
        }

        private void SetCueValue(SoundCue cue, string field, float value)
        {
            var serialized = new SerializedObject(config);
            serialized.FindProperty("cues").GetArrayElementAtIndex((int)cue).FindPropertyRelative(field).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private void AssertHasError(string fragment)
        {
            var errors = config.Validate();
            Assert.IsTrue(errors.Exists(error => error.Contains(fragment)), $"No error containing '{fragment}' in:\n{string.Join("\n", errors)}");
        }
    }
}
