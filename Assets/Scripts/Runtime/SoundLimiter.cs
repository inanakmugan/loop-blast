using System;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Decides, without touching any AudioSource, whether a cue may start now
    /// and on which voice (Module 23, D53). A play is dropped, never queued,
    /// when it comes sooner than the cue's minimum interval after its last
    /// start or while the cue already holds its maximum of voices. Otherwise
    /// it takes a free voice; with none free it steals the oldest voice among
    /// those playing the lowest-priority cue, and only when that priority is
    /// not above its own, else it is dropped. A voice counts as busy until its
    /// start plus the play's duration (clip length over pitch). Time comes in
    /// as an argument, so tests drive it directly. Allocates nothing per call.
    /// </summary>
    public sealed class SoundLimiter
    {
        private readonly SoundCue[] voiceCue;
        private readonly double[] voiceStart;
        private readonly double[] voiceEnd;
        private readonly int[] voicePriority;
        private readonly double[] lastStart = new double[SoundCues.Count];

        /// <summary>Creates a limiter for <paramref name="voiceCount"/> voices, all free.</summary>
        public SoundLimiter(int voiceCount)
        {
            if (voiceCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(voiceCount), voiceCount, "At least one voice is needed.");
            }

            voiceCue = new SoundCue[voiceCount];
            voiceStart = new double[voiceCount];
            voiceEnd = new double[voiceCount];
            voicePriority = new int[voiceCount];
            StopAll();
        }

        /// <summary>Number of voices.</summary>
        public int VoiceCount => voiceCue.Length;

        /// <summary>
        /// Claims a voice for <paramref name="cue"/> starting at <paramref name="now"/>
        /// and playing for <paramref name="durationSeconds"/>, under the given limits
        /// (read from the config at each call, so tuning in play applies at once).
        /// False, and nothing recorded, when the play is dropped.
        /// </summary>
        public bool TryStart(
            SoundCue cue, double now, double durationSeconds, double minIntervalSeconds, int maxVoices, int priority, out int voice)
        {
            voice = -1;
            var cueIndex = (int)cue;
            if (cueIndex < 0 || cueIndex >= lastStart.Length)
            {
                return false;
            }

            if (now - lastStart[cueIndex] < minIntervalSeconds)
            {
                return false;
            }

            var playing = 0;
            var free = -1;
            for (var i = 0; i < voiceCue.Length; i++)
            {
                if (IsBusy(i, now))
                {
                    if (voiceCue[i] == cue)
                    {
                        playing++;
                    }
                }
                else if (free < 0)
                {
                    free = i;
                }
            }

            if (playing >= maxVoices)
            {
                return false;
            }

            voice = free >= 0 ? free : Victim();
            if (voice < 0 || (free < 0 && voicePriority[voice] > priority))
            {
                voice = -1;
                return false;
            }

            voiceCue[voice] = cue;
            voiceStart[voice] = now;
            voiceEnd[voice] = now + Math.Max(0.0, durationSeconds);
            voicePriority[voice] = priority;
            lastStart[cueIndex] = now;
            return true;
        }

        /// <summary>True while <paramref name="voice"/> is still playing at <paramref name="now"/>.</summary>
        public bool IsBusy(int voice, double now) => voiceCue[voice] != SoundCue.None && now < voiceEnd[voice];

        /// <summary>The cue <paramref name="voice"/> last started, or None after a stop.</summary>
        public SoundCue CueAt(int voice) => voiceCue[voice];

        /// <summary>
        /// Frees <paramref name="voice"/> at once (its source was stopped); the cue's last start is kept, so its
        /// minimum interval still counts from it.
        /// </summary>
        public void Free(int voice)
        {
            voiceCue[voice] = SoundCue.None;
            voiceStart[voice] = 0.0;
            voiceEnd[voice] = 0.0;
            voicePriority[voice] = 0;
        }

        /// <summary>Frees every voice and forgets every cue's last start (restart, back to the level list).</summary>
        public void StopAll()
        {
            for (var i = 0; i < voiceCue.Length; i++)
            {
                voiceCue[i] = SoundCue.None;
                voiceStart[i] = 0.0;
                voiceEnd[i] = 0.0;
                voicePriority[i] = 0;
            }

            for (var i = 0; i < lastStart.Length; i++)
            {
                lastStart[i] = double.NegativeInfinity;
            }
        }

        // Every voice is busy here: the oldest among those of the lowest priority.
        private int Victim()
        {
            var victim = -1;
            for (var i = 0; i < voiceCue.Length; i++)
            {
                if (victim < 0 ||
                    voicePriority[i] < voicePriority[victim] ||
                    (voicePriority[i] == voicePriority[victim] && voiceStart[i] < voiceStart[victim]))
                {
                    victim = i;
                }
            }

            return victim;
        }
    }
}
