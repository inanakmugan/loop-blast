# Lookahead revision pass: level_010 to level_025

Branch claude/admiring-cori-rjfjee, on top of the Lookahead policy and
difficulty measure (Claude outputs/solver-difficulty/REPORT.md and
SPEC-DRAFT.md). Levels revised against the mistake-loss rate instead of
the Random bands of D58.

## Summary

- All 16 levels are in their band; the validator reports no errors and
  clean Lookahead wins every level.
- 11 level files changed (010, 012, 014, 015, 017, 018, 020, 021, 023,
  024, 025). 5 intro levels (011, 013, 016, 019, 022) already met
  "at most 20%" and are unchanged.
- Main lever: Slot count. 9 levels now have 4 Slots, level_010 has 3.
  Queue changes on 010, 015, 023, 024 and 025; Board changes on 010
  and 023 (stray Cells) and 025 (Snake).
- GreedyExposed loses 010 and 018; Patient loses 010 (timeout), 018
  and 020. This pass allows that (Lookahead must win; Greedy and
  Patient may lose).
- Hard levels: 010 24%, 014 38%, 018 32%, 021 26%, 024 30%.
  Normal: 012 6%, 015 12%, 017 6%, 020 18%, 023 18%.
  Intro: 011, 013, 016, 019, 022, 025 all 0%.

## Harness

- .NET 8 console project in the session scratchpad, outside the
  repository. It compiles Assets/Scripts/Core, Simulation, Solver and,
  from Serialization, LevelDto.cs and LevelMapper.cs, plus a stand-in
  for LevelJson: a System.Text.Json reader and a writer that reproduces
  JsonUtility's pretty print (4-space indent, DTO field order, empty
  arrays as []) and the shape rules of LevelJson.Write (the mirror
  classes for locked, tube, hammer, housingAtStart, path, stages, the
  elements key, and surprise spliced last).
- Round trip before any edit: all 55 files in Assets/Resources/Levels
  read, mapped to LevelData, mapped back and written: 55 identical
  (level_001.json exactly; the other 54 exactly plus their final
  newline, which JsonUtility does not write). Repeated after the edits:
  55 identical.
- Every revised file was written through that writer (mapped through
  LevelMapper.ToModel and ToDto, then checked to be stable on a second
  pass). No .meta file was touched.
- The baseline numbers reproduce the solver-difficulty report exactly
  for all 16 levels (same mistake loss, Random rate and run lines).

## Method

- Mistake loss: 50 Lookahead runs (default settings, horizon 4 laps)
  with 30% of decisions sent to a random other option, seeds 1-50;
  the share not won. Same runs as DifficultyMeasure, run in parallel
  (each run is independent and deterministic, so the count is the
  same).
- Also per level: LevelSolver.Validate; clean Lookahead; GreedyExposed;
  Patient(2,1); FrontFirst (information only); Random(seed, 50%) for
  seeds 1-50. Default SimConfig, tick budget 36,000.
- Run notation: outcome, t = ticks, p = parks, s = peak Slots used.
- Bands: Normal 5-20%, Hard 20-40%, Very Hard 40-65%; intro levels
  (011, 013, 016, 019, 022, 025) at most 20%. Hard: 010, 014, 018,
  021, 024 (D57).
- A design round is one candidate design, or a small batch of
  alternatives of the same idea, measured with 50 seeds. The first
  round for every level was a Slot sweep (4 Slots; 3 Slots too on Hard
  levels).

## Per level

### level_010 Kite (15x16, Hard)
- Mistake loss: 10% -> 24%. Slots 5 -> 3.
- Pattern: remainder trap, twice. The front Yellow is one Y30 (was
  Y20 in front and Y10 at the back of the column): Yellow is buried
  behind Blue and the Hard Pixel cross, so a Y30 launched early comes
  back with most of its Ammo and holds one of only three Slots. In
  column 2 the two N10 became one N20 in front, which the Hard Pixel
  cross cannot take in one lap either.
- Board: stray Cells of the tail cleaned up. Row 15 read
  "BBBBBNNBNNBBBB." (the right corner empty, the left filled); now
  "BBBBBNN.NNBBBBB", symmetric. Blue stays 140.
- Rounds: 6. 4 Slots alone gave 20% (on the edge); with the Y30 trap
  24%, but the tail cleanup dropped it to 14%; 3 Slots with the Y30 trap
  gave 36%, and the N20 trap brought that to 24%.
- Lookahead Won t1253 p10 s3. GreedyExposed Lost(SlotOverflow) t334.
  Patient Timeout t36000. FrontFirst Won t2901. Random 4/50 (8%, was
  52%).
- Owner: the first Hard level now has 3 Slots, the only level in this
  range with 3. Greedy loses within the first lap by launching the Y30
  and an N; that is the intended lesson. If it feels too harsh for a
  first Hard level, 4 Slots with the Y30 trap measured 14%. That is
  below the band but would make a gentler first Hard level.

### level_011 Cat Face (16x16, Normal, Super Shooter intro)
- Mistake loss: 0% -> 0% (unchanged). Slots 5.
- Pattern: none; an intro level.
- Lookahead Won t936 p3 s2. GreedyExposed Won t1117. Patient Won t1117.
  Random 100%.

### level_012 Bee (17x17, Normal)
- Mistake loss: 0% -> 6%. Slots 5 -> 4.
- Pattern: information hiding (two hidden V10 Shooters; with 4 Slots a
  blind launch now costs). A diagonal link variant measured 4% and was
  not taken.
- Lookahead Won t1117 p6 s3. GreedyExposed Won t1176. Patient Won t1176.
  Random 44/50 (88%).
- Not a stray: the V Hard Pixel of 2 at the stinger completes Violet to
  50; it reads as a stinger and was kept.

### level_013 Owl (18x18, Normal, Key and Lock intro)
- Mistake loss: 0% -> 0% (unchanged). Slots 5.
- Lookahead Won t1080 p5 s2. GreedyExposed Won t1109. Patient Won t1109.
  Random 100%.

### level_014 Fox (19x19, Hard)
- Mistake loss: 6% -> 38%. Slots 5 -> 4.
- Pattern: lock gating. The two Keys sit in the eyes behind Green and
  Orange; the locked C20 and O20 open only once the eyes are reached,
  and with 4 Slots an early Orange or Cyan that cannot finish its
  Colour fills the row.
- Lookahead Won t1547 p14 s4. GreedyExposed Won t1741. Patient Won
  t1741. Random 12/50 (24%).
- 38% is near the top of the band; the next Hard level (018) is 32%.
- Not a stray: the Yellow Hard Pixel of 6 at the chin completes Yellow
  to 80. A cube cleanup would need +-5 Cells in three Colours, so it
  was kept as the fox's nose.

### level_015 Frog (18x18, Normal)
- Mistake loss: 2% -> 12%. Slots 5 -> 4.
- Pattern: layer peeling (Cyan frame, Green body, Yellow eyes and
  belly, Blue legs) under Slot pressure. Column 0 front swapped (C20
  first, G30 second), so it does not repeat 014's lock gating. With 4
  Slots unchanged, 18%.
- Lookahead Won t1606 p14 s2. GreedyExposed Won t1720. Patient Won
  t1639. Random 32/50 (64%).

### level_016 Whale (18x17, Normal, Door intro)
- Mistake loss: 0% -> 0% (unchanged). Slots 5.
- Lookahead Won t990 p3 s1. GreedyExposed Won t1180. Patient Won t1180.
  Random 98%.

### level_017 Turtle (19x19, Normal)
- Mistake loss: 2% -> 6%. Slots 5 -> 4.
- Pattern: layer peeling (Blue water, Green flippers, Orange shell
  rings, Yellow plates), with the two side Doors (Green 17, Pink 30)
  as the outer layer.
- Lookahead Won t1318 p8 s3. GreedyExposed Won t1409. Patient Won
  t1409. Random 21/50 (42%).

### level_018 Penguin (20x20, Hard)
- Mistake loss: 16% -> 32%. Slots 5 -> 4.
- Pattern: stacked Doors. The Orange Door (26) lies over the Blue Door
  (30) on the bottom edge and must open first; together with two links
  (Y30-P10, O20-O10) Orange and Blue Shooters launched early come back
  full.
- Lookahead Won t1661 p10 s4. GreedyExposed Lost(SlotOverflow) t1120.
  Patient Lost(SlotOverflow) t1400. FrontFirst Timeout. Random 8/50
  (16%).
- 3 Slots measured 82% and was not taken.

### level_019 Chick (19x19, Normal, Pixel Pipe intro)
- Mistake loss: 0% -> 0% (unchanged). Slots 5.
- Lookahead Won t1062 p5 s2. GreedyExposed Won t1144. Patient Won t1195.
  Random 98%.

### level_020 Panda (19x20, Normal)
- Mistake loss: 2% -> 18%. Slots 5 -> 4.
- Pattern: refill pressure. The Violet Pipe (30) in the mouth and the
  Green Pipe (32) in the corner keep their Colours' Cubes in place, so
  their Shooters return with Ammo and hold Slots.
- Lookahead Won t1428 p9 s3. GreedyExposed Won t1457. Patient
  Lost(SlotOverflow) t585. FrontFirst Timeout. Random 23/50 (46%).
- 18% is at the top of the Normal band, just before Hard 021.

### level_021 Pizza Slice (20x20, Hard)
- Mistake loss: 12% -> 26%. Slots 5 -> 4.
- Pattern: information hiding (the hidden B30 and Y40, and the B40-N30
  link) on top of the Yellow Pipe's refill pressure. 3 Slots measured
  72% and was not taken.
- Lookahead Won t1334 p8 s4. GreedyExposed Won t1688. Patient Won t1688.
  Random 18/50 (36%).
- Stray Cells not cleaned: the four empty corners are uneven (3 empty
  top left, 1 top right, 1 bottom right, 2 under the Pipe bottom left).
  Every symmetric variant leaves Blue at 186-197, not a multiple of 10.
  Making it fit would mean moving Blue Cells into the slice. Left for
  the owner.

### level_022 Cherries (18x18, Normal, Surprise Pixel intro)
- Mistake loss: 0% -> 0% (unchanged). Slots 5.
- Lookahead Won t1048 p7 s2. GreedyExposed Won t1143. Patient Won t1143.
  Random 98%.

### level_023 Watermelon (20x20, Normal)
- Mistake loss: 0% -> 18%. Slots 5 -> 4.
- Pattern: link blocking. The front G30 of column 1 is linked to the
  B20 behind the front B40 of column 2, a diagonal link: column 1 is
  frozen until column 2 advances, so the opening order matters.
- Queue: link added; G40 -> G30 (Green total 70 -> 60, see Board).
- Board: stray Cells cleaned up. The two 1x3 Green Hard Pixels (7
  each) that patched the rind on the left and right edges are ordinary
  Green Cubes now. The rind's top corners (0,2) and (19,2) became Blue,
  and the four board corners are all empty (two were empty, two Blue
  before). Green 56 + 14 -> 60 Cubes; Blue stays 120.
- Rounds: 4 Slots alone 0%; a misleading front row (R40, L40, B40,
  G40) 10%; the diagonal link 14%; with the Board cleanup 18%.
- Lookahead Won t931 p4 s2. GreedyExposed Won t1102. Patient Won t1102.
  Random 22/50 (44%).
- Kept: the 2x2 Red Hard Pixel (8) in the centre of the flesh. It
  completes Red to 170 but reads as a deliberate centre piece.

### level_024 Coffee Mug (20x20, Hard)
- Mistake loss: 4% -> 30%. Slots 5 -> 4.
- Pattern: lock gating. Both Keys sit inside the Red coffee, behind
  Violet and the Red layer. The lock in column 1 moved from the V20 (row 1) to
  the V30 behind it (row 2), so column 1 can advance once and then
  waits for a Key. 4 Slots with the original Queue measured 58% (too
  hard); this move brings it to 30%.
- Lookahead Won t1736 p12 s4. GreedyExposed Won t1937. Patient Won
  t1962. Random 7/50 (14%).

### level_025 Light Bulb (20x20, Normal, Snake intro)
- Mistake loss: 0% -> 0%. Slots 5.
- Snake shows earlier. Both legs of the filament run down through the
  socket to row 18 (Orange path 20 -> 30 Cells). The head is now at
  (7,18), behind a single Violet Cube on the bottom edge, instead of
  being sealed inside the glass. The O20 at the back of column 0
  became an O30 in row 1. First Snake hit in the clean Lookahead run:
  tick 27 (was 728 of 1018); under GreedyExposed tick 862 (was 869).
  Greedy waits until Orange is the most exposed Colour.
- Board: socket stripes widened by one Cell per side to keep Blue and
  Cyan at 20 each; the top of the bulb is two Cells wider (Yellow stays
  140). Violet 200 -> 190, so the front V20 became V10.
- Pattern: none; an intro level.
- Lookahead Won t1192 p9 s3. GreedyExposed Won t1542. Patient Won t1542.
  Random 49/50 (98%).

## Results at a glance (mistake loss, old -> new)

- 010 Kite, Hard: 10% -> 24%, 3 Slots
- 011 Cat Face, intro: 0% -> 0%, 5 Slots, unchanged
- 012 Bee, Normal: 0% -> 6%, 4 Slots
- 013 Owl, intro: 0% -> 0%, 5 Slots, unchanged
- 014 Fox, Hard: 6% -> 38%, 4 Slots
- 015 Frog, Normal: 2% -> 12%, 4 Slots
- 016 Whale, intro: 0% -> 0%, 5 Slots, unchanged
- 017 Turtle, Normal: 2% -> 6%, 4 Slots
- 018 Penguin, Hard: 16% -> 32%, 4 Slots
- 019 Chick, intro: 0% -> 0%, 5 Slots, unchanged
- 020 Panda, Normal: 2% -> 18%, 4 Slots
- 021 Pizza Slice, Hard: 12% -> 26%, 4 Slots
- 022 Cherries, intro: 0% -> 0%, 5 Slots, unchanged
- 023 Watermelon, Normal: 0% -> 18%, 4 Slots
- 024 Coffee Mug, Hard: 4% -> 30%, 4 Slots
- 025 Light Bulb, intro: 0% -> 0%, 5 Slots

## Open points decided in this pass

- Intro levels already at 0-20% were left unchanged. The band has no
  lower bound for them, and changing them only for the measure would
  risk the feature introduction. Only 025 changed (Snake earlier).
- level_010 counts as Hard, not as an intro. The task's intro list is
  11, 13, 16, 19, 22, 25.
- Stray Cells: cleaned where a symmetric fix keeps every Colour total a
  multiple of 10 (010 tail, 023 rind and corners). Not cleaned on 021
  (no such fix). Kept where the patch reads as a picture detail (012
  stinger, 014 nose, 023 centre).
- Patterns are named from MECHANICS section 13. Where Slot count was
  the only change, the pattern named is the one already in the level
  that the fourth or third Slot now makes bite.
- Mistake loss runs were computed in parallel in the harness instead of
  through DifficultyMeasure.Measure. Same policy, settings and seeds;
  the baseline matched the earlier report on every level.
- Slot count <= Tray count holds everywhere (Trays stay 5).

## Owner steps in Unity

1. Let Unity import the 11 changed level files (no new files; the
   .meta files are unchanged).
2. Loop Blast > Dev > Validate All Levels, then Solver Report All
   Levels. GreedyExposed and Patient report losses on 010, 018 and 020
   (Patient). That is expected under this pass's rule.
3. Play 010, 014, 018, 021, 024 first (the Hard levels), then 023 and
   020 (Normal, at the top of the band), and 025 for the Snake.
4. If the Lookahead bands are accepted (proposed D59 in
   SPEC-DRAFT.md), record them in DECISIONS.
