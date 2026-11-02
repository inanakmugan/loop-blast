# Level drafts, range A: levels 2 to 10

Module 26, cloud session. Branch: claude/festive-cray-omlrye (the owner
replaced cloud/levels-02-10 with this session's branch during the run).
Nine level files, nine previews, this report. No code, tests, docs or
existing levels were changed. No .meta files were written.

## Harness

- .NET 8 SDK (8.0.133, already installed in the container). A console
  project in the session scratchpad, outside the repository, compiles the
  repository sources directly: every .cs under Assets/Scripts/Core,
  Assets/Scripts/Simulation and Assets/Scripts/Solver, plus
  Assets/Scripts/Serialization/LevelDto.cs and LevelMapper.cs. The
  assembly is named LoopBlast.Tests so the Solver's InternalsVisibleTo
  applies. LangVersion 9.
- LevelJson.cs (UnityEngine) is left out. LevelMapper calls
  LevelJson.FormatVersion, so the harness has a stub holding only that
  constant (1).
- Reader: System.Text.Json into LevelDto with fields included.
- Writer: my own pretty printer that reproduces JsonUtility's output (4
  spaces, `"key": value`, `[]` for empty arrays, DTO field order). It
  applies the same shape rules as LevelJson.Write: the full shape for
  Plank or Hammer levels, chain shape, Tube shape, Doors without Snakes
  (housingAtStart, no path), elements without Doors or Snakes (no
  housing, path or stages), Snakes, "locked" only when a Lock exists,
  "elements" left out when empty (except in the full shapes), "surprise"
  last and only when not empty.
- Proof, run before any drafting: every file in Assets/Resources/Levels
  (15 dev_ levels and level_001) read and written back two ways,
  directly from the DTO and through LevelMapper.ToModel then ToDto. All
  16 files were byte-identical both ways; level_001.json has no final
  newline, which is the one accepted difference. The nine new files were
  run through the same round trip after writing and are byte-identical
  as well.
- Level files are written only by the harness: a draft DTO goes through
  ToModel, LevelValidator, ToDto and the writer, and the file gets a
  final newline like the dev_ levels.
- Checks use SimConfigData.Default, which matches
  Assets/Resources/SimConfig.asset (60 ticks/s, 5.5 s lap, x2 Finale,
  park delay 0, 5/5, finale trigger RemainingAtMostSlots; the other
  fields are not in the asset, so the class defaults apply).
- Per level: LevelValidator; LevelSolver.Pressure with FrontFirst,
  GreedyExposed, Patient and RandomPolicy seeds 1 to 20 (default act
  probability 50%); the static metrics from the same report. A random
  run counts as a win only when Won and HitDemandMatches.

How to read the metrics below:
- "time" is ticks at 60 per second.
- "forced waits" is the number of ticks with zero free Trays (the
  closest the PlayResult has; no input was ever rejected, so the
  rejected-input count is 0 everywhere and not repeated).
- "stall events" is the stall check count and the number of Stall
  losses. No level had a Stall loss in any run.
- The static line per colour is: exposed at start, layer depth / max
  layer depth, trapped remainder.

All nine levels keep Trays and Slots at 5/5.

## Level 2: Heart

- File: Assets/Resources/Levels/level_002.json, "Heart", 13x12.
- Colours: red #F2473F (100), pink #FF7EC7 (10).
- Features: tutorial, five Trays. 3 Queue columns, 10 Shooters (eight
  R10 and one R20, one P10).
- Tier: Normal.
- Idea: a big red heart with a pink shine inside its upper left lobe.
  Nine small red Shooters, so the player fills all five Trays at once;
  the pink shine is behind one layer of red and opens by itself.
- Validator: no errors. GreedyExposed Won, Patient Won, both
  HitDemandMatches. FrontFirst Won.
- Random 1-20: 20/20 = 100% (band: 70% or more).
- Pressure (Greedy): max Slots 0, min free Trays 0, forced waits 150,
  Finale at 122, total 255 (about 4 s), stall checks 0.
- Static: red exposed 32, depth 0/0, trapped 0; pink exposed 0, depth
  1/1, trapped 10.
- Look at: very short (4-6 s). The pink Shooter is the last one in
  the left column (row 4), so it is naturally among the last taps.

## Level 3: Apple

- File: level_003.json, "Apple", 14x15.
- Colours: red #F2473F (110), green #52D669 (30), brown #B9733F (20).
- Features: tutorial, Slots full. 3 columns, 13 Shooters.
- Tier: Normal.
- Idea: the stem runs six Cells deep into the apple and the leaf is a
  thin shape on the top edge, so the leaf and stem Shooters in the front
  row come back with Ammo and park while red clears around them.
- Validator: no errors. Greedy Won, Patient Won, HitDemandMatches.
  FrontFirst Won.
- Random 1-20: 20/20 = 100%.
- Pressure (Greedy): max Slots 3, min free Trays 0, forced waits 515,
  Finale at 508, total 647, 4 parks, stall checks 0. Random runs: max
  Slots 1 to 4 (two runs reach 4).
- Static: red exposed 30, depth 0/0, trapped 0; green exposed 9, 0/0,
  0; brown exposed 5, 0/0, 0.
- Look at: the Slots never reach 5 of 5 in any solver run. With five
  Slots and the Finale at five Shooters left, filling every Slot needs
  more returners than a Normal level with this queue size can hold. A
  player who sends the three green and two brown Shooters early gets
  close; if the tutorial bubble must fire for sure, it likely needs a
  scripted trigger at 4 Slots or one Slot fewer for this level.
  Compromise noted below.

## Level 4: Fish

- File: level_004.json, "Fish", 16x14.
- Colours: orange #FF9933 (100), yellow #FFD93D (30), blue #3FA2F7 (30).
- Features: Add Tray intro. 3 columns, 16 Shooters, all 10 Ammo.
- Tier: Normal.
- Idea: a fish with a blue tail and eye, a yellow stripe and yellow
  fins. Sixteen small Shooters keep all five Trays busy almost the
  whole level, so an extra Tray is a clear speed-up; the level never
  needs it.
- Validator: no errors. Greedy Won, Patient Won, HitDemandMatches.
  FrontFirst Won.
- Random 1-20: 20/20 = 100%.
- Pressure (Greedy): max Slots 0, min free Trays 0, forced waits 387 of
  504 ticks, Finale at 343, total 504, stall checks 0.
- Static: orange exposed 14, depth 0/2, trapped 0; yellow exposed 14,
  0/0, 0; blue exposed 12, 0/2, 0.
- Look at: the booster helps with waiting, not with danger (no parking
  at all). If the intro should show Add Tray rescuing a Slot problem
  instead, the queue needs larger Shooters of the inner colours.

## Level 5: Mushroom

- File: level_005.json, "Mushroom", 14x14.
- Colours: red #F2473F (80), yellow #FFD93D (20), brown #B9733F (20),
  green #52D669 (20).
- Features: Surprise Shooter intro (three hidden: ?Y10 in row 2 of
  column 1, ?N10 in row 3 of column 2, ?R10 in row 3 of column 3).
  3 columns, 12 Shooters.
- Tier: Normal.
- Idea: a red cap with yellow spots, a brown stem and grass. The hidden
  Shooters sit in rows 2-3 so each one reveals after one or two taps,
  and each is a colour that is useful when it appears.
- Validator: no errors. Greedy Won, Patient Won, HitDemandMatches.
  FrontFirst Won.
- Random 1-20: 20/20 = 100%.
- Pressure (Greedy): max Slots 1, min free Trays 0, forced waits 421,
  Finale at 408, total 607, stall checks 0.
- Static: red exposed 24, depth 0/1, trapped 0; yellow exposed 0, depth
  1/5, trapped 10; brown exposed 8, 0/1, 0; green exposed 16, 0/0, 0.
- Look at: yellow spots start fully covered, so the revealed ?Y10 parks
  once if launched early; that is the intended small surprise.

## Level 6: Ice Cream

- File: level_006.json, "Ice Cream", 14x16.
- Colours: red #F2473F (10), pink #FF7EC7 (40), cyan #4FD8F0 (40),
  brown #B9733F (40).
- Features: Hand intro. 3 columns, 13 Shooters, all 10 Ammo.
- Tier: Normal.
- Idea: a cone with a mint scoop, a strawberry scoop and a cherry. The
  left column starts with two cyan Shooters, then brown, then cyan,
  with the only pink of that column at the bottom, so a player who wants
  pink while the strawberry scoop is open has a natural reason to reach
  down with Hand.
- Validator: no errors. Greedy Won, Patient Won, HitDemandMatches.
  FrontFirst Won.
- Random 1-20: 20/20 = 100%.
- Pressure (Greedy): max Slots 1, min free Trays 0, forced waits 478,
  Finale at 439, total 658, stall checks 0.
- Static: red exposed 5, 0/0, 0; pink exposed 8, depth 0/1, 0; cyan
  exposed 10, 0/0, 0; brown exposed 14, 0/0, 0.
- Look at: the Hand situation is a convenience, not a need; the level
  is easy without it, as required.

## Level 7: Flower

- File: level_007.json, "Flower", 14x14.
- Colours: pink #FF7EC7 (60), yellow #FFD93D (20), green #52D669 (30).
- Features: Linked Shooter intro. Link 0: horizontal pair in the front
  row (P10 column 1 + Y10 column 2). Link 1: P10 in row 2 of column 2
  with G10 in row 2 of column 3, which becomes a front-row pair after
  one tap in each of those columns. 3 columns, 10 Shooters.
- Tier: Normal.
- Idea: the first pair is pink plus yellow while the yellow centre is
  still covered by petals, so the pair comes back with its yellow member
  holding Ammo and parks as a pair (two Slots): the lesson of how groups
  park and relaunch.
- Validator: no errors. Greedy Won, Patient Won, HitDemandMatches.
  FrontFirst Won.
- Random 1-20: 20/20 = 100%.
- Pressure (Greedy): max Slots 2, min free Trays 0, forced waits 370,
  Finale at 477, total 613, 2 parks, stall checks 0. Random max Slots
  2-3.
- Static: pink exposed 24, 0/0, 0; yellow exposed 0, depth 1/3,
  trapped 10; green exposed 14, 0/0, 0.
- Look at: only 10 Shooters, the minimum of the range.

## Level 8: Cupcake

- File: level_008.json, "Cupcake", 14x15.
- Colours: red #F2473F (10), pink #FF7EC7 (60), yellow #FFD93D (10),
  purple #B67CFF (60).
- Features: Shuffle intro; two hidden (?U20 row 2 of column 2, ?U10
  row 5 of column 1); one link, P10 in row 3 of column 2 with P10 in
  row 2 of column 3 (offset rows, so it opens only after column 2 has
  advanced two and column 3 one). 3 columns, 12 Shooters.
- Tier: Normal.
- Idea: the front row starts with the one yellow sprinkle Shooter,
  whose sprinkles are spread one by one inside the frosting (only 1 of
  10 exposed, trapped remainder 9). It is the Shuffle situation: the
  front row has a bad Shooter in front of good ones. Leaving it in
  place works, launching it early parks it for most of the level.
- Validator: no errors. Greedy Won, Patient Won, HitDemandMatches.
  FrontFirst Won.
- Random 1-20: 20/20 = 100%.
- Pressure (Greedy): max Slots 2, min free Trays 0, forced waits 570,
  Finale at 546, total 659, stall checks 0. Random max Slots 1-4.
- Static: red exposed 6, 0/0, 0; pink exposed 13, depth 0/1, 0; yellow
  exposed 1, depth 0/6, trapped 9; purple exposed 18, 0/0, 0.
- Look at: Shuffle may move the yellow Shooter deeper, which is the
  point, but it can also bring the hidden ?U10 forward.

## Level 9: Umbrella

- File: level_009.json, "Umbrella", 16x15.
- Colours: red #F2473F (30), yellow #FFD93D (40), blue #3FA2F7 (30),
  brown #B9733F (20).
- Features: links (vertical pair B10 + N10 at the front of column 2;
  Y10 in row 3 of column 2 with B10 in row 2 of column 3), one hidden
  (?B10 row 3 of column 1). 3 columns, 12 Shooters.
- Tier: Normal.
- Idea: a striped canopy (red, yellow, blue, yellow, red) on a hooked
  brown handle. The handle covers the bottom of the blue stripe, so blue
  opens from the top first. The vertical pair is new: blue plus brown
  together.
- Validator: no errors. Greedy Won, Patient Won, HitDemandMatches.
  FrontFirst Won.
- Random 1-20: 20/20 = 100%.
- Pressure (Greedy): max Slots 2, min free Trays 0, forced waits 425,
  Finale at 582, total 649, stall checks 0. Random max Slots: 4 in 11
  of 20 runs, the most pressure before level 10.
- Static: red exposed 17, 0/0, 0; yellow exposed 9, 0/0, 0; blue
  exposed 5, depth 0/1, 0; brown exposed 17, 0/0, 0.
- Look at: links in levels 8 and 9 both use a pair split across rows of
  two columns; level 9 adds the vertical pair so the two are not the
  same trick, but they are related.

## Level 10: Kite

- File: level_010.json, "Kite", 15x16.
- Colours: red #F2473F (30), yellow #FFD93D (30), blue #3FA2F7 (140,
  the sky), brown #B9733F (8 tail Cubes + 32 in Hard Pixels = 40).
- Features: Hard Pixel intro, first Hard level. Five brown Hard Pixels
  form the kite's cross spars: top 1x6 (6), bottom 1x6 (6), left 6x1
  (8), right 6x1 (8), centre 1x1 (4). 3 columns, 18 Shooters.
- Tier: Hard.
- Idea: a red and yellow kite inside a blue sky with a brown tail. Red
  and yellow are fully covered at the start (exposed 0, depth 1), and
  the front row is Y20, N10, R10: two of the three front Shooters
  cannot hit anything yet and the brown one reaches only the top spar.
  Clearing the sky first is the plan; launching the kite colours early
  fills the Slots. The spars take one hit per row or column passed, so
  brown Shooters come back with Ammo several times.
- Validator: no errors. Greedy Won, Patient Won, HitDemandMatches.
  FrontFirst Timeout (information only: it relaunches the same parked
  Shooters forever; 541 relaunches, 98 stall checks, never Stall).
- Random 1-20: 11/20 = 55% (band 30% to 70%). All 9 losses are Out of
  space (SlotOverflow); no Stall.
- Pressure (Greedy): max Slots 5, min free Trays 0, forced waits 1472,
  Finale at 1455, total 1647 (about 27 s), 17 parks, stall checks 0.
  Patient: max Slots 5, 151 ticks with Slots full, Finale 1706, total
  1817.
- Static: red exposed 0, depth 1/5, trapped 10; yellow exposed 0, depth
  1/5, trapped 20; blue exposed 48, 0/0, 0; brown exposed 5 Cubes,
  depth 0/1.
- Design rounds: 4 queue rounds on the same picture (100%, 80-85%,
  70%, then 55%).
- Look at: the centre Hard Pixel (4 hits on one Cell) only opens after
  a spar next to it is gone; the board keeps empty corner Cells (seven Cells in three corners), which are only there to bring blue to 140.

## Levels that missed their band or needed compromises

- All nine levels are inside their band: levels 2-9 Normal at 100%,
  level 10 Hard at 55%.
- Level 3 (Slots full tutorial): Slots reach 4 of 5 at most in solver
  runs, never 5. Kept as the closest version after four design rounds; see the
  level notes.
- Level 4 (Add Tray): the helping situation is Tray waiting, not Slot
  danger.
- Levels 2-9 all sit at 100%; difficulty rises through Slot use (0 in
  2 and 4, up to 4 in 3, 8 and 9) and level length rather than the win
  rate. The owner may want 8 and 9 a little sharper after playing.
- Links in 8 and 9 share the split-row pair idea (noted above).

## Owner steps

1. Unity compiles; Unity creates the nine .meta files.
2. Loop Blast > Dev > Validate All Levels, then Solver Report All
   Levels (expected to match the numbers above; Random(1)-(3) in that
   report are the same seeds).
3. Play every level, tune in the Level Editor and save.
