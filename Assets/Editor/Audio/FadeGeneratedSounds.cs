using System;
using System.Collections.Generic;
using System.IO;
using LoopBlast.Runtime;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.EditorTools.Audio
{
    /// <summary>What <see cref="FadeGeneratedSounds.FadeFile"/> did to one file.</summary>
    public enum FadeOutcome
    {
        /// <summary>The fades were applied and the file written.</summary>
        Faded,

        /// <summary>The file already carries these fades; nothing was written.</summary>
        AlreadyFaded,

        /// <summary>The file carries fades of other lengths; fading again would stack them, so nothing was written.</summary>
        OtherFades,

        /// <summary>The file is silent; nothing was written.</summary>
        Silent
    }

    /// <summary>
    /// Loop Blast > Audio > Fade Generated Sounds (Module 50 device fixes): gives the sounds made for this project (launch,
    /// vanish, refill) a raised-cosine fade-in from their onset and a fade-out over their end, with the lengths of
    /// SoundConfig's generatedFadeInSeconds and generatedFadeOutSeconds, so none starts or stops with a click. Each faded
    /// file carries a small mark chunk with the lengths, so a second run compares and writes nothing. Editor only.
    /// </summary>
    public static class FadeGeneratedSounds
    {
        /// <summary>The cues whose clips were generated for this project (CREDITS.md); every other clip is a Kenney sound.</summary>
        public static readonly IReadOnlyList<SoundCue> GeneratedCues = Array.AsReadOnly(new[] { SoundCue.Launch, SoundCue.Vanish, SoundCue.Refill });

        private const string CommandName = "Fade Generated Sounds";
        private const string SfxExtension = ".wav";

        [MenuItem("Loop Blast/Audio/Fade Generated Sounds")]
        private static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(CommandName, "Exit Play mode first. Nothing was changed.", "OK");
                return;
            }

            var config = AssetDatabase.LoadAssetAtPath<SoundConfig>(SceneSetup.SoundConfigPath);
            if (config == null)
            {
                EditorUtility.DisplayDialog(CommandName, $"{SceneSetup.SoundConfigPath} not found. Run Loop Blast > Setup Game Scene first.", "OK");
                return;
            }

            var errors = config.Validate();
            if (errors.Count > 0)
            {
                Fail($"{SceneSetup.SoundConfigPath} is not valid: {string.Join(" ", errors)} Nothing was changed.");
                return;
            }

            foreach (var cue in GeneratedCues)
            {
                var path = $"{AudioImportSettings.SfxFolder}/{SoundCues.FileName(cue)}{SfxExtension}";
                if (!File.Exists(path))
                {
                    Fail($"{path} not found. Nothing else was changed.");
                    return;
                }

                FadeOutcome outcome;
                try
                {
                    outcome = FadeFile(path, config.GeneratedFadeInSeconds, config.GeneratedFadeOutSeconds);
                }
                catch (FormatException exception)
                {
                    Fail($"{path}: {exception.Message} Nothing else was changed.");
                    return;
                }

                Debug.Log($"{CommandName}: {path} {Describe(outcome)}");
                if (outcome == FadeOutcome.OtherFades)
                {
                    Debug.LogWarning($"{CommandName}: {path} was faded with other lengths before; restore the original file to fade it with the new ones.");
                }
            }
        }

        /// <summary>
        /// Fades the WAV at <paramref name="assetPath"/> (an asset path under Assets) and reimports it, unless it already
        /// carries fades; the lengths are seconds, turned into samples at the file's rate.
        /// </summary>
        public static FadeOutcome FadeFile(string assetPath, float fadeInSeconds, float fadeOutSeconds)
        {
            var wav = WavPcm16.Read(File.ReadAllBytes(assetPath));
            var fadeIn = WavEdgeFade.SampleCount(fadeInSeconds, wav.SampleRate);
            var fadeOut = WavEdgeFade.SampleCount(fadeOutSeconds, wav.SampleRate);
            var mark = WavEdgeFade.Mark(fadeIn, fadeOut);
            var existing = wav.FadeMark;
            if (existing != null)
            {
                return existing == mark ? FadeOutcome.AlreadyFaded : FadeOutcome.OtherFades;
            }

            if (WavEdgeFade.Onset(wav.Samples, wav.Channels) < 0)
            {
                return FadeOutcome.Silent;
            }

            WavEdgeFade.Apply(wav.Samples, wav.Channels, fadeIn, fadeOut);
            File.WriteAllBytes(assetPath, wav.Write(mark));
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            return FadeOutcome.Faded;
        }

        private static string Describe(FadeOutcome outcome)
        {
            switch (outcome)
            {
                case FadeOutcome.Faded:
                    return "faded and reimported.";
                case FadeOutcome.AlreadyFaded:
                    return "already has these fades; unchanged.";
                case FadeOutcome.OtherFades:
                    return "has fades of other lengths; unchanged.";
                default:
                    return "is silent; unchanged.";
            }
        }

        private static void Fail(string message)
        {
            Debug.LogError($"{CommandName}: {message}");
            EditorUtility.DisplayDialog(CommandName, message, "OK");
        }
    }
}
