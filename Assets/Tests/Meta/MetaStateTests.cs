using System;
using LoopBlast.Meta;
using LoopBlast.Platform;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class MetaStateTests
    {
        private static MetaState NewState() => MetaState.New(MetaConfig.Default, LevelTierTable.Default, MetaTime.Start);

        [Test]
        public void New_Defaults_StartingValues()
        {
            var state = NewState();

            Assert.AreEqual(MetaState.CurrentFormatVersion, state.FormatVersion);
            Assert.AreEqual(500, state.Wallet.Coins);
            Assert.AreEqual(5, state.Hearts.Count);
            Assert.AreEqual(LevelTierTable.Default.LevelCount, state.Progression.LevelCount);
            Assert.IsEmpty(state.Events);
        }

        [Test]
        public void SaveAndLoad_InMemoryStore_RoundTripsEveryPart()
        {
            var store = new InMemorySaveStore();
            var def = EventDefs.WinStreak("s", MetaTime.Start, MetaTime.Start.AddDays(1));
            var state = NewState()
                .WithWallet(new Wallet(123))
                .WithHearts(new Hearts(2, MetaTime.Start, MetaTime.Start.AddHours(1)))
                .WithBoosters(BoosterInventory.Empty().Add(BoosterId.Shuffle, 4))
                .WithProgression(Progression.New(40).RecordWin(1, 99))
                .WithContinues(new ContinueTracker(true, 1))
                .WithDaily(new DailyRewards(3, 3, 42))
                .WithEvent(EventProgress.Start(def).RecordWin(def, MetaTime.Start, out _));

            store.Save(state);
            Assert.IsTrue(store.TryLoad(out var loaded));

            Assert.AreEqual(123, loaded.Wallet.Coins);
            Assert.AreEqual(2, loaded.Hearts.Count);
            Assert.AreEqual(MetaTime.Start.AddHours(1), loaded.Hearts.UnlimitedUntilUtc);
            Assert.AreEqual(4, loaded.Boosters.Count(BoosterId.Shuffle));
            Assert.AreEqual(1, loaded.Progression.HighestCompleted);
            Assert.AreEqual(99, loaded.Progression.RecordOf(1).BestTicks);
            Assert.AreEqual(1, loaded.Continues.PaidThisAttempt);
            Assert.AreEqual(42, loaded.Daily.LastClaimDay);
            Assert.AreEqual(1, loaded.EventOf("s").Points);
        }

        [Test]
        public void TryLoad_EmptyStore_False()
        {
            Assert.IsFalse(new InMemorySaveStore().TryLoad(out _));
        }

        [Test]
        public void Delete_AfterSave_NothingToLoad()
        {
            var store = new InMemorySaveStore();
            store.Save(NewState());

            store.Delete();

            Assert.IsFalse(store.TryLoad(out _));
        }

        [Test]
        public void WithEvent_SameId_Replaces()
        {
            var state = NewState()
                .WithEvent(new EventProgress("e", 1, 0, 0, false))
                .WithEvent(new EventProgress("e", 5, 0, 0, false));

            Assert.AreEqual(1, state.Events.Count);
            Assert.AreEqual(5, state.EventOf("e").Points);
        }

        [Test]
        public void Constructor_DuplicateEventProgress_Throws()
        {
            var s = NewState();
            var events = new[] { new EventProgress("e", 1, 0, 0, false), new EventProgress("e", 2, 0, 0, false) };

            Assert.Throws<ArgumentException>(() => new MetaState(1, s.Wallet, s.Hearts, s.Boosters, s.Progression, s.Continues, s.Daily, events));
        }

        [Test]
        public void New_NoPendingAttempt()
        {
            Assert.AreEqual(MetaState.NoPendingAttempt, NewState().PendingAttempt);
        }

        [Test]
        public void WithPendingAttempt_EveryOtherWithKeepsIt()
        {
            var state = NewState().WithPendingAttempt(7);

            Assert.AreEqual(7, state.WithWallet(new Wallet(1)).PendingAttempt);
            Assert.AreEqual(7, state.WithHearts(state.Hearts).PendingAttempt);
            Assert.AreEqual(7, state.WithEvent(new EventProgress("e", 0, 0, 0, false)).PendingAttempt);
            Assert.AreEqual(MetaState.NoPendingAttempt, state.WithPendingAttempt(MetaState.NoPendingAttempt).PendingAttempt);
        }

        [Test]
        public void Constructor_NegativePendingAttempt_Throws()
        {
            var s = NewState();

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new MetaState(1, s.Wallet, s.Hearts, s.Boosters, s.Progression, s.Continues, s.Daily, null, -1));
        }

        [Test]
        public void WithWallet_LeavesOriginalUnchanged()
        {
            var state = NewState();

            state.WithWallet(new Wallet(1));

            Assert.AreEqual(500, state.Wallet.Coins);
        }
    }
}
