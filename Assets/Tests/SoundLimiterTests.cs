using System;
using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class SoundLimiterTests
    {
        private const double Long = 10.0;
        private const double Short = 0.1;
        private const double Interval = 0.05;

        [Test]
        public void TryStart_FreeVoice_StartsOnTheFirstFreeVoice()
        {
            var limiter = new SoundLimiter(3);
            Assert.IsTrue(Start(limiter, SoundCue.Launch, 0.0, Long, out var voice));
            Assert.AreEqual(0, voice);
            Assert.AreEqual(SoundCue.Launch, limiter.CueAt(0));
            Assert.IsTrue(limiter.IsBusy(0, 1.0));
        }

        // Module 49: PlayAlone frees the voice of a still-playing cue, so the long super_shooter clip never doubles.
        [Test]
        public void Free_BusyVoice_IsFreeAndTheCueCanTakeItAgain()
        {
            var limiter = new SoundLimiter(1);
            limiter.TryStart(SoundCue.SuperShooter, 0.0, Long, Interval, 1, 2, out var voice);

            limiter.Free(voice);

            Assert.IsFalse(limiter.IsBusy(voice, 1.0));
            Assert.AreEqual(SoundCue.None, limiter.CueAt(voice));
            Assert.IsTrue(limiter.TryStart(SoundCue.SuperShooter, 1.0, Long, Interval, 1, 2, out _), "its one voice is free again");
        }

        [Test]
        public void TryStart_InsideMinimumInterval_IsDropped()
        {
            var limiter = new SoundLimiter(4);
            Start(limiter, SoundCue.Shot, 1.0, Short, out _);
            Assert.IsFalse(Start(limiter, SoundCue.Shot, 1.0 + Interval / 2, Short, out var voice));
            Assert.AreEqual(-1, voice);
        }

        [Test]
        public void TryStart_AfterMinimumInterval_Starts()
        {
            var limiter = new SoundLimiter(4);
            Start(limiter, SoundCue.Shot, 1.0, Short, out _);
            Assert.IsTrue(Start(limiter, SoundCue.Shot, 1.0 + Interval, Short, out _));
        }

        [Test]
        public void TryStart_IntervalIsPerCue_OtherCueStarts()
        {
            var limiter = new SoundLimiter(4);
            Start(limiter, SoundCue.Shot, 1.0, Short, out _);
            Assert.IsTrue(Start(limiter, SoundCue.CubePop, 1.0, Short, out _));
        }

        [Test]
        public void TryStart_OverVoiceCap_IsDropped()
        {
            var limiter = new SoundLimiter(8);
            Assert.IsTrue(limiter.TryStart(SoundCue.CubePop, 0.0, Long, Interval, 2, 1, out _));
            Assert.IsTrue(limiter.TryStart(SoundCue.CubePop, 0.1, Long, Interval, 2, 1, out _));
            Assert.IsFalse(limiter.TryStart(SoundCue.CubePop, 0.2, Long, Interval, 2, 1, out _));
        }

        [Test]
        public void TryStart_CapFreesWhenAVoiceEnds()
        {
            var limiter = new SoundLimiter(8);
            limiter.TryStart(SoundCue.CubePop, 0.0, 0.3, Interval, 1, 1, out _);
            Assert.IsFalse(limiter.TryStart(SoundCue.CubePop, 0.2, 0.3, Interval, 1, 1, out _));
            Assert.IsTrue(limiter.TryStart(SoundCue.CubePop, 0.3, 0.3, Interval, 1, 1, out _));
        }

        [Test]
        public void TryStart_EndedVoice_IsReused()
        {
            var limiter = new SoundLimiter(2);
            Start(limiter, SoundCue.Launch, 0.0, Short, out _);
            Start(limiter, SoundCue.Park, 0.0, Long, out _);
            Assert.IsTrue(Start(limiter, SoundCue.Unlock, 1.0, Short, out var voice));
            Assert.AreEqual(0, voice);
        }

        [Test]
        public void TryStart_AllBusy_StealsOldestOfLowestPriority()
        {
            var limiter = new SoundLimiter(3);
            limiter.TryStart(SoundCue.Launch, 0.0, Long, Interval, 2, 2, out _);
            limiter.TryStart(SoundCue.Shot, 1.0, Long, Interval, 3, 0, out _);
            limiter.TryStart(SoundCue.Shot, 2.0, Long, Interval, 3, 0, out _);

            Assert.IsTrue(limiter.TryStart(SoundCue.Park, 3.0, Long, Interval, 2, 2, out var voice));
            Assert.AreEqual(1, voice, "the older of the two priority-0 shots");
            Assert.AreEqual(SoundCue.Park, limiter.CueAt(1));
        }

        [Test]
        public void TryStart_AllBusyWithHigherPriority_IsDroppedNeverSteals()
        {
            var limiter = new SoundLimiter(2);
            limiter.TryStart(SoundCue.Win, 0.0, Long, Interval, 1, 3, out _);
            limiter.TryStart(SoundCue.Launch, 0.0, Long, Interval, 2, 2, out _);

            Assert.IsFalse(limiter.TryStart(SoundCue.Shot, 1.0, Long, Interval, 3, 0, out var voice));
            Assert.AreEqual(-1, voice);
            Assert.AreEqual(SoundCue.Win, limiter.CueAt(0));
            Assert.AreEqual(SoundCue.Launch, limiter.CueAt(1));
        }

        [Test]
        public void TryStart_AllBusyWithEqualPriority_StealsTheOldest()
        {
            var limiter = new SoundLimiter(2);
            limiter.TryStart(SoundCue.Launch, 0.0, Long, Interval, 2, 2, out _);
            limiter.TryStart(SoundCue.Park, 0.5, Long, Interval, 2, 2, out _);

            Assert.IsTrue(limiter.TryStart(SoundCue.Unlock, 1.0, Long, Interval, 2, 2, out var voice));
            Assert.AreEqual(0, voice);
        }

        [Test]
        public void TryStart_DroppedPlay_DoesNotRestartTheInterval()
        {
            var limiter = new SoundLimiter(4);
            Start(limiter, SoundCue.Shot, 1.0, Short, out _);
            Start(limiter, SoundCue.Shot, 1.03, Short, out _);
            Assert.IsTrue(Start(limiter, SoundCue.Shot, 1.0 + Interval, Short, out _));
        }

        [Test]
        public void TryStart_None_IsDropped()
        {
            var limiter = new SoundLimiter(2);
            Assert.IsFalse(Start(limiter, SoundCue.None, 0.0, Short, out _));
        }

        [Test]
        public void StopAll_FreesEveryVoiceAndResetsIntervals()
        {
            var limiter = new SoundLimiter(1);
            Start(limiter, SoundCue.Shot, 1.0, Long, out _);
            limiter.StopAll();

            Assert.IsFalse(limiter.IsBusy(0, 1.0));
            Assert.AreEqual(SoundCue.None, limiter.CueAt(0));
            Assert.IsTrue(Start(limiter, SoundCue.Shot, 1.0, Long, out _));
        }

        [Test]
        public void Constructor_NoVoices_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoundLimiter(0));
        }

        private static bool Start(SoundLimiter limiter, SoundCue cue, double now, double duration, out int voice) =>
            limiter.TryStart(cue, now, duration, Interval, 3, 1, out voice);
    }
}
