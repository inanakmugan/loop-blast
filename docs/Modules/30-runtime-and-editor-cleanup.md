# Module 30 - Runtime and Editor cleanup

Phase 8, after Module 29 and before level tuning (Module 31) and the
screens (docs/ROADMAP.md). Closes the Runtime and Editor findings of the
two code reviews (docs/portfolio/CODE-REVIEW-2.md and the first review's
list in the ROADMAP), adds the Module 29 follow-ups for the view, and two
readability limits for big Boards. No rule changes; play looks the same
except where listed.

Read first: docs/DECISIONS.md D18, D49-D55, D61, D62, D63, D64;
docs/portfolio/CODE-REVIEW-2.md M4, M5, L5, L6, R1, R3, R4, R6, R7, R8
and section 3 (dead code, duplication); docs/LESSONS.md; the Resolved
sections of Modules 21, 22, 24, 27, 28 and 29; docs/ARCHITECTURE.md
section 9 (tests); the current SpriteLibrary, GameBootstrap, SimDriver,
SimConfig, GameView, BoardRenderer, QueueView, BotView, TubeView (or
wherever Tube entries are drawn), LinkConnectorView, SnakeStrip,
EffectCurves, ElementMarks.CountFitRule, ShotEffects, RefillFlights,
EffectsConfig and its Apply Defaults command, the Sim event types,
BuildGameplaySprites, DraftRecovery and PixelImport.

## Responsibility

Runtime and Editor code that follows the project rules (no mutable
statics, no magic numbers, the view never diffs state, nothing created
during play) with no visible change except the items marked "visible".

## Out of scope

Splitting GameView or BoardRenderer; tests for the Editor menu commands;
merging the Editor and Runtime level catalogs; Undo history across a
domain reload; level content (Module 31); menus and screens. Record a
proposal in the report if a fix makes one of these obvious.

## 1. Runtime rules

- R1: SpriteLibrary becomes an instance. GameBootstrap creates it,
  passes it to the views that need it and releases it; no static fields
  or static properties remain. The Level Editor and menu commands that
  use it create their own instance.
- R3: the remaining curve-shape literals (EffectCurves, LinkConnectorView
  0.75, SnakeStrip) become named EffectsConfig fields with today's
  values as defaults.
- R7: the palette is parsed once per level into a Color array; no
  ParseHex call in per-frame or per-shot code.
- R8: refill flight sprites and link connector bars are pooled when the
  level is built, sized from the level (Pipe stage capacities, link
  groups). Nothing is instantiated during play; report the pool sizes.
- R6 (view side): QueueView no longer calls the allocating
  QueueState.GroupOf on every Queue event.
- Duplication: one reject-shake function for BoardRenderer and QueueView;
  one link body half-size for GameView and QueueView.
- Dead code: BotView.ShowSuper(Vector2, float).

## 2. Event payloads (R4)

- The view never compares its drawn state with the simulation to decide
  what to animate. QueueView.StartShifts and BoardRenderer's refill
  check read event payloads instead.
- Where a payload lacks the data (for example the row an entry slides
  from, or that a Cube appears by refill), the Simulation event gets the
  field. This is the only Simulation change in the module: event
  payloads only, no rule change, determinism tests green, CI list
  updated if a test file is added.
- Tube vanish (visible): when a Tube's shown Shooter vanishes at 0 Ammo
  and the Tube shows its next one, TubeAdvanced carries what the view
  needs to play the vanish flash for the old Shooter (Module 29 removed
  the ShooterRemoved event there).

## 3. Frame stepping and end of level

- M5 (D64): MaxStepsPerFrame becomes a SimConfig field, default 4. Below
  the matching frame rate the game slows down instead of catching up.
  SimConfig.asset gets the field through a menu command that compares
  before it saves; the resave also drops the orphan trayCount and
  slotCount keys (Module 29).
- M4: on the tick the level ends, the view keeps the last interpolation
  alpha; no Bot steps back on the Won or Lost frame.
- Stall check in play: report how often the stall search runs in a normal
  level and its allocation per run, as a note for the device pass (D55).

## 4. Readability limits on big Boards (visible)

- Count ceiling: an element count (Pipe, Hard Pixel, Ice, Plank, Door
  housing) is never taller than it is on a 4-Cell element of the same
  Board. The 4 is an EffectsConfig field (countMaxElementCells). The
  existing floor and fit rules stay; the ceiling is part of
  ElementMarks.CountFitRule, so the Level Editor warnings use it too.
- Projectile floor: projectiles have a minimum world size
  (EffectsConfig projectileMinWorldSize) so shots stay visible on 30x30
  and 40x40 Boards. The owner's current projectile size stays the base
  value. Propose a floor from dev_big40 in the plan.

## 5. Editor

- L5: Build Gameplay Sprites builds the new number font first and swaps
  it in only when it succeeded; the font asset keeps its GUID. A failure
  leaves the old font in place and logs the reason.
- L6: DraftRecovery.Read catches every exception, deletes the bad draft
  file and logs it, so the window always finishes OnEnable. PixelImport
  flags a pixel that is within tolerance of two palette entries at the
  same distance instead of picking one silently.

## 6. Play Mode smoke test

- A Play Mode test assembly (Unity only, not in the CI list) loads the
  game scene, starts level_001 and plays a recorded input list to Won in
  accelerated time, failing on any logged error or exception.
- Assembly definition created as a file; Unity generates its .meta.

## Configuration

Every new value is a named SimConfig or EffectsConfig field with today's
behaviour as its default, validated, and covered by the existing Apply
Defaults commands (or a new one under Loop Blast > ... that compares
before it saves).

## Tests

- Edit Mode: count fit with the ceiling (a 6x6 and an 8x8 Pipe on
  dev_pipe_sizes get the 4-Cell size; small elements unchanged);
  projectile size helper (floor wins on a 40x40 Board); event payload
  tests for the new fields; frame stepping helper (steps per frame capped
  by the config value); PixelImport tie flagged; DraftRecovery with a
  corrupt file; SpriteLibrary has no static state (reflection test).
- Play Mode: the smoke test above.
- Existing tests green; determinism tests unchanged; level files
  byte-identical.

## Exit check (owner)

1. Zero compile errors and warnings; Edit Mode and Play Mode tests green,
   counts reported; CI green on the PR.
2. Validate All Levels and the Solver Report: all OK, results unchanged.
3. dev_pipe_sizes and dev_big40_elements: big Pipe and Hard Pixel counts
   no larger than on a 4-Cell element; small elements as before.
4. dev_big40: projectiles visible; desktop FPS noted.
5. A Tube level (dev_tube): a shown Shooter at 0 Ammo plays its vanish
   flash, then the next one rises.
6. Win and lose a level: no Bot jumps back on the last frame.
7. Run Build Gameplay Sprites: the number font is rebuilt and the game
   still shows counts.

## Report format

Plain text: files created and modified, each fix with its test, the new
config fields with defaults, the event fields added, pool sizes, the
proposed projectile floor, stall search frequency and allocation in
play, test counts, owner steps in order, deviations with reasons.
