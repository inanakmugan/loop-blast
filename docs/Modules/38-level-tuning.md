# Module 38 - Level tuning

Phase 8, last module of the phase (docs/ROADMAP.md, D57, D58, D60,
D72). Fixes the solver's Door and Snake measure, measures every level
again, and tunes the levels the reports and the Level Editor flag.
Gameplay rules do not change.

Read first: docs/DECISIONS.md D21, D57, D58, D60, D69, D71, D72;
docs/MECHANICS.md; docs/LESSONS.md; the Resolved sections of Modules
28, 29, 30 and 35; the Solver (policies, the difficulty measure and
the trapped-remainder count for Hard Pixels); the Solver Report and
level validation commands; LevelTierTable and its data; the Level
Editor Readability warnings (CountFitWarnings and the Door line
check); LookaheadPolicyTests; the level guard in CI; the level_003
tutorial steps in tutorials.json.

## Responsibility

- Door and Snake counted by hit count in the trapped remainder.
- A full measure of the campaign before and after.
- Tier moves and level edits for drift, Readability warnings and
  level_003.
- LookaheadPolicyTests' campaign size from the tier table.

## Out of scope

New levels; new mechanics; rule changes; the Win Streak replay rule
(kept, D72); menu work.

## 1. Solver metric

- Doors and Snakes count by their hit count in the trapped remainder,
  as Hard Pixels do. Tests show the count on a small fixture for each.
- Then the Solver Report runs on all 50 levels; its output (tier,
  measured rate, band, Lookahead and the reference policies) is the
  baseline for this module.

## 2. Tier drift

- From the new baseline, list every level outside its tier's band
  (043, 045 and 048 last time; 047 on the upper Hard edge).
- A level inside another tier's band moves tier in the tier table
  (and keeps its D60 rules: levels 1 to 9 and intro levels at most
  20%). A level outside every band is retuned toward its tier using
  the D60 congestion principle (deep Cubes, links, Locks, Slot count),
  not length.

## 3. Readability warnings

- Doors with a busy neighbouring line: level_016 (0, 16), level_017
  (0, 0) and (18, 0), level_018 (0, 18), level_024 (1, 18), level_040
  (5, 20), level_043 (0, 21), level_048 (0, 20).
- Hard Pixels too small for their count: level_039 (10, 15), level_046
  (22, 12) and (18, 11), level_047 (9, 5).
- Each is fixed by the smallest edit that clears the warning (moving
  or resizing the element, or the count) and keeps the level's tier.

## 4. level_003 and the Slots-full step

- level_003 stays as shipped (D72): no queue change filled its Slots in
  a person's play.
- The Slots-full tutorial step leaves level 3. It shows once, the
  first time the Slots fill in any campaign level, using the existing
  Slots-full step content, with a seen flag in the save (missing key
  reads as not seen; save format stays 2).

## 5. Tests and reports

- LookaheadPolicyTests take the campaign size from
  LevelTierTable.Default.LevelCount.
- Every changed level passes validation and the CI level guard.
- The GreedyExposed and Patient results are recorded in the report,
  not tuned for.

## Rules for level edits (D72)

Claude Code may edit level_*.json in Assets/Resources/Levels/ in this
module only. After each edit: validation, the Solver Report for that
level, and the level guard. No new level files; no edits to levels
not named by a finding.

## Exit check (owner)

1. Zero compile errors and warnings; Edit Mode and Play Mode tests
   green, counts reported; CI green on the PR.
2. The Solver Report shows every level inside its tier's band.
3. The Level Editor shows no Readability warning on the named levels.
4. The Slots-full step shows the first time the Slots fill in any
   level, and never again.
5. The owner plays every changed or moved level once and approves its
   feel.

## Report format

Plain text: the metric change; the before and after measure of every
level (tier, rate, band); tier moves; each level edit with its reason;
level_003; test counts; owner steps in order with exact menu paths,
listing the levels to play; deviations with reasons.
