# Lookahead revision of level_026 to level_040

Branch claude/admiring-cori-rjfjee, on top of the LookaheadPolicy and
difficulty measure commit (Claude outputs/solver-difficulty/). This pass
uses the task's rules instead of the D58 Random bands.

## Summary

- All 15 levels are now in their band. 10 level files were edited in
  place (026, 027, 028, 029, 030, 032, 034, 036, 039, 040). Five were
  already in band and left untouched (031, 033, 035, 037, 038).
- On every level: the validator reports no errors, and clean Lookahead
  wins without using up its tick budget.
- GreedyExposed loses on 027, 032, 034 and 036. Patient loses on 027,
  034 and 036. The task allows this. FrontFirst was not run.
- The main lever was the Slot count: 4 Slots on 026, 027, 029, 030, 032,
  034 and 036; 3 Slots on 028. Queue changes were made on 028, 032, 034
  and 039.
- Pictures cleaned: 032, 034, 036 and 040, all with Colour totals that
  are multiples of 10. 028 has a new Wall layout. 039's Pipe is no
  longer sky-coloured.

## Rules applied

- Measure: the mistake-loss rate. This is the share of 50 Lookahead runs
  that are not won, where each run sends 30% of decisions to a random
  other option (seeds 1-50, default SimConfig, 36,000-tick budget).
- Bands: Normal 5-20%; Hard 20-40%; Very Hard 40-65%; intro levels 031,
  033, 035 and 037 at most 20%. Tiers: Hard 027, 030, 034; Very Hard
  028, 032, 036, 040; the rest Normal.
- Playable: LookaheadPolicy wins and the validator reports no errors.
- Random: RandomPolicy(seed, 50%) over seeds 1-50, recorded only.

## Harness

- A scratch .NET 8 console project outside the repository. It compiles
  Assets/Scripts/Core, Simulation and Solver, plus LevelDto.cs,
  LevelMapper.cs and LevelJson.cs from Serialization. LevelJson.cs is
  compiled unchanged against a small UnityEngine shim:
  - JsonUtility.ToJson reproduces the pretty print by reflection over
    public fields (4-space indent, `[]` for empty arrays).
  - FromJson uses System.Text.Json with fields included.
- Round trip, run before any edit: all 55 files in
  Assets/Resources/Levels were read, mapped to LevelData, mapped back
  and written with LevelJson.Write. All 55 came out byte-identical
  (level_001 exactly, the others plus their final newline). The same
  check was run again after all edits: still 55 of 55.
- Level files were written only through that writer, from candidates
  built by a Python script outside the repository. No .meta files were
  touched.
- The harness reproduced the solver report's numbers for the unchanged
  level_040 (56% mistake loss, Random 9/50) before any edit.

## Levels

Old numbers are from Claude outputs/solver-difficulty/REPORT.md, at 5
Slots. Run notation: t = ticks, p = parks, s = peak Slots used.

### level_026 Guitar (Normal)
- Mistake loss 0% -> 10%. Slots 5 -> 4. Random 90% -> 56%.
- Pattern: layer peeling. The orange body sits behind the cyan
  background, and the brown sound hole sits inside the orange.
- What changed: slotCount 4 only.
- Lookahead Won t1252 p7 s3. GreedyExposed Won t1444 p11 s3. Patient Won t1444 p11 s3.

### level_027 Burger (Hard)
- Mistake loss 2% -> 24%. Slots 5 -> 4. Random 58% -> 42%.
- Pattern: lock gating. The Keys sit in the patty and in the bottom bun,
  and they open the yellow Y30 and the orange O40. The remainder trap is
  the G40 in front.
- What changed: slotCount 4 only.
- Lookahead Won t1537 p12 s4. GreedyExposed Lost(SlotOverflow) t568. Patient Lost(SlotOverflow) t568.

### level_028 Camera (Very Hard, Wall intro)
- Mistake loss 20% -> 54%. Slots 5 -> 3. Random 26% -> 8%.
- Pattern: Wall restriction, link blocking, lock gating and a remainder
  trap.
  - Wall: a new 10-Cell Wall plate across row 2 (x5-14). It hides the
    camera body, the shutter and the flash from the top edge, so they
    must be opened from the sides. The two side Walls in the lens rows
    stay.
  - Link blocking: L30 (column 3, front) is linked diagonally to R20
    (column 4, row 1), so column 3 is frozen until column 4 advances.
  - Lock gating: the Keys in the lens open the locked V20 and Y10.
  - Remainder trap: R50 sits in front while the red body is fully
    behind the lime border.
- What changed:
  - The Wall plate (lime 140 -> 130).
  - A new Queue with sizes 10-50 instead of 10s and 20s: 21 Shooters,
    two hidden.
  - slotCount 3.
- Rounds: 3 (4 Slots with larger Shooters measured 6%; 3 Slots measured
  38%; adding smaller Shooters gave 54%).
- Lookahead Won t1991 p18 s3. GreedyExposed Won t2106 p21 s3. Patient Won t2106 p21 s3.

### level_029 Rocket (Normal)
- Mistake loss 2% -> 10%. Slots 5 -> 4. Random 82% -> 54%.
- Pattern: layer peeling. The cyan window is inside the yellow frame,
  which is inside the blue body. The Surprise Pixels sit around the
  window.
- What changed: slotCount 4 only.
- Lookahead Won t1447 p14 s2. GreedyExposed Won t1766 p19 s3. Patient Won t1766 p19 s3.

### level_030 Sushi Roll (Hard)
- Mistake loss 20% -> 38%. Slots 5 -> 4. Random 40% -> 12%.
- Pattern: link blocking. B20 and P10 are linked in row 1 of columns
  0-1, so both fronts must go first. Layer peeling: nori, then rice,
  then filling.
- What changed: slotCount 4 only.
- Lookahead Won t2849 p21 s4. GreedyExposed Won t2869 p30 s4. Patient Won t2852 p27 s3.

### level_031 Sailboat (Normal, Tube intro): unchanged
- Mistake loss 2% (within the 20% intro limit). Slots 5. Random 92%.
- Lookahead Won t1387 p9 s4. GreedyExposed Won t1419 p8 s4. Patient Won t1419 p8 s4.

### level_032 Castle (Very Hard)
- Mistake loss 10% -> 46%. Slots 5 -> 4. Random 32% -> 12%.
- Pattern: link blocking behind a lock, plus a remainder trap.
  - The locked G30 now leads column 3, and its old linked G20 is behind
    it.
  - Column 2 gets a G20 in front, so the S20-G20 link waits in row 1 of
    two columns.
  - The Keys in the tower windows open the G30 and the Y10.
  - Stone Shooters fill the front row while the stone sits behind the
    sky.
- Picture cleaned:
  - Symmetric roofs (1/3/5 spires, the middle one narrowing to 3).
  - Even battlements.
  - No sky Cells inside the walls, no stone Cells in the grass, no
    ragged right edge.
  - The middle flag hangs from a two-Cell pole.
  - The grass climbs the sides at rows 15-17.
- Totals: sky 110 -> 100, grass 50 -> 60. Queue: the front S10 of
  column 0 becomes E10.
- Rounds: 5. 3 Slots made clean Lookahead lose, so the level uses 4
  Slots plus the Queue changes.
- Lookahead Won t1849 p18 s4. GreedyExposed Lost(SlotOverflow) t1767. Patient Won t2109 p21 s4.

### level_033 Snowman (Normal, Ice intro): unchanged
- Mistake loss 0%. Slots 5. Random 100%.
- Lookahead Won t1366 p6 s1. GreedyExposed Won t1534 p11 s3. Patient Won t1534 p11 s3.

### level_034 Mountain Lake (Hard)
- Mistake loss 22% -> 30%. Slots 5 -> 4. Random 40% -> 12%.
- Pattern: remainder trap. The lake Shooter L40 now leads column 0, but
  most of the lake is under two Ice Blocks. Launched early, it comes
  back with Ammo and holds one of the four Slots.
- Picture cleaned:
  - A round sun (2/4/4).
  - Four even pines (apex, three-wide row, trunk) instead of 1-wide
    stripes at the edge.
  - No lime Cell inside the lake, and no lone mountain Cell at the edge.
  - A centred one-Cell rock island in the lake. A symmetric lake cannot
    hold 130 Cells, so the odd Cell is the island.
  - Totals unchanged.
- Rounds: 4. The cleaned board at 5 Slots measured 18%. 4 Slots alone
  measured 50%. 4 Slots with the lake Shooter in front measured 30%.
- Lookahead Won t1522 p10 s3. GreedyExposed Lost(SlotOverflow) t1934. Patient Lost(SlotOverflow) t1934.

### level_035 Cactus Pot (Normal, Plank intro): unchanged
- Mistake loss 2%. Slots 5. Random 90%.
- Lookahead Won t1195 p5 s2. GreedyExposed Won t2566 p28 s4. Patient Won t1489 p12 s3.

### level_036 Lighthouse (Very Hard)
- Mistake loss 34% -> 56%. Slots 5 -> 4. Random 40% -> 18%.
- Pattern: remainder trap. The tower red R30 leads column 0, linked
  vertically to S40, while the tower is behind the sky. Hammers spread
  over rows 1-5 keep the foot under the Plank closed until late.
- Picture cleaned:
  - The lamp room is symmetric: roof 3/5, lamp two rows of 5, gallery
    5/7.
  - The beams are symmetric and fan out from the lamp.
  - The tower is a straight 5-wide column of red and yellow bands.
  - The sea and rocks are symmetric.
- Totals unchanged. The first-row corner gap stays, because a
  21-wide board with even totals cannot be fully symmetric. The parity
  Cells are hidden instead: one red foundation Cell under the Plank,
  and one rock Cell beside the tower foot at x15.
- Lookahead Won t2338 p20 s4. GreedyExposed Lost(SlotOverflow) t2107. Patient Lost(SlotOverflow) t2107.

### level_037 Rainbow Cloud (Normal, Pipe chain intro): unchanged
- Mistake loss 2%. Slots 5. Random 70%.
- Lookahead Won t1323 p10 s4. GreedyExposed Won t1510 p11 s4. Patient Won t1513 p12 s4.

### level_038 Butterfly (Normal): unchanged
- Mistake loss 12%. Slots 5. Random 64%.
- Lookahead Won t1677 p11 s3. GreedyExposed Won t1795 p12 s4. Patient Won t1795 p12 s4.

### level_039 Hot Air Balloon (Normal)
- Mistake loss 10% -> 6%. Slots 5. Random 72% -> 52%.
- Pattern: refill pressure.
- What changed: the Pipe at the left edge (rows 9-11) was sky-coloured
  and so blended into the sky. It is now cloud silver (#B0BEC5) and
  refills the clouds, which reads clearly against the sky. Its 20 Hit
  Demand moved from sky to cloud: the S20 in column 0, row 1 becomes
  C20.
- 4 Slots measured 38%, too hard for Normal, so 5 Slots stay.
- Lookahead Won t1827 p10 s4. GreedyExposed Won t2190 p21 s5. Patient Won t2190 p21 s5.

### level_040 Palm Island (Very Hard): picture only
- Mistake loss 56% -> 46%. Slots 5. Random 18% -> 14%.
- Pattern: unchanged (lock gating, refill chain, Door and Ice).
- Picture cleaned:
  - No sky Cells in the sea line.
  - No grass Cells in the sand; the grass strip is now full width.
  - No sand Cell beside the Door.
  - The sea rises one row at both edges of the horizon.
  - Sky 210 -> 200, sea 60 -> 70.
- Queue: the S10 in column 4, row 2 becomes U10.
- The palm fronds were kept as drawn. They are diagonal lines, not
  strays.
- Lookahead Won t2258 p19 s5. GreedyExposed Won t3881 p41 s5. Patient Won t3881 p41 s5.

## Open points decided

- In-band levels 031, 033, 035, 037 and 038 were not edited. The task
  asks for changes only to reach the band or to clean pictures, and
  none of them was on the cleanup list.
- 030 was already at the lower edge (20%). 4 Slots moves it to 38%,
  near the top of the Hard band. I kept that over a 5-Slot Queue rework.
- Normal levels that 4 Slots put in band (026 and 029) got no Queue
  change. The pattern named for them is the one already in the level.
- Where symmetry and multiples of 10 conflict (034, 036), the odd Cell
  is placed where it reads as part of the picture (lake island) or is
  hidden (under the Plank).
- Trays stay at 5 everywhere. Slot count 3 or 4 keeps Slots <= Trays.
- Preview tiers come from the task's tier list. Levels show their
  Slot count in the title line.

## Owner check

1. Let Unity compile. No files were added under Assets, so no new .meta
   files are expected.
2. Loop Blast > Dev > Validate All Levels, then Solver Report All
   Levels.
3. Window > General > Test Runner > Edit Mode > Run All. Test count:
   not run (no Unity in the cloud); the suite is unchanged by this pass.
   LookaheadPolicyTests asserts a Lookahead win without budget
   exhaustion per campaign level. That holds in the harness for all 15
   levels here. On level_040 the clean run uses 432,026 simulated ticks,
   under the 3,000,000 cap. The level_040 slip-seed test (seeds 1 and 2
   give different inputs) was not run.
4. Play 028 (new Wall plate), 032 and 036 first: they changed the most.
