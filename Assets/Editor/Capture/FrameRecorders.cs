using System;
using System.Collections.Generic;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;

namespace LoopBlast.EditorTools.Capture
{
    /// <summary>
    /// Unity's own profiler counters for the frame that ended last (Module 54). Reading allocates nothing. The frame time
    /// is the player loop without the step in which it only waits for vSync or a target frame rate; the Editor's own
    /// work is outside the player loop. Garbage, draw calls and SetPass calls are counted by Unity for the whole Editor.
    /// A counter this Unity lacks reads as not a number, never as 0.
    /// </summary>
    internal sealed class FrameRecorders : IDisposable
    {
        /// <summary>The profiler's name for the player loop.</summary>
        public const string PlayerLoopName = "PlayerLoop";

        /// <summary>The profiler's name for the step of the player loop that only waits.</summary>
        public const string WaitName = "TimeUpdate.WaitForLastPresentationAndUpdateTime";

        private const string GarbageName = "GC Allocated In Frame";
        private const string DrawCallsName = "Draw Calls Count";
        private const string SetPassCallsName = "SetPass Calls Count";

        // Every frame is read as it comes, so the recorders keep one.
        private const int OneFrame = 1;
        private const double MillisecondsPerNanosecond = 1e-6;

        private readonly ProfilerRecorder playerLoop;
        private readonly ProfilerRecorder wait;
        private readonly ProfilerRecorder garbage;
        private readonly ProfilerRecorder drawCalls;
        private readonly ProfilerRecorder setPassCalls;

        /// <summary>Starts recording. The game must have played a frame, so that its markers exist.</summary>
        public FrameRecorders()
        {
            var handles = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(handles);
            playerLoop = Start(handles, PlayerLoopName);
            wait = Start(handles, WaitName);
            garbage = Start(handles, GarbageName);
            drawCalls = Start(handles, DrawCallsName);
            setPassCalls = Start(handles, SetPassCallsName);
        }

        /// <summary>Whether the player loop is recorded; without it there is no frame time.</summary>
        public bool HasPlayerLoop => playerLoop.Valid;

        /// <summary>Whether the wait is recorded, and so left out of the frame time.</summary>
        public bool HasWait => wait.Valid;

        /// <summary>The counters of the frame that ended last.</summary>
        public FrameSample Read()
        {
            var waited = wait.Valid ? wait.LastValue : 0L;
            var worked = Math.Max(0L, playerLoop.LastValue - waited) * MillisecondsPerNanosecond;
            return new FrameSample(worked, Value(garbage), Value(drawCalls), Value(setPassCalls));
        }

        /// <summary>Stops recording.</summary>
        public void Dispose()
        {
            playerLoop.Dispose();
            wait.Dispose();
            garbage.Dispose();
            drawCalls.Dispose();
            setPassCalls.Dispose();
        }

        private static double Value(ProfilerRecorder recorder) => recorder.Valid ? recorder.LastValue : double.NaN;

        private static ProfilerRecorder Start(List<ProfilerRecorderHandle> handles, string name)
        {
            foreach (var handle in handles)
            {
                if (ProfilerRecorderHandle.GetDescription(handle).Name == name)
                {
                    var recorder = new ProfilerRecorder(handle, OneFrame);
                    recorder.Start();
                    return recorder;
                }
            }

            return default;
        }
    }
}
