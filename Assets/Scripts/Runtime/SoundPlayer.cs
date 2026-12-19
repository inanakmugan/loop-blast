using System;
using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Plays the game's sound (Module 23, D53): short cues through a fixed pool
    /// of AudioSources and one looping music source, all on one GameObject
    /// created at bootstrap that outlives every level, restart and the level
    /// list; nothing is created during play. A cue starts with clip + Play (not
    /// PlayOneShot), so voices can be counted and stopped; <see cref="SoundLimiter"/>
    /// picks the voice or drops the play. Cue settings and music volumes are
    /// read from <see cref="SoundConfig"/> at play time, so Inspector changes
    /// in Play mode are heard on the next play. Random pitch comes from this
    /// player's own System.Random; audio never reads or changes simulation state.
    /// The mute toggle is AudioListener.volume, so it silences every source at once.
    /// </summary>
    public sealed class SoundPlayer
    {
        // Unity's AudioSource priority: 0 is the highest, so the music is never the voice the mixer drops.
        private const int MusicSourcePriority = 0;

        private readonly SoundConfig config;
        private readonly GameObject root;
        private readonly AudioSource[] voices;
        private readonly AudioSource music;
        private readonly AudioSource jet;
        private readonly SoundLimiter limiter;
        private readonly MusicDuck duck = new MusicDuck();
        private readonly System.Random random = new System.Random();
        private readonly bool needsGestureForMusic;
        private bool isMusicWanted;
        private bool hasGesture;
        private bool isMuted;

        // The player's settings (Module 32), 0..1: music and every cue are scaled by them.
        private float musicVolume = 1f;
        private float effectsVolume = 1f;

        /// <summary>
        /// Creates the voice pool (<see cref="SoundConfig.VoiceCount"/> sources) and
        /// the music source under <paramref name="parent"/>. With
        /// <paramref name="needsGestureForMusic"/> (WebGL, where browsers block
        /// audio until the first user gesture) the music waits for
        /// <see cref="OnUserGesture"/>. Every launch starts with sound on.
        /// </summary>
        public SoundPlayer(Transform parent, SoundConfig config, bool needsGestureForMusic)
        {
            this.config = config != null ? config : throw new ArgumentNullException(nameof(config));
            this.needsGestureForMusic = needsGestureForMusic;
            root = new GameObject("Sound");
            root.transform.SetParent(parent, false);

            limiter = new SoundLimiter(config.VoiceCount);
            voices = new AudioSource[config.VoiceCount];
            for (var i = 0; i < voices.Length; i++)
            {
                voices[i] = MakeSource(false);
            }

            music = MakeSource(true);
            music.priority = MusicSourcePriority;

            // Module 50 device fixes: the Super bot's jet loop, made here with the rest, so a flight creates nothing.
            jet = MakeSource(true);

            // Sound on until the owner applies the saved setting (SetMuted, Module 31), also after a Play session muted it.
            AudioListener.volume = 1f;
            AudioListener.pause = false;
        }

        /// <summary>True while the game is muted.</summary>
        public bool IsMuted => isMuted;

        /// <summary>
        /// False once the sound's GameObject has been destroyed (Unity's null check): leaving Play mode or quitting
        /// destroys every scene in no fixed order, so the Game scene can outlive the app root's sound by a moment.
        /// Every method checks its sources, so none throws then.
        /// </summary>
        public bool IsAlive => root != null;

        /// <summary>
        /// Starts <paramref name="cue"/> on a voice, with its volume and a random
        /// pitch within its spread; dropped when the limiter refuses it (too soon,
        /// too many voices of the cue, or only higher-priority voices to steal).
        /// None does nothing.
        /// </summary>
        public void Play(SoundCue cue)
        {
            if (cue == SoundCue.None)
            {
                return;
            }

            var spread = config.Cue(cue).PitchSpread;
            Start(cue, 1f + spread * (float)(2.0 * random.NextDouble() - 1.0));
        }

        /// <summary>
        /// Starts <paramref name="cue"/> at exactly <paramref name="pitch"/> instead of a random one (Module 49: the
        /// Super bot's shot and pop sounds step through a fixed sequence), under the same limits and volume.
        /// </summary>
        public void Play(SoundCue cue, float pitch)
        {
            if (cue != SoundCue.None)
            {
                Start(cue, pitch);
            }
        }

        /// <summary>
        /// Module 50 device fixes: starts the Super bot's jet, the SuperShooter cue's clip looping on its own source at
        /// level 0; <see cref="SetJetLevel"/> brings it in. The jet never takes a cue voice and is never stolen. A use while
        /// it plays restarts it.
        /// </summary>
        public void StartJet()
        {
            var clip = config.Cue(SoundCue.SuperShooter).Clip;
            if (jet == null || clip == null)
            {
                return;
            }

            jet.Stop();
            jet.clip = clip;
            jet.volume = 0f;
            jet.Play();
        }

        /// <summary>
        /// The jet's level, 0..1 and clamped, through the flight's envelope (SuperBotJet): its volume is the cue's volume
        /// times the effects volume times the level.
        /// </summary>
        public void SetJetLevel(float level01)
        {
            if (jet == null)
            {
                return;
            }

            jet.volume = config.Cue(SoundCue.SuperShooter).Volume * effectsVolume * Mathf.Clamp01(level01);
        }

        /// <summary>Stops the jet (the flight ended, a restart, leaving the level).</summary>
        public void StopJet()
        {
            if (jet == null)
            {
                return;
            }

            jet.Stop();
            jet.volume = 0f;
        }

        /// <summary>Test hook: whether the jet is playing.</summary>
        internal bool IsJetPlaying => jet != null && jet.isPlaying;

        /// <summary>Test hook: the jet source's volume now.</summary>
        internal float JetVolume => jet != null ? jet.volume : 0f;

        private void Start(SoundCue cue, float pitch)
        {
            var settings = config.Cue(cue);
            var clip = settings.Clip;
            if (clip == null)
            {
                return;
            }

            var duration = clip.length / Mathf.Max(pitch, Mathf.Epsilon);
            if (!limiter.TryStart(
                    cue, Time.unscaledTimeAsDouble, duration, settings.MinIntervalSeconds, settings.MaxVoices, settings.Priority, out var voice))
            {
                return;
            }

            var source = voices[voice];
            if (source == null)
            {
                return;
            }

            source.clip = clip;
            source.volume = settings.Volume * effectsVolume;
            source.pitch = pitch;
            source.Play();
        }

        /// <summary>Stops every sound-effect voice and the jet; the music keeps playing (restart, back to the level list).</summary>
        public void StopEffects()
        {
            for (var i = 0; i < voices.Length; i++)
            {
                // Unity's null check: a source destroyed with its scene is skipped.
                if (voices[i] != null)
                {
                    voices[i].Stop();
                }
            }

            limiter.StopAll();
            StopJet();
        }

        /// <summary>
        /// Starts the music loop if it is not playing yet: at once, or on WebGL
        /// at the first user gesture. It then runs for the whole session.
        /// </summary>
        public void StartMusic()
        {
            isMusicWanted = true;
            TryStartMusic();
        }

        /// <summary>A pointer press happened: on WebGL the browser now allows audio, so waiting music starts.</summary>
        public void OnUserGesture()
        {
            hasGesture = true;
            TryStartMusic();
        }

        /// <summary>The win or loss jingle started: the music ducks over MusicDuckSeconds.</summary>
        public void DuckMusic() => duck.RampTo(1f, config.MusicDuckSeconds);

        /// <summary>A level or restart started: ducked music returns over MusicRestoreSeconds.</summary>
        public void RestoreMusic()
        {
            if (duck.Target > 0f)
            {
                duck.RampTo(0f, config.MusicRestoreSeconds);
            }
        }

        /// <summary>Advances the duck ramp and applies the music volume from the current config.</summary>
        public void Update(float unscaledDeltaSeconds)
        {
            var mix = duck.Advance(unscaledDeltaSeconds);
            if (music != null)
            {
                music.volume = MusicSourceVolume(mix);
            }
        }

        /// <summary>The player's volumes (Module 32), each 0..1 and clamped: music at once, effects from the next cue.</summary>
        public void SetVolumes(float music01, float effects01)
        {
            musicVolume = Mathf.Clamp01(music01);
            effectsVolume = Mathf.Clamp01(effects01);
            if (music != null)
            {
                music.volume = MusicSourceVolume(duck.Mix);
            }
        }

        /// <summary>The music volume setting now.</summary>
        public float MusicVolume => musicVolume;

        /// <summary>The effects volume setting now.</summary>
        public float EffectsVolume => effectsVolume;

        private float MusicSourceVolume(float mix) => Mathf.Lerp(config.MusicVolume, config.MusicDuckVolume, mix) * musicVolume;

        /// <summary>Mutes or unmutes music and sounds together; returns the new muted state.</summary>
        public bool ToggleMute()
        {
            SetMuted(!isMuted);
            return isMuted;
        }

        /// <summary>Mutes or unmutes music and sounds together (the saved setting at level start, Module 31).</summary>
        public void SetMuted(bool value)
        {
            isMuted = value;
            AudioListener.volume = isMuted ? 0f : 1f;
        }

        /// <summary>Pauses or resumes all audio (Android application pause and focus).</summary>
        public void SetPaused(bool isPaused) => AudioListener.pause = isPaused;

        /// <summary>Stops everything and puts the listener back to full volume (bootstrap destroyed).</summary>
        public void Dispose()
        {
            StopEffects();
            if (music != null)
            {
                music.Stop();
            }

            AudioListener.volume = 1f;
            AudioListener.pause = false;
        }

        private void TryStartMusic()
        {
            if (!isMusicWanted || (needsGestureForMusic && !hasGesture) || music == null || music.isPlaying || config.MusicClip == null)
            {
                return;
            }

            music.clip = config.MusicClip;
            music.volume = MusicSourceVolume(duck.Mix);
            music.Play();
        }

        private AudioSource MakeSource(bool isLooping)
        {
            var source = root.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = isLooping;
            source.spatialBlend = 0f;
            return source;
        }
    }
}
