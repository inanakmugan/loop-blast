# Level drafts, range C: levels 21-30

Session branch: claude/kind-allen-77csaj. Ten level files
(Assets/Resources/Levels/level_021.json to level_030.json), ten
previews (level_021.png to level_030.png in this folder) and this
report. No code, tests, docs or existing levels were changed, and no
.meta files were written.

Summary:
- 21 Pizza Slice, Hard: random 10/20 (50%)
- 22 Cherries, Normal: random 20/20 (100%)
- 23 Watermelon, Normal: random 18/20 (90%)
- 24 Coffee Mug, Hard: random 12/20 (60%)
- 25 Light Bulb, Normal: random 20/20 (100%)
- 26 Guitar, Normal: random 17/20 (85%)
- 27 Burger, Hard: random 10/20 (50%)
- 28 Camera, Very Hard: random 6/20 (30%)
- 29 Rocket, Normal: random 17/20 (85%)
- 30 Sushi Roll, Hard: random 10/20 (50%)

Every level is inside its band. Every level has validator 0 errors,
and GreedyExposed and Patient both Won with HitDemandMatches true.
Trays and Slots are 5/5 on every level.

## The harness

- .NET 8 SDK (already in the container). A console project in the
  session scratchpad, outside the repository, compiles the files of
  Assets/Scripts/Core, Simulation and Solver unchanged, plus
  Serialization/LevelDto.cs and LevelMapper.cs. LevelJson.cs is
  replaced by my own class of the same name and namespace (LevelMapper
  needs LevelJson.FormatVersion):
  - Read: System.Text.Json into LevelDto, fields included.
  - Write: a hand-written pretty printer that copies JsonUtility's
    output (4-space indent, `"key": value`, empty arrays as `[]`, DTO
    field order). It applies the same shape rules as LevelJson.Write:
    hammer/plank gives the full shape, chains the stage keys, a tube
    the tube key, Doors without Snakes the housing key but no path,
    other elements without Snakes no housing key, Locks the locked key.
    Surprise cells go last and only when present.
- Proof: every file in Assets/Resources/Levels was read, mapped to the
  Core model (LevelMapper.ToModel), mapped back (ToDto) and written.
  Result before drafting: all 15 dev_ files IDENTICAL; level_001.json
  IDENTICAL apart from its missing final newline (the accepted
  difference). The run was repeated at the end with the ten new files
  included, and all ten came out IDENTICAL.
- Checks per level, in the harness: LevelSolver.Validate,
  LevelSolver.Pressure with FrontFirst, GreedyExposed, Patient(2,1) and
  RandomPolicy seeds 1 to 20 (default 50% act probability), using
  SimConfigData.Default. The level file is written from the validated
  model through the harness writer, with a final newline as the dev_
  files have.
- Pictures and queues are drafted with a small Python script, also in
  the scratchpad. It draws the board, computes the per-Colour Hit
  Demand, deals Ammo chunks into columns roughly in peel order (with
  noise, and with chosen chunks moved forward for Hard levels), then
  calls the harness. The final queue of each level is written out
  explicitly. The previews are drawn with Pillow from the same data.

Metric names below: "forced waits" means ticks that ended with no free
Tray (PlayResult.TicksAtZeroTrays). Times are ticks at 60 per second.
"Stall events" means Stall losses plus stall checks (the detector ran
0 times in every Greedy and Patient run). Static metrics are per Colour:
exposed at start / layer depth / max depth / trapped remainder.

## Level 21: Pizza Slice

- File: level_021.json, "Pizza Slice", 20x20.
- Colours: brown #A1662F (crust, 30), orange #FB8C00 (sauce rim, 20),
  yellow #FDD835 (cheese 100 + Pipe 20 = 120), red #E53935 (pepperoni
  32 + one 2x1 Hard Pixel of 8 = 40), green #43A047 (peppers, 10),
  blue #1E88E5 (tablecloth, 190).
- Features: Pixel Pipe (yellow, capacity 20, bottom-left corner on the
  tablecloth), Hard Pixel, one horizontal Linked pair in row 1 (B40 + N30),
  two hidden Shooters. 4 columns, 14 Shooters.
- Tier: Hard.
- Idea: the slice sits on a tablecloth, so every pizza Colour starts
  covered. The front row is R40, Y30, B40, Y40: only the blue Shooter is
  useful at the start. The Pipe refills cheese, so yellow Shooters come
  back with Ammo while the pepperoni they cover stays hidden.
- Validator: 0 errors. Greedy Won, Patient Won, HitDemandMatches.
- Random 1-20: 10/20 = 50% (band 30-70%). All 10 losses are Out of
  space (SlotOverflow). Random max Slots 3-5.
- Pressure (Greedy = Patient): max Slots 3, min free Trays 0, forced
  waits 1203, Finale at 1197 (20.0 s), total 1661 (27.7 s), 11 parks,
  stall events 0.
- Static: brown 0/1/2/30, orange 2/0/0/0, yellow 2/0/6/24, red
  0/3/7/40, green 0/4/7/10, blue 63/0/0/0.
- FrontFirst: Won, 3520 ticks, 38 parks.
- Design rounds: 5. (1) Silhouette without background, 9 Shooters:
  20/20. (2) Smaller chunks: 20/20. (3) Tablecloth background, 30/40
  chunks with inner Colours moved forward: 11-18. (4) Plus link and
  hidden: 6-16, but no front Shooter was useful. (5) One blue chunk
  forced into the front row: 10/20, chosen.
- Look at: whether the Pipe (yellow 20) reads as cheese. A red
  Shooter launched early holds a Slot for a long time.

## Level 22: Cherries

- File: level_022.json, "Cherries", 18x18.
- Colours: red #E53935 (80), pink #F06292 (highlights, 10), green
  #43A047 (leaf, 20), brown #A1662F (stems, 20), cyan #26C6DA (sky,
  190).
- Features: Surprise Pixel intro. 8 red Cubes on the lower edge of the
  two cherries are "?". There is one horizontal Linked pair in the
  front row (C20 + C30) and two hidden Shooters. 4 columns, 12 Shooters.
- Tier: Normal.
- Idea: an easy first look at Surprise Pixels. The "?" Cubes sit right
  above the bottom sky rows, so they reveal as soon as the sky under
  them is cleared, before the red Shooters arrive.
- Validator: 0 errors. Greedy Won, Patient Won, HitDemandMatches.
- Random 1-20: 20/20 = 100% (band 70% or more). Random max Slots 2-5.
- Pressure (Greedy = Patient): max Slots 2, min free Trays 0, forced
  waits 911, Finale at 858 (14.3 s), total 1143 (19.1 s), 7 parks,
  stall events 0.
- Static: red 0/1/3/40, pink 0/2/5/10, green 3/0/2/7, brown 0/2/6/20,
  cyan 61/0/3/0.
- FrontFirst: Won, 1354 ticks.
- Design rounds: 1 (picture redrawn by hand once before the queue run).
- Look at: whether the reveal is noticeable, since the "?" Cubes are
  only the bottom rim.

## Level 23: Watermelon

- File: level_023.json, "Watermelon", 20x20.
- Colours: red #E53935 (flesh 162 + one 2x2 Hard Pixel of 8 = 170),
  lime #C0E040 (inner rind, 40), green #43A047 (rind 56 + two 1x3 Hard
  Pixels of 7 = 70), brown #A1662F (seeds, 10), blue #1E88E5 (sky,
  120).
- Features: Surprise Pixel (all 10 seeds are "?" brown Cubes inside the
  red flesh), Hard Pixels. 4 columns, 14 Shooters. No links or hidden
  Shooters.
- Tier: Normal.
- Idea: a half watermelon. The seeds are hidden in the flesh and show
  their Colour as the red around them is peeled. The two rind Hard
  Pixels on the board edges take 3 hits per pass (one per row). The
  2x2 red Hard Pixel in the middle of the flesh needs 8.
- Validator: 0 errors. Greedy Won, Patient Won, HitDemandMatches.
- Random 1-20: 18/20 = 90%. 2 losses, both Out of space. Random max
  Slots 2-5.
- Pressure (Greedy = Patient): max Slots 2, min free Trays 0, forced
  waits 859, Finale at 808 (13.5 s), total 1065 (17.8 s), 7 parks,
  stall events 0.
- Static: red 0/2/4/40, lime 0/1/5/40, green 14/0/3/12, brown 0/4/9/10,
  blue 60/0/0/0.
- FrontFirst: Won, 2532 ticks.
- Design rounds: 1 queue round (the picture was redrawn twice first).
- Look at: the single brown Shooter (10) waits for seeds spread through
  the whole flesh, so it may come back with Ammo more than once.

## Level 24: Coffee Mug

- File: level_024.json, "Coffee Mug", 20x20.
- Colours: red #E53935 (mug, 130), brown #A1662F (coffee, 10), tan
  #E0B07A (foam and steam, 20), yellow #FDD835 (heart 27 + 3-Cube
  sparkle = 30), blue #1E88E5 (saucer: 10 Cubes + Door of 20 = 30),
  purple #AB47BC (wall behind, 180).
- Features: Surprise Pixel (the 27-Cube yellow heart on the mug is all
  "?"), Door (the saucer: horizontal, 18 Cells, row 18, hit count 20,
  housing at the left), two Keys inside the mug at (8,15) and (13,7)
  with two Locked Shooters (V20 in column 1 row 1, V30 in column 3 row
  2), one vertical Linked pair (V30 + B30, column 0), one hidden
  Shooter. 4 columns, 15 Shooters.
- Tier: Hard.
- Idea: the steam is the only part of the mug picture exposed at the
  start, and the front row is T20, Y30, R30, N10. The tan Shooter is
  useful; the others need the wall peeled first. The Keys are inside the
  mug, so the two purple Locks open only after part of the mug is
  cleared.
- Validator: 0 errors. Greedy Won, Patient Won, HitDemandMatches.
- Random 1-20: 12/20 = 60%. 8 non-wins: 5 Out of space, 2 Stall
  ("Locked"), 1 Timeout (10 minutes without an end). Random max Slots
  3-5.
- Pressure: Greedy max Slots 5, min free Trays 0, forced waits 1551,
  Finale 1576 (26.3 s), total 1913 (31.9 s), 16 parks. Patient max
  Slots 4, forced waits 1419, Finale 1701, total 2009, 16 parks. Stall
  events 0.
- Static: red 0/2/5/30, brown 0/4/4/10, tan 3/0/4/17, yellow 0/1/7/30,
  blue 10/0/1/10, purple 63/0/1/0.
- FrontFirst: Won, 2568 ticks.
- Design rounds: 4. (1) 20-40 chunks: best 13/20. (2) 30-50 chunks:
  10/20, but the Door had the purple background Colour by mistake
  (found while reviewing the preview). (3) Door set to blue and
  re-run: most seeds failed Greedy. (4) 20-40 chunks with less noise:
  12/20, chosen.
- Look at: tan (#E0B07A) next to yellow may be close at a glance;
  check on a device. Greedy reaches 5
  Slots, so the margin for a good player is thin.

## Level 25: Light Bulb

- File: level_025.json, "Light Bulb", 20x20.
- Colours: yellow #FDD835 (glass, 140), orange #FB8C00 (Snake only,
  20), blue #1E88E5 (base, 20), cyan #26C6DA (base threads, 20), purple
  #AB47BC (background, 200).
- Features: Snake intro. The filament is one orange Snake of 20 Cells
  with its head at (7,13), zig-zagging up and over to its nest at
  (12,13). One hidden Shooter. 4 columns, 14 Shooters.
- Tier: Normal.
- Idea: the bulb's filament is the Snake. The glass is peeled first;
  the single orange Shooter (O20) is 4th in column 0, so it comes up
  when most of the glass is gone. Each hit pulls the filament back
  from its head.
- Validator: 0 errors. Greedy Won, Patient Won, HitDemandMatches.
- Random 1-20: 20/20 = 100%. Random max Slots 2-5.
- Pressure (Greedy = Patient): max Slots 3, min free Trays 0, forced
  waits 994, Finale 912 (15.2 s), total 1233 (20.6 s), 7 parks, stall
  events 0.
- Static: yellow 2/0/5/26, orange (Snake) 0/6/7/20, blue 4/0/3/16,
  cyan 0/1/2/20, purple 70/0/0/0.
- FrontFirst: Won, 1319 ticks.
- Design rounds: 1.
- Look at: the Snake is fully enclosed (depth 6). That keeps the intro
  safe, but it may be shown late. If the owner wants the player to see
  the Snake retract early, open a gap in the glass.

## Level 26: Guitar

- File: level_026.json, "Guitar", 20x20.
- Colours: orange #FB8C00 (body, 100), brown #A1662F (sound hole and
  headstock, 20), yellow #FDD835 (bridge and tuning pegs, 10), tan
  #E0B07A (neck, 10), pink #F06292 (two Snakes: cable 30 and a coiled
  cord 10 = 40), cyan #26C6DA (background, 220).
- Features: two Snakes (the cable runs from below the guitar along the
  bottom and up the right side; a short coiled cord sits at the top
  left), one hidden Shooter. 4 columns, 15 Shooters.
- Tier: Normal.
- Idea: Snakes again, now partly on the board edge. The cable is
  exposed from the start and bends through several rows, so one pink
  Shooter retracts it from many angles.
- Validator: 0 errors. Greedy Won, Patient Won, HitDemandMatches.
- Random 1-20: 17/20 = 85%. 3 losses, all Out of space. Random max
  Slots 2-5.
- Pressure (Greedy = Patient): max Slots 3, min free Trays 0, forced
  waits 1200, Finale 1202 (20.0 s), total 1423 (23.7 s), 11 parks,
  stall events 0.
- Static: orange 2/0/4/32, brown 4/0/8/8, yellow 2/0/4/4, tan
  0/3/3/10, pink 7/0/3/24, cyan 61/0/3/0.
- FrontFirst: Won, 1843 ticks.
- Design rounds: 1 (picture count fixes done by hand so the body stays
  symmetric).
- Look at: orange, tan and yellow are all in this picture; check that
  the neck (tan) is clearly different from the body (orange).

## Level 27: Burger

- File: level_027.json, "Burger", 20x20.
- Colours: orange #FB8C00 (buns, 120), yellow #FDD835 (cheese 21 +
  three sesame Hard Pixels 3/3/3 = 30), green #43A047 (lettuce: Snake
  of 23 + 17 Cubes = 40), red #E53935 (tomato 11 + 2x1 Hard Pixel of 9
  = 20), brown #A1662F (patty 52 + 1x1 Hard Pixel of 8 = 60), cyan
  #26C6DA (background, 140).
- Features: Snake (the wavy lettuce), Hard Pixels (sesame, tomato,
  patty), Keys at (9,13) in the patty and (4,16) in the bottom bun,
  with two Locked Shooters (Y30 in column 2 row 1, O40 in column 0 row
  3), one horizontal Linked pair across columns 1 and 3 in row 1 (C40 +
  O40, not neighbours), one hidden Shooter. 4 columns, 14 Shooters.
- Tier: Hard.
- Idea: the burger is peeled layer by layer, with the lettuce Snake
  sitting under the top bun. The yellow Shooter is Locked behind a Key
  in the patty, so the patty must be opened from a side before the
  cheese can be cleared. The far link holds column 3 back until column
  1 catches up.
- Validator: 0 errors. Greedy Won, Patient Won, HitDemandMatches.
- Random 1-20: 10/20 = 50%. 10 losses: 7 Stall ("Locked"), 3 Out of
  space. Random max Slots 2-5.
- Pressure: Greedy max Slots 5, min free Trays 0, forced waits 1349,
  Finale 1505 (25.1 s), total 1665 (27.8 s), 16 parks. Patient max
  Slots 5, forced waits 1452, Finale 1712, total 1804, 19 parks. Stall
  events 0 for both.
- Static: orange 0/1/3/40, yellow 0/1/5/30, green 4/0/0/0, red
  0/2/3/20, brown 0/1/1/20, cyan 66/0/0/0.
- FrontFirst: Lost (Stall) at 2169 ticks, 1 stall check (information
  only).
- Design rounds: 1 (10 queue seeds).
- Look at: most random losses are "Locked", from the lock-gating
  pattern of MECHANICS 13. Check that a human sees why. The Key in the
  patty is deep: it needs the cheese or bun column above or below it
  cleared.

## Level 28: Camera

- File: level_028.json, "Camera", 20x20.
- Colours: red #E53935 (body, 150), orange #FB8C00 (shutter button,
  10), yellow #FDD835 (flash, 10), purple #AB47BC (lens rings, 40), cyan
  #26C6DA (lens glass, 30), lime #C0E040 (background, 140).
- Features: Wall intro. Two 3x2 Walls are the camera grip on both
  sides of the lens, rows 10-11. Two Keys in the centre of the lens at
  (9,12) and (10,12), with two Locked Shooters (Y10 in column 1 row 1,
  R10 in column 3 row 1). One vertical Linked pair (L10 + O10, column
  0), two hidden Shooters. 5 columns, 27 Shooters, all of 10 or 20.
- Tier: Very Hard (first).
- Idea: the Walls are simple, but the queue is the puzzle. 27 small
  Shooters in a shuffled order, most of them red or lime, with the
  lens Colours scattered among them. A careless player launches body
  and lens Shooters before the background is gone and fills the Slots.
  The Keys need the whole lens opened from top or bottom.
- Validator: 0 errors. Greedy Won, Patient Won, HitDemandMatches.
- Random 1-20: 6/20 = 30% (band 10-40%). 14 losses: 13 Out of space, 1
  Stall. Random max Slots 4-5.
- Pressure (Greedy = Patient): max Slots 4, min free Trays 0, forced
  waits 2512, Finale 2495 (41.6 s), total 2671 (44.5 s), 27 parks,
  stall events 0.
- Static: red 0/1/3/10, orange 0/2/2/10, yellow 0/3/3/10, purple
  0/3/7/20, cyan 0/5/6/20, lime 72/0/0/0.
- FrontFirst: Won, 3353 ticks.
- Design rounds: 5. (1) Peel-order queue, 30-50 chunks: 13-19. (2)
  Keys in the lens, 3-member link: 19-20 (easier). (3) 40-50 chunks:
  mostly invalid marks or Greedy losses. (4) Fully shuffled 30-50
  chunks: results were either 0 or 20 wins. (5) Fully shuffled 10-20
  chunks: 6/20, chosen.
- Look at: the queue is long (5-6 rows) and every Ammo is 10 or 20,
  which may feel samey. Merging a few lime 10s into 20s or 30s would
  change the numbers; re-run the solver after tuning. The Walls are
  the first ones in the campaign but do little here; their teaching
  moment is light.

## Level 29: Rocket

- File: level_029.json, "Rocket", 20x20.
- Colours: red #E53935 (nose, stripe, fins, 70), blue #1E88E5 (body,
  50), cyan #26C6DA (window, 10), orange #FB8C00 (flame, 10), yellow
  #FDD835 (window frame 12 + flame core 8 = 20), purple #AB47BC (sky,
  220).
- Features: Walls (a launch tower: a 1x15 Wall on the left board edge
  at x=0, rows 3-17, and a 3x1 arm at row 6), Surprise Pixel (the 8
  yellow Cubes of the flame core are "?"), one hidden Shooter. 4
  columns, 15 Shooters.
- Tier: Normal.
- Idea: Walls in use. The tower closes the left edge for most rows, so
  the left fin and the sky beside it must be cleared from the top,
  bottom or right. The flame's hidden core reveals from below.
- Validator: 0 errors. Greedy Won, Patient Won, HitDemandMatches.
- Random 1-20: 17/20 = 85%. 3 losses, all Out of space. Random max
  Slots 2-5.
- Pressure (Greedy = Patient): max Slots 3, min free Trays 0, forced
  waits 1348, Finale 1048 (17.5 s), total 1442 (24.0 s), 10 parks,
  stall events 0.
- Static: red 2/0/4/10, blue 0/5/6/40, cyan 0/7/8/10, orange 0/1/3/10,
  yellow 0/2/8/20, purple 57/0/5/0.
- FrontFirst: Won, 1890 ticks.
- Design rounds: 1 (picture count fixes by hand).
- Look at: the window ring is a little heavy at the bottom (count
  fix). Redraw it in the editor if it reads badly.

## Level 30: Sushi Roll

- File: level_030.json, "Sushi Roll", 20x20.
- Colours: green #43A047 (nori, 60), pink #F06292 (rice, 100), orange
  #FB8C00 (salmon, 40), lime #C0E040 (cucumber, 10), yellow #FDD835
  (egg, 10), blue #1E88E5 (plate, 140).
- Features: Walls (two chopsticks across the top: 18x1 at row 0 and
  16x1 at row 2), two Linked pairs (horizontal B20 + P10 in row 1;
  vertical B30 + B10 in column 3), three hidden Shooters. 5 columns, 19
  Shooters.
- Tier: Hard.
- Idea: the chopsticks close the top edge for almost every column, so
  the roll is only reachable from the sides and the bottom. Layer
  peeling runs nori, then rice, then the filling. The front row P30,
  Y10, L10, O10, B10 has one useful Shooter (blue); the others are
  filling Colours that would park.
- Validator: 0 errors. Greedy Won, Patient Won, HitDemandMatches.
- Random 1-20: 10/20 = 50%. 10 losses, all Out of space. Random max
  Slots 3-5.
- Pressure: Greedy max Slots 4, min free Trays 0, forced waits 2362,
  Finale 2419 (40.3 s), total 2855 (47.6 s), 29 parks. Patient max
  Slots 3, forced waits 2176, Finale 2397, total 2838. Stall events 0.
- Static: green 10/0/8/16, pink 0/1/7/30, orange 0/4/7/10, lime
  0/5/5/10, yellow 0/5/5/10, blue 44/0/0/0.
- FrontFirst: Won, 3637 ticks.
- Design rounds: 1 (3 queue configurations; one produced invalid
  marks).
- Look at: a front row of four filling Colours plus one blue may be
  harsh for a Hard level. Swapping one filling Shooter with a blue one
  behind it is the easy softener.

## Levels that missed their band or needed compromises

- No level missed its band.
- Compromises and things to check:
  - Hard and Very Hard queues were chosen from seed sweeps. Each design
    round tried 8 to 24 queue seeds and the in-band seed closest to the
    middle of the band was kept. Neighbouring seeds often fell outside
    the band, so the win rate is sensitive to small queue edits. Re-run
    the solver after any tuning.
  - Level 28 (Very Hard) reached its band only with a shuffled queue
    of small Shooters (27 Shooters, all 10 or 20).
  - Level 24: a Door Colour bug in an earlier round was found during
    preview review and fixed; the final numbers are from the fixed
    level.
  - Level 25 introduces the Snake fully enclosed in the glass, so it
    appears late; level 26 then puts Snakes on the open board.
  - Palettes with tan (#E0B07A) beside yellow and orange (levels 24 and
    26) should be checked for "easy to tell apart" on a phone.
  - To keep each Colour's Hit Demand a multiple of 10, a few
    background Cells were removed at the board corners on several
    levels (visible as empty corner Cells in the previews).
  - Keys and Locks (levels 24, 27, 28) produce "Locked" (Stall) losses
    in random play; that is intended (lock gating), but check it reads
    fairly.
