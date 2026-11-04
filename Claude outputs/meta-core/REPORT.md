# Meta core - Report

Branch: claude/awesome-darwin-bbgv1l. Cloud session, unattended; the
task text was the approved plan.

## Test count

155 tests run and passed in a scratch .NET 8 harness (NUnit 3.14,
C# 9) outside the repo that builds Core, Meta and Platform as separate
assemblies, as the asmdefs do: 153 new Meta/Platform tests plus the two
existing smoke tests. Not run in Unity; the Unity count should be the
previous total plus 153.

## Owner steps in Unity

1. Pull the branch and let the Editor import (it generates the .meta
   files for the new scripts and the Assets/Tests/Meta folder).
2. Window > General > Test Runner > Edit Mode > Run All.
3. Review the ASSUMED values and the open points below.

## Files

LoopBlast.Meta (Assets/Scripts/Meta): BoosterId.cs, Reward.cs,
MetaConfig.cs, Wallet.cs, Hearts.cs, BoosterInventory.cs,
UnlockSchedule.cs, LevelTierTable.cs, Progression.cs,
ContinueTracker.cs, RewardRules.cs, DailyRewards.cs, EventDef.cs,
EventProgress.cs, EventDefs.cs, RewardQueue.cs, LossWarning.cs.

LoopBlast.Platform (Assets/Scripts/Platform): ISaveStore.cs,
MetaState.cs, MetaSession.cs. IClock.cs unchanged.

Tests (Assets/Tests/Meta): MetaTestSupport.cs (FakeClock,
InMemorySaveStore, MetaTime), WalletTests, HeartsTests,
BoosterInventoryTests, ProgressionTests, LevelTierTableTests,
UnlockScheduleTests, RewardRulesTests, DailyRewardsTests,
EventProgressTests, EventDefTests, EventDefsTests, RewardQueueTests,
LossWarningTests, MetaConfigTests, RewardTests, MetaStateTests,
MetaSessionTests.

## Public surface

The class list and members are in SPEC-DRAFT.md in this folder. In
short: immutable rule types in Meta whose methods take `DateTime
nowUtc` and return new values (Try methods return false and change
nothing on refusal), a MetaState snapshot and ISaveStore in Platform,
and MetaSession as the single mutable entry point that reads IClock,
applies rewards, queues them and saves.

## Decisions made (open points decided by me)

1. Meta rules take `DateTime nowUtc`, not IClock: Platform references
   Meta, so Meta cannot see IClock. MetaSession in Platform injects
   the clock. This adds a class not named in the task (MetaSession).
2. Meta has its own BoosterId enum (same order as Runtime BoosterKind)
   because Meta cannot reference Runtime.
3. "Unlocked" means the current level (next level to play) has reached
   the feature level. "Daily rewards after 3" (D27) is therefore level
   4 in the schedule.
4. Tiers live in LevelTierTable with the Module 26 suggested tiers,
   since level files have no tier field. A test checks the first Hard
   and Very Hard levels match the schedule.
5. Booster purchase: one pack of 3 for 1900 coins (from the Hand x3 for
   1900 offer in MECHANICS 10). ASSUMED. Locked boosters cannot be
   bought.
6. Continue: the free continue does not count as a paid step, so the
   next continue in that same attempt costs 900, not 1900. Steps past
   the configured list repeat the last price (the third price is OPEN
   in MECHANICS). A new attempt is started by TryStartLevel.
7. Hearts: a heart is taken on RecordLoss (declined continue, give-up,
   restart), not on start; starting needs a heart or unlimited hearts.
   Losing from full starts the regen timer at that moment. A clock set
   back grants nothing and restarts the interval. Regen runs during
   unlimited periods as normal.
8. Unlimited hearts granted while a period runs extend it from its
   current end.
9. Daily rewards: a day is the date of UTC plus a configurable offset
   (default 0, UTC midnight; Istanbul would be +3 h). A missed day
   does not reset the calendar by default (flag in config). The
   cumulative milestones pay once each and do not repeat after 23.
   Calendar and milestone contents are ASSUMED (the reference hides
   them).
10. Events: one generic progress engine. Pixel Pass keeps keys on a
    loss; Win Streak falls back to the highest checkpoint at or below
    its points. Each tier pays once per track, so climbing back never
    pays a checkpoint twice. Wins and losses outside [start, end) change
    nothing. Unlocking the paid track pays the paid rewards of tiers
    already reached and is allowed after the event ends. Default tables
    (Pass: 1 key per win, 10 tiers every 2 keys; Streak: checkpoints
    3, 6, 10 with coin and booster chests) are ASSUMED.
11. Events only count once unlocked by the schedule (Win Streak 9,
    Pixel Pass 15) and while active; progress is created on the first
    counted win.
12. LossWarning lists the heart and only events that would actually
    lose points. Pixel Pass progress is never lost on a loss in the
    reference, so it does not appear unless its rule is changed; the
    task mentioned "pass progress", which the generic rule covers if a
    pass with a losing rule is ever defined.
13. Rewards are applied when earned; RewardQueue is presentation only
    and is not saved.
14. Progression records attempts, wins and best time in simulation
    ticks per level ("per-level best"). A save from a campaign of
    another length is resized on load.
15. Booster intro grants are handed out in TryStartLevel for every
    unlocked booster not yet granted, and queued with source
    BoosterIntro.
16. Tests live in a new Assets/Tests/Meta folder (same asmdef) rather
    than flat in Assets/Tests, to keep the Meta suite together.

## Deviations from the task

- MetaState is in Platform as asked; it is composed of the Meta value
  types. The in-memory store is test-only (Assets/Tests/Meta).
- MetaAssemblyInfo and PlatformAssemblyInfo markers are kept because
  the existing smoke tests use them and test helpers were not to be
  edited.
- No JSON round trip: JsonUtility belongs to Serialization; the round
  trip is through ISaveStore with the snapshot type.

## Open for the owner

- Booster pack size and price, daily calendar and milestone contents,
  Pass and Streak tables, all marked ASSUMED in code comments.
- Third and later continue price (now repeats 1900).
- Whether a missed daily day should reset the calendar.
- Day boundary: UTC midnight or the player's local midnight (the
  offset could come from the platform at runtime).

## Commits

- feat(meta): add meta core rules, unlock schedule, events and save snapshot
- test(meta): add edit mode tests for the meta core
- docs(meta): add meta core draft spec and report
