# Solver difficulty report: Lookahead policy on level_001 to level_040

Branch claude/admiring-cori-rjfjee. Draft spec of the policy and the
measure: SPEC-DRAFT.md next to this file.

## Summary

- The new Lookahead policy (a careful player: tries every legal tap and
  waiting on a replayed copy of the game, rolls each out four laps with
  GreedyExposed, takes the best score) wins all 40 campaign levels and
  all 15 dev levels, without boosters and well inside its tick budget.
- The new headline measure is the mistake loss rate: the share of 50
  Lookahead runs with 30% random slips (seeds 1-50) that are not won. It
  agrees with the owner's play-test: level_040, the only level the owner
  found hard, measures 56%; 30 of the 40 levels measure 0-2%.
- By the proposed bands (Normal 5-20%, Hard 20-40%, Very Hard 40-65%;
  levels 1-9 and intro levels at most 20%), 3 of the 12 Hard and Very
  Hard levels are about right (030, 034, 040); the other 9 are too easy
  for their tier, several far off. No level is too hard. 11 Normal
  levels sit just under 5% (too easy, mildly).
- The Random rates measured here are far above the D58 bands (Normal
  levels at 76-100%, Hard at 40-60%). The level files on this branch are
  the ones on main at commit 15e0f1e; either the D58 revision pass has
  not been merged yet or it missed its bands. Worth checking before
  tuning further.
- The strongest lever found: one Slot less. In an in-memory experiment
  (no level file changed) 4 Slots move 014, 021 and 036 into their band
  while GreedyExposed and Patient still win; see Suggestions.

## Harness (verification without Unity)

- Scratch .NET 8 console project outside the repository
  (/tmp/claude-0/-home-user-loop-blast/1c8b3ee1-09f6-51d7-9cf1-216aa38b2cd0/scratchpad/harness),
  compiling Assets/Scripts/Core, Simulation, Solver and, from
  Serialization, LevelDto.cs and LevelMapper.cs, plus a replacement for
  LevelJson: System.Text.Json reader, hand-written writer that applies
  LevelJson.Write's shape rules and JsonUtility's pretty print, and a
  UnityEngine shim (TextAsset, Resources.Load reading Assets/Resources)
  so the test helpers compile. NUnit 3.14 with NUnitLite as the runner.
- Round trip: all 55 files in Assets/Resources/Levels read, mapped to
  LevelData, mapped back and written; every file byte-identical
  (level_001.json exactly; the 54 others exactly plus their final
  newline, which the writer, like JsonUtility, does not emit).
- Tests: the existing solver test classes that build without Unity
  (PolicyTests, PlayRunnerTests, StaticMetricsTests, PressureReportTests,
  LevelSolverTests, with SimTestHelpers and LevelBuilder) plus the new
  LookaheadPolicyTests and DifficultyMeasureTests: 230 tests, 230 passed
  (172 existing, 58 new, 40 of them one case per campaign level), in
  about 13 s.
- Not run: the Unity Edit Mode suite. The owner should run it (steps at
  the end).

## Method

Per level: LevelSolver.Validate; FrontFirst, GreedyExposed and
Patient(2,1) once; Random(seed, 50%) for seeds 1-50; Lookahead with the
default settings (horizon 4 laps); DifficultyMeasure with 50 slip runs.
Default SimConfig, tick budget LevelSolver.DefaultMaxTicks (36,000).

Run notation: outcome, then t = ticks (Step calls), p = parks, s = peak
Slots used.

Difficulty numbers:
- mistake loss: slip runs not won, of 50, as a percent. The verdict
  uses only this number.
- critical decisions: decisions on the clean Lookahead line where at
  least two options exist and at most half survive the four-lap
  rollout.
- losing options: mean share of options per decision whose rollout
  loses within four laps.
- winning first moves: options at the first decision that still win
  when Lookahead plays on.
- Greedy takes N% of Lookahead's time: GreedyExposed ticks over clean
  Lookahead ticks; how much careful play pays.

Why mistake loss is the measure (more in SPEC-DRAFT.md): it rewards
decisions over length, it models a careful player who still errs
instead of a random tapper, and it is deterministic and cheap. The
other candidates the task named were measured and do not separate the
levels: only 3 of 55 levels have any critical decision; every level has
every first move winning; the Greedy gap measures how much skill pays,
not whether a mistake is punished.

Tiers (D57, Module 26, confirmed by the draft reports): Hard 10, 14, 18,
21, 24, 27, 30, 34; Very Hard 28, 32, 36, 40; the rest Normal. Intro
levels (first appearance, D57): 4 Add Tray, 5 Surprise Shooter, 6 Hand,
7 Linked Shooter, 8 Shuffle, 10 Hard Pixel, 11 Super Shooter, 13 Key and
Lock, 16 Door, 19 Pixel Pipe, 22 Surprise Pixel, 25 Snake, 28 Wall, 31
Shooter Tube, 33 Ice Block, 35 Plank and Hammer, 37 Pipe colour chains.
An intro level keeps its tier's band when it is Hard or Very Hard (010,
028).

Proposed bands, mistake loss at 30% slips: levels 1-9 and Normal intro
levels 0-20%; Normal 5-20%; Hard 20-40%; Very Hard 40-65%. Below is too
easy for its tier, above too hard. Anchored on the owner's report (D58):
040 felt hard and measures 56%; everything else was cleared first try.

## Difficulty curve (campaign, sorted by mistake loss, then losing options)

1. 0% (losing options 0%) level_001 First Picture, Normal: about right; Random 100%
2. 0% (losing options 0%) level_002 Heart, Normal: about right; Random 100%
3. 0% (losing options 0%) level_003 Apple, Normal: about right; Random 100%
4. 0% (losing options 0%) level_004 Fish, Normal: about right; Random 100%
5. 0% (losing options 0%) level_005 Mushroom, Normal: about right; Random 100%
6. 0% (losing options 0%) level_006 Ice Cream, Normal: about right; Random 100%
7. 0% (losing options 0%) level_007 Flower, Normal: about right; Random 100%
8. 0% (losing options 0%) level_008 Cupcake, Normal: about right; Random 100%
9. 0% (losing options 0%) level_009 Umbrella, Normal: about right; Random 100%
10. 0% (losing options 0%) level_011 Cat Face, Normal: about right; Random 100%
11. 0% (losing options 0%) level_012 Bee, Normal: too easy for its tier; Random 94%
12. 0% (losing options 0%) level_013 Owl, Normal: about right; Random 100%
13. 0% (losing options 0%) level_016 Whale, Normal: about right; Random 98%
14. 0% (losing options 0%) level_019 Chick, Normal: about right; Random 98%
15. 0% (losing options 0%) level_022 Cherries, Normal: about right; Random 98%
16. 0% (losing options 0%) level_023 Watermelon, Normal: too easy for its tier; Random 94%
17. 0% (losing options 0%) level_025 Light Bulb, Normal: about right; Random 100%
18. 0% (losing options 0%) level_033 Snowman, Normal: about right; Random 100%
19. 0% (losing options 1%) level_026 Guitar, Normal: too easy for its tier; Random 90%
20. 2% (losing options 0%) level_015 Frog, Normal: too easy for its tier; Random 88%
21. 2% (losing options 0%) level_017 Turtle, Normal: too easy for its tier; Random 76%
22. 2% (losing options 0%) level_020 Panda, Normal: too easy for its tier; Random 86%
23. 2% (losing options 0%) level_027 Burger, Hard: too easy for its tier; Random 58%
24. 2% (losing options 0%) level_029 Rocket, Normal: too easy for its tier; Random 82%
25. 2% (losing options 0%) level_031 Sailboat, Normal: about right; Random 92%
26. 2% (losing options 0%) level_035 Cactus Pot, Normal: about right; Random 90%
27. 2% (losing options 0%) level_037 Rainbow Cloud, Normal: about right; Random 70%
28. 4% (losing options 4%) level_024 Coffee Mug, Hard: too easy for its tier; Random 52%
29. 6% (losing options 2%) level_014 Fox, Hard: too easy for its tier; Random 58%
30. 10% (losing options 0%) level_010 Kite, Hard: too easy for its tier; Random 52%
31. 10% (losing options 2%) level_032 Castle, Very Hard: too easy for its tier; Random 32%
32. 10% (losing options 2%) level_039 Hot Air Balloon, Normal: about right; Random 72%
33. 12% (losing options 0%) level_021 Pizza Slice, Hard: too easy for its tier; Random 60%
34. 12% (losing options 4%) level_038 Butterfly, Normal: about right; Random 64%
35. 16% (losing options 5%) level_018 Penguin, Hard: too easy for its tier; Random 60%
36. 20% (losing options 1%) level_030 Sushi Roll, Hard: about right; Random 40%
37. 20% (losing options 13%) level_028 Camera, Very Hard: too easy for its tier; Random 26%
38. 22% (losing options 0%) level_034 Mountain Lake, Hard: about right; Random 40%
39. 34% (losing options 6%) level_036 Lighthouse, Very Hard: too easy for its tier; Random 40%
40. 56% (losing options 9%) level_040 Palm Island, Very Hard: about right; Random 18%

Shape: flat at 0-2% for the first 27 places, then a short ramp; the
curve does not follow the level order. Hard 027 sits among the Normal
levels; Very Hard 032 is easier than Normal 038 and 039.

## Suggestions for the levels furthest off

Distance to the lower edge of the band, largest first: 032 (10% vs 40),
027 (2% vs 20), 028 (20% vs 40), 024 (4% vs 20), 014 (6% vs 20), 010
(10% vs 20), 021 (12% vs 20), 036 (34% vs 40), 018 (16% vs 20).

Experiment: the same levels with slotCount 4 and 3, changed in memory
only (Trays stay 5, so Slot count <= Tray count holds), 20 slip seeds:
- level_010: 4 Slots 15%, 3 Slots 45%; GreedyExposed loses, Patient times out at both.
- level_014: 4 Slots 35%, Greedy and Patient win; 3 Slots Lookahead loses.
- level_018: 4 Slots 35%, 3 Slots 90%; Greedy and Patient lose at both.
- level_021: 4 Slots 35%, 3 Slots 75%; Greedy and Patient win at both.
- level_024: 4 Slots 55%, Greedy loses, Patient wins; 3 Slots Lookahead loses.
- level_027: 4 Slots 20%, 3 Slots 55%; Greedy and Patient lose at both.
- level_028: 4 Slots 70%, Greedy and Patient win; 3 Slots Lookahead loses.
- level_032: 4 Slots 35%, 3 Slots 60%; Greedy and Patient lose at both.
- level_036: 4 Slots 60%, Greedy and Patient win; 3 Slots 90%, Greedy and Patient lose.

Concrete suggestions:
1. level_014 Fox, level_021 Pizza Slice (Hard), level_036 Lighthouse
   (Very Hard): set slotCount 4. Each lands in its band (35%, 35%, 60%)
   and keeps the D58 rule that GreedyExposed and Patient win. One edit
   per file, no picture or Queue change.
2. level_028 Camera (Very Hard, Wall intro): slotCount 4 gives 70%,
   just above the band; a Wall intro should not be the hardest level
   in the game. Either keep 5 Slots and harden the Queue, or retier 028
   as Hard (20% is in the Hard band) and let 029 or 032 carry the first
   Very Hard.
3. level_032 Castle (Very Hard, furthest off): 4 Slots gives 35% but
   GreedyExposed and Patient then lose, which D58 forbids. The Queue
   needs a decision trap instead: a remainder trap (a front Shooter
   whose Colour is mostly outside with 10-20 cubes deep inside, so it
   returns and holds a Slot) combined with link blocking in a second
   column, so that two of five front choices fill the Slots.
4. level_027 Burger and level_024 Coffee Mug (Hard): length without
   decisions (Random 52-58% but mistake loss 2-4%). With 4 Slots, 024
   reaches 55% but Greedy loses; 027 only 20% and Greedy loses. Rework
   the front rows so the first two launches are not all useful: put a
   blind high-Ammo Shooter in front of the exposed Colour in two
   columns (a misleading front row, D58), and lock one Colour's second
   Shooter behind a Key that only the deep Colour releases (lock gating).
5. level_010 Kite and level_018 Penguin (Hard): close to the band (10%
   and 16%). Fewer Slots breaks Greedy; prefer one more remainder trap
   (move 10 cubes of the front Colour behind another Colour) and re-measure.
6. Proposal on the rule itself: D58 requires GreedyExposed and Patient
   to win. With a careful player in the solver that requirement can be
   replaced by "clean Lookahead wins": several levels become properly
   hard exactly when Greedy stops winning (010, 018, 027, 032 at 4
   Slots), and Greedy losing a level a careful player wins is the point
   of a Hard level. This is the owner's call; see the proposed D59 in
   SPEC-DRAFT.md.
7. Normal levels at 0-2% (012, 015, 017, 020, 023, 026, 029): leave them
   for now; 5% is a soft floor and the campaign needs breathing levels
   between Hard ones. If the curve should rise, 029 and 020 are the
   natural candidates (just before 030 and 021).

## Per level

### level_001 First Picture (16x15, 2 colours, 2 columns) - Normal
- Validate: no errors. FrontFirst Won t416 p0 s0. GreedyExposed Won t417 p0 s0. Patient Won t417 p0 s0.
- Random seeds 1-50: 50/50 won (100%).
- Lookahead: Won t360 p0 s0; 7 decisions, 7,849 simulated ticks.
- Difficulty: mistake loss 0% (50/50 slip runs won); critical decisions 0; losing options 0%; winning first moves 3/3; Greedy takes 115% of Lookahead's time.
- Band 0-20%. Verdict: about right.

### level_002 Heart (13x12, 2 colours, 3 columns) - Normal
- Validate: no errors. FrontFirst Won t339 p0 s0. GreedyExposed Won t255 p0 s0. Patient Won t255 p0 s0.
- Random seeds 1-50: 50/50 won (100%).
- Lookahead: Won t249 p0 s0; 10 decisions, 9,682 simulated ticks.
- Difficulty: mistake loss 0% (50/50 slip runs won); critical decisions 0; losing options 0%; winning first moves 4/4; Greedy takes 102% of Lookahead's time.
- Band 0-20%. Verdict: about right.

### level_003 Apple (14x15, 3 colours, 3 columns) - Normal
- Validate: no errors. FrontFirst Won t562 p2 s1. GreedyExposed Won t647 p4 s3. Patient Won t647 p4 s3.
- Random seeds 1-50: 50/50 won (100%).
- Lookahead: Won t538 p1 s1; 16 decisions, 32,755 simulated ticks.
- Difficulty: mistake loss 0% (50/50 slip runs won); critical decisions 0; losing options 0%; winning first moves 4/4; Greedy takes 120% of Lookahead's time.
- Band 0-20%. Verdict: about right.

### level_004 Fish (16x14, 3 colours, 3 columns) - Normal - intro: Add Tray
- Validate: no errors. FrontFirst Won t516 p0 s0. GreedyExposed Won t504 p0 s0. Patient Won t504 p0 s0.
- Random seeds 1-50: 50/50 won (100%).
- Lookahead: Won t471 p0 s0; 17 decisions, 28,516 simulated ticks.
- Difficulty: mistake loss 0% (50/50 slip runs won); critical decisions 0; losing options 0%; winning first moves 4/4; Greedy takes 107% of Lookahead's time.
- Band 0-20%. Verdict: about right.

### level_005 Mushroom (14x14, 4 colours, 3 columns) - Normal - intro: Surprise Shooter
- Validate: no errors. FrontFirst Won t675 p2 s1. GreedyExposed Won t607 p1 s1. Patient Won t607 p1 s1.
- Random seeds 1-50: 50/50 won (100%).
- Lookahead: Won t535 p1 s1; 13 decisions, 26,426 simulated ticks.
- Difficulty: mistake loss 0% (50/50 slip runs won); critical decisions 0; losing options 0%; winning first moves 4/4; Greedy takes 113% of Lookahead's time.
- Band 0-20%. Verdict: about right.

### level_006 Ice Cream (14x16, 4 colours, 3 columns) - Normal - intro: Hand
- Validate: no errors. FrontFirst Won t670 p2 s1. GreedyExposed Won t658 p1 s1. Patient Won t658 p1 s1.
- Random seeds 1-50: 50/50 won (100%).
- Lookahead: Won t599 p0 s0; 13 decisions, 28,324 simulated ticks.
- Difficulty: mistake loss 0% (50/50 slip runs won); critical decisions 0; losing options 0%; winning first moves 4/4; Greedy takes 109% of Lookahead's time.
- Band 0-20%. Verdict: about right.

### level_007 Flower (14x14, 3 colours, 3 columns) - Normal - intro: Linked Shooter
- Validate: no errors. FrontFirst Won t613 p2 s2. GreedyExposed Won t613 p2 s2. Patient Won t613 p2 s2.
- Random seeds 1-50: 50/50 won (100%).
- Lookahead: Won t510 p2 s2; 9 decisions, 17,666 simulated ticks.
- Difficulty: mistake loss 0% (50/50 slip runs won); critical decisions 0; losing options 0%; winning first moves 4/4; Greedy takes 120% of Lookahead's time.
- Band 0-20%. Verdict: about right.

### level_008 Cupcake (14x15, 4 colours, 3 columns) - Normal - intro: Shuffle
- Validate: no errors. FrontFirst Won t686 p3 s1. GreedyExposed Won t659 p2 s2. Patient Won t659 p2 s2.
- Random seeds 1-50: 50/50 won (100%).
- Lookahead: Won t604 p2 s2; 14 decisions, 28,772 simulated ticks.
- Difficulty: mistake loss 0% (50/50 slip runs won); critical decisions 0; losing options 0%; winning first moves 4/4; Greedy takes 109% of Lookahead's time.
- Band 0-20%. Verdict: about right.

### level_009 Umbrella (16x15, 4 colours, 3 columns) - Normal
- Validate: no errors. FrontFirst Won t702 p2 s1. GreedyExposed Won t649 p2 s2. Patient Won t649 p2 s2.
- Random seeds 1-50: 50/50 won (100%).
- Lookahead: Won t633 p3 s2; 12 decisions, 22,639 simulated ticks.
- Difficulty: mistake loss 0% (50/50 slip runs won); critical decisions 0; losing options 0%; winning first moves 4/4; Greedy takes 102% of Lookahead's time.
- Band 0-20%. Verdict: about right.

### level_010 Kite (15x16, 4 colours, 3 columns) - Hard - intro: Hard Pixel
- Validate: no errors. FrontFirst Timeout t36000 p541 s1. GreedyExposed Won t1647 p17 s5. Patient Won t1817 p17 s5.
- Random seeds 1-50: 26/50 won (52%).
- Lookahead: Won t1132 p9 s4; 27 decisions, 157,560 simulated ticks.
- Difficulty: mistake loss 10% (45/50 slip runs won); critical decisions 0; losing options 0%; winning first moves 4/4; Greedy takes 145% of Lookahead's time.
- Band 20-40%. Verdict: too easy for its tier.

### level_011 Cat Face (16x16, 5 colours, 4 columns) - Normal - intro: Super Shooter
- Validate: no errors. FrontFirst Won t1316 p9 s1. GreedyExposed Won t1117 p5 s3. Patient Won t1117 p5 s3.
- Random seeds 1-50: 50/50 won (100%).
- Lookahead: Won t936 p3 s2; 20 decisions, 93,119 simulated ticks.
- Difficulty: mistake loss 0% (50/50 slip runs won); critical decisions 0; losing options 0%; winning first moves 5/5; Greedy takes 119% of Lookahead's time.
- Band 0-20%. Verdict: about right.

### level_012 Bee (17x17, 5 colours, 4 columns) - Normal
- Validate: no errors. FrontFirst Won t1606 p12 s2. GreedyExposed Won t1176 p7 s3. Patient Won t1176 p7 s3.
- Random seeds 1-50: 47/50 won (94%).
- Lookahead: Won t1062 p5 s3; 22 decisions, 93,299 simulated ticks.
- Difficulty: mistake loss 0% (50/50 slip runs won); critical decisions 0; losing options 0%; winning first moves 5/5; Greedy takes 110% of Lookahead's time.
- Band 5-20%. Verdict: too easy for its tier.

### level_013 Owl (18x18, 5 colours, 4 columns) - Normal - intro: Key and Lock
- Validate: no errors. FrontFirst Won t1462 p10 s1. GreedyExposed Won t1109 p4 s2. Patient Won t1109 p4 s2.
- Random seeds 1-50: 50/50 won (100%).
- Lookahead: Won t1080 p5 s2; 25 decisions, 112,997 simulated ticks.
- Difficulty: mistake loss 0% (50/50 slip runs won); critical decisions 0; losing options 0%; winning first moves 5/5; Greedy takes 102% of Lookahead's time.
- Band 0-20%. Verdict: about right.

### level_014 Fox (19x19, 5 colours, 4 columns) - Hard
- Validate: no errors. FrontFirst Won t2353 p24 s2. GreedyExposed Won t1704 p16 s4. Patient Won t1704 p16 s4.
- Random seeds 1-50: 29/50 won (58%).
- Lookahead: Won t1336 p11 s4; 28 decisions, 145,951 simulated ticks.
- Difficulty: mistake loss 6% (47/50 slip runs won); critical decisions 0; losing options 2%; winning first moves 5/5; Greedy takes 127% of Lookahead's time.
- Band 20-40%. Verdict: too easy for its tier.

### level_015 Frog (18x18, 5 colours, 4 columns) - Normal
- Validate: no errors. FrontFirst Won t1763 p15 s1. GreedyExposed Won t1838 p16 s4. Patient Won t1640 p12 s4.
- Random seeds 1-50: 44/50 won (88%).
- Lookahead: Won t1520 p12 s3; 33 decisions, 219,153 simulated ticks.
- Difficulty: mistake loss 2% (49/50 slip runs won); critical decisions 0; losing options 0%; winning first moves 5/5; Greedy takes 120% of Lookahead's time.
- Band 5-20%. Verdict: too easy for its tier.

### level_016 Whale (18x17, 5 colours, 4 columns) - Normal - intro: Door
- Validate: no errors. FrontFirst Won t1508 p13 s1. GreedyExposed Won t1180 p6 s2. Patient Won t1180 p6 s2.
- Random seeds 1-50: 49/50 won (98%).
- Lookahead: Won t990 p3 s1; 23 decisions, 121,646 simulated ticks.
- Difficulty: mistake loss 0% (50/50 slip runs won); critical decisions 0; losing options 0%; winning first moves 5/5; Greedy takes 119% of Lookahead's time.
- Band 0-20%. Verdict: about right.

### level_017 Turtle (19x19, 5 colours, 4 columns) - Normal
- Validate: no errors. FrontFirst Won t2065 p19 s1. GreedyExposed Won t1373 p9 s2. Patient Won t1373 p9 s2.
- Random seeds 1-50: 38/50 won (76%).
- Lookahead: Won t1305 p8 s2; 30 decisions, 199,929 simulated ticks.
- Difficulty: mistake loss 2% (49/50 slip runs won); critical decisions 0; losing options 0%; winning first moves 5/5; Greedy takes 105% of Lookahead's time.
- Band 5-20%. Verdict: too easy for its tier.

### level_018 Penguin (20x20, 5 colours, 4 columns) - Hard
- Validate: no errors. FrontFirst Timeout t36000 p530 s2. GreedyExposed Won t2085 p20 s5. Patient Won t2419 p21 s5.
- Random seeds 1-50: 30/50 won (60%).
- Lookahead: Won t1604 p9 s3; 28 decisions, 158,027 simulated ticks.
- Difficulty: mistake loss 16% (42/50 slip runs won); critical decisions 1; losing options 5%; winning first moves 5/5; Greedy takes 129% of Lookahead's time.
- Band 20-40%. Verdict: too easy for its tier.

### level_019 Chick (19x19, 5 colours, 4 columns) - Normal - intro: Pixel Pipe
- Validate: no errors. FrontFirst Won t2969 p32 s1. GreedyExposed Won t1144 p6 s2. Patient Won t1195 p6 s2.
- Random seeds 1-50: 49/50 won (98%).
- Lookahead: Won t1062 p5 s2; 24 decisions, 145,283 simulated ticks.
- Difficulty: mistake loss 0% (50/50 slip runs won); critical decisions 0; losing options 0%; winning first moves 5/5; Greedy takes 107% of Lookahead's time.
- Band 0-20%. Verdict: about right.

### level_020 Panda (19x20, 5 colours, 4 columns) - Normal
- Validate: no errors. FrontFirst Timeout t36000 p539 s1. GreedyExposed Won t1449 p9 s3. Patient Won t1487 p10 s5.
- Random seeds 1-50: 43/50 won (86%).
- Lookahead: Won t1337 p8 s4; 29 decisions, 252,842 simulated ticks.
- Difficulty: mistake loss 2% (49/50 slip runs won); critical decisions 0; losing options 0%; winning first moves 5/5; Greedy takes 108% of Lookahead's time.
- Band 5-20%. Verdict: too easy for its tier.

### level_021 Pizza Slice (20x20, 6 colours, 4 columns) - Hard
- Validate: no errors. FrontFirst Won t3520 p38 s2. GreedyExposed Won t1661 p11 s3. Patient Won t1661 p11 s3.
- Random seeds 1-50: 30/50 won (60%).
- Lookahead: Won t1378 p7 s5; 21 decisions, 176,819 simulated ticks.
- Difficulty: mistake loss 12% (44/50 slip runs won); critical decisions 0; losing options 0%; winning first moves 5/5; Greedy takes 120% of Lookahead's time.
- Band 20-40%. Verdict: too easy for its tier.

### level_022 Cherries (18x18, 5 colours, 4 columns) - Normal - intro: Surprise Pixel
- Validate: no errors. FrontFirst Won t1354 p11 s1. GreedyExposed Won t1143 p7 s2. Patient Won t1143 p7 s2.
- Random seeds 1-50: 49/50 won (98%).
- Lookahead: Won t1048 p7 s2; 19 decisions, 78,696 simulated ticks.
- Difficulty: mistake loss 0% (50/50 slip runs won); critical decisions 0; losing options 0%; winning first moves 5/5; Greedy takes 109% of Lookahead's time.
- Band 0-20%. Verdict: about right.

### level_023 Watermelon (20x20, 5 colours, 4 columns) - Normal
- Validate: no errors. FrontFirst Won t2532 p28 s1. GreedyExposed Won t1065 p7 s2. Patient Won t1065 p7 s2.
- Random seeds 1-50: 47/50 won (94%).
- Lookahead: Won t825 p5 s2; 20 decisions, 85,700 simulated ticks.
- Difficulty: mistake loss 0% (50/50 slip runs won); critical decisions 0; losing options 0%; winning first moves 5/5; Greedy takes 129% of Lookahead's time.
- Band 5-20%. Verdict: too easy for its tier.

### level_024 Coffee Mug (20x20, 6 colours, 4 columns) - Hard
- Validate: no errors. FrontFirst Won t2568 p25 s2. GreedyExposed Won t1913 p16 s5. Patient Won t2009 p16 s4.
- Random seeds 1-50: 26/50 won (52%).
- Lookahead: Won t1644 p9 s4; 22 decisions, 170,513 simulated ticks.
- Difficulty: mistake loss 4% (48/50 slip runs won); critical decisions 0; losing options 4%; winning first moves 5/5; Greedy takes 116% of Lookahead's time.
- Band 20-40%. Verdict: too easy for its tier.

### level_025 Light Bulb (20x20, 5 colours, 4 columns) - Normal - intro: Snake
- Validate: no errors. FrontFirst Won t1319 p9 s1. GreedyExposed Won t1233 p7 s3. Patient Won t1233 p7 s3.
- Random seeds 1-50: 50/50 won (100%).
- Lookahead: Won t1018 p4 s2; 19 decisions, 106,373 simulated ticks.
- Difficulty: mistake loss 0% (50/50 slip runs won); critical decisions 0; losing options 0%; winning first moves 5/5; Greedy takes 121% of Lookahead's time.
- Band 0-20%. Verdict: about right.

### level_026 Guitar (20x20, 6 colours, 4 columns) - Normal
- Validate: no errors. FrontFirst Won t1843 p15 s1. GreedyExposed Won t1423 p11 s3. Patient Won t1423 p11 s3.
- Random seeds 1-50: 45/50 won (90%).
- Lookahead: Won t1130 p6 s3; 20 decisions, 119,686 simulated ticks.
- Difficulty: mistake loss 0% (50/50 slip runs won); critical decisions 0; losing options 1%; winning first moves 5/5; Greedy takes 125% of Lookahead's time.
- Band 5-20%. Verdict: too easy for its tier.

### level_027 Burger (20x20, 6 colours, 4 columns) - Hard
- Validate: no errors. FrontFirst Lost(Stall) t2169 p17 s2. GreedyExposed Won t1665 p16 s5. Patient Won t1804 p19 s5.
- Random seeds 1-50: 29/50 won (58%).
- Lookahead: Won t1362 p8 s4; 19 decisions, 109,448 simulated ticks.
- Difficulty: mistake loss 2% (49/50 slip runs won); critical decisions 0; losing options 0%; winning first moves 5/5; Greedy takes 122% of Lookahead's time.
- Band 20-40%. Verdict: too easy for its tier.

### level_028 Camera (20x20, 6 colours, 5 columns) - Very Hard - intro: Wall
- Validate: no errors. FrontFirst Won t3353 p35 s2. GreedyExposed Won t2671 p27 s4. Patient Won t2671 p27 s4.
- Random seeds 1-50: 13/50 won (26%).
- Lookahead: Won t2223 p21 s5; 47 decisions, 334,218 simulated ticks.
- Difficulty: mistake loss 20% (40/50 slip runs won); critical decisions 6; losing options 13%; winning first moves 6/6; Greedy takes 120% of Lookahead's time.
- Band 40-65%. Verdict: too easy for its tier.

### level_029 Rocket (20x20, 6 colours, 4 columns) - Normal
- Validate: no errors. FrontFirst Won t1890 p15 s1. GreedyExposed Won t1442 p10 s3. Patient Won t1442 p10 s3.
- Random seeds 1-50: 41/50 won (82%).
- Lookahead: Won t1346 p10 s3; 26 decisions, 168,381 simulated ticks.
- Difficulty: mistake loss 2% (49/50 slip runs won); critical decisions 0; losing options 0%; winning first moves 5/5; Greedy takes 107% of Lookahead's time.
- Band 5-20%. Verdict: too easy for its tier.

### level_030 Sushi Roll (20x20, 6 colours, 5 columns) - Hard
- Validate: no errors. FrontFirst Won t3637 p34 s2. GreedyExposed Won t2855 p29 s4. Patient Won t2838 p27 s3.
- Random seeds 1-50: 20/50 won (40%).
- Lookahead: Won t2685 p18 s4; 34 decisions, 291,845 simulated ticks.
- Difficulty: mistake loss 20% (40/50 slip runs won); critical decisions 0; losing options 1%; winning first moves 6/6; Greedy takes 106% of Lookahead's time.
- Band 20-40%. Verdict: about right.

### level_031 Sailboat (20x20, 6 colours, 5 columns) - Normal - intro: Shooter Tube
- Validate: no errors. FrontFirst Won t2345 p21 s1. GreedyExposed Won t1419 p8 s4. Patient Won t1419 p8 s4.
- Random seeds 1-50: 46/50 won (92%).
- Lookahead: Won t1387 p9 s4; 29 decisions, 242,122 simulated ticks.
- Difficulty: mistake loss 2% (49/50 slip runs won); critical decisions 0; losing options 0%; winning first moves 6/6; Greedy takes 102% of Lookahead's time.
- Band 0-20%. Verdict: about right.

### level_032 Castle (21x21, 7 colours, 5 columns) - Very Hard
- Validate: no errors. FrontFirst Won t2656 p28 s2. GreedyExposed Won t1794 p17 s5. Patient Won t1751 p15 s5.
- Random seeds 1-50: 16/50 won (32%).
- Lookahead: Won t1604 p11 s5; 31 decisions, 308,111 simulated ticks.
- Difficulty: mistake loss 10% (45/50 slip runs won); critical decisions 0; losing options 2%; winning first moves 6/6; Greedy takes 111% of Lookahead's time.
- Band 40-65%. Verdict: too easy for its tier.

### level_033 Snowman (20x20, 6 colours, 5 columns) - Normal - intro: Ice Block
- Validate: no errors. FrontFirst Won t2014 p16 s2. GreedyExposed Won t1534 p11 s3. Patient Won t1534 p11 s3.
- Random seeds 1-50: 50/50 won (100%).
- Lookahead: Won t1366 p6 s1; 27 decisions, 154,378 simulated ticks.
- Difficulty: mistake loss 0% (50/50 slip runs won); critical decisions 0; losing options 0%; winning first moves 6/6; Greedy takes 112% of Lookahead's time.
- Band 0-20%. Verdict: about right.

### level_034 Mountain Lake (21x21, 7 colours, 5 columns) - Hard
- Validate: no errors. FrontFirst Timeout t36000 p542 s1. GreedyExposed Won t1909 p17 s5. Patient Won t1909 p17 s5.
- Random seeds 1-50: 20/50 won (40%).
- Lookahead: Won t1807 p15 s4; 37 decisions, 385,193 simulated ticks.
- Difficulty: mistake loss 22% (39/50 slip runs won); critical decisions 0; losing options 0%; winning first moves 6/6; Greedy takes 105% of Lookahead's time.
- Band 20-40%. Verdict: about right.

### level_035 Cactus Pot (20x20, 6 colours, 5 columns) - Normal - intro: Plank and Hammer
- Validate: no errors. FrontFirst Won t4588 p54 s2. GreedyExposed Won t2566 p28 s4. Patient Won t1489 p12 s3.
- Random seeds 1-50: 45/50 won (90%).
- Lookahead: Won t1195 p5 s2; 25 decisions, 173,880 simulated ticks.
- Difficulty: mistake loss 2% (49/50 slip runs won); critical decisions 0; losing options 0%; winning first moves 6/6; Greedy takes 214% of Lookahead's time.
- Band 0-20%. Verdict: about right.

### level_036 Lighthouse (21x21, 7 colours, 5 columns) - Very Hard
- Validate: no errors. FrontFirst Won t3488 p36 s2. GreedyExposed Won t2944 p32 s4. Patient Won t2944 p32 s4.
- Random seeds 1-50: 20/50 won (40%).
- Lookahead: Won t2189 p18 s4; 34 decisions, 288,004 simulated ticks.
- Difficulty: mistake loss 34% (33/50 slip runs won); critical decisions 0; losing options 6%; winning first moves 6/6; Greedy takes 134% of Lookahead's time.
- Band 40-65%. Verdict: too easy for its tier.

### level_037 Rainbow Cloud (21x21, 7 colours, 5 columns) - Normal - intro: Pipe colour chains
- Validate: no errors. FrontFirst Won t2691 p28 s2. GreedyExposed Won t1510 p11 s4. Patient Won t1513 p12 s4.
- Random seeds 1-50: 35/50 won (70%).
- Lookahead: Won t1323 p10 s4; 29 decisions, 184,068 simulated ticks.
- Difficulty: mistake loss 2% (49/50 slip runs won); critical decisions 0; losing options 0%; winning first moves 6/6; Greedy takes 114% of Lookahead's time.
- Band 0-20%. Verdict: about right.

### level_038 Butterfly (22x22, 7 colours, 5 columns) - Normal
- Validate: no errors. FrontFirst Timeout t36000 p542 s1. GreedyExposed Won t1795 p12 s4. Patient Won t1795 p12 s4.
- Random seeds 1-50: 32/50 won (64%).
- Lookahead: Won t1677 p11 s3; 36 decisions, 307,118 simulated ticks.
- Difficulty: mistake loss 12% (44/50 slip runs won); critical decisions 0; losing options 4%; winning first moves 6/6; Greedy takes 107% of Lookahead's time.
- Band 5-20%. Verdict: about right.

### level_039 Hot Air Balloon (22x22, 7 colours, 5 columns) - Normal
- Validate: no errors. FrontFirst Won t3422 p36 s2. GreedyExposed Won t2364 p19 s3. Patient Won t2364 p19 s3.
- Random seeds 1-50: 36/50 won (72%).
- Lookahead: Won t1768 p9 s5; 39 decisions, 375,749 simulated ticks.
- Difficulty: mistake loss 10% (45/50 slip runs won); critical decisions 1; losing options 2%; winning first moves 6/6; Greedy takes 133% of Lookahead's time.
- Band 5-20%. Verdict: about right.

### level_040 Palm Island (22x22, 8 colours, 5 columns) - Very Hard
- Validate: no errors. FrontFirst Timeout t36000 p543 s1. GreedyExposed Won t3334 p36 s5. Patient Won t3334 p36 s5.
- Random seeds 1-50: 9/50 won (18%).
- Lookahead: Won t2542 p23 s5; 46 decisions, 412,416 simulated ticks.
- Difficulty: mistake loss 56% (22/50 slip runs won); critical decisions 0; losing options 9%; winning first moves 6/6; Greedy takes 131% of Lookahead's time.
- Band 40-65%. Verdict: about right.

## Dev levels (no tier, no verdict)

Every dev level validates and is won by GreedyExposed, Patient and
Lookahead; FrontFirst times out on dev_perf. Mistake loss is 0% on all
of them except dev_lose 4% and dev_perf 2%.
- dev_doors 10x10: FrontFirst Won t550 p4 s1; GreedyExposed Won t510 p2 s1; Patient Won t510 p2 s1; Random 50/50; Lookahead Won t436 p0 s0, 9 decisions, 12,844 ticks; mistake loss 0%, first moves 4/4.
- dev_hard 12x12: FrontFirst Won t508 p3 s1; GreedyExposed Won t515 p3 s2; Patient Won t515 p3 s2; Random 50/50; Lookahead Won t508 p3 s1, 11 decisions, 19,022 ticks; mistake loss 0%, first moves 4/4.
- dev_ice 12x12: FrontFirst Won t820 p4 s1; GreedyExposed Won t676 p1 s1; Patient Won t676 p1 s1; Random 50/50; Lookahead Won t580 p1 s1, 13 decisions, 36,331 ticks; mistake loss 0%, first moves 5/5.
- dev_keys 12x8: FrontFirst Won t342 p0 s0; GreedyExposed Won t295 p0 s0; Patient Won t295 p0 s0; Random 50/50; Lookahead Won t295 p0 s0, 7 decisions, 6,693 ticks; mistake loss 0%, first moves 4/4.
- dev_links 10x8: FrontFirst Won t327 p0 s0; GreedyExposed Won t327 p0 s0; Patient Won t327 p0 s0; Random 50/50; Lookahead Won t314 p0 s0, 7 decisions, 6,467 ticks; mistake loss 0%, first moves 3/3.
- dev_lose 10x5: FrontFirst Won t590 p2 s1; GreedyExposed Won t594 p1 s1; Patient Won t594 p1 s1; Random 38/50; Lookahead Won t594 p1 s1, 4 decisions, 6,186 ticks; mistake loss 4%, first moves 3/3.
- dev_perf 20x20: FrontFirst Timeout t36000 p539 s1; GreedyExposed Won t1345 p8 s3; Patient Won t1345 p8 s3; Random 45/50; Lookahead Won t1273 p5 s2, 27 decisions, 173,064 ticks; mistake loss 2%, first moves 6/6.
- dev_pipe_chain 16x16: FrontFirst Won t636 p3 s1; GreedyExposed Won t673 p0 s0; Patient Won t701 p0 s0; Random 50/50; Lookahead Won t493 p0 s0, 14 decisions, 26,344 ticks; mistake loss 0%, first moves 4/4.
- dev_pipes 14x14: FrontFirst Won t669 p3 s1; GreedyExposed Won t600 p1 s1; Patient Won t600 p1 s1; Random 50/50; Lookahead Won t509 p1 s1, 12 decisions, 24,786 ticks; mistake loss 0%, first moves 4/4.
- dev_planks 12x12: FrontFirst Won t557 p1 s1; GreedyExposed Won t350 p0 s0; Patient Won t350 p0 s0; Random 50/50; Lookahead Won t332 p0 s0, 9 decisions, 11,088 ticks; mistake loss 0%, first moves 3/3.
- dev_snake 14x14: FrontFirst Won t493 p0 s0; GreedyExposed Won t510 p0 s0; Patient Won t510 p0 s0; Random 50/50; Lookahead Won t435 p0 s0, 9 decisions, 15,552 ticks; mistake loss 0%, first moves 4/4.
- dev_stripes 12x12: FrontFirst Won t931 p8 s1; GreedyExposed Won t882 p7 s2; Patient Won t882 p7 s2; Random 50/50; Lookahead Won t694 p5 s3, 15 decisions, 45,994 ticks; mistake loss 0%, first moves 4/4.
- dev_surprise 12x13: FrontFirst Won t845 p5 s1; GreedyExposed Won t578 p1 s1; Patient Won t627 p1 s1; Random 50/50; Lookahead Won t547 p0 s0, 11 decisions, 22,166 ticks; mistake loss 0%, first moves 4/4.
- dev_tube 16x15: FrontFirst Won t939 p4 s1; GreedyExposed Won t879 p2 s1; Patient Won t879 p2 s1; Random 50/50; Lookahead Won t816 p2 s2, 17 decisions, 51,291 ticks; mistake loss 0%, first moves 4/4.
- dev_walls 12x12: FrontFirst Won t1049 p4 s1; GreedyExposed Won t922 p4 s1; Patient Won t922 p4 s1; Random 50/50; Lookahead Won t786 p3 s1, 13 decisions, 48,286 ticks; mistake loss 0%, first moves 5/5.

## Findings besides difficulty

- FrontFirst times out (36,000 ticks) on 010, 018, 020, 034, 038, 040
  and dev_perf and loses to a stall on 027. It is informational only,
  but the Module 03 live panel shows it first; a reader may take a
  timeout for a broken level.
- GreedyExposed never launches a blind Shooter with fewer than 2 free
  Slots, so on a one-Slot level it can wait forever (the test trap
  level times out under GreedyExposed while Lookahead wins it).

## Owner steps in Unity

1. Let Unity compile; it creates the .meta files for the 6 new Solver
   files and the 2 new test files.
2. Window > General > Test Runner > Edit Mode > Run All. Estimated
   count: the existing suite plus 58 new tests (LookaheadPolicyTests 51
   cases, 40 of them one per campaign level; DifficultyMeasureTests 7).
   The new tests take about 15 s.
3. Decide on the proposed bands and D59 (SPEC-DRAFT.md); then the
   suggested Slot changes can be tried in the Level Editor.
