# Loop Blast - Architecture

Unity 6000.3.25f1 LTS (same editor as Gate Rush), URP 2D, C#.
Targets: WebGL (itch.io); Android deferred until a studio asks (D54).
Second portfolio project after Gate Rush; inherits its layering discipline
and changes what the game needs changed. See DECISIONS D4 for the
reasoning.

## 1. Layers

Dependencies point downward only. The engine-free assemblies reference
no Unity namespaces; they compile in a plain .NET test project.

```
Runtime       (Unity: MonoBehaviours, views, VFX, audio, input, UI)
Editor        (Unity Editor: Level Editor window and tooling)
    |               |
    v               v
Solver        (pure C#, editor/test only: policies and metrics)
Platform      (service interfaces: save, clock)
    |
    v
Meta          (hearts, coins, boosters, progression, economy rules)
    |
    v
Simulation    (deterministic game loop: conveyor, firing, slots, finale)
    |
    v
Core          (data model: LevelData, Board, Shooter, Queue, Coord)
```

Assembly definitions (folder names under Assets/Scripts match):
- LoopBlast.Core           - pure C#, no references.
- LoopBlast.Simulation     - pure C#, refs Core.
- LoopBlast.Solver         - pure C#, refs Core, Simulation. Editor and
                             test only; never reachable from a player
                             build (same rule as Gate Rush).
- LoopBlast.Meta           - pure C#, refs Core.
- LoopBlast.Platform       - pure C#, service interfaces; refs Core, Meta.
- LoopBlast.Serialization  - refs UnityEngine (JsonUtility); DTOs only.
- LoopBlast.UI             - pure C#, screen stack and presenters
                             (Assets/Scripts/Runtime/UI); refs Core,
                             Meta, Platform.
- LoopBlast.Runtime        - MonoBehaviours, presentation, input, UI
                             views (Runtime/Menu); refs UI.
- LoopBlast.ImageToLevel   - pure C#, turns an image into a level draft
                             (Assets/Scripts/ImageToLevel); refs Core.
- LoopBlast.Editor         - Assets/Editor: Level Editor window and
                             tooling (no in-game editor, D6).
- LoopBlast.Editor.Testing - Assets/Editor/Testing: Run Tests And Save
                             Results.
- LoopBlast.TestSupport    - Assets/TestSupport: shared test helpers
                             (SpriteAssert).
- LoopBlast.Tests          - Assets/Tests, Edit Mode.
- LoopBlast.PlayModeTests  - Assets/PlayModeTests, Play Mode smoke
                             tests.

Rule: Core, Simulation, Solver, Meta, Platform, UI and ImageToLevel have
`noEngineReferences` enabled; `using UnityEngine` is a compile error.
Use the project's own `Coord` struct and `System.*` types.

## 2. Core

Pure data, no behaviour beyond validation and simple queries.

- `ColorId` : small int index into the level palette.
- `Cell` : (x, y). `Board` : width, height, `ColorId?[,]` cells, cube
  count per color, bounds.
- Board elements beyond Cubes (MECHANICS 3.1: Hard Pixel, Key, Door,
  Pixel Pipe, Surprise Pixel, Snake, Wall) are a separate element layer
  on top of the Cube grid, each with its Cells and parameters. Each type
  states which rays it blocks, which Color it accepts and its Hit Demand
  (D21); `HitDemand.PerColor(level)` / `HitDemand.Total(level)` is the
  only place that sums it. Added type by type in the board elements
  phase as optional JSON fields (absent means none).
- `ShooterDef` : color, ammo, flags (Hidden; Locked from the Key and Lock
  module), `LinkId?`.
- `QueueRules.IsGroupLaunchable` : the one link launch rule (D20), used
  by the simulation, the stall detector and the solver.
- `QueueLayout` : column count, `ShooterDef[column][row]`, links as
  (LinkId -> list of (column,row)).
- `LevelData` : id, palette, board, queue layout, trayCount (default 5),
  slotCount (default 5), conveyor speed multipliers, tuning overrides.
- `LevelValidator` : I1 (ammo == Hit Demand per color, D21), I1a (queue
  ammo multiples of 10), link membership, Slot count <= Tray count
  (D19), Keys == Locks, every element reachable from some edge with all
  Walls in place, palette use, board bounds. Returns a list of errors,
  never throws.

Serialization: JSON via a Serialization-owned DTO, one file per level
under `Assets/Resources/Levels/`. Board stored as rows of palette symbol
characters with `.` for empty. The format is human-diffable so level
changes show in PRs.

## 3. Simulation

The heart of the project. A fixed-step, deterministic state machine that
both the game and the solver run.

- `SimState` : board (mutable copy), queue state, shooters on conveyor
  (each with lap position in [0,1) and ammo), slots, free trays, phase
  (Normal / Finale / Won / Lost), elapsed ticks.
- `SimConfig` : tick length (e.g. 1/60 s), lap duration, finale speed
  multiplier, park delay, cell firing resolution. All values from
  MECHANICS section 11 as defaults.
- `SimInput` : a tap at a tick: `LaunchFromQueue(column)`,
  `LaunchFromSlot(index)`, `UseBooster(kind, args)`.
- `Sim.Step(state, inputs)` : advances one tick. Order per tick:
  1. Apply inputs (validity checked: tray free, front row, group
     launchable per D20, not locked, slot occupied...). Invalid inputs
     are ignored and reported, never fatal.
  2. Move shooters along the lap by `speed * dt`.
  3. For each shooter, for each cell boundary crossed this tick, cast the
     perpendicular ray and resolve hits (I2).
  4. Shooters reaching lap end: ammo 0 -> removed; ammo > 0 -> park in a
     slot (group needs group-size free slots) or, in Finale, continue
     lapping. No slot -> phase = Lost with LossReason.OutOfSpace.
  5. Finale trigger (rule selected in SimConfig: RemainingAtMostSlots
     (default, D19), RemainingAtMostTrays (reference) or QueueEmpty)
     and phase Normal -> phase = Finale, speed x2.
  6. Board empty -> phase = Won.
  7. Stall check (D15): when a full lap has passed with zero hits, and on
     a continue tick, run `StallDetector.IsStalled(state)`: a BFS
     over (queue index per column, shooters on conveyor vs slots) with
     moves park / relaunch / launch-from-front-row (link rule applied),
     looking for any reachable launch of a Shooter whose Color is in the
     exposed set E (first visible Color along each ray from all four
     edges), with a Vanish move for all-zero groups; the shortcut and the
     exact move set are in docs/Modules/02-simulation.md. Boosters are
     not moves (D23). If stalled -> phase = Lost with LossReason.Stall,
     presented as "Locked". The search is bounded by
     MaxStallSearchStates; at the bound the state counts as not stalled
     (D63).
- Events: the sim emits a compact event list per tick (CubeDestroyed,
  ShooterLaunched, ShooterParked, ShooterVanished, SlotsFullWarning,
  FinaleEntered, Won, Lost). Runtime consumes events; it never
  inspects sim internals to decide what to animate.
- Determinism: integers and fixed-point where positions are compared
  against cell boundaries; no floating accumulation across ticks (store
  lap position as integer sub-cells). Same inputs -> same event list. A
  test asserts this by replaying recorded input logs.

Lap geometry: the lap is a 1-D parameter. Cell crossings are precomputed
per level: for each edge, the lap-parameter intervals that correspond to
each board column/row. Firing resolution is "once per cell interval
entered", which matches the measured cadence and makes the rule
independent of frame rate.

## 4. Solver

A library on top of Simulation. It answers three separate questions, and
each is a separate API so we never again blur "solvable" with "playable"
(the Gate Rush lesson):

- `Validate(level)` : I1 and structural checks. Cheap, always run.
- `Playable(level, policy)` : run the sim with a scripted policy and
  report whether it reaches Won without Lost. Policies:
  - Greedy: launch the front-row shooter whose color currently has the
    most exposed cubes; relaunch parked shooters first.
  - Patient: like Greedy but never launches when free slots < N.
  - Random seeds: K random policies for a rough success rate.
- `Pressure(level)` : difficulty metrics from the Playable runs: max
  slots used, min free trays, number of forced waits, time to finale,
  total level time, stall events (laps with zero hits while no Tray is
  free, see MECHANICS 7.1); plus static metrics from the board alone:
  per-color layer depth (how many other colors must be cleared before a
  color is reachable from each edge), per-color exposure at start, and
  trapped remainder per color (Ammo the front-most Shooter of that color
  would keep after clearing everything currently exposed, weighted by
  the depth of the cubes it still needs; see MECHANICS 13). These feed
  the level editor's difficulty readout.

The solver is not a search over all tap sequences; it is a set of
deterministic policy replays. If a level needs exhaustive search to be
proven playable it is too hard for a player, which is itself the answer.

## 5. Meta

- Wallet (coins), Hearts (count, max, regen timer, unlimited-until),
  BoosterInventory, Progression (highest level, per-level best),
  RewardRules (40 per win, ad x2, continue price steps, booster unlock
  levels), DailyRewards.
- Event framework: an event is data (id, start and end time, progress
  rule, reward table); Pixel Pass and Win Streak are the first two, Pixel
  Race optional (D24). A RewardQueue collects rewards for presentation;
  a StreakWarning lists what a give-up or loss would cost.
- Pure rules with injected clock; Platform provides persistence.
- Scope is D24.

## 6. Platform

Interfaces in Platform:
- `ISaveStore`: the Meta snapshot as JSON (`TextSaveStore` in
  Serialization). The snapshot and the settings record sit on
  `ITextStorage`: localStorage with PlayerPrefs behind it in a WebGL
  build, PlayerPrefs in the Editor (D88).
- `IClock`: the device clock, with the browser's time zone on WebGL.

There are no ads, haptics or analytics; the ad buttons are a demo wait.

## 7. Runtime (Presentation)

- One scene for gameplay, one for menus, additive loading. The Menu
  scene is never unloaded; its AppRoot owns the clock, the save store
  and MetaSession, and the Game scene reports results back to it.
- Screen logic lives in UI-free presenters (LoopBlast.UI); views are
  code-drawn sprites with hand-written hit tests, no uGUI.
- Board: cubes rendered as sprites with a single material and a
  per-instance color (SpriteRenderer + MaterialPropertyBlock or a custom
  instanced mesh). 400 cubes with per-hit pop VFX must stay well under
  frame budget on mid Android.
- Object pools for cubes, projectiles, pop particles, shooters.
- Shooters: a `ShooterView` follows the sim's lap parameter mapped to the
  conveyor spline; projectile VFX is spawned on `CubeDestroyed` events.
- Finale: speed change via a tween on the view-side speed, triggered by
  `FinaleEntered`; the sim's speed is already x2 the same tick.
- Input: single tap; hit-test queue columns and slots; forward to sim as
  `SimInput`. No gameplay logic in input code.
- Juice checklist: cube pop + small debris, shooter squash on launch and
  land, slot red flash, finale speed-up whoosh, super shooter flyover with
  sequential cube bursts, camera pull-back for super shooter.

## 8. Level Editor

Lives in LoopBlast.Editor as a Unity EditorWindow (no in-game editor,
see D6). The painting, import, queue generation and validation logic is
a UI-free core class so the window stays thin and testable.

Inputs:
- Pixel paint: palette picker, pencil, fill, eraser, rectangle, resize
  board, mirror. Paints `ColorId` cells directly. Board elements are
  placed with their own tools as each type lands.
- Image import: PNG -> grid. Palette is defined by the designer first;
  pixels are matched to the nearest palette entry and anything beyond a
  tolerance is flagged, never silently merged (colors are exact, see
  MECHANICS section 3).

Queue authoring:
- Auto-generate: split each color's Hit Demand into 10/20/30/40/50
  chunks by a chosen profile (many small / few large / mixed), lay them
  out in N columns, then mark Hidden and Linked entries by hand or by
  percentage.
- Manual edit of any cell: color, ammo, hidden flag, lock, link
  membership.

Content production:
- Level content is produced in collaboration, as Gate Rush levels were:
  pixel art and queue drafts are generated in chat as text grids or PNG
  files against the level's palette, imported through the editor,
  validated by the live panel, then tuned by hand and play-tested.
- Text grid format for drafts: one character per cell, `.` for empty,
  one letter per palette entry, e.g. `..PPCC..`.

Live panel (updates on every edit):
- Validator errors (I1 per color with the exact delta).
- Playable result per policy, with the event timeline of the failing run
  when it fails.
- Pressure metrics.
- One-click "play this level" in the Editor.

## 9. Testing

- Core: validator cases, serialization round-trip.
- Simulation: rule tests per MECHANICS section (ray stops at first cube,
  no ammo spent on other colors, park/vanish, slots full warning vs loss,
  finale trigger and exit-closed behaviour, linked group slot usage,
  determinism replay).
- Solver: Level 1 reference data must validate and be Playable under
  Greedy.
- Runtime: play-mode smoke test only.

## 10. Platform Targets

- WebGL: itch.io build, main public link. Compression gzip
  (D94), 2D renderer, no threads.
- Android: deferred (D54); built, with haptics and on-device profiling,
  only if a studio asks. Min API per Unity default, portrait locked,
  60 fps target on mid-range devices. Until then feel and performance
  on phones are checked in the phone browser.
- Aspect handling: 9:16 reference, safe-area aware HUD, board scaled to
  fit the conveyor's inner rect on any aspect.

## 11. Working Model

- Design decisions are made in chat and recorded in DECISIONS.md.
- Implementation is done by Claude Code inside Rider from English prompts
  written in chat; plans and reports as plain text, no tables.
- Code, commits, PRs in English; commit titles with type prefixes; no AI
  attribution lines.
- Docs-only changes go to main; code changes get a branch and PR.
- Roadmap order is followed as recorded; phases are not reordered
  mid-project.
