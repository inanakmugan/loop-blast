# Loop Blast: building a deterministic puzzle game with its own solver

> Draft for the owner to edit, from the 2026-11-04 review. Facts updated to
> D60 (50 levels, Lookahead measure, CI). Fill the [OWNER] and link
> placeholders before publishing.

## Goals

Loop Blast is my second portfolio project after Gate Rush. It is a
conveyor-and-shooter pixel puzzle for the phone browser, built in Unity 6.
Shooters ride a loop around a pixel-art picture and fire at the first cube
in their line, but only at cubes of their own colour. Shooters that come
back with ammo park in five Slots, and a full set of Slots loses the run.

I did not want to show that I can make one level work. I wanted to show
a way of working a studio could use:
- a layered codebase where the rules cannot leak into the presentation;
- a simulation exact enough that tools can play the game;
- content tooling that tells a designer whether a level is broken,
  playable or hard;
- a written design record where every rule has a reason.

## Architecture decisions

**Engine-free core (D4).** Core, Simulation, Solver, Meta and Platform
are separate assemblies with `noEngineReferences` turned on. A stray
`Vector2Int` or `Mathf` is a compile error, not a code-review comment. I
kept this from Gate Rush, but put a real-time simulation that the game
and the tools both run at the centre.
The pure assemblies compile and run their tests under plain .NET, outside
Unity, and that later turned out to be the key to drafting levels in the
cloud.

**One count for everything (D21).** Every level obeys one invariant: per
colour, the total Shooter ammo equals the Hit Demand of the board. Hard
Pixels, Doors and Pipes make that count less obvious, so one function,
`HitDemand`, computes it for the validator, the editor and the solver.
The solver also checks after every run that the ammo spent equals the
demand, which catches a wrong formula the first time a level is played.

**One link rule (D20).** Linked Shooters launch together. One rule
covers every verified shape: a group is launchable when each
member is in the front row or directly behind another member of its
group. The simulation, the stall detector and the solver all call the
same function.

**A different Finale trigger (D19).** I start the speed-up Finale on the
Slot count rather than the Tray count, so the Add Tray booster cannot
become a skip button.

**WebGL first (D54).** Reviewers open an itch.io link, so the browser is
the shipping target. A native Android build waits until a studio asks.
Feel on phones is checked in the phone browser.

## The simulation and stall detection

The simulation is a fixed-step state machine at 60 ticks per second.
Time is an integer tick count, and the lap position is an integer in
sub-cell units, so no floating-point value is carried from one tick to
the next. Each tick:
1. applies the player's inputs, rejecting invalid ones without changing
   state;
2. moves the Shooters;
3. fires once per board column or row crossed;
4. resolves parking, vanishing and losses;
5. emits a compact event list.

The Unity side only consumes those events. Animation can never change
the outcome. Tests replay recorded input logs, including one that uses
every booster, and assert identical event lists.

The interesting problem was the soft-lock. In the genre you can reach a
state that is neither won nor lost: every Tray is held by a Shooter that
can see nothing of its colour, and every landing Shooter has to be
relaunched at once. The player can tap forever. I decided to detect such
states exactly and end the level fairly (D15).

The stall detector runs after a lap with zero hits, and on park and
launch events. It is a breadth-first search over:
- the front index of each Queue column;
- whether each off-Queue group is on the Conveyor or in a Slot;
- the lock state.

Its moves are park, relaunch, launch a front group (applying the link
rule), let an all-zero group vanish, and the Key and Hammer moves added
later. If no reachable state puts a Shooter of an exposed colour on the
Conveyor with ammo, the level is lost as "Locked". Boosters are
deliberately not moves (D23): using one is the player's choice.

## The solver and difficulty measurement

The solver is not a search over every tap sequence. It replays the real
simulation with scripted policies:
- FrontFirst;
- GreedyExposed, which prefers colours with exposed cubes;
- Patient, which refuses blind launches when Slots are short;
- seeded Random.

It answers three questions through three APIs, so "well formed",
"playable" and "how hard" never get mixed up again. Mixing them up was a
lesson from Gate Rush (D5).

On top of the runs it reports pressure metrics:
- the maximum number of Slots used;
- ticks with Slots full and ticks with no Tray free;
- time to the Finale;
- per colour, the layer depth and the trapped remainder: the ammo the
  front Shooter of a colour will bring back because its cubes are buried.

The policies differ in what they prove. A level is playable when the
Lookahead policy wins it (D60); the CI level guard enforces that on every
campaign file. Difficulty is the mistake-loss rate: how often Lookahead
loses when 30% of its decisions go to a random other option, over 50
seeds. Normal levels sit at 5-20%, Hard at 20-40%, Very Hard at 40-65%.
It is a proxy, not a measurement of players. I play-test every level on
top of it.

## The level pipeline, including cloud drafting

Each level is one JSON file, with board rows written as palette
characters, so every change reads cleanly in a pull request.

In the editor I:
1. paint or import a picture against a fixed palette (off-palette pixels
   are flagged, never merged);
2. generate the Queue from each colour's Hit Demand in chunks of 10 to
   50;
3. add hidden, linked and locked Shooters;
4. watch the live panel update the validator errors, each policy's
   result and the pressure metrics on every edit.

For levels 2 to 40 I tried something new (D57). Four cloud coding
sessions ran in parallel, each with a fixed range of levels: 2-10, 11-20,
21-30 and 31-40. Later sessions revised them against the Lookahead
measure and added levels 41-50 (D60). There is no Unity in the cloud, so each session built a
.NET harness that compiles the real Core, Simulation and Solver sources.
Before drafting anything, the harness proved that its JSON writer matched
Unity's output byte for byte on all existing level files.

Every draft had to pass three gates, with up to five design rounds per
level:
1. the validator;
2. a win by the solver's policies (Lookahead from D60 on);
3. a difficulty rate inside its tier band.

Each session returned level files, PNG previews and a report; I then
played and tuned everything in the editor.

## Performance on WebGL

The effects budget was fixed early (D52):
- DOTween on pooled sprites;
- no particle systems, post-processing or render textures;
- a single board material and a Sprite Atlas;
- every effect pooled at level build, with a cap per kind.

When a pool is exhausted, the effect is skipped rather than allocated.

To measure, I built a 387-cube stress level, an on-screen frame readout
and a development autoplay. The results (D55):
- 37 draw events idle and 62 during heavy firing;
- a steady 60 fps on desktop;
- on a Galaxy A72 in Chrome, about 60 fps with a worst frame of 18-19 ms
  in play;
- a 15.1 MB Brotli build.

The one fix needed was replacing `int.ToString` in on-board counters
with TMP's `SetText` with format arguments, which brought per-frame view
allocations to zero. The simulation's event records still allocate about
84 bytes per frame while firing. I accepted that rather than pool them.

## What went wrong and what I learned

- **Editor tooling can fail silently.** A menu command loaded an asset
  and then opened a scene in Single mode. It compared against a destroyed
  object and saved nothing. Every setup command now loads after opening,
  checks the save result and reads the file back from disk.
- **Profile where it ships.** The WebGL profiler connection was
  unreliable and background tabs were throttled. I measure garbage
  collection in the Editor and speed with an on-screen readout on a real
  phone.
- **The proxy player is too weak.** My first difficulty bands left
  almost every drafted level too easy, because a random policy plays far
  worse than a person. Tightening the bands (D58) was not enough; I
  replaced the random player with a Lookahead player that makes a share
  of mistakes (D60). Playing the reference again showed its difficulty
  comes mostly from Slot congestion: buried cubes send a Shooter back
  with ammo, links force unwanted picks, locks fix the order. Hard levels
  are now built on that, and some use 3 or 4 Slots instead of 5.
- **Trust, but verify, AI-written changes.** I implement through an AI
  coding assistant, one module spec per session: plan, review,
  implement, report. Twice a shell-based edit failed silently, and once a
  report counted tests that had never run. Since then edits go only
  through file tools, reports state whether test counts are measured or
  estimated, and I compile and run every test myself.
- **Independent review finds what tests do not.** A late independent
  review found level shapes the validator accepts but nobody can win: a
  Pipe colour chain whose later colour can be cleared too early, and
  linked groups larger than the Tray count. Every rule had its tests;
  the gaps were between rules. They became new validator rules and the
  Pipe refill rule (D59), and the review now runs before each release.

## Status

[OWNER: update before publishing.] Done:
- core;
- simulation;
- solver;
- Level Editor;
- all board elements and boosters;
- feel, audio and WebGL performance;
- 50 levels, played and tuned;
- CI on GitHub Actions with about 95% coverage;
- the meta core (coins, hearts, continue) in plain C#.

Next: the menus and screens, the tall-screen layout, and the itch.io
release.

[PLAY LINK] [VIDEO] [REPOSITORY]
