# Level drafts B: levels 11-20

Session: cloud, Module 26, range B. Ten levels drafted, all valid and won by
GreedyExposed and Patient. Two levels (14, 18) are Hard; the rest are Normal.
Previews are the PNG files next to this report.

## Harness

- .NET 8 console project in /tmp/harness, outside the repository. It
  compiles the repository sources directly (by path, nothing copied):
  Assets/Scripts/Core, Simulation (without IsExternalInit.cs, which .NET 8
  already has), Solver, and Serialization/LevelDto.cs and LevelMapper.cs.
  A two-line stand-in supplies LevelJson.FormatVersion, the only LevelJson
  member LevelMapper uses.
- Reader: System.Text.Json with fields included. Writer: a small pretty
  printer that reproduces JsonUtility's output (4-space indent, DTO field
  order, `[]` for empty arrays) and LevelJson.Write's shape rules (which
  keys appear for plain, Hard Pixel, Door, Lock, Snake, Tube, chain and
  Plank/Hammer levels; "surprise" only when not empty).
- Proof, before drafting and again at the end: every file in
  Assets/Resources/Levels was read and written back twice, once directly
  from the DTO and once through LevelMapper.ToModel and ToDto. At the start
  all 16 files came out byte-identical (level_001.json without its final
  newline, the one accepted difference). At the end all 26 files did,
  including the 10 new ones.
- Level files were written only by this writer, from the LevelData model
  (LevelMapper.ToDto), and each one was read back and compared after
  writing.
- Checks per level: LevelValidator; LevelSolver.Pressure with
  GreedyExposed, Patient(2,1), FrontFirst and Random seeds 1 to 20 (act
  probability 50, the default); SimConfigData.Default, which equals
  Assets/Resources/SimConfig.asset (60 ticks/s, 5.5 s lap, finale x2,
  RemainingAtMostSlots).
- Drafting: each level is a small Python file (palette, text grid,
  elements, queue columns) turned into a draft JSON. The script shows the
  demand and Ammo per Colour before the validator runs, then renders the
  preview with Pillow.

## Metrics used

- Times are ticks at 60 per second.
- "Forced waits" is TicksAtZeroTrays (ticks with no free Tray), from
  PlayResult. The Pressure code has no "laps with zero hits and no free
  Tray" count. For stall events I record the stall detector run count
  (StallChecks) and the random runs lost to Stall. Every GreedyExposed
  and Patient run had StallChecks 0.
- Static metrics are from StaticMetrics.Compute. For each Colour:
  exposed at start / free, layer depth / max depth, front Ammo, trapped
  remainder (depth).
- Random win rate bands: Normal 70% or more, Hard 30-70%.

## Levels

### level_011 - Cat Face - 16x16 - Normal
- Colours: sky, orange, pink, yellow, green.
- Features: Hard Pixels (the two pupils, 1x2, 5 hits each). Super
  Shooter intro level.
- Idea: an orange cat face. Orange is 150 of the 260 Hit Demand and wraps
  the pink ears and the yellow eyes, so orange is the obvious target for
  Super Shooter: it opens the eyes and ears at once. Without the booster
  the level is a calm peel from the outside in.
- Validator: no errors. GreedyExposed Won, 1117 ticks; Patient Won, 1117;
  both HitDemandMatches. FrontFirst Won, 1316.
- Random 1-20: 20/20 (100%).
- Pressure (Greedy): max Slots 3, min free Trays 0, forced waits 913
  ticks, Finale at 925, total 1117, stall checks 0.
- Static: sky 26/40 exposed, depth 0; orange 30/106, depth 0 (max 3);
  pink 0/0, depth 1, trapped 10; yellow 2/2, depth 0 (max 3), trapped 18
  (depth 2); green 0/0, depth 4, trapped 10 (depth 4).
- Look at: whether Super Shooter on orange feels like a clear win here.
  The front row has a pink 10 that cannot hit anything at the start (on
  purpose, a small reason to think).

### level_012 - Bee - 17x17 - Normal
- Colours: green, yellow, purple, sky, pink.
- Features: Hard Pixel (stinger, 2 hits), 2 hidden Shooters, 1
  horizontal linked pair (green 20 + pink 10, row 1).
- Idea: layer peeling. The body is horizontal yellow and purple stripes
  that open from the sides one row at a time once the green meadow is
  cleared.
- Validator: no errors. GreedyExposed Won, 1176; Patient Won, 1176;
  HitDemandMatches. FrontFirst Won, 1606.
- Random 1-20: 18/20 (90%); losses SlotOverflow 2.
- Pressure (Greedy): max Slots 3, min free Trays 0, forced waits 883,
  Finale 1069, total 1176, stall checks 0.
- Static: green 51/114, depth 0; yellow 0/0, depth 1, trapped 20; purple
  3/3, depth 0 (max 5), trapped 7; sky 6/24, depth 0; pink 4/6, depth 0
  (max 6), trapped 4.
- Look at: the stripes peel one row per lap per side. Check this feels
  rhythmic and not slow.

### level_013 - Owl - 18x18 - Normal
- Colours: green, purple, sky, yellow, orange.
- Features: Key and Lock intro: 2 Keys (the pupils) and 2 Locks (yellow
  20 in column 0, row 3; yellow 10 in column 2, row 3). Hard Pixel beak
  (2x2, 2 hits).
- Idea: each Key sits in the middle of a sky eye ring. Clearing green,
  purple and sky on any straight line from a pupil frees its Key, and the
  Key opens a yellow Shooter for the belly. The Locks are two rows deep,
  so they reach the front about when the eyes open.
- Validator: no errors. GreedyExposed Won, 1109; Patient Won, 1109;
  HitDemandMatches. FrontFirst Won, 1462.
- Random 1-20: 20/20 (100%).
- Pressure (Greedy): max Slots 2, min free Trays 0, forced waits 856,
  Finale 875, total 1109, stall checks 0.
- Static: green 48/80, depth 0; purple 2/8, depth 0 (max 3), trapped 22;
  sky 0/0, depth 3, trapped 20 (depth 3); yellow 0/0, depth 2, trapped
  20; orange 18/18 (branch), depth 0.
- Look at: whether a Key flying to a Lock in the front row reads clearly
  as the level's lesson.

### level_014 - Fox - 19x19 - Hard
- Colours: sky, orange, yellow, pink, green.
- Features: 2 Keys (in the eyes) and 2 Locks (sky 20 in column 0, row
  3; orange 20 in column 2, row 4). Hard Pixel chin (1x1, 6 hits). Linked
  front pair (pink 10 + green 10).
- Idea: lock gating. The front row opens with a linked pink-and-green
  pair that cannot hit anything yet: launched early it takes 2 Trays and
  comes back to 2 Slots. The Locked Shooters block their columns until
  the eyes (green rings behind orange) are opened, so the order in which
  columns are advanced matters.
- Validator: no errors. GreedyExposed Won, 1704; Patient Won, 1704;
  HitDemandMatches. FrontFirst Won, 2353.
- Random 1-20: 13/20 (65%); losses SlotOverflow 7. In the Hard band.
- Pressure (Greedy): max Slots 4, min free Trays 0, forced waits 1328,
  Finale 1495, total 1704, parks 16, stall checks 0.
- Static: sky 47/90, depth 0; orange 12/70, depth 0 (max 5); yellow
  11/37, depth 0; pink 0/0, depth 2, trapped 10; green 0/0, depth 3,
  trapped 10 (depth 3).
- Design rounds: 2 (round 1 had 20/20 random; the deep colours and the
  link were moved to the front).
- Look at: the first move should feel like a real choice. Launching the
  linked pair first is the trap.

### level_015 - Frog - 18x18 - Normal
- Colours: sky, green, yellow, pink, blue.
- Features: 2 Keys (between the eyes and in the belly), 2 Locks (yellow
  10 in column 0, row 2; blue 10 in column 3, row 1). Hard Pixel pupils
  (2x2, 3 hits each).
- Idea: Keys again, now at two depths. The upper Key frees early, the
  belly Key late, so one Lock opens soon and the other waits. The column
  with the early Lock stays easy.
- Validator: no errors. GreedyExposed Won, 1838; Patient Won, 1640;
  HitDemandMatches. FrontFirst Won, 1763.
- Random 1-20: 17/20 (85%); losses Stall 1, SlotOverflow 2.
- Pressure (Greedy): max Slots 4, min free Trays 0, forced waits 1649,
  Finale 1614, total 1838, parks 16, stall checks 0.
- Static: sky 44/70, depth 0; green 0/0, depth 1, trapped 30; yellow
  0/0, depth 2, trapped 10; pink 0/0, depth 2, trapped 10; blue 24/44,
  depth 0.
- Look at: one random run ended "Locked" (Stall). A player can lock it
  by spending the columns in front of a Lock before its Key is free. That
  fits after the Key intro but is worth a play.

### level_016 - Whale - 18x17 - Normal
- Colours: sky, purple, pink, blue, yellow.
- Features: Door intro: one yellow Door along the whole bottom edge (18
  Cells, 23 hits, housing on the left). Board is 18 wide by 17 tall.
- Idea: a purple whale over blue water with a sand Door below. Yellow
  Shooters hit the sun at the top and the Door along the bottom. The
  Door shrinks toward its housing as it is hit, and after that the water
  opens from below.
- Validator: no errors. GreedyExposed Won, 1180; Patient Won, 1180;
  HitDemandMatches. FrontFirst Won, 1508.
- Random 1-20: 20/20 (100%).
- Pressure (Greedy): max Slots 2, min free Trays 0, forced waits 1049,
  Finale 1026, total 1180, stall checks 0.
- Static: sky 37/122, depth 0; purple 2/3, depth 0 (max 4), trapped 17;
  pink 0/0, depth 1, trapped 10; blue 4/36, depth 0; yellow 22/34,
  depth 0.
- Look at: the top-left Cell is empty (needed to make sky a multiple of
  10). The whale's eye is one yellow Cube.

### level_017 - Turtle - 19x19 - Normal
- Colours: blue, orange, yellow, green, pink.
- Features: two vertical Doors on the side edges: green on the left (19
  Cells, 17 hits, housing at the top) and pink on the right (19 Cells,
  30 hits, housing at the bottom). 1 hidden Shooter.
- Idea: the Doors close both sides, so at the start the sea and the
  turtle can only be hit from the top and the bottom. Opening a side
  Door opens a new angle on the shell.
- Validator: no errors. GreedyExposed Won, 1373; Patient Won, 1373;
  HitDemandMatches. FrontFirst Won, 2065.
- Random 1-20: 18/20 (90%); losses SlotOverflow 2.
- Pressure (Greedy): max Slots 2, min free Trays 0, forced waits 1154,
  Finale 1148, total 1373, stall checks 0.
- Static: blue 31/146, depth 0; orange 0/0, depth 3, trapped 20; yellow
  0/0, depth 2, trapped 10; green 22/27, depth 0; pink 19/19 (the Door),
  depth 0.
- Design rounds: 2 (round 1 had 14/20, on the edge of the Normal band;
  the blue 40 was split into two 20s).
- Look at: 22 Shooters, the longest Queue in this range.

### level_018 - Penguin - 20x20 - Hard
- Colours: sky, blue, yellow, orange, pink.
- Features: two stacked Doors on the bottom edge: blue outermost (row
  19, 20 Cells, 30 hits) and orange inside it (row 18, 26 hits). Hard
  Pixel cheeks (1x1, 5 hits each). Two linked pairs: yellow 30 + pink 10
  in the front row, and orange 20 + orange 10 in row 2. 1 hidden Shooter.
- Idea: a remainder trap with stacked Doors. The yellow belly (90) and
  the pink cheeks are 4 to 6 layers deep, but the front row offers a big
  linked yellow-and-pink pair and a yellow 20. Launched early they come
  back nearly full and hold Slots for a long time. The useful early
  Shooters are blue (bottom Door) and sky.
- Validator: no errors. GreedyExposed Won, 2085; Patient Won, 2419;
  HitDemandMatches. FrontFirst: Timeout at 36000 ticks (for information
  only; it keeps relaunching and never reaches the Finale).
- Random 1-20: 10/20 (50%); losses SlotOverflow 10. In the Hard band.
- Pressure (Greedy): max Slots 5, min free Trays 0, forced waits 1749,
  Finale 1888, total 2085, parks 20, stall checks 0. Patient: max Slots
  5, Slots full 48 ticks.
- Static: sky 52/138, depth 0; blue 20/20, depth 0; yellow 0/0, depth 4
  (max 5), trapped 30 (depth 4); orange 2/20, depth 0 (max 6); pink 0/0,
  depth 6, trapped 10 (depth 6).
- Design rounds: 2 (round 1 had 19/20 random).
- Look at: Slots reach 5 even for Greedy, so the Slots-full flash will
  show. Side rays reach the end Cells of both Doors, so the stacking
  order is not strict.

### level_019 - Chick - 19x19 - Normal
- Colours: sky, yellow, green, orange, purple.
- Features: Pixel Pipe intro: one yellow Pipe (3x3, capacity 20) in the
  top-right sky. Hard Pixels: eyes (1x2, 5 hits each), beak (1x2, 4
  hits).
- Idea: a round yellow chick. The Pipe refills the first 20 yellow Cubes
  destroyed, so yellow Shooters seem to hit nothing at first. The
  capacity is small, so this is shown without much pressure.
- Validator: no errors. GreedyExposed Won, 1144; Patient Won, 1195;
  HitDemandMatches. FrontFirst Won, 2969.
- Random 1-20: 20/20 (100%).
- Pressure (Greedy): max Slots 2, min free Trays 0, forced waits 907,
  Finale 872, total 1144, stall checks 0.
- Static: sky 47/140, depth 0; yellow 0/0, depth 1, trapped 30 (the
  Pipe's 20 is part of yellow's 170); green 22/49, depth 0; orange 0/0,
  trapped 10; purple 0/0, depth 5, trapped 10.
- Look at: FrontFirst needs 2969 ticks. A player who launches only the
  front-left column will find the Pipe level slow, which shows what the
  Pipe does.

### level_020 - Panda - 19x20 - Normal
- Colours: green, sky, purple, silver (#B0BEC5), pink.
- Features: two Pipes: purple (capacity 30) inside the picture as the
  nose, and green (capacity 32) in the bottom-left corner. Hard Pixel
  cheeks (1x2, 5 hits each).
- Idea: refill pressure. The nose Pipe refills the purple ears and eye
  patches and blocks rays through the middle of the face. The bamboo
  Pipe keeps the green frame in place. Purple Shooters come back with
  Ammo while the nose Pipe lasts.
- Validator: no errors. GreedyExposed Won, 1449; Patient Won, 1487;
  HitDemandMatches. FrontFirst: Timeout (for information only).
- Random 1-20: 17/20 (85%); losses SlotOverflow 3.
- Pressure (Greedy): max Slots 3, min free Trays 0, forced waits 1216,
  Finale 1237, total 1449, stall checks 0. Patient reached 5 Slots
  briefly (2 ticks full).
- Static: green 52/88, depth 0; sky 17/30, depth 0; purple 0/0, depth 1,
  trapped 30; silver 0/0, depth 1, trapped 30; pink 0/0, depth 6,
  trapped 10 (depth 6).
- Look at: the panda needs a black-and-white look, but black is too
  close to the board panel and white is not allowed. The face is silver
  #B0BEC5 and the patches are purple; check that silver reads as a
  separate, toy-like colour and not as "almost white". The mouth is a
  small purple "V-S-V" pair.

## Compromises and items for the owner

- Every level is inside its band. Normal levels: 11 (100%), 12 (90%),
  13 (100%), 15 (85%), 16 (100%), 17 (90%), 19 (100%), 20 (85%). Hard:
  14 (65%), 18 (50%).
- FrontFirst times out on 18 and 20 (for information only). In both
  cases, launching only the front-left Shooter keeps relaunching
  Shooters that cannot hit anything.
- No metric for "laps with zero hits while no Tray is free" exists in the
  Solver. Stall checks and Stall losses are reported instead.
- Colour counts were forced to multiples of 10 with Hard Pixels (all
  levels except 016 and 017) and with one empty corner Cell (016). The
  Pipe capacity on 020 is 32 so that green adds up to 120. These choices
  are tuning knobs for the owner.
- Level 016 is 18x17, level 020 is 19x20; the others are square.
- Trays and Slots are 5/5 everywhere.
- Super Shooter (011) was not run by the solver (no boosters, D23). The
  "booster helps" situation is argued from the board: orange covers the
  eyes and ears.
- Palette across the range: sky #4FD8F0, orange #FB8C00, pink #F063B0,
  yellow #FDD835, green #43A047, purple #8E24AA, blue #1E88E5, silver
  #B0BEC5 (020 only).
