# Module 26 - Level drafts (cloud sessions)

Phase 9 preparation (docs/ROADMAP.md, D57). Four cloud sessions run in
parallel, each drafting one range of the campaign: A levels 2-10, B
11-20, C 21-30, D 31-40. Each works on its own branch and delivers level
files, picture previews and a report. The owner then plays and tunes
every level in Unity. This spec is shared by the four sessions; the
task text names the range and the picture themes.

Read first: CLAUDE.md (the cloud exception to rule 5), docs/MECHANICS.md
(all of it), docs/DECISIONS.md D15-D57 (D19, D20, D21, D23, D27, D29,
D35-D48, D56, D57 above all), docs/ARCHITECTURE.md sections 2-4 and 8,
docs/LESSONS.md, the element module specs in docs/Modules (10 and
12-20, 25) for each feature your range uses, and the level files in
Assets/Resources/Levels as format examples (level_001.json and every
dev_ level, dev_planks.json for the full shape).

## Working mode

The sessions run unattended. This spec and the task text are the
approved plan: do not stop to wait for approval (CLAUDE.md rule 2) and
do not stop on an open question (rule 3); take the most reasonable
reading, note it in the report and carry on. Everything else in
CLAUDE.md applies.

## Environment

- There is no Unity in the cloud. Build a .NET harness in a scratch
  folder outside the repository (for example /tmp/harness): a console
  project that compiles the source files of Assets/Scripts/Core,
  Assets/Scripts/Simulation, Assets/Scripts/Solver and, from
  Assets/Scripts/Serialization, LevelDto.cs and LevelMapper.cs (they do
  not use UnityEngine; LevelJson.cs does and is left out).
- Replace LevelJson with your own reader and writer on System.Text.Json
  that reproduce Unity JsonUtility's pretty print exactly (4-space
  indent, field order of the DTOs, the shape rules LevelJson.Write
  applies for elements, locked, surprise, tube, stages, hammer).
- Prove the writer before drafting: read every file in
  Assets/Resources/Levels and write it back; every file must come out
  byte-identical (level_001.json has no final newline; that is the only
  accepted difference). Do not draft until this passes.
- If .NET cannot be installed or the harness cannot be made to pass in
  reasonable time, stop and write the report with what failed. Never
  hand-check a level instead of running the validator and solver.
- Never change code, tests, docs or existing levels in the repository.
  The harness and any helper scripts stay outside the repository.

## Level files

- Assets/Resources/Levels/level_NNN.json (three digits, e.g.
  level_007.json); "id" equals the file name without extension;
  "name" is a short English picture name ("Owl", "Pizza Slice");
  "formatVersion" 1.
- Written only through the harness writer.
- Trays and Slots stay at the defaults (5/5) unless a level needs
  otherwise; say so in the report if changed.

## Pictures

- Each Board is a recognisable pixel picture on the theme list of the
  task, drawn as a text grid against the level's palette. Silhouettes
  with empty Cells are fine; most of the Board should be filled.
- Original subjects only: no copyrighted characters, logos, brands or
  real people.
- Colours: bright, toy-like (D51); every Colour in a level must be easy
  to tell from the others at a glance; no Colour close to the dark board
  panel (#3B3F6B area) or to white. Use hex values that read well on
  that panel.
- Each picture is used once across the campaign; stay on your theme
  list.

## Progression by range

- A (2-10): boards 12x12 to 16x16, 2-4 Colours, 3 Queue columns (2 is
  allowed for level 2), 10-25 Shooters.
- B (11-20): 16x16 to 20x20, 4-5 Colours, 4 columns.
- C (21-30): 18x18 to 20x20, 5-6 Colours, 4-5 columns.
- D (31-40): 20x20 to 22x22, 5-8 Colours, 5 columns.

## Features

- Only features unlocked at or before the level (D57) may appear. The
  level where a feature first appears is an easy intro to it; the next
  one or two use it more.
- A booster's intro level (4, 6, 8, 11) contains a situation where the
  booster helps; it must still be won without boosters.
- Tiers: level 10 is the first Hard, 28 the first Very Hard. Suggested
  Hard levels: 10, 14, 18, 21, 24, 27, 30, 34; Very Hard: 28, 32, 36,
  40. Every other level is Normal. Tier is recorded in the report only
  (there is no tier field yet).
- Use the level design patterns of MECHANICS section 13 as a toolbox;
  do not repeat the same trick in neighbouring levels.

## Queue

- I1 per Colour through the shared Hit Demand function (D21); every
  Queue Ammo a multiple of 10 between 10 and 50; Keys equal Locks;
  Hammers equal the Plank count; at most one Plank.
- Vary the front rows: the first move should not be obvious on Hard
  levels, and a Normal level should start with at least one useful
  Shooter.

## Checks per level (all required)

1. LevelValidator: no errors.
2. Solver: GreedyExposed and Patient both Won with HitDemandMatches.
3. Random policy, seeds 1 to 20: record the win rate. Targets: Normal
   70% or more; Hard 30% to 70%; Very Hard 10% to 40%. A level outside
   its band is reworked (at most five design rounds per level); if it
   still misses, keep the closest version and say so in the report.
4. Record the Pressure metrics (max Slots used, min free Trays, forced
   waits, time to Finale, total time, stall events) and the static
   metrics (layer depth and exposure per Colour, trapped remainder).
5. FrontFirst result is recorded for information only.

## Previews

- One PNG per level in Claude outputs/level-drafts/<range>/
  (for example Claude outputs/level-drafts/A-02-10/level_002.png),
  made with Python and Pillow: the Board at 24 px per Cell on #3B3F6B
  with each Colour's hex, elements drawn simply and labelled (count on
  Hard Pixels, Doors, Pipes, Ice, the Plank; K for Keys; ? for Surprise
  Cubes; a dark grey for Walls), and the Queue under it as columns of
  coloured squares with their Ammo (L for Locked, ? for hidden, H for
  Hammers, a line between linked members, xN for a Tube).
- Title line on the image: level number, name, size, tier.

## Report

Claude outputs/level-drafts/<range>/REPORT.md, plain Markdown:
- The harness: how it was built and the byte-identical proof.
- Per level: file, name, size, Colours, features used, intended tier,
  the idea of the level in one or two sentences, every check result
  with the numbers, and anything the owner should look at when playing.
- A short list of levels that missed their band or needed compromises.

## Git

- Work on the session's own branch (the claude/... branch the platform
  created), commit only the new level files and the files under Claude
  outputs/level-drafts/<range>/, and push that branch. Never touch main or another branch; never
  merge, rebase or force-push (CLAUDE.md rule 5 exception).
- No .meta files (Unity creates them). Commit messages:
  "feat(levels): add level_NNN <name>" for levels (one commit per level
  or per few levels) and "docs(levels): add <range> draft report" for
  the report; no AI attribution lines.

## Budget

The credit for these sessions is fixed. Work lean: build the harness
once, keep every level to at most five design rounds, do not explore
beyond the range, and stop when the range is delivered.

## Owner check after merge

1. Unity compiles; Unity creates the .meta files.
2. Loop Blast > Dev > Validate All Levels and Solver Report All Levels.
3. Play every level; tune in the Level Editor; save (the editor's save
   format is the reference).

## Revision pass (D58)

A second pass reworks the drafts on main with the D58 bands. It follows
everything above, with these changes:
- Bands, Random policy over seeds 1 to 50: Normal 40% to 80%, Hard 10%
  to 30%, Very Hard 2% to 10%. Feature intro levels may stay above 80%.
  GreedyExposed and Patient must still win.
- Keep each level's picture, theme, features and tier; change the
  Queue (order, sizes, links, hidden Shooters, Locks) first, and the
  Board only where the picture allows. Build Hard and Very Hard levels
  on the MECHANICS section 13 patterns on purpose and name the pattern
  used in the report.
- Clean up stray Cells left by rounding Colour totals (most visible on
  032, 034, 036 and 040); every Colour total stays a multiple of 10.
- Level 028: give the Wall intro a clearer role and a less uniform
  Queue. Level 025: let the Snake show earlier.
- Edit the existing level files in place (same ids, names and files);
  never touch their .meta files. Up to six design rounds per level.
- Report folder: Claude outputs/level-drafts/revision-<range>/ with a
  REPORT.md and new previews; the report lists every level with its old
  and new Random rate, the pattern used and what changed.
- Commit messages: "feat(levels): revise level_NNN <name>".
