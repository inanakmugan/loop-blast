# Large boards: engine-free scaling report

Question: are levels with a thousand or more Cubes viable? This report
covers the engine-free side only (Core, Simulation, Solver). Drawing was
measured on dev_perf in Module 24 (D55); drawing at these sizes is still
to be measured in Unity (last section).

Short answer: yes. The simulation is not the limit at any size measured,
up to 60x60 with 3518 Cubes. Sim.Step stays in microseconds per tick and
allocates almost nothing. The limits on big boards come from the
presentation and the game design: Cube size on a phone, shots per second
for the effects, and level length.

## Machine and method

- Cloud container: Intel Xeon Processor @ 2.10GHz, 4 cores, 15 GB RAM,
  Ubuntu 24.04.5 LTS. .NET 8.0.33 (SDK 8.0.133), Release build,
  workstation GC, Stopwatch at 1 GHz resolution.
- Scratch harness outside the repository. It compiles the repository
  sources of Assets/Scripts/Core, Simulation and Solver, plus
  Serialization/LevelDto.cs and LevelMapper.cs, without changing them.
  LevelJson.cs (it uses UnityEngine) is replaced by a System.Text.Json
  reader and a writer that copies JsonUtility's pretty print and the
  shape rules of LevelJson.Write.
- Writer proof: every file in Assets/Resources/Levels is read and
  written back in two ways, directly from the DTO and through
  LevelMapper.ToModel/ToDto. All 57 files come out byte-identical; this
  count includes the two new levels. The only difference allowed was
  level_001.json's missing final newline, as in Module 26.
- Each benchmark process runs every level twice and prints only the
  second pass, so the JIT is warm. Inside a pass, Sim.Step is timed on
  every tick of 7 GreedyExposed runs, and policy time is left out. Solver
  runs report the median of 7 (Random: 3 per seed, seeds 1-20).
  Validator and StaticMetrics report the median of 21 calls after 5
  warm-up calls.
- Three full runs: two with default tiered JIT (runs A and B) and one
  with DOTNET_TieredCompilation=0, which is closer to ahead-of-time code.
  The figures below come from run B; where the others differ, the range
  is given. The no-tiering run is 1.3x to 1.6x slower per tick and
  changes no conclusion.
- Allocation: GC.GetAllocatedBytesForCurrentThread before and after each
  Sim.Step.
- Boards: dev_perf (20x20), the new dev_big30 and dev_big40, and two
  scratch boards, scaled50 and scaled60. Those are the dev_big40 picture
  scaled up by nearest neighbour, with elements moved to match and the
  Queue rebuilt the same way. GreedyExposed and Patient win both. They
  exist only in the scratch folder and are not saved to the repository.

## The two new levels

dev_big30, "Hot Air Balloon", 30x30 (preview dev_big30.png)
- 847 Cubes, Hit Demand 960, 7 Colours (sky, red, yellow, purple, brown,
  green, orange), 29 Shooters in 5 Queue columns, Trays and Slots 5/5.
- Elements: one red Pipe (capacity 22) on the left edge, a brown 3x1
  Hard Pixel (15) in the basket, an orange 1x1 Hard Pixel (14) in the
  sun, a green Door along the bottom edge (30 Cells, hit count 62) and an
  Ice Block of 6x3 over the hills (count 250).
- Validator: no errors. GreedyExposed Won and Patient Won, both in 3242
  ticks (54 s), with HitDemandMatches. FrontFirst Won. Random 3/20.

dev_big40, "Lighthouse", 40x40 (preview dev_big40.png)
- 1538 Cubes, Hit Demand 1700, 8 Colours (sky, sea, red, yellow, orange,
  grey, green, pink), 50 Shooters in 5 Queue columns, Trays and Slots
  5/5.
- Elements: one sea-blue Pipe (35) in the sea, a grey 3x3 Hard Pixel
  (23) in the rock, a red 1x1 Hard Pixel (11) on the roof, a green 3x1
  Hard Pixel (8) on the grass, a sky-blue Door along the left edge (40
  Cells, hit count 85) and an Ice Block of 10x4 in the sea (count 400).
- Validator: no errors. GreedyExposed Won and Patient Won, both in 4511
  ticks (75 s), with HitDemandMatches. FrontFirst Won. Random 1/20.

How they were made: a Python script draws each picture as a text grid
and places the elements. Every Colour's Hit Demand is made a multiple of
10, either by adjusting that Colour's element count or by recolouring a
few edge Cubes. The harness then splits each Colour's Hit Demand into
Shooters of 20 to 50 Ammo (10 only as a Colour's last remainder) and orders them outer Colours first, with
seeded noise. It keeps the first seed where GreedyExposed and Patient
both win (seed 3 for dev_big30, seed 14 for dev_big40), and writes the
level with the proven writer. These are dev levels for performance, not
tuned for difficulty: both are far below any Random band, because 29 to
50 Shooters against 5 Slots overflow easily.

## Numbers per size

Times are in milliseconds unless marked µs. "Per tick" means one
Sim.Step, which is one 60 Hz frame in the game.

dev_perf, 20x20, 387 Cubes, 21 Shooters
- Ticks per level (GreedyExposed): 1345 (22 s). Peak 3 hits in one
  tick, 76 hits in one second.
- Sim.Step: mean 0.3 µs, p99 0.9 µs, p99.9 2.5 µs, max 13 µs.
- Allocation per tick: mean 25 bytes, p99 608, max 1168; 954 of 1345
  ticks allocate nothing; 33 KiB over the level; 0 gen0 GCs. Sim
  constructor: 0.03 ms, 39 KiB.
- StallDetector: 0 runs in GreedyExposed play and 0 in 20 Random runs.
  Cost of one call, measured on every tick: mean 6 µs, p99 17 µs.
- Full runs: GreedyExposed 1.3, Patient 1.3, Random mean 0.7 (max 1.0,
  17/20 won), FrontFirst 10.7 (times out).
- Validator 0.007, StaticMetrics 0.02 to 0.04.

dev_big30, 30x30, 847 Cubes, 29 Shooters
- Ticks per level: 3242 (54 s). Peak 4 hits in one tick, 88 hits in one
  second.
- Sim.Step: mean 0.5 µs, p99 1.4 µs, p99.9 5.4 µs, max 94 µs.
- Allocation per tick: mean 22 bytes, p99 224, max 1168; 70 KiB per
  level; 0 GCs. Constructor 0.06 ms, 54 KiB.
- StallDetector: 0 runs in play. One call: mean 12 µs, p99 30 µs.
- Full runs: GreedyExposed 5.4, Patient 5.4, Random mean 1.2 (max 2.6),
  FrontFirst 2.2.
- Validator 0.014, StaticMetrics 0.04.

dev_big40, 40x40, 1538 Cubes, 50 Shooters
- Ticks per level: 4511 (75 s). Peak 3 hits in one tick, 115 hits in
  one second.
- Sim.Step: mean 0.7 µs, p99 1.8 µs, p99.9 15 µs, max 122 µs.
- Allocation per tick: mean 26 bytes, p99 608, max 1680; 117 KiB per
  level; 0 GCs. Constructor 0.08 ms, 83 KiB.
- StallDetector: 0 runs in play. One call: mean 19 µs, p99 46 µs.
- Full runs: GreedyExposed 7.8, Patient 7.9, Random mean 1.8 (max 5.1),
  FrontFirst 4.9.
- Validator 0.025, StaticMetrics 0.08.

scaled50, 50x50, 2428 Cubes, 77 Shooters (scratch only)
- Ticks per level: 5697 (95 s). Peak 4 hits in one tick, 122 hits in
  one second.
- Sim.Step: mean 1.1 µs (0.8 to 1.1 across runs A and B), p99 3.1 µs,
  p99.9 17 µs, max 0.36 ms (one outlier; run A max 1.06 ms with a
  no-stall-tick max of 0.02 ms, so it is scheduler noise, not a slow
  tick).
- Allocation per tick: mean 32 bytes, p99 608, max 2704; 178 KiB per
  level; 0 GCs. Constructor 0.13 ms, 112 KiB.
- StallDetector: 0 runs in play. One call: mean 35 µs, p99 73 µs.
- Full runs: GreedyExposed 11.4, Patient 11.7, Random mean 4.9 (max
  11.1), FrontFirst 9.2.
- Validator 0.035, StaticMetrics 0.12.

scaled60, 60x60, 3518 Cubes, 112 Shooters (scratch only)
- Ticks per level: 7384 (123 s). Peak 5 hits in one tick, 160 hits in
  one second.
- Sim.Step: mean 1.4 µs, p99 3.2 µs, p99.9 17 µs, max 2.2 ms. The max
  is a single outlier: run A max 0.10 ms, no-tiering run max 0.10 ms.
- Allocation per tick: mean 34 bytes, p99 608, max 2752; 248 KiB per
  level; 0 GCs. Constructor 0.20 ms, 147 KiB.
- StallDetector: 0 runs in play. One call: mean 41 µs, p99 78 µs.
- Full runs: GreedyExposed 20.4, Patient 21.3, Random mean 5.3 (max
  11.1), FrontFirst 26.5 (times out).
- Validator 0.05, StaticMetrics 0.16.

StallDetector in detail. No policy run triggered the sim's own stall
check on any board: GreedyExposed always hits within a lap, and Random
runs end by Slot overflow first. To measure its cost anyway,
IsStalled was called on the state after every tick of one GreedyExposed
run and of Random seeds 1 to 10, on every board. Each run was repeated
5 times, keeping the lowest time per tick to remove OS noise. The worst
call found on any board was 0.075 ms (dev_perf, Random seed 1). The
worst per board under GreedyExposed was 0.043 ms (20x20, the cold first
call), 0.014 (30), 0.022 (40), 0.033 (50) and 0.047 ms (60). Single
timings show maxima up to 2.4 ms, but these do not repeat, so they are
noise. It allocated nothing measurable on the ticks checked. The sim calls it at most once per
lap without a hit (5.5 s), so its share of frame time rounds to zero.
These states did not include a near-stalled endgame with many Locks or
links, where the BFS has more to explore; the dev_keys and dev_links
levels are the place to check that, at any board size.

## How each figure grows with board size

From 20x20 to 60x60 the side grows 3x and the Cell count 9x.
- Sim.Step mean: 0.3 to 1.4 µs, about 4x, roughly in line with the side.
  The lap time is fixed (5.5 s), so a bigger board means more Cell
  crossings and ray casts per tick. The cost of a ray is its length up
  to the first element, which is short while the outer layers are full.
- Sim.Step p99: 0.9 to 3.2 µs, about 3.5x, linear in the side.
- Allocation per tick: 22 to 34 bytes on average, almost flat. Zero GCs
  during a whole level at every size. Sim constructor allocation grows
  with the Cell count (39 to 147 KiB); it is allocated once at level
  load.
- StallDetector per call: 6 to 41 µs mean, about 7x. That is close to
  the Cell count, which points to a full-Board pass for exposure.
- Ticks per level: 1345 to 7384, about 5.5x, roughly linear in the Cube
  count divided by the fire rate.
- Peak hits per second: 76 to 160, about 2x. This growth matters for
  presentation.
- Full solver runs (GreedyExposed): 1.3 to 20 ms, about 15x, which is
  ticks times cost per tick. Editor only.
- Validator: 0.007 to 0.05 ms. StaticMetrics: 0.02 to 0.16 ms, about 8x,
  linear in Cells. Fine for the Level Editor's live panel at any size.

## First bottleneck and where it matters

On the engine-free side there is no bottleneck within the sizes
measured. A 60 fps frame has 16.7 ms, and suppose the simulation may use
5% of it, about 0.8 ms. At 60x60 the worst repeatable Sim.Step is under
0.02 ms (p99.9) on this machine. Assume IL2CPP to WebAssembly in a
mid-range phone browser is 10 to 20 times slower than desktop .NET JIT
(an estimate, not measured). That gives 0.03 to 0.06 ms at p99 and 0.2
to 0.4 ms at p99.9, still within the 0.8 ms share.

The first engine-side cost that grows faster than the side is
StallDetector's per-call cost, which grows with the Cell count. It
reaches about 0.05 ms per call at 60x60. Extrapolated to a 0.8 ms call
on a phone at 20x, that is near 0.04 ms on this machine, about 2400
Cells or a 50x50 board. Even then it is one call per lap without a hit
(at most one frame in 330), so at worst it is a single slightly long
frame. It would only matter for a Board well above 60x60, or for a
level that causes many zero-hit laps.

The real first bottlenecks are outside this assembly set:
- Fire rate. Lap time stays 5.5 s, so peak hits per second double from
  20x20 to 60x60 (76 to 160 measured). Projectiles, pops, debris and
  sound cues grow with it. This is the first thing likely to cost
  frames.
- Cube size on a phone. On a portrait phone about 1080 px wide, with the
  Conveyor inside, a board about 900 px wide gives about 45 px per Cell
  at 20x20, 30 px at 30x30, 22 px at 40x40 and 15 px at 60x60. From 40x40
  up, single Cubes and Hard Pixel numbers get hard to read.
- Level length. 75 s at 40x40 and about 2 minutes at 60x60, per policy
  run, before any waiting. That is a design choice, not a performance
  limit.
- Slot pressure. With 50 to 112 Shooters against 5 Slots, the Random
  win rate falls to 0 to 3 in 20 at 40x40 and above. Big levels need
  larger Ammo per Shooter, or more Slots, to stay fair.

Largest size the engine side supports comfortably: 60x60 (3500 Cubes)
with a wide margin, and very likely beyond. For a recommendation that
includes the phone screen, 40x40 (about 1500 Cubes) is the practical
ceiling for regular levels. 30x30 (800 to 900 Cubes) is the comfortable
size for the campaign. A "thousand or more Cubes" level is viable on the
engine side; whether it is viable as a whole depends on the Unity
measurements below.

## What the owner must still measure in Unity

1. Draw cost. Load dev_big30 and dev_big40 with the Module 24 tooling
   (FPS readout and frame stats), on desktop WebGL and on the mid-range
   phone: frame time, draw calls and batches with 847 and 1538 Cubes,
   against the 2.9 ms measured on dev_perf.
2. Cube size on the phone. Check Cubes, Hard Pixel numbers, the Door
   count and the Ice count at 30x30 and 40x40 on the real screen, in
   portrait with the safe area.
3. Effect pools at higher fire rates. dev_big40 peaks at about 115 hits
   per second, against 76 on dev_perf. Watch the pop, debris and
   projectile pool sizes for growth or overflow, sound cue limiting, and
   GC spikes during the Finale (double speed doubles the hit rate).
4. Level load. Board build time and memory for 1538 Cubes on the phone,
   including the first frame after load.
5. Optional: the WebGL Sim.Step cost itself, read with the profiler
   while the level plays, to replace the assumed 10x to 20x factor with a
   measured one.

## Decisions taken in this session

- The scaled 50x50 and 60x60 boards are nearest-neighbour scales of the
  dev_big40 picture. Their Queues are rebuilt with the same generator,
  so that GreedyExposed and Patient win and the full runs are complete
  games. They stay in the scratch folder.
- The two dev levels are not tuned for difficulty and have no tier. They
  exist for performance and scale checks. All their Shooters are visible
  and unlinked, with no Locks, so the solver measures the Board, not
  Queue tricks.
- StallDetector cost was measured by calling it on every tick, since no
  policy run reached the sim's own stall check.
- Ammo per Shooter is 20 to 50, drawn at random per chunk; a Colour's
  last Shooter takes the remainder, which can be 10.
- No code, test, docs or existing level was changed; no .meta files were
  written.

## Files

- Assets/Resources/Levels/dev_big30.json, dev_big40.json (Unity creates
  the .meta files on import).
- Claude outputs/big-boards/dev_big30.png, dev_big40.png: previews at 24
  px per Cell on #3B3F6B. Elements are labelled with their counts, and
  the Queue is shown below the Board.
