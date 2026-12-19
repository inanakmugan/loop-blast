using LoopBlast.EditorTools;
using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// The shipped music: SoundConfig plays the clip Setup Game Scene assigns, the music folder holds no other clip
    /// (no leftover candidate or old track in the build's reach), and the clip carries the music import settings.
    /// </summary>
    public sealed class MusicClipTests
    {
        private const string ShippedConfigResource = "SoundConfig";
        private const string AndroidPlatform = "Android";
        private const float QualityTolerance = 1e-4f;

        [Test]
        public void ShippedConfig_MusicClip_IsTheSceneSetupMusicClip()
        {
            var shipped = Resources.Load<SoundConfig>(ShippedConfigResource);
            Assert.IsNotNull(shipped, "Assets/Resources/SoundConfig.asset is missing; run Loop Blast > Setup Game Scene.");
            Assert.AreEqual(SceneSetup.MusicClipPath, AssetDatabase.GetAssetPath(shipped.MusicClip));
        }

        [Test]
        public void MusicFolder_HoldsOnlyTheMusicClip()
        {
            var guids = AssetDatabase.FindAssets("t:AudioClip", new[] { AudioImportSettings.MusicFolder });
            var paths = new string[guids.Length];
            for (var i = 0; i < guids.Length; i++)
            {
                paths[i] = AssetDatabase.GUIDToAssetPath(guids[i]);
            }

            CollectionAssert.AreEqual(new[] { SceneSetup.MusicClipPath }, paths);
        }

        [Test]
        public void MusicClip_Importer_HasTheMusicSettings()
        {
            var importer = AssetImporter.GetAtPath(SceneSetup.MusicClipPath) as AudioImporter;
            Assert.IsNotNull(importer, SceneSetup.MusicClipPath);
            AssertMusicSettings(importer.defaultSampleSettings, "default");
            Assert.IsTrue(importer.loadInBackground);
            Assert.IsFalse(importer.forceToMono);
            Assert.IsTrue(importer.ContainsSampleSettingsOverride(AndroidPlatform));
            AssertMusicSettings(importer.GetOverrideSampleSettings(AndroidPlatform), AndroidPlatform);
        }

        private static void AssertMusicSettings(AudioImporterSampleSettings settings, string label)
        {
            Assert.AreEqual(AudioClipLoadType.CompressedInMemory, settings.loadType, label);
            Assert.AreEqual(AudioCompressionFormat.Vorbis, settings.compressionFormat, label);
            Assert.AreEqual(AudioImportSettings.MusicVorbisQuality, settings.quality, QualityTolerance, label);
            Assert.IsTrue(settings.preloadAudioData, label);
        }
    }
}
