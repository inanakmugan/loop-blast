using System;
using LoopBlast.Meta;
using LoopBlast.Platform;
using LoopBlast.Serialization;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>The Meta snapshot's JSON form (Module 31): round trip, missing keys, rejected text.</summary>
    public sealed class MetaStateDtoTests
    {
        private static readonly DateTime Now = MetaTime.Start;

        private static MetaState Read(string json) => MetaStateMapper.Read(json, MetaConfig.Default, LevelTierTable.Default, Now);

        // A state with every part away from its new-player value.
        private static MetaState Busy()
        {
            var fresh = MetaState.New(MetaConfig.Default, LevelTierTable.Default, Now);
            var progression = fresh.Progression.RecordWin(1, 400).RecordLoss(2).RecordWin(2, 380);
            var hearts = new Hearts(3, Now.AddMinutes(-7), Now.AddMinutes(45));
            var boosters = new BoosterInventory(new[] { 2, 0, 5, 1 }, new[] { true, false, true, false });
            var daily = new DailyRewards(9, 2, 20512L);
            var events = new[] { new EventProgress("pixel_pass", 14, 2, 1, true) };
            return new MetaState(MetaState.CurrentFormatVersion, new Wallet(1234), hearts, boosters, progression, new ContinueTracker(true, 1),
                daily, events, 3);
        }

        [Test]
        public void WriteRead_EveryPart_RoundTrips()
        {
            var state = Busy();

            var read = Read(MetaStateMapper.Write(state));

            Assert.AreEqual(state.FormatVersion, read.FormatVersion);
            Assert.AreEqual(1234, read.Wallet.Coins);
            Assert.AreEqual(state.Hearts.Count, read.Hearts.Count);
            Assert.AreEqual(state.Hearts.RegenAnchorUtc, read.Hearts.RegenAnchorUtc);
            Assert.AreEqual(state.Hearts.UnlimitedUntilUtc, read.Hearts.UnlimitedUntilUtc);
            CollectionAssert.AreEqual(state.Boosters.Counts, read.Boosters.Counts);
            CollectionAssert.AreEqual(state.Boosters.IntroClaimed, read.Boosters.IntroClaimed);
            Assert.AreEqual(state.Progression.HighestCompleted, read.Progression.HighestCompleted);
            CollectionAssert.AreEqual(state.Progression.Records, read.Progression.Records);
            Assert.IsTrue(read.Continues.IsFreeContinueUsed);
            Assert.AreEqual(1, read.Continues.PaidThisAttempt);
            Assert.AreEqual(9, read.Daily.ClaimedDays);
            Assert.AreEqual(2, read.Daily.CalendarIndex);
            Assert.AreEqual(20512L, read.Daily.LastClaimDay);
            Assert.AreEqual(1, read.Events.Count);
            Assert.AreEqual("pixel_pass", read.Events[0].EventId);
            Assert.AreEqual(14, read.Events[0].Points);
            Assert.AreEqual(2, read.Events[0].FreeTiersPaid);
            Assert.AreEqual(1, read.Events[0].PaidTiersPaid);
            Assert.IsTrue(read.Events[0].HasPaidTrack);
            Assert.AreEqual(3, read.PendingAttempt);
        }

        [Test]
        public void WriteRead_NewPlayer_NeverClaimedDailyKept()
        {
            var fresh = MetaState.New(MetaConfig.Default, LevelTierTable.Default, Now);

            var read = Read(MetaStateMapper.Write(fresh));

            Assert.AreEqual(DailyRewards.NeverClaimed, read.Daily.LastClaimDay);
            Assert.AreEqual(MetaState.NoPendingAttempt, read.PendingAttempt);
            Assert.AreEqual(500, read.Wallet.Coins);
        }

        [Test]
        public void Read_EmptyObject_NewPlayerValues()
        {
            var read = Read("{}");

            Assert.AreEqual(MetaState.CurrentFormatVersion, read.FormatVersion);
            Assert.AreEqual(500, read.Wallet.Coins);
            Assert.AreEqual(5, read.Hearts.Count);
            Assert.AreEqual(Now, read.Hearts.RegenAnchorUtc);
            Assert.IsFalse(read.Hearts.IsUnlimited(Now));
            CollectionAssert.AreEqual(new[] { 0, 0, 0, 0 }, read.Boosters.Counts);
            Assert.AreEqual(0, read.Progression.HighestCompleted);
            Assert.AreEqual(LevelTierTable.Default.LevelCount, read.Progression.LevelCount);
            Assert.AreEqual(DailyRewards.NeverClaimed, read.Daily.LastClaimDay);
            Assert.AreEqual(0, read.Events.Count);
            Assert.AreEqual(MetaState.NoPendingAttempt, read.PendingAttempt);
        }

        [Test]
        public void Read_MissingKeysInParts_EachTakesItsDefault()
        {
            // A save from before some fields existed: coins only, hearts without timers, a record without bestTicks.
            var read = Read("{\"coins\":77,\"hearts\":{\"count\":2},\"progression\":{\"highestCompleted\":1,\"records\":[{\"attempts\":1,\"wins\":1,\"bestTicks\":90},{\"attempts\":2}]}}");

            Assert.AreEqual(77, read.Wallet.Coins);
            Assert.AreEqual(2, read.Hearts.Count);
            Assert.AreEqual(Now, read.Hearts.RegenAnchorUtc, "a missing anchor starts the timer now");
            Assert.AreEqual(new LevelRecord(1, 1, 90), read.Progression.RecordOf(1));
            Assert.AreEqual(new LevelRecord(2, 0, LevelRecord.NoBestTicks), read.Progression.RecordOf(2));
            Assert.AreEqual(MetaState.NoPendingAttempt, read.PendingAttempt);
        }

        [Test]
        public void Read_ShortBoosterArrays_PaddedWithNewPlayerValues()
        {
            var read = Read("{\"boosters\":{\"counts\":[4,1],\"introClaimed\":[true]}}");

            CollectionAssert.AreEqual(new[] { 4, 1, 0, 0 }, read.Boosters.Counts);
            CollectionAssert.AreEqual(new[] { true, false, false, false }, read.Boosters.IntroClaimed);
        }

        [Test]
        public void Read_MoreBoostersThanExist_Throws()
        {
            Assert.Throws<FormatException>(() => Read("{\"boosters\":{\"counts\":[1,1,1,1,1]}}"));
        }

        [Test]
        public void Read_NewerFormat_Throws()
        {
            Assert.Throws<FormatException>(() => Read("{\"formatVersion\":" + (MetaState.CurrentFormatVersion + 1) + "}"));
        }

        [Test]
        public void Read_NegativeCoins_Throws()
        {
            Assert.Catch<ArgumentException>(() => Read("{\"coins\":-5}"));
        }

        [Test]
        public void Read_Empty_Throws()
        {
            Assert.Throws<FormatException>(() => Read(string.Empty));
        }

        [Test]
        public void Read_NotJson_Throws()
        {
            Assert.Catch<Exception>(() => Read("not a save"));
        }

        // Module 36: the day the calendar last opened by itself rides in the daily record; the format stays 2.
        [Test]
        public void WriteRead_LastShownDay_RoundTrips()
        {
            var fresh = MetaState.New(MetaConfig.Default, LevelTierTable.Default, Now);
            var state = fresh.WithDaily(new DailyRewards(4, 4, 20510L, 20511L));

            var read = Read(MetaStateMapper.Write(state));

            Assert.AreEqual(20511L, read.Daily.LastShownDay);
            Assert.AreEqual(20510L, read.Daily.LastClaimDay);
            Assert.AreEqual(2, MetaState.CurrentFormatVersion, "no format bump for the new key");
        }

        [Test]
        public void Read_DailyWithoutLastShownDay_NeverShown()
        {
            var read = Read("{\"formatVersion\":2,\"daily\":{\"claimedDays\":3,\"calendarIndex\":3,\"lastClaimDay\":20500}}");

            Assert.AreEqual(DailyRewards.NeverShown, read.Daily.LastShownDay);
            Assert.AreEqual(20500L, read.Daily.LastClaimDay);
        }

        [Test]
        public void WriteRead_NewPlayer_NeverShownKept()
        {
            var read = Read(MetaStateMapper.Write(MetaState.New(MetaConfig.Default, LevelTierTable.Default, Now)));

            Assert.AreEqual(DailyRewards.NeverShown, read.Daily.LastShownDay);
        }

        // Module 37: the Win Streak progress round-trips with no extra key; the format stays 2.
        [Test]
        public void WriteRead_StreakProgress_RoundTripsWithoutARoundKey()
        {
            var fresh = MetaState.New(MetaConfig.Default, LevelTierTable.Default, Now);
            var state = fresh.WithEvent(new EventProgress("win-streak", 4, 1, 0, false));

            var json = MetaStateMapper.Write(state);
            var read = Read(json);

            Assert.AreEqual(4, read.EventOf("win-streak").Points);
            Assert.AreEqual(1, read.EventOf("win-streak").FreeTiersPaid);
            StringAssert.DoesNotContain("\"round\"", json, "D71: no round count is kept");
            Assert.AreEqual(2, MetaState.CurrentFormatVersion);
        }

        // D71: a save from a build that still wrote the round key loads; the key is ignored.
        [Test]
        public void Read_EventWithAStrayRoundKey_Loads()
        {
            var read = Read("{\"formatVersion\":2,\"events\":[{\"eventId\":\"win-streak\",\"points\":5,\"freeTiersPaid\":1,\"paidTiersPaid\":0,\"hasPaidTrack\":false,\"round\":2}]}");

            Assert.AreEqual(5, read.EventOf("win-streak").Points);
            Assert.AreEqual(1, read.EventOf("win-streak").FreeTiersPaid);
        }
    }
}
