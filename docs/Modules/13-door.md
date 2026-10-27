# Module 13 - Door

Phase 6 of docs/ROADMAP.md. The third element type on the Module 10
layer: a straight bar of one Colour with its own hit count that
retracts toward its housing as it is hit (D31, D37).

Read first: docs/MECHANICS.md section 3.1 (Door); docs/DECISIONS.md
D21, D31, D32, D37; the Resolved sections of Modules 10, 11 and 12; the
current ElementType, BoardElement, ElementRules, HitDemand,
LevelValidator, LevelDto, LevelMapper, Sim (element hits), SimState,
SimEvent, BoardView, ExposureMap, StaticMetrics, SuperShooterSweep,
the Level Editor core and window (Element tool, element fields,
SelectionTools), BoardRenderer and ElementView.

## Responsibility

- Door data, rules, JSON, validator, simulation, editor and view.
- Retraction: the occupied Cells shrink toward the housing as hits
  drop; freed Cells become empty.

## Out of scope

Pipes, Surprise Pixels, Walls, Snakes (Modules 14-16); final art.

## Core

- `ElementType.Door` appended (explicit value).
- A Door is a 1-Cell-thick straight line: its rectangle has width 1 or
  height 1 (a 1x1 Door is allowed). It has a Colour, a hit count and a
  housing end: `HousingAtStart` (true = the left end of a horizontal
  Door or the top end of a vertical one; report the field shape). For
  a 1x1 Door orientation does not matter.
- ElementRules: blocks every ray, accepts its own Colour, Hit Demand =
  hit count.
- Pure function `DoorLength(length, hitsLeft, hitCount)` =
  ceiling(length x hitsLeft / hitCount) in integer arithmetic, 0 when
  hitsLeft is 0, at least 1 otherwise. Pure function for the occupied
  Cells given the current length (the ones nearest the housing).
- Validator: DoorShape (neither width nor height is 1); hit count < 1
  uses the existing ElementHitCountInvalid.

## Serialization

- Element type "door" with color, x, y, width, height, hitCount and a
  new optional `housingAtStart` (bool). Report how the optional field is
  written so files without Doors stay byte-identical (mirror classes as
  in Modules 10 and 12).

## Simulation

- A Door Cell is occupied only while it is within the current length.
  Hit rule as Hard Pixel: a ray of the Door's Colour whose first
  occupied Cell is a Door Cell takes one hit per Cell crossing, from any
  edge (D37).
- After a hit, the new length is computed; Cells beyond it (the end
  opposite the housing) are freed in the same tick and become empty.
  Event ElementHit as today; new event DoorRetracted(Tick, ElementId,
  NewLength) when the length changes. At 0 hits the existing
  ElementRemoved.
- Freed Cells count for Key release (Module 12) in the same tick.
- Exposure, stall check and win: no special case beyond the occupancy
  change; confirm or describe.
- Super Shooter removes Doors of its Colour (D32).
- StaticMetrics treats Door Cells like Hard Pixel Cells (full length at
  the start).

## Solver

- Hits include Door hits; HitDemandMatches covers them. dev_doors won by
  the default policies.

## Level Editor

- Element tool type dropdown gains Door. A drag draws a straight line:
  the line follows the longer axis of the drag (a 1-thick preview),
  the press Cell is the housing end. A click makes a 1x1 Door.
- Element fields for a selected Door: colour, hit count, and a "Flip
  housing" button (one undo step). New Door hit count default = 2 x
  length (named constant for the factor).
- Move, copy, paste and delete work through the Module 11 selection
  like any element; a pasted or moved Door keeps its housing end.
- Canvas: the Door drawn as a bar in its Colour, a darker square at the
  housing end with the hit count.

## View

- ElementView / BoardRenderer: a bar sprite in the Door's Colour over
  its current Cells and a housing sprite (darker square) at the housing
  end, just outside or on the end Cell (report which reads better);
  TMP number with hits left on the housing.
- On DoorRetracted the bar shrinks toward the housing with a short
  lerp (named constant, about 0.15 s); on ElementRemoved bar and
  housing hide. The view follows the events; it never computes length
  on its own.

## Test level

Assets/Resources/Levels/dev_doors.json: inspired by Level 82. Three
horizontal Doors stacked on the bottom rows (opened from the outside
in), one vertical Door on a side, two or three colours, a Key is not
needed. I1 holds; all default policies win. dev_ levels are test
fixtures; do not save edits to them.

## Tests

- DoorLength: full at the start, proportional, ceiling, 1 before the
  last hit, 0 at the end; hit count smaller than length.
- Validator: DoorShape; hit count < 1.
- Serialization: Door round trip with both housing ends; old files
  byte-identical.
- Simulation: hits from the edge along the Door and from a side edge
  into its end Cell; Cells freed from the far end; a ray passes through
  a freed Cell in the next crossing; stacked Doors opened outside in;
  Super Shooter removes a Door; a Key behind a Door released when the
  Door frees the last blocking Cell.
- Solver: dev_doors with HitDemandMatches.
- Editor core: create from a drag (axis and housing end), flip housing,
  move and paste keep the housing end, undo.

## Exit check (owner)

1. Zero compile errors and warnings; tests green, count reported.
2. Validate All Levels: all OK, including dev_doors. Solver Report: no
   HIT DEMAND MISMATCH.
3. Level Editor: draw a horizontal and a vertical Door, flip a housing,
   change the hit count, move and undo.
4. Play dev_doors (Editor or Development Build list): Doors shrink
   toward their housing as they are hit, the number on the housing
   drops, freed Cells let rays through, the outer Door goes first.
5. WebGL build: needed.

## Report format

Plain text: files created and modified, the Door data shape and JSON,
the length function, the new event, named constants, test count, owner
steps in order, deviations with reasons.

## Resolved during implementation

- Plan answers: Mirror H flips the housing of horizontal Doors and
  Mirror V of vertical ones; the hit count field is hidden while Door is
  the chosen type (a new Door starts at 2 x length); a drag tie goes
  horizontal; the housing is drawn on the end Cell in canvas and game;
  the last hit emits only ElementRemoved; in files with a Door every
  element writes housingAtStart; Flip housing is disabled for a 1x1
  Door; ElementType.Door = 2.
- BoardElement.HousingAtStart (9-argument constructor; the 8-argument
  one passes false). ElementRules.DoorLength computes in long;
  ElementRules.DoorCellRange returns (Start, Count) into Cells so the
  simulation allocates nothing. BoardView keeps each Door's length
  (public DoorLength, internal RetractDoor); freed Cells leave the
  occupancy grid, so rays, exposure, the stall check and Key release
  needed no change.
- JSON: mirror classes ElementWithoutHousingDto, LevelWithoutHousingDto
  and LevelWithoutLockedOrHousingDto; LevelJson.Write picks one from
  "has elements / has Locks / has Doors"; reflection tests keep them in
  step.
- Constants: DoorHitCountPerCell 2, DoorRetractSeconds 0.15,
  DoorHousingDarken 0.55 (game) and 0.45 (canvas), Sorting.DoorHousing
  11 (ElementText moved to 12). The bar uses the plain palette Colour;
  only the housing is darker.
- dev_doors: full-width stacked Doors let the side edges hit their end
  Cells, so the outer Door went last. The stacked Doors are 8 Cells
  (columns 1-8) with yellow Cubes at column 0 and a full-height vertical
  Door in column 9; the outer Door is hit first from the bottom. Strict
  outside-in order cannot be forced: a partly retracted outer Door
  already exposes the middle one in the freed columns.
- ElementTools.Create with type Door still builds a rectangle; the
  window uses CreateDoor, and DoorShape catches anything else.
- 1021 tests green; WebGL checked with and without Development Build.
