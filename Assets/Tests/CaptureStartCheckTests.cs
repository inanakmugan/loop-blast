using System;
using System.IO;
using LoopBlast.EditorTools.Capture;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>Module 51: when a capture command and its Play Mode half may run.</summary>
    public sealed class CaptureStartCheckTests
    {
        private const string Command = "Portfolio Shots";

        [Test]
        public void CommandRefusal_EditModeAndIdle_MayStart()
        {
            Assert.IsNull(CaptureStartCheck.CommandRefusal(Command, false, false, false));
        }

        [TestCase(true, false, false)]
        [TestCase(false, true, false)]
        [TestCase(false, false, true)]
        public void CommandRefusal_PlayingCompilingOrPending_Refuses(bool isPlaying, bool isCompiling, bool isRunPending)
        {
            Assert.IsNotNull(CaptureStartCheck.CommandRefusal(Command, isPlaying, isCompiling, isRunPending));
        }

        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(false, false)]
        public void RunnerRefusal_OutsidePlayModeOrWithoutBackup_Refuses(bool isPlaying, bool hasVerifiedBackup)
        {
            Assert.IsNotNull(CaptureStartCheck.RunnerRefusal(isPlaying, hasVerifiedBackup));
        }

        [Test]
        public void RunnerRefusal_PlayModeWithBackup_MayRun()
        {
            Assert.IsNull(CaptureStartCheck.RunnerRefusal(true, true));
        }

        [Test]
        public void HasVerifiedBackup_MissingBrokenAndGoodFile()
        {
            var path = Path.Combine(Path.GetTempPath(), "LoopBlastCaptureStartCheckTests" + Guid.NewGuid().ToString("N") + ".txt");
            try
            {
                Assert.IsFalse(CaptureSaveGuard.HasVerifiedBackup(path), "missing");
                File.WriteAllText(path, "not a backup");
                Assert.IsFalse(CaptureSaveGuard.HasVerifiedBackup(path), "broken");
                File.WriteAllText(path, CaptureSaveGuard.Header + "\nSave.Meta\t0\t\n");
                Assert.IsTrue(CaptureSaveGuard.HasVerifiedBackup(path), "good");
            }
            finally
            {
                File.Delete(path);
            }
        }
    }
}
