# Meta core - Report

Branch: claude/awesome-darwin-bbgv1l. Cloud session, unattended; the
task text was the approved plan. Updated after the owner's decisions on
the values that were first guessed.

## Test count

164 tests run and passed in a scratch .NET 8 harness (NUnit 3.14,
C# 9) outside the repo that builds Core, Meta and Platform as separate
assemblies, as the asmdefs do: 162 new Meta/Platform tests plus the two
existing smoke tests. Not run in Unity; the Unity count should be the
previous total plus 162.

## Owner steps in Unity

1. Pull the branch and let the Editor import (it generates the .meta
   files for the new scripts and the Assets/Tests/Meta folder).
2. Window > General > Test Runner > Edit Mode > Run All.

## Files

LoopBlast.Meta (Assets/Scripts/Meta): BoosterId.cs, Reward.cs,
MetaConfig.cs, Wallet.cs, Hearts.cs, BoosterInventory.cs,
UnlockSchedule.cs, LevelTierTable.cs, Progression.cs,
ContinueTracker.cs, RewardRules.cs, DailyRewards.cs, EventDef.cs,
EventProgress.cs, EventDefs.cs, RewardQueue.cs, LossWarning.cs.

LoopBlast.Platform (Assets/Scripts/Platform): ISaveStore.cs,
MetaState.cs, MetaSession.cs; IClock.cs extended with LocalUtcOffset.

Tests (Assets/Tests/Meta): MetaTestSupport.cs (FakeClock with a
settable local offset, InMemorySaveStore, MetaTime), WalletTests,
HeartsTests, BoosterInventoryTests, ProgressionTests,
LevelTierTableTests, UnlockScheduleTests, RewardRulesTests,
DailyRewardsTests, EventProgressTests, EventDefTests, EventDefsTests,
RewardQueueTests, LossWarningTests, MetaConfigTests, RewardTests,
MetaStateTests, MetaSessionTests.

## Public surface

The class list and members are in SPEC-DRAFT.md in this folder. In
short: immutable rule types in Meta whose methods take `DateTime
nowUtc` (and, for daily rewards, the local UTC offset) and return new
values (Try methods return false and change nothing on refusal), a
MetaState snapshot and ISaveStore in Platform, and MetaSession as the
single mutable entry point that reads IClock, applies rewards, queues
them and saves.

## Defaults now in MetaConfig and EventDefs (owner decisions)

- Starting coins 500; 40 per win; ad x2.
- Hearts 5, one every 30 minutes, full refill 900.
- Continue: first continue in the game free, then per attempt 900,
  1900, 2900, then 2900 repeating.
- Booster purchase: 3 boosters for 1900 coins; intro grant 1.
- Day boundary: the device's local midnight (IsDayBoundaryLocal true,
  DayStartOffset 0); MetaSession passes IClock.LocalUtcOffset. Both
  switches stay configurable.
- Missing a day does not reset the calendar (switch kept, off).
- Calendar: day 1 100 coins; day 2 one Add Tray; day 3 150 coins; day 4
  one Hand; day 5 200 coins; day 6 one Shuffle; day 7 500 coins, one
  Super Shooter and 30 minutes of unlimited hearts.
- Milestones: day 8 300 coins and one of each booster; day 15 600
  coins and 60 minutes of unlimited hearts; day 23 1000 coins and two
  of each booster.
- Pixel Pass: 1 key per win, keys kept on a loss, 10 tiers every 2
  keys; free track alternates coins (50 + 25 per tier index) and one
  booster; paid track coins (100 + 50 per tier index) plus one booster,
  last tier 1000 coins and 60 minutes of unlimited hearts.
- Win Streak: checkpoints 3, 6, 10; 3 gives 100 coins; 6 one of each
  booster; 10 500 coins and 60 minutes of unlimited hearts.

## Decisions made

1. Meta rules take the time as parameters, not IClock: Platform
   references Meta, so Meta cannot see IClock. MetaSession in Platform
   injects the clock and its local offset.
2. Meta has its own BoosterId enum (same order as Runtime BoosterKind)
   because Meta cannot reference Runtime.
3. "Unlocked" means the current level (next level to play) has reached
   the feature level. "Daily rewards after 3" (D27) is level 4.
4. Tiers live in LevelTierTable with the Module 26 suggested tiers,
   since level files have no tier field.
5. Locked boosters cannot be bought.
6. The free continue does not count as a paid step, so the next
   continue in that same attempt costs 900. A new attempt starts in
   TryStartLevel.
7. A heart is taken on RecordLoss (declined continue, give-up,
   restart), not on start; starting needs a heart or unlimited hearts.
   Losing from full starts the regen timer. A clock set back grants
   nothing and restarts the interval.
8. Unlimited hearts granted while a period runs extend it from its
   current end.
9. Day number = date of (UTC + local offset + shift). A device that
   changes time zone moves the boundary with it; a claim is allowed
   only on a day number above the last claim's, so travelling west
   never gives a second claim, travelling east can bring the next one
   forward by the zone difference.
10. Milestones pay once each and do not repeat after 23.
11. Events: one generic progress engine; each tier pays once per track,
    so a streak that falls back never pays a checkpoint twice; wins
    and losses outside [start, end) change nothing; unlocking the paid
    track pays the paid backlog and is allowed after the event ends.
    Custom Win Streak checkpoints must come with their own tiers (the
    builder throws otherwise) so no generated reward amounts remain.
12. Events count only once unlocked (Win Streak 9, Pixel Pass 15) and
    while active.
13. LossWarning lists the heart and only events that would actually
    lose points; Pixel Pass keeps its keys, so it appears only if its
    rule is changed.
14. Rewards are applied when earned; RewardQueue is presentation only
    and is not saved.
15. Progression records attempts, wins and best time in simulation
    ticks per level; a save from a campaign of another length is
    resized on load.
16. Tests live in Assets/Tests/Meta (same asmdef).

## Deviations from the task

- MetaSession is an extra Platform class (decision 1).
- MetaState is in Platform as asked; the in-memory store is test-only.
- MetaAssemblyInfo and PlatformAssemblyInfo markers are kept because
  the existing smoke tests use them.
- No JSON round trip: JsonUtility belongs to Serialization; the round
  trip is through ISaveStore with the snapshot type.
- IClock gained a member (LocalUtcOffset); no other implementation
  exists in the repo yet, so nothing else had to change.

## Commits

- feat(meta): add meta core rules, unlock schedule, events and save snapshot
- test(meta): add edit mode tests for the meta core
- docs(meta): add meta core draft spec and report
- feat(meta): apply owner defaults for economy, calendar and events
