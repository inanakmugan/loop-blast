using System;
using System.Collections.Generic;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// How one cue plays (Module 23): its clip, volume, random pitch spread,
    /// the shortest time between two starts, the most voices it may hold at
    /// once and its priority for voice stealing (higher wins).
    /// </summary>
    [Serializable]
    public struct CueSettings
    {
        [SerializeField] private SoundCue cue;
        [SerializeField] private AudioClip clip;
        [SerializeField] private float volume;
        [SerializeField] private float pitchSpread;
        [SerializeField] private float minIntervalSeconds;
        [SerializeField] private int maxVoices;
        [SerializeField] private int priority;

        /// <summary>Settings for <paramref name="cue"/> without a clip; Setup Game Scene assigns the clip by file name.</summary>
        public CueSettings(SoundCue cue, float volume, float pitchSpread, float minIntervalSeconds, int maxVoices, int priority)
        {
            this.cue = cue;
            clip = null;
            this.volume = volume;
            this.pitchSpread = pitchSpread;
            this.minIntervalSeconds = minIntervalSeconds;
            this.maxVoices = maxVoices;
            this.priority = priority;
        }

        /// <summary>The cue these settings belong to; must equal its index in the table.</summary>
        public SoundCue Cue => cue;

        /// <summary>The clip, Assets/Audio/Sfx/&lt;file name&gt;.wav.</summary>
        public AudioClip Clip => clip;

        /// <summary>Playback volume, 0..1.</summary>
        public float Volume => volume;

        /// <summary>Each play's pitch is 1 plus or minus up to this fraction, at random.</summary>
        public float PitchSpread => pitchSpread;

        /// <summary>A play sooner than this after the cue's last start is dropped.</summary>
        public float MinIntervalSeconds => minIntervalSeconds;

        /// <summary>A play while this many voices already play the cue is dropped.</summary>
        public int MaxVoices => maxVoices;

        /// <summary>Voice stealing rank: a play only steals a voice of equal or lower priority.</summary>
        public int Priority => priority;
    }

    /// <summary>
    /// Every tunable of Module 23's audio (D53): the per-cue table, the voice
    /// pool size and the music volumes and duck times. The defaults are the
    /// spec's (docs/Modules/23-audio.md); final values are set by ear in play.
    /// SoundPlayer reads the cue values and music volumes at play time, so a
    /// change in the Inspector during Play mode is heard on the next play;
    /// only <see cref="VoiceCount"/> is read once, when the pool is created.
    /// Lives at Assets/Resources/SoundConfig.asset, created and assigned by
    /// Loop Blast > Setup Game Scene, which also assigns the clips by file name.
    /// </summary>
    [CreateAssetMenu(menuName = "Loop Blast/Sound Config", fileName = "SoundConfig")]
    public sealed class SoundConfig : ScriptableObject
    {
        /// <summary>Priority of the shot cue, the most frequent one: stolen first.</summary>
        public const int ShotPriority = 0;

        /// <summary>Priority of the pop, refill and element-hit cues.</summary>
        public const int ImpactPriority = 1;

        /// <summary>Priority of every other cue.</summary>
        public const int DefaultPriority = 2;

        /// <summary>Priority of the win and loss jingles: never stolen.</summary>
        public const int ResultPriority = 3;

        [Header("Cues (one per SoundCue, in order)")]
        [SerializeField] private CueSettings[] cues = DefaultCues();

        [Header("Voices")]
        [SerializeField] private int voiceCount = 8;

        [Header("Music")]
        [SerializeField] private AudioClip musicClip;
        [SerializeField] private float musicVolume = 0.35f;
        [SerializeField] private float musicDuckVolume = 0.1f;
        [SerializeField] private float musicDuckSeconds = 0.2f;
        [SerializeField] private float musicRestoreSeconds = 0.5f;

        [Header("Generated sounds (Module 50 device fixes)")]
        [SerializeField] private float generatedFadeInSeconds = 0.005f;
        [SerializeField] private float generatedFadeOutSeconds = 0.02f;

        /// <summary>
        /// The fade-in from the onset of each generated sound (launch, vanish, refill), applied to its WAV file by
        /// Loop Blast > Audio > Fade Generated Sounds: a sound that jumps from silence clicks, most audibly on iPhone.
        /// </summary>
        public float GeneratedFadeInSeconds => generatedFadeInSeconds;

        /// <summary>The fade-out over the end of each generated sound, applied by the same command.</summary>
        public float GeneratedFadeOutSeconds => generatedFadeOutSeconds;

        /// <summary>The cue table, one entry per cue in <see cref="SoundCue"/> order.</summary>
        public IReadOnlyList<CueSettings> Cues => cues;

        /// <summary>Sound-effect voices in the pool, created once at bootstrap.</summary>
        public int VoiceCount => voiceCount;

        /// <summary>The looping music track.</summary>
        public AudioClip MusicClip => musicClip;

        /// <summary>Music volume while nothing ducks it.</summary>
        public float MusicVolume => musicVolume;

        /// <summary>Music volume under the win and loss jingles.</summary>
        public float MusicDuckVolume => musicDuckVolume;

        /// <summary>Time the music takes to duck when a jingle starts.</summary>
        public float MusicDuckSeconds => musicDuckSeconds;

        /// <summary>Time the music takes to come back when the next level or restart starts.</summary>
        public float MusicRestoreSeconds => musicRestoreSeconds;

        /// <summary>
        /// The settings of <paramref name="cue"/>. Call only on a config that
        /// passed <see cref="Validate"/>, where the table is complete and in order.
        /// </summary>
        public CueSettings Cue(SoundCue cue) => cues[(int)cue];

        /// <summary>The spec's default settings of <paramref name="cue"/>, without a clip.</summary>
        public static CueSettings DefaultFor(SoundCue cue)
        {
            switch (cue)
            {
                case SoundCue.Shot:
                    return new CueSettings(cue, 0.5f, 0.06f, 0.045f, 3, ShotPriority);
                case SoundCue.CubePop:
                    return new CueSettings(cue, 0.6f, 0.08f, 0.04f, 3, ImpactPriority);
                case SoundCue.Refill:
                    return new CueSettings(cue, 0.5f, 0.06f, 0.05f, 2, ImpactPriority);
                case SoundCue.ElementHit:
                    return new CueSettings(cue, 0.6f, 0.06f, 0.05f, 2, ImpactPriority);
                case SoundCue.Win:
                case SoundCue.Loss:
                    // The spec gives no interval for the jingles; the common 0.05 s keeps every interval positive.
                    return new CueSettings(cue, 0.9f, 0f, 0.05f, 1, ResultPriority);
                case SoundCue.SuperShooter:
                    // Module 50 device fixes: the jet loop under the Super bot's shots (0.5), at its own pitch, on its own source.
                    return new CueSettings(cue, 0.3f, 0f, 0.05f, 1, DefaultPriority);
                default:
                    return new CueSettings(cue, 0.7f, 0.04f, 0.05f, 2, DefaultPriority);
            }
        }

        /// <summary>A new default table: every cue in order, without clips.</summary>
        public static CueSettings[] DefaultCues()
        {
            var table = new CueSettings[SoundCues.Count];
            for (var i = 0; i < table.Length; i++)
            {
                table[i] = DefaultFor((SoundCue)i);
            }

            return table;
        }

        /// <summary>
        /// Every problem that would make the audio misbehave: a missing,
        /// misplaced or clipless cue, a volume outside 0..1, a pitch spread
        /// outside 0..1 (exclusive of 1), a non-positive interval, cap, voice
        /// count or duck time, or no music clip. Empty when the config is usable.
        /// </summary>
        public List<string> Validate()
        {
            var errors = new List<string>();
            if (cues == null || cues.Length != SoundCues.Count)
            {
                errors.Add($"cues must hold {SoundCues.Count} entries, one per cue (holds {cues?.Length ?? 0}).");
            }
            else
            {
                for (var i = 0; i < cues.Length; i++)
                {
                    var expected = (SoundCue)i;
                    var entry = cues[i];
                    var name = $"cues[{i}] ({SoundCues.FileName(expected)})";
                    if (entry.Cue != expected)
                    {
                        errors.Add($"{name} is set for {entry.Cue}; the table must follow the SoundCue order.");
                    }

                    if (entry.Clip == null)
                    {
                        errors.Add($"{name} has no clip; run Loop Blast > Setup Game Scene.");
                    }

                    Unit(errors, name + ".volume", entry.Volume);
                    if (!(entry.PitchSpread >= 0f && entry.PitchSpread < 1f))
                    {
                        errors.Add($"{name}.pitchSpread must be at least 0 and below 1 (is {entry.PitchSpread}).");
                    }

                    Positive(errors, name + ".minIntervalSeconds", entry.MinIntervalSeconds);
                    AtLeastOne(errors, name + ".maxVoices", entry.MaxVoices);
                }
            }

            AtLeastOne(errors, nameof(voiceCount), voiceCount);
            if (musicClip == null)
            {
                errors.Add("musicClip is not set; run Loop Blast > Setup Game Scene.");
            }

            Unit(errors, nameof(musicVolume), musicVolume);
            Unit(errors, nameof(musicDuckVolume), musicDuckVolume);
            Positive(errors, nameof(musicDuckSeconds), musicDuckSeconds);
            Positive(errors, nameof(musicRestoreSeconds), musicRestoreSeconds);
            Positive(errors, nameof(generatedFadeInSeconds), generatedFadeInSeconds);
            Positive(errors, nameof(generatedFadeOutSeconds), generatedFadeOutSeconds);
            return errors;
        }

        private static void Positive(List<string> errors, string name, float value)
        {
            if (!(value > 0f))
            {
                errors.Add($"{name} must be above 0 (is {value}).");
            }
        }

        private static void Unit(List<string> errors, string name, float value)
        {
            if (!(value >= 0f && value <= 1f))
            {
                errors.Add($"{name} must be between 0 and 1 (is {value}).");
            }
        }

        private static void AtLeastOne(List<string> errors, string name, int value)
        {
            if (value < 1)
            {
                errors.Add($"{name} must be at least 1 (is {value}).");
            }
        }
    }
}
