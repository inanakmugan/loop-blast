# Range E: levels 41 to 50 (draft report)

Branch claude/admiring-cori-rjfjee, on top of the Lookahead policy and
difficulty measure (Claude outputs/solver-difficulty). Ten new level
files, Assets/Resources/Levels/level_041.json to level_050.json; no
existing file, code or doc was changed; no .meta files.

## Summary

- All ten levels pass the validator. Clean Lookahead wins every one
  without spending its budget. Every mistake-loss rate is inside its
  tier's band (50 seeds, 30% slips).
- Normal 041, 043, 046: 12%, 14%, 14% (band 5-20%).
- Hard 042, 045, 047, 049: 28%, 38%, 36%, 30% (band 20-40%).
- Very Hard 044, 048, 050: 58%, 40%, 52% (band 40-65%). 048 sits on
  the lower edge.
- Slots: 5 on 041, 043, 045, 046, 047 and 048; 4 on 049 and 050; 3 on
  042 and 044. Trays stay at 5 everywhere.
- GreedyExposed wins all ten. Patient loses 044 (out of space at 3
  Slots). FrontFirst stalls on 044 and times out on 045 and 047. The
  task allows these losses; they are recorded below.

## Harness and writer

- Scratch .NET 8 console project outside the repository
  (scratchpad/h). It compiles Assets/Scripts/Core, Simulation and
  Solver, plus LevelDto.cs, LevelMapper.cs and the real LevelJson.cs
  from Serialization. LevelJson.cs is not copied: a small
  UnityEngine.JsonUtility shim replaces Unity. Its ToJson writes the
  public fields of a type in declaration order with JsonUtility's
  4-space pretty print ([] for empty arrays). Its FromJson uses
  System.Text.Json and fills missing arrays, strings and objects with
  empty values, as JsonUtility does. Because LevelJson.cs itself is
  compiled, all its shape rules (locked, tube, stages, hammer,
  housingAtStart, path, the surprise splice) are the shipped code.
- Proof before drafting: all 55 existing files were read, mapped to
  LevelData and back, and written. All 55 came out byte-identical
  (level_001.json exactly; the others exactly plus the final newline,
  which the writer does not emit).
- After drafting, the same check over all 65 files (the 55 old ones
  plus the 10 new ones): 65 identical. Each new file is also written,
  read back and written again by the harness before it is saved. New
  files end with a newline, like 54 of the 55 existing files.
- Level sources are Python text grids (one character per Cell,
  lowercase letters for Surprise Pixels, marker characters for element
  Cells). A generator checks Hit Demand against Queue Ammo per Colour
  and that every total is a multiple of 10, and refuses unknown or
  left-over marker characters. The harness then validates, measures
  and writes. Files are written only through the harness writer.
- Measure: for each seed 1 to 50, one LookaheadPolicy run with
  LookaheadSettings.Default.WithSlips(30, seed) and LevelSolver.DefaultMaxTicks.
  These are the slip runs of DifficultyMeasure.Measure, run in
  parallel. The harness reproduces the earlier report's 56% on
  level_040. Random is RandomPolicy(seed, 50%) over seeds 1 to 50.
  Policy runs use SimConfigData.Default.
- The Unity Edit Mode suite was not run (no Unity in the cloud).

Run notation: outcome, t = ticks, p = parks, s = most Slots used at once.

## Per level

### level_041 Strawberry (22x22, 6 Colours) - Normal, 5 Slots
- Colours: sky 200, red 210, yellow 20, green 40 (30 Cubes + a 2x2 Hard
  Pixel of 10, the stem), lime 10, pink 10. 18 Shooters.
- Features: 20 Surprise Pixels (the seeds), Hard Pixel, one horizontal
  link (pink + lime, row 3), one hidden Shooter.
- Pattern: layer peeling. The sky ring comes off first, then the red
  body. As the red peels, the seeds turn yellow one by one, so the
  yellow Shooters are only worth launching late.
- Mistake loss 12% (6/50). Random 86% (43/50).
- Lookahead Won t1574 p13 s3 (30 decisions). GreedyExposed Won t1958
  p19 s3. Patient Won t1958 p19 s3. FrontFirst Won t2401 p25 s2.
- When playing: whether the seeds read as "?" and not as stray grey
  Cells, and whether the 10-hit stem feels slow (two columns, one hit
  per column per pass).

### level_042 Anchor (22x22, 6 Colours) - Hard, 3 Slots
- Colours: teal sea 160, light-blue sky 150, gold anchor 100, brown
  seabed 40, red rope 10, purple fish 10. 17 Shooters.
- Features: two Keys and two Locks (gold 30 and purple 10), two Walls
  (1x3, on the left and right edges at the flukes). Six empty corner
  Cells at the top round off the sky; they keep every total a multiple
  of 10 without stray Cubes.
- Pattern: lock gating. One Key sits in the hole of the anchor ring,
  the other is the fish's eye. The locked purple Shooter is the only
  one that can open the fish, so a Key from the ring has to reach its
  Lock before the fish Key can come out. The
  front row leads with a gold 50, which mostly comes back with Ammo
  left (a mild remainder trap).
- Mistake loss 28% (14/50). Random 18% (9/50).
- Lookahead Won t1609 p14 s2 (33 decisions). GreedyExposed Won t1807
  p16 s2. Patient Won t1807 p16 s2. FrontFirst Won t2031 p20 s1.
- With 5 Slots this level measured 3% and with 4 Slots 3%; only 3
  Slots puts it in the band. When playing: check that 3 Slots feels
  tense rather than unfair. The walls are a light touch here; they
  only shield the fluke tips from the sides.

### level_043 Tulip (20x22, 7 Colours) - Normal, 5 Slots
- Colours: sky 260, red 60, pink 10, green 10 (the Snake), lime 30,
  brown 60 (40 Cubes + a 20-hit Door), yellow 10 (the sun). 17 Shooters.
- Features: Snake (the stem, 10 Cells, head under the flower, nest in
  the soil), Door along the whole bottom edge (count 20, housing at
  the start), one horizontal link (red + sky, front row), one hidden
  Shooter.
- Pattern: layer peeling: sky, then petals, then the stem behind them;
  the soil sits behind the Door.
- Mistake loss 14% (7/50). Random 44% (22/50).
- Lookahead Won t1535 p11 s3 (27 decisions). GreedyExposed Won t1830
  p18 s5. Patient Won t1830 p18 s5. FrontFirst Won t2345 p21 s2.
- When playing: the first Queue I tried, with the green Shooter in
  row 3 and one brown 40, measured 33% and Greedy lost. Moving green
  to the back fixed it. A green or brown Shooter launched early comes
  back full, so watch whether that feels like a trap on a Normal level.

### level_044 Treasure Chest (22x22, 6 Colours) - Very Hard, 3 Slots
- Colours: cyan 120, brown 170, yellow 90, orange 90 (74 coins + Pipe
  16), red 10, green 10. 18 Shooters.
- Features: Pixel Pipe (orange, capacity 16, top-right corner), Ice
  Block (8x4 over the left coin pile, count 60), one Key in the chest's
  lock plate and one Lock (yellow 30), a Tube (brown 30 then yellow 10),
  two hidden Shooters.
- Pattern: refill pressure plus lock gating. Every orange coin
  destroyed is refilled from the Pipe, so the orange Shooters come
  back with Ammo. The Key in the lock plate frees a yellow Shooter that
  the lid and rims need.
- Mistake loss 58% (29/50). Random 2% (1/50).
- Lookahead Won t1770 p16 s2 (34 decisions). GreedyExposed Won t2032
  p18 s2. Patient Lost (out of space) t927 p9 s3. FrontFirst Lost
  (Locked/stall) t2459 p18 s1.
- 5 Slots measured 26% (30 seeds) and 4 Slots 36%, so 3 Slots it is.
  When playing: Random winning 1 run in 50 means a careless start is
  punished hard. Check that a careful first attempt can read the Pipe
  and the Ice in time.

### level_045 Windmill (22x22, 7 Colours) - Hard, 5 Slots
- Colours: sky 260, red roof 30, orange tower 60, yellow sails 50,
  brown 10 (hub and door), green field 60, pink flowers 10. 19
  Shooters and 3 Hammers.
- Features: Plank and Hammer (Plank 6x5 over the tower door, count 3,
  Hammers in columns 1, 2 and 4), two links. Link 1 is diagonal (yellow
  30 in column 2 front, green 20 in column 3 row 2): it blocks column 2
  until column 3 moves up once. Link 2 is horizontal in row 3. Four
  empty corner Cells at the top keep the sky total at 260.
- Pattern: link blocking, with the Plank as a second gate (the brown
  door Cubes stay hidden until all three Hammers reach the front).
- Mistake loss 38% (19/50). Random 2% (1/50).
- Lookahead Won t1939 p17 s5 (33 decisions). GreedyExposed Won t2309
  p24 s5. Patient Won t2309 p24 s5. FrontFirst Timeout t36000.
- With 4 Slots it measured 60% and Greedy lost, so it keeps 5. When
  playing: near the top of the Hard band; Random almost never wins.
  The sails are diagonal two-Cell lines, so check that they read as
  sails.

### level_046 Hedgehog (24x20, 6 Colours) - Normal, 5 Slots
- Colours: sky 190, brown spines 150 (147 Cubes + a 1x1 Hard Pixel
  eye of 3), tan face 50, red apple 10, green 80, pink 10 (the nose, a
  2x1 Hard Pixel of 10). 14 Shooters in 5 columns.
- Features: Surprise Pixels (the inner spines, 48 Cells), two Shooter
  Tubes (green 30 then brown 20; brown 50, sky 30, brown 10), two
  hidden Shooters, two Hard Pixels.
- Pattern: information hiding: the Surprise Pixels, the hidden
  Shooters and the Tubes all hide what the player would plan with.
- Mistake loss 14% (7/50). Random 54% (27/50).
- Lookahead Won t1677 p14 s4 (32 decisions). GreedyExposed Won t1899
  p17 s3. Patient Won t1899 p17 s3. FrontFirst Won t2238 p20 s1.
- When playing: column 3 is a single Tube of three Shooters, and the
  pink nose needs ten single hits on a 2x1 Cell pair at the right edge.
  Check that this does not drag.

### level_047 Teapot (22x22, 7 Colours) - Hard, 5 Slots
- Colours: lilac 220, blue 180 (157 Cubes + two Pipe stages 10 and
  13), red 10 (3x1 Hard Pixel knob), yellow 20 (5 Cubes + a Pipe stage
  of 15), brown 70, green 10, light-blue steam 10. 18 Shooters.
- Features: Pipe colour chain (the sugar box on the table: blue 10,
  then yellow 15, then blue 13), Hard Pixel (the lid knob), one
  horizontal link (row 2, yellow + lilac), one hidden Shooter.
- Pattern: refill pressure. The chain keeps refilling blue Cubes, then
  the yellow flower centres, then blue again, so blue Shooters come
  back with Ammo and hold Slots far longer than the Cube count suggests.
- Mistake loss 36% (18/50). Random 24% (12/50).
- Lookahead Won t2259 p17 s5 (38 decisions). GreedyExposed Won t3337
  p41 s4. Patient Won t2673 p31 s4. FrontFirst Timeout t36000.
- When playing: with a blue 50 in front it measured 40%; the front
  row now starts with lilac. Greedy needs 41 parks, so this level
  rewards patience more than any other in the range.

### level_048 Octopus (22x22, 7 Colours) - Very Hard, 5 Slots
- Colours: teal 240, orange 130, magenta 20 (two Snake tentacles of 10
  each), yellow eyes 10, light-blue bubbles 10, brown 20 (outer Door),
  green 40 (30 seaweed Cubes + inner Door of 10). 20 Shooters.
- Features: two Snakes (curling tentacles, heads under the head,
  nests at the curl ends), two Doors stacked on the bottom edge (green
  inside, count 10; brown outside, count 20), a three-member linked
  group in row 2 (teal 40, green 20, yellow 10) that takes three Trays
  and needs three Slots if it returns, one hidden Shooter.
- Pattern: big groups plus stacked Doors (the brown Door must go
  before the green one).
- Mistake loss 40% (20/50). Random 22% (11/50).
- Lookahead Won t1662 p14 s4 (30 decisions). GreedyExposed Won t1681
  p15 s4. Patient Won t1725 p13 s5. FrontFirst Won t2148 p18 s3.
- On the lower edge of the band: other Queue orders gave 33% to 40%,
  and 4 Slots gave 73% to 86% (Patient lost). When playing: if it feels
  easy, the next step is a harder Queue, not fewer Slots. The eyes are
  2x3 blocks; check that they read as eyes.

### level_049 Bicycle (24x20, 6 Colours) - Hard, 4 Slots
- Colours: sky 290, slate wheels and handlebar 70, red frame 30, brown
  seat 10, yellow 30 (14 Cubes for the sun and pedals + two 2x2 Hard
  Pixel hubs of 8 each), green 50. 16 Shooters.
- Features: two Walls (1x4, on the left and right edges beside the
  wheels), two Hard Pixels (wheel hubs inside the rings), one hidden
  Shooter.
- Pattern: Walls plus a remainder trap. The hubs can be hit only
  through the inside of the rings, and the Walls shut the side angles
  to the lower wheels. Yellow 20 and yellow 10 sit in the front row:
  the sun is exposed, but the hubs are not, so they come back with
  Ammo and hold a Slot.
- Mistake loss 30% (15/50). Random 14% (7/50).
- Lookahead Won t1647 p16 s3 (34 decisions). GreedyExposed Won t2195
  p23 s4. Patient Won t2195 p23 s4. FrontFirst Won t2407 p27 s1.
- With 5 Slots it measured 0%; 3 Slots measured 53% and Greedy lost.
  When playing: the top five rows are mostly sky (with the sun). Check
  that the picture is not too small on the board.

### level_050 Crown (22x22, 7 Colours) - Very Hard, 4 Slots
- Colours: cyan 100, gold 140, orange 110, red 10, green 10, blue 10
  (the three jewels, 2x2 Hard Pixels of 10), magenta cushion 120. 19
  Shooters.
- Features: two Keys in the gold body and two Locks (gold 30 and
  magenta 30), Surprise Pixels over the whole jewel band (60 Cells), an
  Ice Block over the cushion (10x4, count 80), a Tube (magenta 40 then
  cyan 10), a diagonal link (gold 50 in column 1 row 2, orange 50 in
  column 2 row 3), one hidden Shooter, three Hard Pixels.
- Pattern: lock gating and link blocking, with information hiding (the
  band is all "?"). The finale of the range mixes every Queue feature.
- Mistake loss 52% (26/50). Random 80% (40/50).
- Lookahead Won t2877 p29 s4 (49 decisions). GreedyExposed Won t2839
  p27 s4. Patient Won t2638 p25 s3. FrontFirst Won t5377 p69 s2.
- Tuning: locking red 10 instead of magenta 30 gave 34%, and 3 Slots
  gave 78%. When playing: this is the one level where Random wins
  often (80%) while careful play with slips loses half the time. The
  danger is a well-timed wrong choice, not careless play. The magenta
  #AD1457 is the darkest Colour in the range; check it against the
  board panel.

## Decisions taken without asking (open points)

1. Board size: "20x20 to 24x24" was read as each side between 20 and
   24. 043 is 20x22; 046 and 049 are 24x20.
2. Multiples of 10 without stray Cubes: where the picture could not
   absorb a remainder, element hit counts do it. These are the Hedgehog
   eye (3), the Pipe in 044 (16), the chain stages in 047 (13 and 15),
   the hubs in 049 (8 each) and the Door counts (043, 048). In two
   levels a few empty Cells round the top corners of the sky (six in
   042, four in 045). No single stray Cube was left anywhere.
3. Hidden flags do not change the solver's numbers: the policies read
   the real Colour. Hidden Shooters were placed for the player only.
4. Patient and FrontFirst losses were accepted as the task allows
   ("they may lose"). GreedyExposed wins every level.
5. Pictures and tiers: Strawberry 41, Anchor 42, Tulip 43, Treasure
   Chest 44, Windmill 45, Hedgehog 46, Teapot 47, Octopus 48, Bicycle
   49, Crown 50.
6. Level files end with a newline (like 54 of the 55 existing files).
   Tiers are recorded here only (no tier field exists).
7. Not done: Pressure metrics per level are not listed (the task asked
   for policy results). The harness prints them, so they can be added
   if wanted.

## Owner steps in Unity

1. Pull the branch; let Unity import (it creates the ten .meta files).
2. Loop Blast > Dev > Validate All Levels; expect no errors.
3. Loop Blast > Dev > Solver Report All Levels; compare with the
   numbers above.
4. Run the Edit Mode tests (Window > General > Test Runner > Edit Mode
   > Run All). Test count not run here; the solver tests that iterate
   over level files may now include 041 to 050.
5. Play 041 to 050 in order; tune in the Level Editor.

Previews: level_041.png to level_050.png in this folder. They show the
Board at 24 px per Cell and the Queue below it: L for Locked, ? for
hidden, xN for Tubes, H for Hammers, white lines for links, S and N for
Snake head and nest.
