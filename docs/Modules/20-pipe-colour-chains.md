# Module 20 - Pixel Pipe colour chains

Phase 6 of docs/ROADMAP.md, its last module. Pipes gain an ordered list
of colour stages (D47). A single-colour Pipe becomes a one-stage chain,
so existing levels keep working.

Read first: docs/MECHANICS.md section 3.1 (Pixel Pipe); docs/DECISIONS.md
D21, D22, D38, D40, D43, D46, D47; the Resolved sections of Modules 14,
16 and 19; the current BoardElement, ElementRules, HitDemand,
LevelValidator (Pipe codes, IceUnbreakable), LevelDto, LevelMapper,
LevelJson, BoardView (live Pipe table, RefillCube), Sim (RefillFromPipe,
Super Shooter Pipe drain), SimEvent, StallDetector, StaticMetrics, the
Level Editor core and window (Element tool, element fields,
DraftElement, DraftSnapshot), PipeView, GameView.

## Responsibility

- Pipe stages in Core, JSON, validator and HitDemand.
- Refill by the current stage, stage changes, several Pipes of one
  Colour.
- Super Shooter drains only the current stage.
- Editor stage list and view.

## Out of scope

The Level 119 refill of earlier destroyed Cells after a recolour (D47);
Phase 7 effects.

## Core

- A Pipe carries an ordered list of stages (Colour, capacity >= 1).
  Report the shape. Its Colour and HitCount as seen by older code are
  the first stage and the total; say where that matters.
- HitDemand: each stage's capacity is added to its own Colour.
- Validator: PipeColorTwice is removed. PipeWithoutCubes is checked per
  stage (a stage whose Colour has no Cube on the Board). New
  PipeStageInvalid for a stage with capacity < 1 or a Colour not in the
  palette. IceUnbreakable (D46) adds the total capacity of every Pipe.

## Serialization

- Element type "pipe" gains an optional `stages` list of { color,
  capacity } in order. A one-stage Pipe keeps today's form (color and
  hitCount, no "stages" key), so existing files stay byte-identical.
  Report the mirror or splice approach.

## Simulation

- BoardView keeps, per Pipe, the current stage index and the capacity
  left in it; the live table maps a Colour to the Pipes whose current
  stage has that Colour.
- Refill: when a Shooter's hit destroys a Cube of Colour C, the nearest
  live Pipe whose current stage is C refills it (squared distance from
  the Cube to the Pipe's centre Cell, ties to the lower element id).
  CubeRefilled as today with the stage capacity left and the total left
  (report the event shape).
- When the current stage reaches 0 the Pipe moves to the next stage in
  the same step: PipeStageChanged(Tick, ElementId, NewColor,
  TotalLeft). After the last stage it is removed (ElementRemoved).
- Super Shooter (D43, D47): for every live Pipe whose current stage has
  the chosen Colour, that stage's capacity left is added to the amount
  owed and the Pipe moves to its next stage (PipeStageChanged), or is
  removed if it was the last. Stages of other Colours stay. A Pipe that
  moves into a stage of the swept Colour is not drained a second time in
  that sweep (report and test the rule chosen; the simplest is to drain
  once per Pipe per sweep).
- Ice (D46): unchanged; refilled Cubes destroyed again still count.
- StallDetector and StaticMetrics: confirm or describe changes (the
  exposed set does not involve Pipes; a stage change can make a new
  Colour refillable).

## Level Editor

- Selected Pipe fields: a stage list (Colour popup and capacity per
  stage, Add copies the last stage, Remove, Up, Down; at least one
  stage), one undo step per change. The total is shown.
- New Pipe: one stage of the selected palette Colour with the default
  capacity (unchanged).
- Canvas: the Pipe drawn in its first stage Colour with the total; a
  thin strip of the following stage Colours along its bottom edge.

## View

- PipeView shows the current stage Colour and the total left. On
  PipeStageChanged the block changes Colour with a short flash (named
  constant, about 0.2 s). The refill flight starts from the Pipe that
  refilled the Cube.

## Test level

Assets/Resources/Levels/dev_pipe_chain.json: inspired by Level 99. Two
Pipes in opposite corners, both starting with the same Colour, with
three or four stages each, over a picture that holds every stage
Colour. I1 holds; all default policies win. dev_pipes stays unchanged.
dev_ levels are test fixtures; do not save edits to them.

## Tests

- HitDemand and validator: stages added per Colour; PipeColorTwice gone;
  PipeWithoutCubes per stage; PipeStageInvalid; IceUnbreakable with
  chain totals.
- Serialization: chain round trip; single-stage Pipes and old files
  byte-identical.
- Simulation: refill by the current stage only; stage change at 0;
  removal after the last stage; two Pipes of one Colour, the nearer one
  refills, a tie goes to the lower id; Super Shooter drains only the
  current stage and the Pipe moves on; Ice count with chains.
- Solver: dev_pipe_chain with HitDemandMatches; dev_pipes unchanged.
- Editor core: add, remove and reorder stages, undo, snapshot round
  trip.

## Exit check (owner)

1. Zero compile errors and warnings; tests green, count reported.
2. Validate All Levels: all OK, including dev_pipe_chain. Solver Report:
   no HIT DEMAND MISMATCH.
3. Level Editor: give a Pipe three stages, reorder them, watch the
   Hit Demand lines change, undo.
4. Play dev_pipe_chain: each Pipe changes Colour when its stage runs
   out and its number only drops; when both show the same Colour, the
   nearer one refills; Super Shooter on the current Colour moves the
   Pipe to its next stage.
5. Play dev_pipes: unchanged.
6. WebGL build: needed.

## Report format

Plain text: files created and modified, the stage data shape and JSON,
the refill choice between Pipes, the new event and validator code, the
Super Shooter rule for chains, named constants, test count, owner steps
in order, deviations with reasons.

## Resolved during implementation

- Plan answers: Super Shooter drains every stage of the chosen Colour
  in every Pipe, current and later (D48); PipeStageInvalid only for
  Pipes with two or more stages, one-stage Pipes keep today's codes;
  back-to-back stages of one Colour are allowed.
- New Core PipeStage (Colour, capacity); BoardElement.Stages and the
  BoardElement.Pipe factory; the old constructor gives a one-stage
  Pipe. Older code sees the first stage's Colour and the total.
- BoardView: per-Pipe stage index and capacity per stage; LivePipeOf
  replaced by LivePipesOf and NearestLivePipe (squared integer distance
  to the centre Cell X + (Width-1)/2, Y + (Height-1)/2, ties to the
  lower id); PipeStageIndex, PipeStageLeft (also per stage) and
  PipeCurrentColor. CubeRefilled carries StageLeft and TotalLeft.
  PipeStageChanged is also emitted in a sweep when only a later stage
  was drained (same Colour, new total); the view flashes only on a
  Colour change.
- JSON: "stages" only on chain Pipes; chain levels use the full shape;
  existing mirrors now use ElementWithoutStagesDto so Snake and Tube
  levels are unchanged.
- Editor: DraftPipeStage, stage tools in ElementTools; the stage list is
  stacked (one popup, capacity, Up/Down/Remove per stage) because one
  row did not fit; canvas strip PipeStageStripFraction 0.2. View:
  PipeStageFlashSeconds 0.2, flash white.
- dev_pipe_chain: 16x16 rings green 36, orange 28, dark green 20,
  yellow 16; Pipe 0 green 12 / orange 6 / dark green 10 / yellow 2,
  Pipe 1 green 12 / orange 6 / yellow 2; a Cube on x + y = 15 tests the
  tie; all default policies win.
- 1431 tests green (estimated by Claude Code; confirm); WebGL checked.
  Phase 6 complete.
