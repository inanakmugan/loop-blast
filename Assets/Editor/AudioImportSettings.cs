using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.EditorTools
{
    /// <summary>
    /// Import settings for every clip under Assets/Audio (Module 23, D53),
    /// applied on import by this AssetPostprocessor. Sound effects
    /// (Assets/Audio/Sfx) are Decompress On Load PCM with their audio data
    /// preloaded, never forced to mono or loaded in the background, and carry
    /// no platform override, so every platform uses those settings. The music
    /// (Assets/Audio/Music) is Compressed In Memory Vorbis at quality 0.6,
    /// loaded in the background, with the same values as an explicit Android
    /// override; WebGL transcodes every clip to AAC whatever is set, so it gets
    /// none. Loop Blast > Audio > Reimport Audio applies the settings to clips
    /// imported before this class existed; it compares first and reimports only
    /// the clips that differ.
    /// </summary>
    public sealed class AudioImportSettings : AssetPostprocessor
    {
        /// <summary>Folder of the sound-effect clips.</summary>
        public const string SfxFolder = "Assets/Audio/Sfx";

        /// <summary>Folder of the music clip.</summary>
        public const string MusicFolder = "Assets/Audio/Music";

        /// <summary>Vorbis quality of the music, 0..1 (the Inspector shows it as 60).</summary>
        public const float MusicVorbisQuality = 0.6f;

        private const string AudioFolder = "Assets/Audio";
        private const string CommandName = "Reimport Audio";
        private const string AndroidPlatform = "Android";

        // Every platform a sound-effect override could exist for; each is cleared so the defaults apply everywhere.
        private static readonly IReadOnlyList<string> OverridePlatforms = Array.AsReadOnly(new[] { "Standalone", AndroidPlatform, "WebGL", "iOS" });

        private void OnPreprocessAudio()
        {
            if (assetImporter is AudioImporter importer)
            {
                Apply(importer, assetPath);
            }
        }

        [MenuItem("Loop Blast/Audio/Reimport Audio")]
        private static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(CommandName, "Exit Play mode first.", "OK");
                return;
            }

            var guids = AssetDatabase.FindAssets("t:AudioClip", new[] { AudioFolder });
            var changed = new List<string>();
            var report = new List<string>();
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is AudioImporter importer) || Kind(path) == ClipKind.Other)
                {
                    continue;
                }

                if (!Matches(importer, path))
                {
                    Apply(importer, path);
                    importer.SaveAndReimport();
                    changed.Add(path);
                }

                report.Add(Describe((AudioImporter)AssetImporter.GetAtPath(path), path));
            }

            foreach (var line in report)
            {
                Debug.Log($"{CommandName}: {line}");
            }

            var stillDifferent = new List<string>();
            foreach (var path in changed)
            {
                if (!Matches((AudioImporter)AssetImporter.GetAtPath(path), path))
                {
                    stillDifferent.Add(path);
                }
            }

            if (stillDifferent.Count > 0)
            {
                Debug.LogError($"{CommandName}: these clips still differ after reimport: {string.Join(", ", stillDifferent)}");
                return;
            }

            Debug.Log(changed.Count == 0
                ? $"{CommandName}: all {report.Count} clips already have the Module 23 settings; nothing was reimported."
                : $"{CommandName}: reimported {changed.Count} of {report.Count} clips: {string.Join(", ", changed)}");
        }

        private enum ClipKind
        {
            Other,
            Sfx,
            Music
        }

        private static ClipKind Kind(string path)
        {
            if (path.StartsWith(SfxFolder + "/", StringComparison.Ordinal))
            {
                return ClipKind.Sfx;
            }

            return path.StartsWith(MusicFolder + "/", StringComparison.Ordinal) ? ClipKind.Music : ClipKind.Other;
        }

        private static AudioImporterSampleSettings Wanted(AudioImporter importer, ClipKind kind)
        {
            // Start from the importer's own settings so the sample rate fields stay as imported.
            var settings = importer.defaultSampleSettings;
            if (kind == ClipKind.Sfx)
            {
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.PCM;
                settings.preloadAudioData = true;
            }
            else
            {
                settings.loadType = AudioClipLoadType.CompressedInMemory;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = MusicVorbisQuality;
                settings.preloadAudioData = true;
            }

            return settings;
        }

        private static void Apply(AudioImporter importer, string path)
        {
            var kind = Kind(path);
            if (kind == ClipKind.Other)
            {
                return;
            }

            var settings = Wanted(importer, kind);
            importer.defaultSampleSettings = settings;
            importer.forceToMono = false;
            importer.loadInBackground = kind == ClipKind.Music;
            foreach (var platform in OverridePlatforms)
            {
                var keepsOverride = kind == ClipKind.Music && platform == AndroidPlatform;
                if (keepsOverride)
                {
                    importer.SetOverrideSampleSettings(platform, settings);
                }
                else if (importer.ContainsSampleSettingsOverride(platform))
                {
                    importer.ClearSampleSettingOverride(platform);
                }
            }
        }

        private static bool Matches(AudioImporter importer, string path)
        {
            var kind = Kind(path);
            var wanted = Wanted(importer, kind);
            if (!SameSettings(importer.defaultSampleSettings, wanted) ||
                importer.forceToMono ||
                importer.loadInBackground != (kind == ClipKind.Music))
            {
                return false;
            }

            foreach (var platform in OverridePlatforms)
            {
                var wantsOverride = kind == ClipKind.Music && platform == AndroidPlatform;
                var hasOverride = importer.ContainsSampleSettingsOverride(platform);
                if (hasOverride != wantsOverride ||
                    (wantsOverride && !SameSettings(importer.GetOverrideSampleSettings(platform), wanted)))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool SameSettings(AudioImporterSampleSettings a, AudioImporterSampleSettings b) =>
            a.loadType == b.loadType &&
            a.compressionFormat == b.compressionFormat &&
            a.preloadAudioData == b.preloadAudioData &&
            (a.compressionFormat != AudioCompressionFormat.Vorbis || Mathf.Approximately(a.quality, b.quality));

        private static string Describe(AudioImporter importer, string path)
        {
            var settings = importer.defaultSampleSettings;
            var line = $"{path}: {settings.loadType}, {settings.compressionFormat}";
            if (settings.compressionFormat == AudioCompressionFormat.Vorbis)
            {
                line += $" quality {settings.quality:0.##}";
            }

            line += $", preload {settings.preloadAudioData}, force to mono {importer.forceToMono}, load in background {importer.loadInBackground}";
            foreach (var platform in OverridePlatforms)
            {
                if (importer.ContainsSampleSettingsOverride(platform))
                {
                    var o = importer.GetOverrideSampleSettings(platform);
                    line += $", {platform} override {o.loadType} {o.compressionFormat}";
                    if (o.compressionFormat == AudioCompressionFormat.Vorbis)
                    {
                        line += $" quality {o.quality:0.##}";
                    }
                }
            }

            return line;
        }
    }
}
