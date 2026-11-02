# Level drafts D: levels 31-40

Cloud session draft for Module 26, range D. Ten levels, `Assets/Resources/Levels/level_031.json`
to `level_040.json`, one preview PNG per level in this folder. All ten pass the validator, are
won by GreedyExposed and Patient with HitDemandMatches, and land inside their random-policy
band. Nothing in the repository other than these files was changed.

## Harness

- .NET 8 console project in `/tmp/harness` (outside the repository). It compiles every source
  file of `Assets/Scripts/Core`, `Assets/Scripts/Simulation` and `Assets/Scripts/Solver`, plus
  `Serialization/LevelDto.cs` and `Serialization/LevelMapper.cs`, straight from the repository
  paths. `Simulation/IsExternalInit.cs` was left out because .NET 8 already defines the type.
  `LevelJson.cs` was left out; a one-line stub supplies `LevelJson.FormatVersion` for
  `LevelMapper.ToDto`.
- Reader: `System.Text.Json` into `LevelDto` (fields included). Writer: a small JSON tree
  printer reproducing the JsonUtility pretty print (4-space indent, DTO field order, `[]` for
  empty arrays, final newline). It applies the `LevelJson.Write` shape rules: the full shape
  with `hammer` and `stages` for Hammers or a Plank; `stages` without `hammer` for Pipe chains;
  `tube` without `stages` for Tubes; `housingAtStart` without `path` for Doors without Snakes;
  no `housingAtStart` for other elements without Snakes; `locked` only when a Lock exists
  (or a later shape needs it); no `elements` key without elements; `surprise` appended only
  when present.
- Byte-identical proof, before drafting: every file in `Assets/Resources/Levels` was read,
  mapped to `LevelData`, mapped back with `LevelMapper.ToDto` and written. All 15 `dev_` files
  came out byte-identical; `level_001.json` was identical except for the final newline
  (accepted difference). The same check run after drafting is byte-identical for all ten new
  levels.
- Checks per level: `LevelValidator`, then `LevelSolver.Pressure` with GreedyExposed, Patient
  (defaults 2,1), FrontFirst and RandomPolicy seeds 1-20 (default act probability), default
  `SimConfigData`, default tick budget. The level files were written only by this writer from
  the mapped `LevelData`.
- Pictures and queues are built by Python scripts in `/tmp/harness/py` (shape primitives on a
  text grid, a queue dealer that splits each Colour's Hit Demand into 10-40 Shooters and deals
  them over 5 columns, then Tubes, links, hidden flags, Locks and Hammers). Previews come from
  Pillow reading the written JSON.

How to read the numbers: 60 ticks per second. "Ticks at 0 Trays" is reported as the forced-wait
figure (time the player could not launch because every Tray was out) and "stall checks" as
the stall-event figure; the solver has no field with exactly those names. The static metrics
come from `StaticMetrics` (exposed = Cubes hit-able at the start, depth = layers in front of
the Colour, trapped = front Shooter Ammo the Colour cannot spend on what is exposed).

## Method notes the owner should know

- A Colour's Hit Demand has to be a multiple of 10 (I1a). After drawing, the builder recolours a
  few boundary Cells (a Colour gives or takes Cells from its neighbour, the background last)
  and trims background Cells at the board edge or next to empty Cells. That is why some edges
  have stray Cells (castle roof, snowman outline, lighthouse beams, the sky corner next to the
  Key on level 40). Worth a quick clean-up pass in the Level Editor; keep each Colour's total
  a multiple of 10 when doing it.
- Small details whose Cube count could not be a multiple of 10 were made Hard Pixels (snowman
  buttons and nose, balloon flame and basket).
- Queue order: for each design round the dealer was run with 5 to 14 seeds of the same recipe
  and the closest seed to the centre of the band that GreedyExposed and Patient both win was
  kept. A "round" below is a change of picture or recipe, not a seed.
- Trays and Slots are 5/5 on every level.
- The previews draw the Snake head as "S" and its nest as "N"; Tube cells show the shown
  Shooter's Ammo and "xN" for the Shooters in the Tube including the shown one; links are white
  bars; "L" = Locked, "?" = hidden, "H" = Hammer.

## Levels


### level_031  Sailboat

- File: `Assets/Resources/Levels/level_031.json`, preview `level_031.png`
- Intended tier: Normal
- Idea: Shooter Tube intro (D57). A sailboat on a wavy sea; the sky and sea are open from the start, the two sails sit behind the sky and the hull. Three small Tubes of two Shooters each in rows 1-2, so the player sees a Tube release its second Shooter early without pressure.
- Size 20x20; colours 6: sky #4FC3F7, sail yellow #FFD54F, sail red #E53935, hull brown #8D6E63, sea blue #1E63D6, sun orange #FB8C00
- Queue 5 columns, 19 Shooters; Hit Demand 400
- Features: 3 Shooter Tube(s) (sizes 2, 2, 2)
- Validator: 0 errors
- GreedyExposed: Won, HitDemandMatches True, total 1419 ticks (23.6 s), finale at 1193, max Slots 4, min free Trays 0, ticks at 0 Trays 1261, ticks Slots full 0, stall checks 0, parks 8
- Patient: Won, HitDemandMatches True, total 1419 ticks (23.6 s), finale at 1193, max Slots 4, min free Trays 0, ticks at 0 Trays 1261, ticks Slots full 0, stall checks 0, parks 8
- FrontFirst (info): Won, HitDemandMatches True, total 2345 ticks (39.1 s), finale at 1999, max Slots 1, min free Trays 0, ticks at 0 Trays 1983, ticks Slots full 0, stall checks 0, parks 21
- Random 1-20: 17/20 = 85%
- Random losses: seed 3 SlotOverflow, seed 6 SlotOverflow, seed 15 SlotOverflow
- Static metrics per Colour:
  - sky: demand 170, cubes 170, Shooters 8, exposed 48, depth 0 (max 3), trapped 0 (depth 1)
  - sail yellow: demand 30, cubes 30, Shooters 2, exposed 0, depth 2 (max 5), trapped 20 (depth 2)
  - sail red: demand 40, cubes 40, Shooters 1, exposed 0, depth 3 (max 6), trapped 0 (depth 3)
  - hull brown: demand 60, cubes 60, Shooters 3, exposed 0, depth 1 (max 3), trapped 10 (depth 1)
  - sea blue: demand 80, cubes 80, Shooters 4, exposed 28, depth 0 (max 0), trapped 0 (depth 0)
  - sun orange: demand 20, cubes 20, Shooters 1, exposed 0, depth 1 (max 1), trapped 20 (depth 1)
- Design rounds: 2 rounds (first version had the jib striped and red down to 10 Cubes; redrawn with red jib and a red band on the main sail).
- Look at when playing: The sail bottom edge picked up a few sky Cells from the multiple-of-10 fix-up. Front row is four sky Shooters and the sun (useful at once).

### level_032  Castle

- File: `Assets/Resources/Levels/level_032.json`, preview `level_032.png`
- Intended tier: Very Hard
- Idea: Castle with two towers and a keep; Keys sit in the two tower windows and open two Locks in rows 1-3. Four Tubes (one of three), a linked pair in the front row and three hidden Shooters. The stone grey (170) is the bulk and is behind the sky, so Slots fill fast if the player launches grey too early.
- Size 21x21; colours 7: sky #4FC3F7, stone grey #9E9E9E, roof red #E53935, flag yellow #FDD835, gate brown #8D6E63, window orange #FB8C00, grass green #43A047
- Queue 5 columns, 21 Shooters; Hit Demand 430
- Features: 4 Shooter Tube(s) (sizes 2, 2, 2, 3); 3 hidden Shooter(s); 1 linked pair(s); 2 Lock(s); 2 key
- Validator: 0 errors
- GreedyExposed: Won, HitDemandMatches True, total 1794 ticks (29.9 s), finale at 1677, max Slots 5, min free Trays 0, ticks at 0 Trays 1648, ticks Slots full 1, stall checks 0, parks 17
- Patient: Won, HitDemandMatches True, total 1751 ticks (29.2 s), finale at 1619, max Slots 5, min free Trays 0, ticks at 0 Trays 1538, ticks Slots full 1, stall checks 0, parks 15
- FrontFirst (info): Won, HitDemandMatches True, total 2656 ticks (44.3 s), finale at 2431, max Slots 2, min free Trays 0, ticks at 0 Trays 2180, ticks Slots full 0, stall checks 0, parks 28
- Random 1-20: 6/20 = 30%
- Random losses: seed 2 SlotOverflow, seed 3 SlotOverflow, seed 4 SlotOverflow, seed 5 SlotOverflow, seed 7 SlotOverflow, seed 9 SlotOverflow, seed 10 SlotOverflow, seed 12 SlotOverflow, seed 14 SlotOverflow, seed 15 SlotOverflow, seed 16 SlotOverflow, seed 17 SlotOverflow, seed 18 SlotOverflow, seed 20 SlotOverflow
- Static metrics per Colour:
  - sky: demand 110, cubes 110, Shooters 5, exposed 42, depth 0 (max 3), trapped 0 (depth 1)
  - stone grey: demand 170, cubes 170, Shooters 7, exposed 0, depth 1 (max 3), trapped 30 (depth 1)
  - roof red: demand 40, cubes 40, Shooters 2, exposed 0, depth 1 (max 4), trapped 10 (depth 1)
  - flag yellow: demand 10, cubes 10, Shooters 1, exposed 7, depth 0 (max 0), trapped 0 (depth 0)
  - gate brown: demand 40, cubes 40, Shooters 2, exposed 5, depth 0 (max 3), trapped 0 (depth 1)
  - window orange: demand 10, cubes 10, Shooters 1, exposed 0, depth 3 (max 8), trapped 10 (depth 3)
  - grass green: demand 50, cubes 50, Shooters 3, exposed 23, depth 0 (max 0), trapped 0 (depth 0)
- Design rounds: 3 rounds (first queue order had inner colours first: 5% and GreedyExposed lost on most seeds; reordered outer-first, then picked the seed at 30%).
- Look at when playing: Random losses are all Out of space; check that the loss feels fair and not like Tray starvation. Roof edges and grass row have fix-up Cells.

### level_033  Snowman

- File: `Assets/Resources/Levels/level_033.json`, preview `level_033.png`
- Intended tier: Normal
- Idea: Ice Block intro. A snowman on snow; one Ice Block of 30 over the snowy ground in the bottom-left corner, which breaks once the first 30 Cubes anywhere are destroyed. Buttons and eyes are 2-hit Hard Pixels, the carrot a 3-wide Hard Pixel of 10.
- Size 20x20; colours 6: teal sky #26A69A, snow blue #90CAF9, hat purple #8E24AA, scarf red #E53935, carrot orange #FB8C00, button yellow #FDD835
- Queue 5 columns, 21 Shooters; Hit Demand 410
- Features: 1 Shooter Tube(s) (sizes 2); 1 hidden Shooter(s); 1 linked pair(s); 1 ice (30); 6 hardPixel (2, 2, 2, 2, 2, 10)
- Validator: 0 errors
- GreedyExposed: Won, HitDemandMatches True, total 1534 ticks (25.6 s), finale at 1421, max Slots 3, min free Trays 0, ticks at 0 Trays 1388, ticks Slots full 0, stall checks 0, parks 11
- Patient: Won, HitDemandMatches True, total 1534 ticks (25.6 s), finale at 1421, max Slots 3, min free Trays 0, ticks at 0 Trays 1388, ticks Slots full 0, stall checks 0, parks 11
- FrontFirst (info): Won, HitDemandMatches True, total 2014 ticks (33.6 s), finale at 1784, max Slots 2, min free Trays 0, ticks at 0 Trays 1561, ticks Slots full 0, stall checks 0, parks 16
- Random 1-20: 20/20 = 100%
- Static metrics per Colour:
  - teal sky: demand 200, cubes 200, Shooters 9, exposed 44, depth 0 (max 1), trapped 0 (depth 1)
  - snow blue: demand 140, cubes 140, Shooters 7, exposed 16, depth 0 (max 5), trapped 0 (depth 1)
  - hat purple: demand 30, cubes 30, Shooters 2, exposed 6, depth 0 (max 2), trapped 0 (depth 1)
  - scarf red: demand 20, cubes 20, Shooters 1, exposed 0, depth 6 (max 6), trapped 20 (depth 6)
  - carrot orange: demand 10, cubes 0, Shooters 1, exposed 0, depth 7 (max 7), trapped 10 (depth 7)
  - button yellow: demand 10, cubes 0, Shooters 1, exposed 0, depth 3 (max 6), trapped 0 (depth 3)
- Design rounds: 1 round.
- Look at when playing: Random win rate is 100%: the easiest level of the range, fitting an intro. The hat merges into the head row slightly; the owner may want a darker brim colour.

### level_034  Mountain Lake

- File: `Assets/Resources/Levels/level_034.json`, preview `level_034.png`
- Intended tier: Hard
- Idea: Mountain Lake: two peaks with snow caps, pines on the meadow, and a frozen lake with two Ice Blocks (60 and 90). The lake is mostly hidden at the start, so lake Shooters in the front row come back with Ammo unless the sky and meadow are worked first.
- Size 21x21; colours 7: sky #4FC3F7, mountain purple #7E57C2, snow cap #B39DDB, pine green #2E9E48, lake blue #1E63D6, sun yellow #FDD835, meadow lime #C0CA33
- Queue 5 columns, 23 Shooters; Hit Demand 440
- Features: 2 Shooter Tube(s) (sizes 2, 2); 3 hidden Shooter(s); 2 linked pair(s); 2 ice (60, 90)
- Validator: 0 errors
- GreedyExposed: Won, HitDemandMatches True, total 1909 ticks (31.8 s), finale at 1857, max Slots 5, min free Trays 0, ticks at 0 Trays 1839, ticks Slots full 3, stall checks 0, parks 17
- Patient: Won, HitDemandMatches True, total 1909 ticks (31.8 s), finale at 1857, max Slots 5, min free Trays 0, ticks at 0 Trays 1839, ticks Slots full 3, stall checks 0, parks 17
- FrontFirst (info): Timeout, HitDemandMatches True, total 36000 ticks (600.0 s), finale at -, max Slots 1, min free Trays 0, ticks at 0 Trays 35449, ticks Slots full 0, stall checks 99, parks 542
- Random 1-20: 9/20 = 45%
- Random losses: seed 2 SlotOverflow, seed 4 SlotOverflow, seed 7 SlotOverflow, seed 8 SlotOverflow, seed 10 SlotOverflow, seed 11 SlotOverflow, seed 12 SlotOverflow, seed 15 SlotOverflow, seed 17 SlotOverflow, seed 18 SlotOverflow, seed 20 SlotOverflow
- Static metrics per Colour:
  - sky: demand 140, cubes 140, Shooters 8, exposed 41, depth 0 (max 1), trapped 0 (depth 1)
  - mountain purple: demand 80, cubes 80, Shooters 4, exposed 1, depth 0 (max 6), trapped 29 (depth 1)
  - snow cap: demand 10, cubes 10, Shooters 1, exposed 0, depth 3 (max 6), trapped 10 (depth 3)
  - pine green: demand 20, cubes 20, Shooters 2, exposed 2, depth 0 (max 4), trapped 3 (depth 1)
  - lake blue: demand 130, cubes 130, Shooters 4, exposed 22, depth 0 (max 4), trapped 0 (depth 1)
  - sun yellow: demand 10, cubes 10, Shooters 1, exposed 0, depth 1 (max 2), trapped 10 (depth 1)
  - meadow lime: demand 50, cubes 50, Shooters 3, exposed 13, depth 0 (max 4), trapped 0 (depth 2)
- Design rounds: 2 rounds (fix-up chain for meadow and pines; sun moved to the right so it does not touch a peak).
- Look at when playing: FrontFirst times out (info only). The pines are thin single-column lines; consider widening them in the editor.

### level_035  Cactus Pot

- File: `Assets/Resources/Levels/level_035.json`, preview `level_035.png`
- Intended tier: Normal
- Idea: Plank and Hammer intro. A cactus in a terracotta pot; the Plank (3) covers the middle of the pot and three Hammers sit in rows 1-3 of three columns, so they fly as soon as the player works those columns.
- Size 20x20; colours 6: lilac wall #B39DDB, cactus green #43A047, flower pink #F06292, pot terracotta #E65100, rim yellow #FDD835, soil brown #8D6E63
- Queue 5 columns, 20 Shooters; Hit Demand 400
- Features: 1 Shooter Tube(s) (sizes 2); 1 hidden Shooter(s); 1 linked pair(s); 3 Hammer(s); 1 plank (3)
- Validator: 0 errors
- GreedyExposed: Won, HitDemandMatches True, total 2566 ticks (42.8 s), finale at 2464, max Slots 4, min free Trays 0, ticks at 0 Trays 2370, ticks Slots full 0, stall checks 0, parks 28
- Patient: Won, HitDemandMatches True, total 1489 ticks (24.8 s), finale at 1427, max Slots 3, min free Trays 0, ticks at 0 Trays 1343, ticks Slots full 0, stall checks 0, parks 12
- FrontFirst (info): Won, HitDemandMatches True, total 4588 ticks (76.5 s), finale at 4403, max Slots 2, min free Trays 0, ticks at 0 Trays 2665, ticks Slots full 0, stall checks 0, parks 54
- Random 1-20: 17/20 = 85%
- Random losses: seed 14 SlotOverflow, seed 16 SlotOverflow, seed 17 SlotOverflow
- Static metrics per Colour:
  - lilac wall: demand 240, cubes 240, Shooters 11, exposed 67, depth 0 (max 1), trapped 0 (depth 1)
  - cactus green: demand 80, cubes 80, Shooters 4, exposed 0, depth 2 (max 5), trapped 30 (depth 2)
  - flower pink: demand 10, cubes 10, Shooters 1, exposed 2, depth 0 (max 3), trapped 6 (depth 2)
  - pot terracotta: demand 40, cubes 40, Shooters 2, exposed 7, depth 0 (max 5), trapped 7 (depth 1)
  - rim yellow: demand 20, cubes 20, Shooters 1, exposed 0, depth 5 (max 5), trapped 20 (depth 5)
  - soil brown: demand 10, cubes 10, Shooters 1, exposed 0, depth 5 (max 5), trapped 10 (depth 5)
- Design rounds: 2 rounds (rim made exactly 20 Cells so the fix-up does not chew it).
- Look at when playing: Background lilac is 240 of 400: a calm intro, maybe a little long.

### level_036  Lighthouse

- File: `Assets/Resources/Levels/level_036.json`, preview `level_036.png`
- Intended tier: Very Hard
- Idea: Lighthouse with light beams, red tower with yellow bands and rocks in the sea. The Plank (5) covers the tower foot and rocks; the five Hammers are spread over rows 1-5, so opening the foot needs most columns advanced. The tower red is a single 30 Shooter in the front row, linked vertically with a sky Shooter: launching it early wastes a Slot for most of the level (remainder trap).
- Size 21x21; colours 7: sky #4FC3F7, tower red #E53935, stripe yellow #FDD835, lamp orange #FB8C00, roof purple #7E57C2, rock grey #9E9E9E, sea blue #1E63D6
- Queue 5 columns, 21 Shooters; Hit Demand 440
- Features: 2 Shooter Tube(s) (sizes 2, 3); 3 hidden Shooter(s); 2 linked pair(s); 5 Hammer(s); 1 plank (5)
- Validator: 0 errors
- GreedyExposed: Won, HitDemandMatches True, total 2944 ticks (49.1 s), finale at 2821, max Slots 4, min free Trays 0, ticks at 0 Trays 2712, ticks Slots full 0, stall checks 0, parks 32
- Patient: Won, HitDemandMatches True, total 2944 ticks (49.1 s), finale at 2821, max Slots 4, min free Trays 0, ticks at 0 Trays 2712, ticks Slots full 0, stall checks 0, parks 32
- FrontFirst (info): Won, HitDemandMatches True, total 3488 ticks (58.1 s), finale at 3211, max Slots 2, min free Trays 0, ticks at 0 Trays 3279, ticks Slots full 0, stall checks 0, parks 36
- Random 1-20: 7/20 = 35%
- Random losses: seed 2 SlotOverflow, seed 3 SlotOverflow, seed 8 SlotOverflow, seed 11 SlotOverflow, seed 12 SlotOverflow, seed 13 SlotOverflow, seed 14 SlotOverflow, seed 15 SlotOverflow, seed 16 SlotOverflow, seed 17 SlotOverflow, seed 18 SlotOverflow, seed 19 SlotOverflow, seed 20 SlotOverflow
- Static metrics per Colour:
  - sky: demand 220, cubes 220, Shooters 9, exposed 43, depth 0 (max 4), trapped 0 (depth 1)
  - tower red: demand 30, cubes 30, Shooters 1, exposed 0, depth 5 (max 8), trapped 30 (depth 5)
  - stripe yellow: demand 60, cubes 60, Shooters 4, exposed 6, depth 0 (max 7), trapped 0 (depth 2)
  - lamp orange: demand 10, cubes 10, Shooters 1, exposed 0, depth 4 (max 5), trapped 10 (depth 4)
  - roof purple: demand 20, cubes 20, Shooters 2, exposed 0, depth 1 (max 7), trapped 10 (depth 1)
  - rock grey: demand 60, cubes 60, Shooters 2, exposed 16, depth 0 (max 3), trapped 0 (depth 1)
  - sea blue: demand 40, cubes 40, Shooters 2, exposed 14, depth 0 (max 1), trapped 0 (depth 1)
- Design rounds: 2 rounds (first order gave 45%; inner colours moved forward, seed at 35%).
- Look at when playing: Sea strip on the right has a few fix-up Cells. Two Tubes and two links on top of the Plank; check the queue does not read as cluttered.

### level_037  Rainbow Cloud

- File: `Assets/Resources/Levels/level_037.json`, preview `level_037.png`
- Intended tier: Normal
- Idea: Pipe colour chain intro. A rainbow arching over two clouds; one Pipe in the top-left corner with stages red 10, orange 10, yellow 10 (it changes colour in rainbow order). Red is open from the start, so the first stage is visible at once.
- Size 21x21; colours 7: red #E53935, orange #FB8C00, yellow #FDD835, green #43A047, blue #1E88E5, purple #9C27B0, cloud silver #B0BEC5
- Queue 5 columns, 21 Shooters; Hit Demand 360
- Features: 1 Shooter Tube(s) (sizes 2); 1 hidden Shooter(s); 1 linked pair(s); 1 pipe (red 10 -> orange 10 -> yellow 10)
- Validator: 0 errors
- GreedyExposed: Won, HitDemandMatches True, total 1510 ticks (25.2 s), finale at 1312, max Slots 4, min free Trays 0, ticks at 0 Trays 1325, ticks Slots full 0, stall checks 0, parks 11
- Patient: Won, HitDemandMatches True, total 1513 ticks (25.2 s), finale at 1453, max Slots 4, min free Trays 0, ticks at 0 Trays 1360, ticks Slots full 0, stall checks 0, parks 12
- FrontFirst (info): Won, HitDemandMatches True, total 2691 ticks (44.9 s), finale at 2514, max Slots 2, min free Trays 0, ticks at 0 Trays 2300, ticks Slots full 0, stall checks 0, parks 28
- Random 1-20: 16/20 = 80%
- Random losses: seed 5 SlotOverflow, seed 6 SlotOverflow, seed 7 SlotOverflow, seed 10 SlotOverflow
- Static metrics per Colour:
  - red: demand 70, cubes 60, Shooters 4, exposed 32, depth 0 (max 0), trapped 0 (depth 0)
  - orange: demand 60, cubes 50, Shooters 4, exposed 0, depth 1 (max 3), trapped 20 (depth 1)
  - yellow: demand 40, cubes 30, Shooters 3, exposed 0, depth 3 (max 5), trapped 10 (depth 3)
  - green: demand 20, cubes 20, Shooters 2, exposed 0, depth 5 (max 7), trapped 10 (depth 5)
  - blue: demand 10, cubes 10, Shooters 1, exposed 0, depth 5 (max 7), trapped 10 (depth 5)
  - purple: demand 10, cubes 10, Shooters 1, exposed 0, depth 2 (max 4), trapped 10 (depth 2)
  - cloud silver: demand 150, cubes 150, Shooters 6, exposed 28, depth 0 (max 0), trapped 0 (depth 0)
- Design rounds: 2 rounds (first rainbow sat in the lower half and left the top empty; redrawn as a tall arch).
- Look at when playing: Random win rate 80%, but some seeds of the same recipe dropped to 10-45%; the chain is less forgiving than it looks when orange or yellow is cleared before its stage comes up.

### level_038  Butterfly

- File: `Assets/Resources/Levels/level_038.json`, preview `level_038.png`
- Intended tier: Normal
- Idea: Butterfly, mixed: the body is a Snake (21 Cells) from an antenna down the body, the wing spots are Surprise Pixels (30), an Ice Block of 30 sits in the grass corner, two Tubes, a link and two hidden Shooters.
- Size 22x22; colours 7: leaf lime #9CCC65, wing orange #FB8C00, wing yellow #FDD835, spot pink #F06292, spot blue #1E88E5, body brown #8D6E63, edge purple #8E24AA
- Queue 5 columns, 24 Shooters; Hit Demand 480
- Features: 2 Shooter Tube(s) (sizes 3, 2); 2 hidden Shooter(s); 1 linked pair(s); 1 snake (length 21); 1 ice (30); 30 Surprise Pixels
- Validator: 0 errors
- GreedyExposed: Won, HitDemandMatches True, total 1795 ticks (29.9 s), finale at 1614, max Slots 4, min free Trays 0, ticks at 0 Trays 1658, ticks Slots full 0, stall checks 0, parks 12
- Patient: Won, HitDemandMatches True, total 1795 ticks (29.9 s), finale at 1614, max Slots 4, min free Trays 0, ticks at 0 Trays 1658, ticks Slots full 0, stall checks 0, parks 12
- FrontFirst (info): Timeout, HitDemandMatches True, total 36000 ticks (600.0 s), finale at -, max Slots 1, min free Trays 0, ticks at 0 Trays 35448, ticks Slots full 0, stall checks 93, parks 542
- Random 1-20: 15/20 = 75%
- Random losses: seed 4 SlotOverflow, seed 5 SlotOverflow, seed 6 SlotOverflow, seed 10 SlotOverflow, seed 14 SlotOverflow
- Static metrics per Colour:
  - leaf lime: demand 160, cubes 160, Shooters 8, exposed 79, depth 0 (max 7), trapped 0 (depth 1)
  - wing orange: demand 100, cubes 100, Shooters 5, exposed 0, depth 1 (max 5), trapped 20 (depth 1)
  - wing yellow: demand 60, cubes 60, Shooters 3, exposed 0, depth 3 (max 5), trapped 10 (depth 3)
  - spot pink: demand 10, cubes 10, Shooters 1, exposed 0, depth 5 (max 5), trapped 10 (depth 5)
  - spot blue: demand 20, cubes 20, Shooters 1, exposed 0, depth 3 (max 4), trapped 20 (depth 3)
  - body brown: demand 40, cubes 19, Shooters 2, exposed 1, depth 0 (max 2), trapped 8 (depth 1)
  - edge purple: demand 90, cubes 90, Shooters 4, exposed 4, depth 0 (max 8), trapped 6 (depth 1)
- Design rounds: 1 round (two seed batches).
- Look at when playing: 75% is near the bottom of the Normal band; seeds of this recipe ranged 20-75%. The Snake makes the purple outline the real gate. FrontFirst times out (info).

### level_039  Hot Air Balloon

- File: `Assets/Resources/Levels/level_039.json`, preview `level_039.png`
- Intended tier: Normal
- Idea: Hot Air Balloon, mixed: striped balloon, a 2-wide Hard Pixel flame (10), Walls as the basket ropes, a 6x2 Hard Pixel basket (20), a sky Pipe (20) on the left edge, a Key in the right cloud opening one Lock, two Tubes and a link.
- Size 22x22; colours 7: sky #4FC3F7, balloon red #E53935, balloon yellow #FDD835, balloon blue #1E63D6, basket brown #8D6E63, cloud silver #B0BEC5, flame orange #FB8C00
- Queue 5 columns, 25 Shooters; Hit Demand 500
- Features: 2 Shooter Tube(s) (sizes 3, 2); 2 hidden Shooter(s); 1 linked pair(s); 1 Lock(s); 2 wall; 2 hardPixel (20, 10); 1 key; 1 pipe (sky 20)
- Validator: 0 errors
- GreedyExposed: Won, HitDemandMatches True, total 2364 ticks (39.4 s), finale at 2054, max Slots 3, min free Trays 0, ticks at 0 Trays 1978, ticks Slots full 0, stall checks 0, parks 19
- Patient: Won, HitDemandMatches True, total 2364 ticks (39.4 s), finale at 2054, max Slots 3, min free Trays 0, ticks at 0 Trays 1978, ticks Slots full 0, stall checks 0, parks 19
- FrontFirst (info): Won, HitDemandMatches True, total 3422 ticks (57.0 s), finale at 3155, max Slots 2, min free Trays 0, ticks at 0 Trays 3066, ticks Slots full 0, stall checks 0, parks 36
- Random 1-20: 16/20 = 80%
- Random losses: seed 8 SlotOverflow, seed 17 SlotOverflow, seed 18 SlotOverflow, seed 20 SlotOverflow
- Static metrics per Colour:
  - sky: demand 270, cubes 250, Shooters 13, exposed 77, depth 0 (max 3), trapped 0 (depth 1)
  - balloon red: demand 70, cubes 70, Shooters 4, exposed 0, depth 1 (max 5), trapped 20 (depth 1)
  - balloon yellow: demand 70, cubes 70, Shooters 2, exposed 0, depth 3 (max 6), trapped 40 (depth 3)
  - balloon blue: demand 10, cubes 10, Shooters 1, exposed 0, depth 1 (max 2), trapped 10 (depth 1)
  - basket brown: demand 20, cubes 0, Shooters 2, exposed 0, depth 2 (max 2), trapped 10 (depth 2)
  - cloud silver: demand 50, cubes 50, Shooters 2, exposed 4, depth 0 (max 3), trapped 16 (depth 1)
  - flame orange: demand 10, cubes 0, Shooters 1, exposed 0, depth 6 (max 6), trapped 10 (depth 6)
- Design rounds: 1 round.
- Look at when playing: The Pipe is sky-coloured, which reads oddly; a cloud-silver Pipe would look better but would change the balance. The basket can only be hit from below and the sides (Walls).

### level_040  Palm Island

- File: `Assets/Resources/Levels/level_040.json`, preview `level_040.png`
- Intended tier: Very Hard
- Idea: Palm Island, mixed finale of the range, 8 colours: palm with fronds and Surprise coconuts, a sea Door (20) along the bottom, an Ice Block (70) over the lower-right sea and sand, a Pipe chain sea 10 -> sand 10 -> sea 10, two Keys (sky corner and right sea) for two Locks, three Tubes, two vertical links and four hidden Shooters.
- Size 22x22; colours 8: sky #4FC3F7, sea blue #1E63D6, sand yellow #FFD54F, trunk brown #8D6E63, leaf green #2E9E48, coconut orange #FB8C00, sun pink #F06292, grass lime #C0CA33
- Queue 5 columns, 27 Shooters; Hit Demand 510
- Features: 3 Shooter Tube(s) (sizes 3, 2, 3); 4 hidden Shooter(s); 2 linked pair(s); 2 Lock(s); 1 pipe (sea blue 10 -> sand yellow 10 -> sea blue 10); 1 ice (70); 2 key; 1 door (20); 4 Surprise Pixels
- Validator: 0 errors
- GreedyExposed: Won, HitDemandMatches True, total 3334 ticks (55.6 s), finale at 3254, max Slots 5, min free Trays 0, ticks at 0 Trays 2961, ticks Slots full 1, stall checks 0, parks 36
- Patient: Won, HitDemandMatches True, total 3334 ticks (55.6 s), finale at 3254, max Slots 5, min free Trays 0, ticks at 0 Trays 2961, ticks Slots full 1, stall checks 0, parks 36
- FrontFirst (info): Timeout, HitDemandMatches True, total 36000 ticks (600.0 s), finale at -, max Slots 1, min free Trays 0, ticks at 0 Trays 35451, ticks Slots full 0, stall checks 107, parks 543
- Random 1-20: 6/20 = 30%
- Random losses: seed 2 Stall, seed 3 SlotOverflow, seed 7 SlotOverflow, seed 8 SlotOverflow, seed 9 Stall, seed 10 SlotOverflow, seed 11 SlotOverflow, seed 13 SlotOverflow, seed 14 SlotOverflow, seed 15 SlotOverflow, seed 16 SlotOverflow, seed 17 SlotOverflow, seed 19 SlotOverflow, seed 20 SlotOverflow
- Static metrics per Colour:
  - sky: demand 210, cubes 210, Shooters 11, exposed 50, depth 0 (max 3), trapped 0 (depth 1)
  - sea blue: demand 100, cubes 60, Shooters 5, exposed 20, depth 0 (max 3), trapped 0 (depth 1)
  - sand yellow: demand 60, cubes 50, Shooters 2, exposed 0, depth 1 (max 3), trapped 20 (depth 1)
  - trunk brown: demand 20, cubes 20, Shooters 1, exposed 0, depth 6 (max 9), trapped 20 (depth 6)
  - leaf green: demand 70, cubes 70, Shooters 4, exposed 1, depth 0 (max 5), trapped 18 (depth 1)
  - coconut orange: demand 10, cubes 10, Shooters 1, exposed 0, depth 5 (max 7), trapped 10 (depth 5)
  - sun pink: demand 20, cubes 20, Shooters 1, exposed 0, depth 1 (max 1), trapped 20 (depth 1)
  - grass lime: demand 20, cubes 20, Shooters 2, exposed 0, depth 4 (max 5), trapped 10 (depth 4)
- Design rounds: 1 round (twelve seeds).
- Look at when playing: Random losses are Out of space; the trunk (depth 6) and coconuts (depth 5) are the deep colours. FrontFirst times out (info). The sky next to the top-left Key was trimmed by the fix-up.

## Bands, misses and compromises

Random-policy win rate against the band (Normal 70%+, Hard 30-70%, Very Hard 10-40%):

- level_031 Normal: 85%
- level_032 Very Hard: 30%
- level_033 Normal: 100%
- level_034 Hard: 45%
- level_035 Normal: 85%
- level_036 Very Hard: 35%
- level_037 Normal: 80%
- level_038 Normal: 75%
- level_039 Normal: 80%
- level_040 Very Hard: 30%

No level missed its band. Compromises:
- Pictures carry a few recoloured edge Cells from the multiple-of-10 fix-up (all levels; most
  visible on 32, 34, 36 and 40).
- Several levels sit near a band edge: 32 and 40 at 30% (Very Hard), 38 at 75% (Normal), 33 at
  100% (Normal intro).
- Tubes appear on every level from 31 on (unlocked at 31); hidden Shooters, links, Locks, Hard
  Pixels, Walls, a Door, a Snake, Surprise Pixels and single Pipes are the earlier features used
  in 32 and 38-40.
- Tier is recorded here only (no tier field yet): Hard 34; Very Hard 32, 36, 40; the rest Normal.

