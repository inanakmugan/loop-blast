# Module 27 (draft) - Meta core

Draft for owner review, written after the implementation on branch
claude/awesome-darwin-bbgv1l. Phase 8 (docs/ROADMAP.md). The pure C#
rules of the meta systems of D24, with Edit Mode tests; no UI, no
Runtime wiring, no JSON. Once approved it can move to docs/Modules with
the number the owner picks.

Read first: docs/ARCHITECTURE.md sections 1, 5 and 6; docs/DECISIONS.md
D24, D25, D27, D34, D57; docs/MECHANICS.md sections 7 (continue), 9
(booster intro) and 10 (economy); docs/CONVENTIONS.md.

## Responsibility

- Every Meta tunable as data (MetaConfig), every unlock as data
  (UnlockSchedule, D27/D57), tiers per level as data (LevelTierTable).
- Rules for coins, hearts, boosters, progression, continue pricing,
  daily rewards and events, as immutable values with pure methods that
  take the current UTC time instead of reading a clock.
- One persisted snapshot (MetaState) behind ISaveStore, and one session
  object (MetaSession) where the clock, the store and the rules meet.

## Out of scope

UI screens and the reward and loss dialogs; Runtime switching from the
D34 development counts to the inventory; the JSON form of MetaState and
the WebGL ISaveStore (Serialization/Runtime); shop coin packs (only a
credit call), leaderboard, Pixel Race; the "Locked" continue effect
(simulation); `Loop Blast > Dev > Clear Saved Data` (needs the real
store).

## Layering

- LoopBlast.Meta references only Core and cannot see IClock (Platform
  references Meta). Rules therefore take `DateTime nowUtc`.
- LoopBlast.Platform holds ISaveStore, MetaState and MetaSession;
  MetaSession reads IClock once per call and passes the time down.
- Meta has its own BoosterId (same order as Runtime BoosterKind);
  Runtime maps the two.

## Meta

- MetaConfig. Starting coins 500, 40 per win, ad x2, hearts 5, regen 30
  minutes, refill 900, continue steps 900 then 1900 (last repeats),
  first continue free, booster pack 3 for 1900 (ASSUMED), intro grant
  1, 7-day calendar and milestones 8 / 15 / 23 (contents ASSUMED), day
  start offset (0 = UTC midnight), calendar reset on a missed day
  (false). Validated on construction.
- Reward, RewardKind (Coins, Booster, UnlimitedHeartsMinutes),
  RewardSource, RewardGrant.
- Wallet. Credit, CanAfford, TrySpend; never negative.
- Hearts. Count, regen anchor, unlimited-until. Settle(now) applies any
  number of intervals in one step; a clock set back grants nothing and
  restarts the interval. Lose (nothing while unlimited), AddOne (ad),
  TryRefill (fails when full or short), GrantUnlimited (extends from
  the current end), CanPlay, NextHeartAtUtc.
- BoosterInventory. Counts and intro-claimed flags; Add, TryUse,
  TryBuyPack (locked boosters cannot be bought), ClaimIntroGrants (the
  free one of the intro dialog, once per booster).
- UnlockSchedule. Feature enum covering tutorials, boosters, Queue
  features, Board Elements, tiers and meta screens; every feature must
  be listed once. Default = D57, meta screens per D27 (daily rewards 4,
  Win Streak 9, Pixel Pass 15). "Unlocked" means the current level
  (the next to play) has reached the feature's level.
- LevelTierTable. Level count and tier per level; default 40 levels
  with the Module 26 tiers (Hard 10, 14, 18, 21, 24, 27, 30, 34; Very
  Hard 28, 32, 36, 40).
- Progression. Highest completed, a LevelRecord per level (attempts,
  wins, best ticks), CurrentLevel, CanPlay, RecordWin, RecordLoss,
  WithLevelCount (saves from a campaign of another length).
- ContinueTracker and RewardRules. Win coins and grants; continue
  price: 0 while the game's free continue is unused, then the paid
  step of this attempt; NewAttempt resets the steps.
- DailyRewards. Claimed days, calendar index, last claim day number.
  One claim per day; the calendar advances per claim and cycles; the
  cumulative track pays each milestone once; a clock set back never
  allows a second claim.
- Events. EventDef (id, kind, start, end, ProgressRule, RewardTier
  list), active on [start, end). ProgressRule: points per win and a
  LossRule (Keep, FallBackToCheckpoint, ResetToZero) with checkpoints.
  RewardTier: threshold, free and paid rewards. EventProgress: points,
  tiers paid per track, paid-track flag; each tier pays once per
  track, so a streak that falls back never pays a checkpoint twice;
  unlocking the paid track pays the paid backlog. EventDefs builds
  Pixel Pass (keys per win, kept on loss, 10 tiers) and Win Streak
  (checkpoints 3, 6, 10).
- RewardQueue. Grants in earn order, presentation only.
- LossWarning. One list for give-up, restart and declined continue:
  the heart (unless unlimited) and every active event whose loss rule
  would lower its points.

## Platform

- ISaveStore: TryLoad, Save, Delete.
- MetaState: format version, Wallet, Hearts, BoosterInventory,
  Progression, ContinueTracker, DailyRewards, EventProgress list; With
  methods; the reward queue is not saved.
- MetaSession: TryStartLevel (heart and playable level; resets the
  continue steps; booster intro grants), RecordWin (progress, coins,
  active unlocked events), RecordLoss (heart, event loss rules,
  attempt), PendingLossWarning, ContinuePrice, TryBuyContinue,
  TryBuyBooster, TryUseBooster, TryRefillHearts, AddHeartFromAd,
  CreditCoins, CanClaimDaily, TryClaimDaily, TryUnlockPaidTrack,
  TryDequeueReward. Rewards are applied when earned, then queued; the
  state is saved after every change.

## Tests

One class per production class, fake clock for every time case: regen
across many intervals, stepwise equals at-once, clock set back,
unlimited expiry and extension, day boundaries with and without an
offset, missed days with and without reset, milestones 8/15/23 once,
event window edges, streak fallback and no double payout, paid-track
backlog, loss warning content, snapshot round trip, session flows.

## Exit check (owner)

- Unity compiles; Test Runner Edit Mode all green.
- Review the ASSUMED values and the open points in the report.

## Later

- JSON DTO for MetaState and the WebGL ISaveStore; Clear Saved Data
  menu command.
- Runtime: booster bar from the inventory (replacing D34 counts), map
  from Progression and LevelTierTable, dialogs from RewardQueue and
  LossWarning.
- Event definitions as a data file once the event screens exist.
