using System;
using System.Collections.Generic;
using LoopBlast.Meta;

namespace LoopBlast.Platform
{
    /// <summary>
    /// The one place where Meta rules meet the clock and the save store. Reads the
    /// time from <see cref="IClock"/>, applies a Meta rule, applies any rewards it
    /// earned, queues them for presentation and saves. UI screens call this; they
    /// never combine Meta rules themselves. Not static: the owner of the game
    /// session holds one instance.
    /// </summary>
    public sealed class MetaSession
    {
        private readonly IClock clock;
        private readonly ISaveStore store;
        private readonly EventDef[] events;

        /// <summary>
        /// Loads the saved state or creates a new player. A save from a campaign of
        /// another length is resized (<see cref="Progression.WithLevelCount"/>).
        /// </summary>
        public MetaSession(IClock clock, ISaveStore store, MetaConfig config, UnlockSchedule schedule,
            LevelTierTable tiers, IReadOnlyList<EventDef> events)
        {
            this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            Config = config ?? throw new ArgumentNullException(nameof(config));
            Schedule = schedule ?? throw new ArgumentNullException(nameof(schedule));
            Tiers = tiers ?? throw new ArgumentNullException(nameof(tiers));
            var source = events ?? new EventDef[0];
            this.events = new EventDef[source.Count];
            for (var i = 0; i < source.Count; i++)
            {
                this.events[i] = source[i] ?? throw new ArgumentException($"Event {i} is null.", nameof(events));
            }

            Rewards = RewardQueue.Empty;
            if (store.TryLoad(out var loaded) && loaded != null)
            {
                State = loaded.WithProgression(loaded.Progression.WithLevelCount(tiers.LevelCount));
                SettleLeftoverAttempt();
            }
            else
            {
                State = MetaState.New(config, tiers, clock.UtcNow);
                store.Save(State);
            }
        }

        /// <summary>
        /// The level whose unfinished attempt this session recorded as a loss when it
        /// loaded the save (the game was closed during a level or on its loss result),
        /// or <see cref="MetaState.NoPendingAttempt"/>.
        /// </summary>
        public int RecoveredLossLevel { get; private set; }

        /// <summary>Tunables.</summary>
        public MetaConfig Config { get; }

        /// <summary>Unlock schedule.</summary>
        public UnlockSchedule Schedule { get; }

        /// <summary>Campaign levels and tiers.</summary>
        public LevelTierTable Tiers { get; }

        /// <summary>The current snapshot; saved after every change.</summary>
        public MetaState State { get; private set; }

        /// <summary>Rewards earned and not yet shown.</summary>
        public RewardQueue Rewards { get; private set; }

        /// <summary>The next level to play.</summary>
        public int CurrentLevel => State.Progression.CurrentLevel;

        /// <summary>Hearts now, regeneration included.</summary>
        public int HeartCount => State.Hearts.CountAt(Config, clock.UtcNow);

        /// <summary>Whether unlimited hearts are running now.</summary>
        public bool IsUnlimitedHearts => State.Hearts.IsUnlimited(clock.UtcNow);

        /// <summary>Events that count now: unlocked at the current level and inside their window.</summary>
        public IReadOnlyList<EventDef> ActiveEvents()
        {
            var now = clock.UtcNow;
            var list = new List<EventDef>();
            foreach (var def in events)
            {
                if (def.IsActive(now) && Schedule.IsUnlocked(def.UnlockFeature, CurrentLevel))
                {
                    list.Add(def);
                }
            }

            return list;
        }

        /// <summary>
        /// Starts an attempt: needs a playable level and a heart (or unlimited).
        /// Resets the continue price steps, hands out booster intro grants due
        /// at the current level and saves the attempt as pending until
        /// <see cref="RecordWin"/> or <see cref="RecordLoss"/> ends it. False changes nothing.
        /// </summary>
        public bool TryStartLevel(int level)
        {
            var now = clock.UtcNow;
            if (!State.Progression.CanPlay(level) || !State.Hearts.CanPlay(Config, now))
            {
                return false;
            }

            var boosters = State.Boosters.ClaimIntroGrants(Config, Schedule, CurrentLevel, out var granted);
            var grants = new List<RewardGrant>();
            foreach (var id in granted)
            {
                if (Config.BoosterIntroGrant > 0)
                {
                    grants.Add(new RewardGrant(RewardSource.BoosterIntro, Reward.BoosterReward(id, Config.BoosterIntroGrant)));
                }
            }

            Commit(State.WithContinues(State.Continues.NewAttempt()).WithBoosters(boosters).WithPendingAttempt(level), grants, false);
            return true;
        }

        /// <summary>Whether an in-level restart of <paramref name="level"/> is free (levels 1 to <see cref="MetaConfig.FreeRestartLevels"/>, D65).</summary>
        public bool IsRestartFree(int level) => level >= 1 && level <= Config.FreeRestartLevels;

        /// <summary>
        /// Records an in-level restart of <paramref name="level"/>: on a free level only
        /// the continue price steps start over and the attempt stays pending; on any
        /// other level it is a lost attempt (<see cref="RecordLoss"/>), and playing again
        /// needs <see cref="TryStartLevel"/> with its heart check.
        /// </summary>
        public void RecordRestart(int level)
        {
            if (IsRestartFree(level))
            {
                Commit(State.WithContinues(State.Continues.NewAttempt()), null, false);
                return;
            }

            RecordLoss(level);
        }

        /// <summary>
        /// Ends the pending attempt of <paramref name="level"/> without a result: no loss, no heart, no progress
        /// (a level file that failed to load, or leaving a free level 1 to <see cref="MetaConfig.FreeRestartLevels"/>
        /// for the map). The continue reset and intro grants of <see cref="TryStartLevel"/> stay. False, changing
        /// nothing, when <paramref name="level"/> is not the pending attempt.
        /// </summary>
        public bool CancelPendingAttempt(int level)
        {
            if (level == MetaState.NoPendingAttempt || State.PendingAttempt != level)
            {
                return false;
            }

            Commit(State.WithPendingAttempt(MetaState.NoPendingAttempt), null, false);
            return true;
        }

        /// <summary>Whether crediting <paramref name="amount"/> coins now stays within <see cref="MetaConfig.MaxCoins"/>.</summary>
        public bool CanCredit(int amount) => amount >= 0 && State.Wallet.Coins <= Config.MaxCoins - amount;

        /// <summary>
        /// Records a win: progress, win coins (doubled by the ad), event points and
        /// newly reached tiers. Returns every grant, also queued in <see cref="Rewards"/>.
        /// </summary>
        public IReadOnlyList<RewardGrant> RecordWin(int level, int ticks, bool isAdDoubled)
        {
            var now = clock.UtcNow;
            var active = ActiveEvents();
            var state = State.WithProgression(State.Progression.RecordWin(level, ticks)).WithPendingAttempt(MetaState.NoPendingAttempt);
            var grants = new List<RewardGrant>(RewardRules.WinGrants(Config, isAdDoubled));
            foreach (var def in active)
            {
                var progress = (state.EventOf(def.Id) ?? EventProgress.Start(def)).RecordWin(def, now, out var eventGrants);
                state = state.WithEvent(progress);
                grants.AddRange(eventGrants);
            }

            Commit(state, grants, true);
            return grants;
        }

        /// <summary>The single loss dialog's content for a loss right now (D24).</summary>
        public LossWarning PendingLossWarning()
        {
            var active = ActiveEvents();
            return LossWarning.Build(Config, State.Hearts, clock.UtcNow, active, State.Events);
        }

        /// <summary>
        /// Records a lost attempt (declined continue, give-up or restart): one
        /// heart unless unlimited, the loss rule of every active event, and the
        /// attempt in the level's record.
        /// </summary>
        public void RecordLoss(int level)
        {
            var now = clock.UtcNow;
            var state = State.WithProgression(State.Progression.RecordLoss(level)).WithHearts(State.Hearts.Lose(Config, now))
                .WithPendingAttempt(MetaState.NoPendingAttempt);
            foreach (var def in ActiveEvents())
            {
                var progress = state.EventOf(def.Id);
                if (progress != null)
                {
                    state = state.WithEvent(progress.RecordLoss(def, now));
                }
            }

            Commit(state, null, false);
        }

        /// <summary>Price of the next continue in this attempt (0 for the free one).</summary>
        public int ContinuePrice => RewardRules.ContinuePrice(Config, State.Continues);

        /// <summary>Buys a continue; false when coins are short (D25 opens the coin-pack card).</summary>
        public bool TryBuyContinue()
        {
            if (!RewardRules.TryBuyContinue(Config, State.Continues, State.Wallet, out var tracker, out var wallet))
            {
                return false;
            }

            Commit(State.WithContinues(tracker).WithWallet(wallet), null, false);
            return true;
        }

        /// <summary>Buys one booster pack; false while locked or when coins are short.</summary>
        public bool TryBuyBooster(BoosterId id)
        {
            if (!State.Boosters.TryBuyPack(id, Config, Schedule, CurrentLevel, State.Wallet, out var boosters, out var wallet))
            {
                return false;
            }

            Commit(State.WithBoosters(boosters).WithWallet(wallet), null, false);
            return true;
        }

        /// <summary>Spends one booster after the simulation accepted its use; false at 0.</summary>
        public bool TryUseBooster(BoosterId id)
        {
            if (!State.Boosters.TryUse(id, out var boosters))
            {
                return false;
            }

            Commit(State.WithBoosters(boosters), null, false);
            return true;
        }

        /// <summary>Refills hearts for coins; false when full or short.</summary>
        public bool TryRefillHearts()
        {
            if (!State.Hearts.TryRefill(Config, clock.UtcNow, State.Wallet, out var hearts, out var wallet))
            {
                return false;
            }

            Commit(State.WithHearts(hearts).WithWallet(wallet), null, false);
            return true;
        }

        /// <summary>+1 heart for a (representative) rewarded ad.</summary>
        public void AddHeartFromAd() => Commit(State.WithHearts(State.Hearts.AddOne(Config, clock.UtcNow)), null, false);

        /// <summary>
        /// Credits coins from the representative shop (no payment, D24), stopping at <see cref="MetaConfig.MaxCoins"/>,
        /// so the unlimited demo shop never overflows the wallet. Returns the coins actually credited; a negative
        /// amount throws.
        /// </summary>
        public int CreditCoins(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "Credit cannot be negative.");
            }

            var coins = State.Wallet.Coins;
            var credited = coins >= Config.MaxCoins ? 0 : Math.Min(amount, Config.MaxCoins - coins);
            if (credited > 0)
            {
                Commit(State.WithWallet(State.Wallet.Credit(credited)), null, false);
            }

            return credited;
        }

        /// <summary>Whether daily rewards are unlocked and today's is unclaimed.</summary>
        public bool CanClaimDaily =>
            Schedule.IsUnlocked(Feature.DailyRewards, CurrentLevel) && State.Daily.CanClaim(Config, clock.UtcNow, clock.LocalUtcOffset);

        /// <summary>Claims today's daily reward; false when locked or already claimed.</summary>
        public bool TryClaimDaily()
        {
            if (!Schedule.IsUnlocked(Feature.DailyRewards, CurrentLevel)
                || !State.Daily.TryClaim(Config, clock.UtcNow, clock.LocalUtcOffset, out var daily, out var grants))
            {
                return false;
            }

            Commit(State.WithDaily(daily), grants, true);
            return true;
        }

        /// <summary>Whether daily rewards are unlocked at the current level (Module 36: the map button shows from here).</summary>
        public bool IsDailyUnlocked => Schedule.IsUnlocked(Feature.DailyRewards, CurrentLevel);

        /// <summary>Whether today's daily reward has been claimed (unlock aside: the calendar view's checks).</summary>
        public bool IsDailyClaimedToday => !State.Daily.CanClaim(Config, clock.UtcNow, clock.LocalUtcOffset);

        /// <summary>The 0-based calendar day today's claim pays (or the next claim pays, after today's), missed-day rule applied.</summary>
        public int DailyNextCalendarIndex => State.Daily.NextCalendarIndex(Config, clock.UtcNow, clock.LocalUtcOffset);

        /// <summary>
        /// Whether the calendar should open by itself on this map open (Module 36, D70): unlocked, today's reward
        /// unclaimed and the calendar not yet shown today.
        /// </summary>
        public bool ShouldAutoShowDaily =>
            IsDailyUnlocked && State.Daily.ShouldAutoShow(Config, clock.UtcNow, clock.LocalUtcOffset);

        /// <summary>Saves that the calendar was shown today, so it does not open by itself again until tomorrow.</summary>
        public void MarkDailyShown()
        {
            var daily = State.Daily.WithShown(Config, clock.UtcNow, clock.LocalUtcOffset);
            if (!ReferenceEquals(daily, State.Daily))
            {
                Commit(State.WithDaily(daily), null, false);
            }
        }

        /// <summary>
        /// Development tool only (the map's Dev panel, Module 36): the daily rewards record starts over as a new
        /// player's (nothing claimed, never shown), so today's claim and the auto-open can be tried again. Saves.
        /// </summary>
        public void DevResetDaily() => Commit(State.WithDaily(DailyRewards.New()), null, false);

        /// <summary>Unlocks the paid track of an event (flag only, D24); false when unknown or owned.</summary>
        public bool TryUnlockPaidTrack(string eventId)
        {
            var def = Find(eventId);
            if (def == null)
            {
                return false;
            }

            var progress = State.EventOf(def.Id) ?? EventProgress.Start(def);
            if (!progress.TryUnlockPaidTrack(def, out var next, out var grants))
            {
                return false;
            }

            Commit(State.WithEvent(next), grants, true);
            return true;
        }

        /// <summary>
        /// The win screen's x2 after its representative ad (D67): credits
        /// <see cref="RewardRules.AdBonusCoins"/> once more, stopping at
        /// <see cref="MetaConfig.MaxCoins"/>; nothing is queued, the win screen shows it
        /// where it was earned. Returns the coins credited. One x2 per win is the
        /// win screen's rule.
        /// </summary>
        public int CreditWinAdBonus() => CreditCoins(RewardRules.AdBonusCoins(Config));

        /// <summary>
        /// Takes the newest waiting reward from <paramref name="source"/>, leaving every
        /// other one in order (D67: the win screen takes its LevelWin entry, BoosterIntro
        /// entries stay for Module 35). False when none from that source waits.
        /// </summary>
        public bool TryTakeReward(RewardSource source, out RewardGrant grant)
        {
            if (!Rewards.TryTakeLast(source, out grant, out var rest))
            {
                return false;
            }

            Rewards = rest;
            return true;
        }

        /// <summary>
        /// Development tool only (the map's Dev panel in development builds and the
        /// Editor, Module 33): makes <paramref name="level"/> the current level, every
        /// earlier level counted as won, with no coins, rewards, hearts or records
        /// added, and saves. Throws outside 1..the campaign size.
        /// </summary>
        public void DevSetCurrentLevel(int level)
        {
            if (level < 1 || level > Tiers.LevelCount)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, $"Level must be 1..{Tiers.LevelCount}.");
            }

            // Module 35: the levels counted as won count as taught too (exit check: the jumped-to level shows its card).
            Commit(State.WithProgression(State.Progression.WithCurrentLevel(level)).WithTutorials(State.Tutorials.WithSeenThroughLevel(level - 1)),
                null, false);
        }

        /// <summary>Tutorial steps done and intro cards seen (Module 35).</summary>
        public TutorialFlags Tutorials => State.Tutorials;

        /// <summary>Saves that <paramref name="count"/> steps of <paramref name="level"/>'s tutorial are finished; a lower count changes nothing.</summary>
        public void MarkTutorialStepsDone(int level, int count) => CommitTutorials(State.Tutorials.WithStepsDone(level, count));

        /// <summary>Saves that the New Feature card of <paramref name="feature"/> was seen.</summary>
        public void MarkFeatureCardSeen(Feature feature) => CommitTutorials(State.Tutorials.WithFeatureCardSeen(feature));

        /// <summary>Saves that the intro card of <paramref name="booster"/> was seen.</summary>
        public void MarkBoosterCardSeen(BoosterId booster) => CommitTutorials(State.Tutorials.WithBoosterCardSeen(booster));

        /// <summary>
        /// Takes the waiting BoosterIntro reward of <paramref name="booster"/> and no other (Module 35: its intro card
        /// consumes it; the grant is already in the inventory). False when none waits.
        /// </summary>
        public bool TryTakeBoosterIntro(BoosterId booster, out RewardGrant grant)
        {
            if (!Rewards.TryTakeLast(RewardSource.BoosterIntro, booster, out grant, out var rest))
            {
                return false;
            }

            Rewards = rest;
            return true;
        }

        /// <summary>
        /// Development tool only (the map's Dev panel, Module 35, and the Play Mode tests): with
        /// <paramref name="isSeen"/> false every tutorial step and intro card shows again ("Reset tutorials"); with
        /// true every one counts as seen. Saves.
        /// </summary>
        public void DevSetTutorialsSeen(bool isSeen) =>
            CommitTutorials(isSeen ? State.Tutorials.WithSeenThroughLevel(Tiers.LevelCount) : TutorialFlags.None);

        private void CommitTutorials(TutorialFlags flags)
        {
            if (ReferenceEquals(flags, State.Tutorials))
            {
                return;
            }

            Commit(State.WithTutorials(flags), null, false);
        }

        /// <summary>Takes the next reward to show; false when none waits.</summary>
        public bool TryDequeueReward(out RewardGrant grant)
        {
            if (!Rewards.TryDequeue(out grant, out var rest))
            {
                return false;
            }

            Rewards = rest;
            return true;
        }

        // A saved attempt that never ended (the game closed in a level or on its loss result) costs its heart once now.
        // A level the campaign no longer offers is dropped without a loss.
        private void SettleLeftoverAttempt()
        {
            var level = State.PendingAttempt;
            if (level == MetaState.NoPendingAttempt)
            {
                return;
            }

            if (!State.Progression.CanPlay(level))
            {
                Commit(State.WithPendingAttempt(MetaState.NoPendingAttempt), null, false);
                return;
            }

            RecordLoss(level);
            RecoveredLossLevel = level;
        }

        private EventDef Find(string eventId)
        {
            foreach (var def in events)
            {
                if (string.Equals(def.Id, eventId, StringComparison.Ordinal))
                {
                    return def;
                }
            }

            return null;
        }

        private void Commit(MetaState state, IReadOnlyList<RewardGrant> grants, bool isApplyingGrants)
        {
            if (grants != null && isApplyingGrants)
            {
                var now = clock.UtcNow;
                foreach (var grant in grants)
                {
                    state = Apply(state, grant.Reward, now);
                }
            }

            State = state;
            Rewards = Rewards.Enqueue(grants);
            store.Save(State);
        }

        private static MetaState Apply(MetaState state, Reward reward, DateTime nowUtc)
        {
            switch (reward.Kind)
            {
                case RewardKind.Coins:
                    return state.WithWallet(state.Wallet.Credit(reward.Amount));
                case RewardKind.Booster:
                    return state.WithBoosters(state.Boosters.Add(reward.Booster, reward.Amount));
                case RewardKind.UnlimitedHeartsMinutes:
                    return state.WithHearts(state.Hearts.GrantUnlimited(nowUtc, TimeSpan.FromMinutes(reward.Amount)));
                default:
                    throw new ArgumentOutOfRangeException(nameof(reward), reward.Kind, "Unknown reward kind.");
            }
        }
    }
}
