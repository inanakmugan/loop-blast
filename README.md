# Loop Blast

[![Tests](https://github.com/inanakmugan/loop-blast/actions/workflows/tests.yml/badge.svg?branch=main)](https://github.com/inanakmugan/loop-blast/actions/workflows/tests.yml)

![The Finale: the conveyor at double speed clears the last of the picture](media/loopblast_finale.gif)

A conveyor-and-shooter pixel puzzle for desktop and phone browsers, built in
Unity 6 as a portfolio project on a deterministic simulation that the game,
the level tools and the tests all run.

**Play it in the browser: https://inanakmugan.itch.io/loop-blast**

Source code under the MIT licence ([LICENSE](LICENSE)); third-party assets
under their own licences ([CREDITS.md](CREDITS.md)).

<a href="media/screens/01_map.png"><img src="media/screens/01_map.png" width="135" alt="Map"></a>
<a href="media/screens/02_level.png"><img src="media/screens/02_level.png" width="135" alt="A level"></a>
<a href="media/screens/03_finale.png"><img src="media/screens/03_finale.png" width="135" alt="The Finale"></a>
<a href="media/screens/04_super_bot.png"><img src="media/screens/04_super_bot.png" width="135" alt="The Super bot"></a>
<a href="media/screens/05_profile.png"><img src="media/screens/05_profile.png" width="135" alt="Profile"></a>
<a href="media/screens/06_level_select.png"><img src="media/screens/06_level_select.png" width="135" alt="Level Select"></a>

Unity 6000.3.25f1 (6.3 LTS) · Universal Render Pipeline, 2D Renderer · WebGL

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
- Boosters: Add Tray, Hand (pick any Shooter), Shuffle and Super Shooter,
  whose Super bot flies over the board and shoots every cube of one colour.
- Two loss reasons, both exact:
  - Out of space: a returning Shooter finds no free Slot.
  - Locked: no sequence of taps can ever make progress again, proved by a
    search and shown at once instead of letting the player tap forever.
- Levels use 3 to 5 Slots; fewer Slots is the strongest difficulty lever.
- Meta screens: level map, hearts, coins, continue offer, tutorials and
  feature cards, daily rewards, Win Streak and Pixel Pass events, a demo
  shop, a leaderboard, a profile with 12 avatars, settings, and Level
  Select for free play of any level. Saves live in the browser and are
  kept when the game is updated.
- Feel: pooled DOTween effects, cube pops and debris, Bot squash, the
  Finale speed-up, the Super bot flight and 19 sound cues. No particle
  systems or post-processing, to stay light on WebGL.

## Technical highlights

- **Deterministic simulation.** A fixed-step state machine at 60 ticks per
  second. Time is an integer tick count and the lap position an integer in
  sub-cell units, so no float survives a tick. The same level and the same
  timestamped taps always produce the same event list; tests replay
  recorded input logs and compare the events.
- **Events, not state diffs.** The view only consumes the simulation's
  events (CubeDestroyed, ShooterParked, FinaleEntered...). Animation never
  changes the outcome.
- **Engine-free assemblies.** Core, Simulation, Solver, ImageToLevel, Meta,
  Platform and UI have `noEngineReferences` set, so a `using UnityEngine`
  there is a compile error. They build and test under plain .NET.
- **One count for everything.** One function computes Hit Demand for the
  validator, the editor and the solver, and the solver checks after every
  run that the ammo spent equals it.
- **Exact stall detection.** A breadth-first search over Queue progress,
  Conveyor and Slot occupancy, link rules, Locks and Hammers proves when no
  tap sequence can hit anything again and ends the level as "Locked".
- **Solver and difficulty measures.** The solver replays the real
  simulation with scripted policies (Lookahead, Greedy, Patient, Random,
  and a FrontFirst baseline). A level is playable when Lookahead wins it.
  Difficulty is measured, not guessed: the mistake-loss rate is how often
  Lookahead loses when 30% of its decisions go to a random other option,
  over 50 seeds. Normal levels sit at 5-20%, Hard at 20-40%, Very Hard at
  40-65%. Static measures add layer depth, exposure and trapped remainder
  per colour.
- **Level Editor.** An Editor window for painting boards, placing
  elements and authoring the Queue, with undo and crash recovery. Its live
  panel shows validator errors, each policy's runs and the pressure
  metrics on every edit, and marks in red a level that none of the solver
  policies wins.
- **Image to Level.** Any suitable image (illustration, icon, logo) is
  turned into a playable level: resampling, automatic palette, background
  removal, cleanup, Queue generation and a solver loop until Lookahead wins
  inside the wanted difficulty band, or a clear reason why the image is
  unsuitable.

  ![Four images and the level boards Image to Level made from them](media/image_to_level.png)

- **Tests and CI.** 4,897 Edit Mode tests and 32 Play Mode tests (NUnit,
  Unity Test Framework), all passing in the last run. The `Tests` workflow
  on GitHub Actions builds the engine-free assemblies under .NET 8 and runs
  their tests on every push and pull request, with line coverage in the job
  summary and a level guard that checks every campaign level validates and
  is won by Lookahead. To run them locally:

      dotnet test ci/LoopBlast.Ci.Tests

- **WebGL release.** Gzip, a portrait page template, a release build
  command with a build report; the download is about 15 MB, measured on
  the live page.
  Measured at 60 fps on desktop and about 60 fps on a mid-range Android
  phone in Chrome during heavy firing, with no per-frame allocations in
  view code.
- **Measured rendering.** A menu command records frame times and draw
  calls in fixed situations and compares them with the run before. The
  busiest level went from 1082 to 110 draw calls standing still and from
  990 to 128 while playing.
- **Capture and release tooling.** Menu commands capture every dialog and
  the portfolio screenshots from the real scenes, run all tests and save
  the results to a file, and make the release build.

![The Level Editor with its live panel](media/screens/07_level_editor.png)

## How levels are made

1. Draw or import the picture against the level's palette in the Level
   Editor (or start from an image with Image to Level). Off-palette pixels
   are flagged, never merged into the nearest colour.
2. Generate the Queue from each colour's Hit Demand in chunks of 10-50,
   then add hidden, linked and locked Shooters, Tubes and Hammers by hand.
3. The validator checks the invariants (ammo equals Hit Demand per colour,
   multiples of 10, Slots at most Trays, Keys equal Locks, Hammers equal
   the Plank count, every element reachable from some edge).
4. The solver checks the level is playable and measures its difficulty.
5. Play-test and tune by hand.

Levels are stored as one human-diffable JSON file each, with board rows
written as palette characters. The first drafts of the levels were made by
parallel cloud coding sessions that compiled the real Core, Simulation and
Solver sources in a .NET harness, after proving its JSON writer matched
Unity's output byte for byte; every level was then played and tuned by
hand.

## Project structure

Assemblies (dependencies point downward only):

    LoopBlast.Runtime        Assets/Scripts/Runtime   views, effects, input, menus
    LoopBlast.UI             Assets/Scripts/Runtime/UI  screen stack, presenters (pure C#)
    LoopBlast.Editor         Assets/Editor            Level Editor, menu commands
    LoopBlast.Editor.Testing Assets/Editor/Testing    Run Tests And Save Results
    LoopBlast.ImageToLevel   Assets/Scripts/ImageToLevel  image to level (pure C#, Editor only)
    LoopBlast.Solver         Assets/Scripts/Solver    policies, metrics (pure C#, Editor only)
    LoopBlast.Platform       Assets/Scripts/Platform  save, clock, service interfaces (pure C#)
    LoopBlast.Meta           Assets/Scripts/Meta      economy, progression, events (pure C#)
    LoopBlast.Serialization  Assets/Scripts/Serialization  JSON DTOs
    LoopBlast.Simulation     Assets/Scripts/Simulation  deterministic game loop (pure C#)
    LoopBlast.Core           Assets/Scripts/Core      level data, validator, Hit Demand (pure C#)
    LoopBlast.Tests          Assets/Tests             Edit Mode tests
    LoopBlast.PlayModeTests  Assets/PlayModeTests     Play Mode smoke tests
    LoopBlast.TestSupport    Assets/TestSupport       helpers for both test assemblies

Top folders:

    Assets/      the Unity project (levels in Assets/Resources/Levels)
    ci/          .NET 8 test project for GitHub Actions
    docs/        design record: rules, architecture, decisions, module specs
    media/       GIF, screenshots and cover
    Tools/       scripts outside Unity (UI kit drawing, font patch, cover and
                 loading page title, local WebGL server)

## How to open and run

1. Open the folder in Unity 6000.3.25f1 (6.3 LTS).
2. Press Play in any scene: the Editor starts from Assets/Scenes/Menu.unity,
   the game's entry; Game.unity is loaded additively for a level.
3. The main menu commands, under **Loop Blast**:
   - Level Editor
   - Dev > Play Level..., Validate All Levels, Solver Report All Levels,
     Difficulty Report All Levels, Run Tests And Save Results,
     Measure Performance
   - Levels > Image Folder to Levels
   - Setup Game Scene and Setup Menu Scene (rebuild the scenes, safe to
     rerun)
   - Capture > Portfolio Shots, Dev > Capture All Dialogs
   - Build > WebGL Release, WebGL Test (a faster build for device tests)
4. Tests: Window > General > Test Runner, or Loop Blast > Dev > Run Tests
   And Save Results.

## Design record

Code comments cite design decisions as D1 to D93 and module specifications
by number; both are in `docs/`.

- [`docs/MECHANICS.md`](docs/MECHANICS.md): the rules, each marked verified,
  measured, assumed or open.
- [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) and
  [`docs/CONVENTIONS.md`](docs/CONVENTIONS.md).
- [`docs/DECISIONS.md`](docs/DECISIONS.md): the numbered decisions, each
  with its rationale and the alternatives rejected.
- [`docs/ROADMAP.md`](docs/ROADMAP.md), [`docs/LESSONS.md`](docs/LESSONS.md)
  and one specification per module in `docs/Modules/`.

## On process

The implementation was written with Claude Code. The architecture, the
rules and the module specifications in `docs/` are mine; they were written
first, one module per session, and the code was written against them and
reviewed by me. Level drafts and code reviews also ran as cloud sessions
against written specs.

## Author and credits

Inan Akmugan, https://github.com/inanakmugan

Credits for music, sounds, fonts, code and art (including which art is
AI-generated) are in [CREDITS.md](CREDITS.md).
