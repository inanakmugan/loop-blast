# Integration rehearsal - Report

Branch: claude/happy-gates-fgnti6, starting from main at 22e8abc
(docs: recoloured Pipe refills earlier destroyed Cells, D59). Every merge
was "git merge --no-ff origin/<branch>", no rebase, no force-push.
Nothing was pushed to main or any other branch; no pull request was
opened. claude/vibrant-wright-l1933i and the revision pass branches were
not merged.

## Merge order and results

1. claude/laughing-planck-f2lzq0 (Unity-free CI, coverage)
   - Conflicts: none.
   - Tests after merge: 1067 passed, 0 failed. (The branch name said 947;
     the higher count is the level guard and the tests main gained since
     the branch was cut.)
   - Fixes: none needed. This branch has no report under Claude outputs/.

2. claude/admiring-cori-rjfjee (LookaheadPolicy, DifficultyMeasure,
   revised levels 010-040)
   - Conflicts: none. Levels 041-050 were not on the branch at merge
     time; only level_001 to level_040 ship.
   - Tests after merge: 1054 passed, 13 failed.
     - 12 level guard cases: GreedyExposed or Patient no longer win
       level_010, 018, 020 (Patient only), 027, 032 (Greedy only), 034,
       036. This is intended by the branch's revision reports (the D58
       revision rules: clean Lookahead must win, Greedy and Patient may
       lose).
     - CompileList_EveryEngineFreeTestFile_IsIncluded: DifficultyMeasureTests.cs
       was not in the CI compile list.
   - Fix commit "test(ci): require LookaheadPolicy to win every shipped level":
     - ci/LoopBlast.Ci.Tests/LevelGuardTests.cs: the guard now has
       Playable_<level>_LookaheadWins (fails unless LookaheadPolicy with
       default settings wins with the Hit Demand cross-check, D21; the
       message also says whether its tick budget ran out) and
       Playable_<level>_GreedyExposedRecorded / _PatientRecorded (run both
       policies, write the outcome to the test output, never fail on a
       loss; a win must still match Hit Demand).
       Validate_ShippedLevel_NoErrors is kept unchanged.
     - Assets/Tests/LookaheadPolicyTests.cs used UnityEngine only for
       Resources.Load, which kept it out of CI. It now loads levels through
       a new SimTestHelpers.ShippedLevel(name), added with the same
       signature to both Assets/Tests/SimTestHelpers.Levels.cs (Unity,
       Resources) and ci/LoopBlast.Ci.Tests/SimTestHelpers.Levels.cs
       (file system). "using UnityEngine" removed. No assertion changed.
     - DifficultyMeasureTests.cs and LookaheadPolicyTests.cs added to the
       CI compile list.
   - Tests after the fix: 1165 passed, 0 failed.

3. claude/peaceful-euler-y2nvfq (continue flow in the Simulation)
   - Conflicts: none. It touches Sim.cs, SimState.cs, StallDetector.cs and
     the other Simulation files; the admiring-cori branch only added Solver
     files, so the LookaheadPolicy rollouts compile and pass against the
     new Sim unchanged.
   - Tests after merge: the forgotten-file guard failed on
     ContinueTests.cs and ContinueTestHelpers.cs.
   - Fix commit "test(ci): add continue flow tests to the CI compile list".
   - Tests after the fix: 1195 passed, 0 failed.

4. claude/awesome-darwin-bbgv1l (Meta core and Platform)
   - Conflicts: none (new files in Meta, Platform and Assets/Tests/Meta;
     the CI project compiles Scripts/Meta/** and Scripts/Platform/** by
     wildcard).
   - Tests after merge: the forgotten-file guard failed on the 18 files
     in Assets/Tests/Meta.
   - Fix commit "test(ci): add Meta core tests to the CI compile list".
   - Tests after the fix: 1357 passed, 0 failed.
   - Note, no change made: the Simulation counts continues in
     SimState.ContinuesUsed (branch 3) and Meta prices them with its own
     ContinueTracker (branch 4). The continue-flow report allows either
     ("Meta reads ContinuesUsed or keeps its own count"); wiring the two
     together is Runtime work for the owner to decide.

5. claude/large-boards-scaling-bojqyh (dev_big30, dev_big40, benchmark)
   - Conflicts: none.
   - The two new files are dev_ levels, so the level guard (level_*.json)
     does not cover them; that is unchanged behaviour.
   - Tests after merge: 1359 passed, 0 failed (the 2 new cases come from
     the existing per-file level tests picking up the two new files). No
     fix needed.

Conflicts in total: none. Every merge was clean at the git level; the
only breakage was semantic (the guard's policy rule and the CI compile
list), fixed as listed.

## Final run

Command: dotnet test ci/LoopBlast.Ci.Tests --collect "XPlat Code Coverage"
--settings ci/coverage.runsettings, then ci/coverage_summary.py.

Tests: 1359 passed, 0 failed, 0 skipped (measured, not estimated). This
is the Unity-free CI suite; the Unity Edit Mode suite additionally holds
the Runtime and Editor tests and was not run.

Line coverage per assembly:
- LoopBlast.Core: 1471 of 1548 lines, 95.0%
- LoopBlast.Simulation: 2899 of 3054 lines, 94.9%
- LoopBlast.Solver: 1093 of 1117 lines, 97.9%
- LoopBlast.Serialization: 650 of 689 lines, 94.3%
- LoopBlast.Meta: 880 of 957 lines, 92.0%
- LoopBlast.Platform: 227 of 240 lines, 94.6%
- Total: 7220 of 7605 lines, 94.9%

Run time: about 2 minutes without coverage, 14 minutes with coverage on
this container. Almost all of it is the 40 Playable_<level>_LookaheadWins
cases, which run much slower under coverage instrumentation. The GitHub
Actions job collects coverage, so expect it to take a similar time there.
If that is too slow, a later change could run the Lookahead guard in a
separate step without coverage. Not done here: it is outside this
rehearsal's scope.

## Files under Assets that need a .meta file from Unity

Created by the merged branches (and none by the fixes); Unity generates
these on import. No .meta file was written by hand.

Folder:
- Assets/Tests/Meta

Files:
- Assets/Resources/Levels/dev_big30.json
- Assets/Resources/Levels/dev_big40.json
- Assets/Scripts/Meta/BoosterId.cs
- Assets/Scripts/Meta/BoosterInventory.cs
- Assets/Scripts/Meta/ContinueTracker.cs
- Assets/Scripts/Meta/DailyRewards.cs
- Assets/Scripts/Meta/EventDef.cs
- Assets/Scripts/Meta/EventDefs.cs
- Assets/Scripts/Meta/EventProgress.cs
- Assets/Scripts/Meta/Hearts.cs
- Assets/Scripts/Meta/LevelTierTable.cs
- Assets/Scripts/Meta/LossWarning.cs
- Assets/Scripts/Meta/MetaConfig.cs
- Assets/Scripts/Meta/Progression.cs
- Assets/Scripts/Meta/Reward.cs
- Assets/Scripts/Meta/RewardQueue.cs
- Assets/Scripts/Meta/RewardRules.cs
- Assets/Scripts/Meta/UnlockSchedule.cs
- Assets/Scripts/Meta/Wallet.cs
- Assets/Scripts/Platform/ISaveStore.cs
- Assets/Scripts/Platform/MetaSession.cs
- Assets/Scripts/Platform/MetaState.cs
- Assets/Scripts/Solver/DifficultyMeasure.cs
- Assets/Scripts/Solver/DifficultyReport.cs
- Assets/Scripts/Solver/DifficultySettings.cs
- Assets/Scripts/Solver/LookaheadDecision.cs
- Assets/Scripts/Solver/LookaheadPolicy.cs
- Assets/Scripts/Solver/LookaheadSettings.cs
- Assets/Tests/ContinueTestHelpers.cs
- Assets/Tests/ContinueTests.cs
- Assets/Tests/DifficultyMeasureTests.cs
- Assets/Tests/LookaheadPolicyTests.cs
- Assets/Tests/SimTestHelpers.Levels.cs
- Assets/Tests/Meta/BoosterInventoryTests.cs
- Assets/Tests/Meta/DailyRewardsTests.cs
- Assets/Tests/Meta/EventDefTests.cs
- Assets/Tests/Meta/EventDefsTests.cs
- Assets/Tests/Meta/EventProgressTests.cs
- Assets/Tests/Meta/HeartsTests.cs
- Assets/Tests/Meta/LevelTierTableTests.cs
- Assets/Tests/Meta/LossWarningTests.cs
- Assets/Tests/Meta/MetaConfigTests.cs
- Assets/Tests/Meta/MetaSessionTests.cs
- Assets/Tests/Meta/MetaStateTests.cs
- Assets/Tests/Meta/MetaTestSupport.cs
- Assets/Tests/Meta/ProgressionTests.cs
- Assets/Tests/Meta/RewardQueueTests.cs
- Assets/Tests/Meta/RewardRulesTests.cs
- Assets/Tests/Meta/RewardTests.cs
- Assets/Tests/Meta/UnlockScheduleTests.cs
- Assets/Tests/Meta/WalletTests.cs

## Deviations from the plan

- LookaheadPolicyTests.cs was edited (level loading only) so it could
  join CI; the plan asked to add new engine-free test files, and this
  file was engine-free except for that one Resources.Load call.
- Levels 041-050 were not merged because they were not on
  claude/admiring-cori-rjfjee.

## Owner's Unity steps, in order

1. Fetch claude/happy-gates-fgnti6 in GitHub Desktop and open the
   project; let Unity import and compile. Check the Console shows no
   compile errors and that the .meta files listed above were generated.
2. Loop Blast > Dev > Validate All Levels: expect no errors on level_001 to
   level_040 and the dev levels, including dev_big30 and dev_big40.
3. Loop Blast > Dev > Solver Report All Levels: read the per-policy
   results. The Editor report does not run LookaheadPolicy yet (no Editor
   code references it); the CI guard is the record that it wins every
   level_*.json; GreedyExposed or Patient losing on 010, 018, 020, 027,
   032, 034 and 036 is expected under the revision rules.
4. Window > General > Test Runner > Edit Mode > Run All: all green
   (the Unity suite also includes the Runtime and Editor tests that CI
   does not run).
5. Play a short session of the revised Hard levels (010, 014, 018, 021,
   024, 027, 030, 034) and Very Hard levels (028, 032, 036, 040), at
   least 027, 032 and 036 (Greedy and Patient lose there), and judge
   whether the difficulty matches the tier.

## Follow-up (2026-11-05)

### Levels 041-050

- "git merge --no-ff origin/claude/admiring-cori-rjfjee" again, commit
  message "fix(merge): bring in levels 41-50". No conflicts. It adds
  level_041 to level_050 and Claude outputs/level-drafts/E-41-50/.
- Full CI suite after the merge: 1409 passed, 0 failed. That is 50 more
  cases than before; the level guard passes for level_041 to
  level_050 (Validate, LookaheadWins, GreedyExposed and Patient recorded).
  Nothing broke, so no fix commit was needed.
- Not changed: LookaheadPolicyTests still checks levels 1-40 only
  (CampaignLevels = 40). The CI guard covers 041-050.
- New files needing a .meta from Unity: Assets/Resources/Levels/level_041.json
  to level_050.json (10 files).

### CI split (commit "ci: run the level guard without coverage")

- LevelGuardTests carries [Category("LevelGuard")] (the name is the
  constant LevelGuardTests.Category).
- .github/workflows/tests.yml:
  1. the suite with coverage and --filter "TestCategory!=LevelGuard";
  2. the coverage summary, so the table is still written if the guard
     fails;
  3. the guard with --no-build --filter "TestCategory=LevelGuard", no
     coverage.
- Local times on this container, after one build:
  - Step 1 (coverage, guard excluded): 1208 tests passed, 405 s.
  - Step 3 (level guard, no coverage): 201 tests passed, 61 s.
  - Together: 1409 tests, about 7.8 minutes. The single coverage run
    before the split took 14 minutes.
- Coverage table: the same as in the Final run section, line for line
  (Core 95.0%, Simulation 94.9%, Solver 97.9%, Serialization 94.3%,
  Meta 92.0%, Platform 94.6%, total 94.9%).
- Most of step 1 is still LookaheadPolicyTests (one case per campaign
  level) and DifficultyMeasureTests under instrumentation. These could
  get their own category in a later change.

### Note on earlier commits

- The four commits of the first pass carry Co-Authored-By and
  Claude-Session trailers, which the plan forbade. History is not
  rewritten (no force-push); the follow-up commits have no trailers.
