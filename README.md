# Loop Blast

[![Tests](https://github.com/inanakmugan/loop-blast/actions/workflows/tests.yml/badge.svg?branch=main)](https://github.com/inanakmugan/loop-blast/actions/workflows/tests.yml)

A conveyor-and-shooter pixel puzzle for the phone browser, built in Unity 6
as a portfolio project, with a deterministic simulation that the game, the
level tools and the tests all run.

[PLAY IN THE BROWSER: itch.io link here]

[GAMEPLAY GIF OR VIDEO here]

[SCREENSHOTS: Level 1, a Hard level with Keys and Doors, the Finale, the Level Editor]

Unity 6000.3.25f1 (6.3 LTS) · Universal Render Pipeline, 2D Renderer · WebGL

**Status:** in progress. The game itself is complete: 50 campaign levels,
ten board elements, four Queue features and four boosters, with art, effects,
sound and a measured WebGL build. The meta core (coins, hearts, continue) is
built and tested in plain C#; the menus and screens around it come next,
then the itch.io release. Progress by phase is in
[`docs/ROADMAP.md`](docs/ROADMAP.md).

## The game

A pixel-art picture sits in the middle of the screen, surrounded by a
conveyor loop.

- Tap a Shooter in the Queue to send it around the loop.
- As it rides, it fires at the picture, but only at the first cube in its
  line, and only if that cube is its own colour.
- A Shooter that comes back with ammo left parks in a Slot.
- If a Shooter returns and no Slot is free, the run is lost.
- When only a few Shooters are left, the conveyor doubles its speed for the
  Finale.

Every level is exact in ammo: per colour, the total Shooter ammo equals the
hits the board needs. So the puzzle is never "do I have enough". It is "in
what order do I peel the picture, from which side, before the Slots fill
up".

## Features

- 50 campaign levels in Normal, Hard and Very Hard tiers, each an original
  pixel picture.
- Board elements: Hard Pixels (multi-hit, multi-cell), Keys and Locks,
  Doors that retract as they are hit, Pixel Pipes that refill cubes (with
  colour chains), Surprise Pixels, Walls, Snakes, Ice Blocks, and Planks
  broken by Hammers that travel through the Queue.
- Queue features: hidden "?" Shooters, linked Shooters that launch and park
  together, locked Shooters and Shooter Tubes.
- Boosters: Add Tray, Hand (pick any Shooter), Shuffle and Super Shooter.
- Two loss reasons, both exact:
  - Out of space: a returning Shooter finds no free Slot.
  - Locked: no sequence of taps can ever make progress again, proved by a
    search and shown at once instead of letting the player tap forever.
- Levels use 3 to 5 Slots. Fewer Slots is the strongest difficulty lever
  and a deliberate difference from the genre's fixed five.
- Juice: pooled DOTween effects, cube pops and debris, Bot squash, a Finale
  speed-up, the Super Shooter flyover and 19 sound cues. No particle
  systems or post-processing, to stay light on WebGL.

## Architecture in short

The code is split into assemblies whose dependencies point downward only:

    Runtime / Editor        Unity: views, effects, input, Level Editor
    Solver / Platform       pure C#: policies and metrics; service interfaces
    Meta                    pure C#: economy and progression rules
    Simulation              pure C#: deterministic game loop
    Core                    pure C#: level data, validator, Hit Demand

- Core, Simulation, Solver, Meta and Platform have `noEngineReferences`
  set, so a `using UnityEngine` there is a compile error. They build and
  test under plain .NET.
- The Solver is Editor-only and can never reach a player build.
- The Simulation is a fixed-step state machine at 60 ticks per second. Time
  is an integer tick count and the lap position an integer in sub-cell
  units, so no float survives a tick.
  - The same level and the same timestamped taps always produce the same
    event list. Tests replay recorded input logs and compare the events.
  - The view only consumes events (CubeDestroyed, ShooterParked,
    FinaleEntered...). Animation never changes the outcome.
- One function computes Hit Demand for the validator, the editor and the
  solver, and the solver checks after every run that the ammo spent equals
  it.
- The stall detector is a breadth-first search over Queue progress,
  Conveyor and Slot occupancy, link rules, Locks and Hammers. It proves
  when no tap sequence can hit anything again and ends the level as
  "Locked".

## How levels are made and measured

1. Draw or import the picture against the level's palette in the Level
   Editor. Off-palette pixels are flagged, never merged into the nearest
   colour.
2. Generate the Queue from each colour's Hit Demand in chunks of 10-50,
   then add hidden, linked and locked Shooters, Tubes and Hammers by hand.
3. The validator checks the invariants (ammo equals Hit Demand per colour,
   multiples of 10, Slots at most Trays, Keys equal Locks, Hammers equal
   the Plank count, every element reachable from some edge).
4. The solver replays the real simulation with scripted policies. A level
   is playable when the Lookahead policy wins it.
5. Difficulty is measured, not guessed: the mistake-loss rate is how often
   Lookahead loses when 30% of its decisions go to a random other option,
   over 50 seeds. Normal levels sit at 5-20%, Hard at 20-40%, Very Hard at
   40-65%.
6. Play-test and tune by hand.

The Level Editor shows validator errors, each policy's result and the
pressure metrics (Slots used, forced waits, layer depth, trapped remainder)
live on every edit, with undo and crash recovery.

Levels are stored as one human-diffable JSON file each, with board rows
written as palette characters. The first drafts of levels 2-50 were made by
parallel cloud coding sessions that compiled the real Core, Simulation and
Solver sources in a .NET harness, after proving its JSON writer matched
Unity's output byte for byte; every level was then played and tuned by
hand.

## Tests and CI

- About 2,050 Edit Mode tests (NUnit, Unity Test Framework): every rule
  module, the validator against every level file, the solver, the editor
  core, Runtime layout helpers and determinism replays.
- Run them in Unity: Window > General > Test Runner > Edit Mode > Run All.
- The `Tests` workflow on GitHub Actions builds the engine-free assemblies
  under .NET 8 and runs the tests that use only them (about 1,400) on every
  push and pull request, with about 95 percent line coverage. A level guard
  in the same run checks that every campaign level validates and is won by
  the Lookahead policy. To run them locally:

      dotnet test ci/LoopBlast.Ci.Tests

## Tech stack

- Unity 6000.3.25f1 (6.3 LTS), C#.
- Universal Render Pipeline with the 2D Renderer, Sprite-Unlit materials,
  a single board material and a Sprite Atlas.
- Input System, TextMesh Pro, DOTween (free).
- Target: WebGL (Brotli, about 15 MB), played in desktop and phone
  browsers. Measured: 60 fps on desktop and about 60 fps on a mid-range
  Android phone in Chrome during heavy firing, with no per-frame
  allocations in view code. A native Android build is deferred (D54).
- Audio: CC0 sound effects and music, see CREDITS.md.

## Repository layout

    Assets/Scripts/Core            level data, validator, Hit Demand
    Assets/Scripts/Simulation      deterministic game loop, stall detector
    Assets/Scripts/Solver          policies, play runner, pressure metrics
    Assets/Scripts/Meta            coins, hearts, continue rules
    Assets/Scripts/Serialization   JSON DTOs
    Assets/Scripts/Runtime         views, effects, input, UI
    Assets/Editor                  Level Editor and menu tooling
    Assets/Tests                   Edit Mode tests
    Assets/Resources/Levels        level JSON files
    ci/                            .NET 8 test project for CI
    docs/                          design record

## Design record

- [`docs/MECHANICS.md`](docs/MECHANICS.md): the rules, each marked verified,
  measured, assumed or open.
- [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) and
  [`docs/CONVENTIONS.md`](docs/CONVENTIONS.md).
- [`docs/DECISIONS.md`](docs/DECISIONS.md): 60 numbered decisions, each with
  its rationale and the alternatives rejected.
- [`docs/LESSONS.md`](docs/LESSONS.md) and one specification per module in
  `docs/Modules/`.

## On process

The implementation was written with Claude Code. The architecture, the
rules and the module specifications in `docs/` are mine; they were written
first, one module per session, and the code was written against them and
reviewed by me. Level drafts and code reviews also ran as cloud sessions
against written specs.

## Credits

See CREDITS.md. Game design: [NAME]. [LinkedIn / e-mail]
