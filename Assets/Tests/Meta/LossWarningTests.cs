using System;
using LoopBlast.Meta;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class LossWarningTests
    {
        private static readonly MetaConfig Config = MetaConfig.Default;
        private static readonly DateTime Now = MetaTime.Start;

        private static EventDef Streak() => EventDefs.WinStreak("streak", Now.AddDays(-1), Now.AddDays(6));

        private static EventDef Pass() => EventDefs.PixelPass("pass", Now.AddDays(-1), Now.AddDays(6));

        [Test]
        public void Build_HeartsOnly_ListsOneHeart()
        {
            var warning = LossWarning.Build(Config, Hearts.Full(Config, Now), Now, null, null);

            Assert.AreEqual(1, warning.Items.Count);
            Assert.IsTrue(warning.Items[0].IsHeart);
            Assert.AreEqual(5, warning.Items[0].Before);
            Assert.AreEqual(4, warning.Items[0].After);
        }

        [Test]
        public void Build_UnlimitedHearts_NoHeartLine()
        {
            var hearts = Hearts.Full(Config, Now).GrantUnlimited(Now, TimeSpan.FromMinutes(30));

            Assert.IsTrue(LossWarning.Build(Config, hearts, Now, null, null).IsEmpty);
        }

        [Test]
        public void Build_StreakAboveCheckpoint_ListsStreakAfterHeart()
        {
            // D24: one dialog listing heart and streak.
            var def = Streak();
            var progress = EventProgress.Start(def);
            for (var i = 0; i < 5; i++)
            {
                progress = progress.RecordWin(def, Now, out _);
            }

            var warning = LossWarning.Build(Config, Hearts.Full(Config, Now), Now, new[] { def }, new[] { progress });

            Assert.AreEqual(2, warning.Items.Count);
            Assert.IsTrue(warning.Items[0].IsHeart);
            Assert.AreEqual("streak", warning.Items[1].EventId);
            Assert.AreEqual(EventKind.WinStreak, warning.Items[1].EventKind);
            Assert.AreEqual(5, warning.Items[1].Before);
            Assert.AreEqual(0, warning.Items[1].After, "D71: a loss resets the streak to 0");
        }

        // D71: no fallback to the checkpoint, so a streak on one is listed too.
        [Test]
        public void Build_StreakOnCheckpoint_ListedToZero()
        {
            var def = Streak();
            var progress = new EventProgress("streak", 3, 1, 0, false);

            var warning = LossWarning.Build(Config, Hearts.Full(Config, Now), Now, new[] { def }, new[] { progress });

            Assert.AreEqual(2, warning.Items.Count);
            Assert.AreEqual(0, warning.Items[1].After);
        }

        [Test]
        public void Build_StreakAtZero_NotListed()
        {
            var def = Streak();
            var progress = new EventProgress("streak", 0, 0, 0, false);

            var warning = LossWarning.Build(Config, Hearts.Full(Config, Now), Now, new[] { def }, new[] { progress });

            Assert.AreEqual(1, warning.Items.Count);
        }

        [Test]
        public void Build_PixelPassStars_NotListedBecauseKept()
        {
            var def = Pass();
            var progress = new EventProgress("pass", 7, 3, 0, false);

            var warning = LossWarning.Build(Config, Hearts.Full(Config, Now), Now, new[] { def }, new[] { progress });

            Assert.AreEqual(1, warning.Items.Count);
        }

        [Test]
        public void Build_PassWithResetRule_Listed()
        {
            var def = new EventDef("pass", EventKind.PixelPass, Now.AddDays(-1), Now.AddDays(1), new ProgressRule(1, LossRule.ResetToZero), null);
            var progress = new EventProgress("pass", 4, 0, 0, false);

            var warning = LossWarning.Build(Config, Hearts.Full(Config, Now), Now, new[] { def }, new[] { progress });

            Assert.AreEqual(2, warning.Items.Count);
            Assert.AreEqual(0, warning.Items[1].After);
        }

        [Test]
        public void Build_EventWithoutProgress_Skipped()
        {
            var warning = LossWarning.Build(Config, Hearts.Full(Config, Now), Now, new[] { Streak() }, null);

            Assert.AreEqual(1, warning.Items.Count);
        }
    }
}
