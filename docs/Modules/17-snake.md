# Module 17 - Snake

Phase 6 of docs/ROADMAP.md. A bending element of one Colour laid
through Board Cells as a path from a head to a nest. Every hit removes
the Cell at the head end, so the Snake retracts into its nest (D31,
D44). It behaves like a Door that can bend.

Read first: docs/MECHANICS.md section 3.1 (Snake); docs/DECISIONS.md
D21, D31, D37, D40, D43, D44; the Resolved sections of Modules 10, 13,
14, 15 and 16; the current ElementType, BoardElement, ElementRules,
HitDemand, LevelValidator, LevelDto, LevelMapper, LevelJson, Sim
(element hits, Door retraction, Key release, Surprise reveal), SimEvent,
BoardView, ExposureMap, StallDetector, StaticMetrics, the Level Editor
core and window (Element tool, selection, mirror, resize), BoardRenderer,
DoorView, ElementView.

## Responsibility

- Snake data, rules, JSON, validator, simulation, editor and view.
- Retraction from the head end, one Cell per hit; freed Cells empty.

## Out of scope

Shooter Tube, Ice Block, Pipe colour chains (Modules 18-20); final art.

## Core

- `ElementType.Snake` appended (explicit value).
- A Snake has a Colour and an ordered path of Cells (Cells[0] = head,
  last = nest). Its bounding rectangle is derived from the path, not
  stored. Report how BoardElement carries a path (a Cells list for
  Snakes; Hard Pixel, Door, Pipe, Key and Wall keep their rectangle).
- ElementRules: blocks every ray, accepts its own Colour, Hit Demand =
  path length (nest included). Hit count is not stored.
- Validator, new codes: SnakePathBroken (two consecutive Cells not
  orthogonally next to each other), SnakeSelfOverlap (a Cell twice),
  SnakeTooShort (fewer than 2 Cells: a head and a nest). Bounds and
  overlap with Cubes or elements use the existing codes.

## Serialization

- Element type "snake" with color and a new optional `path` field:
  a list of { x, y } from head to nest. x, y, width, height are written
  as the bounding rectangle (or as for Keys if simpler; report). Files
  without Snakes stay byte-identical (mirror classes or the splice
  approach used for "surprise"; report which).

## Simulation

- A Snake Cell is occupied while it is still part of the Snake. Hit rule
  as Door: a ray of the Snake's Colour whose first occupied Cell is a
  Snake Cell takes one hit per Cell crossing, from any edge.
- Each hit removes the Cell at the head end (the hit Cell itself may
  stay): ElementHit as today, then SnakeRetracted(Tick, ElementId,
  FreedCell, NewLength). The last hit removes the nest and emits
  ElementRemoved instead.
- Freed Cells are empty at once and count for Key release and Surprise
  reveal in that tick.
- Exposure, stall check, win and solver: no special case beyond the
  occupancy change; confirm.
- Super Shooter leaves Snakes in place (D40).
- StaticMetrics: Snake Cells are Cells of its Colour at full length.

## Level Editor

- Element tool type dropdown gains Snake. A drag draws the path from
  the press Cell (the nest) to the release Cell (the head), following
  the Cells the cursor enters; moving diagonally inserts the needed
  orthogonal step; stepping back onto the previous Cell removes the
  last Cell (backtracking). Crossing the path or an element is refused
  for that Cell. Cubes under the path are cleared in the same undo step.
  A click alone makes nothing (at least 2 Cells).
- Selected Snake fields: colour; a "Reverse" button that swaps head and
  nest (one undo step).
- Module 11 selection: move, copy and paste carry the path; mirror and
  resize transform it.
- Canvas: the path drawn as a connected band in the Colour, a darker
  square at the nest, a small mark at the head.

## View

- SnakeView: one pooled sprite per Cell (or a simple band), joined
  visually, a head marker on Cells[0] of the current path and a darker
  nest block on the last Cell. The view follows SnakeRetracted: the
  freed head Cell hides and the head marker moves to the next Cell
  (short lerp, named constant, about 0.1 s). ElementRemoved hides the
  rest.

## Test level

Assets/Resources/Levels/dev_snake.json: inspired by Level 100. A Snake
winding around a small picture with its head inside and its nest near
an edge, plus a short Snake of another Colour with a bend. I1 holds; all
default policies win. dev_ levels are test fixtures; do not save edits
to them.

## Tests

- Rules and HitDemand: path length, nest included.
- Validator: SnakePathBroken, SnakeSelfOverlap, SnakeTooShort.
- Serialization: round trip, old files byte-identical.
- Simulation: a hit on a middle Cell removes the head Cell; a hit on the
  nest when it is the only Cell removes the Snake; one hit per crossing
  along a straight run; other Colours blocked; freed Cell releases a
  Key and reveals a Surprise Cube in the same tick; Super Shooter leaves
  the Snake.
- Solver: dev_snake with HitDemandMatches.
- Editor core: draw a bent path with backtracking, refuse a crossing,
  Reverse, move and paste keep the path, mirror transforms it, undo.

## Exit check (owner)

1. Zero compile errors and warnings; tests green, count reported.
2. Validate All Levels: all OK, including dev_snake. Solver Report: no
   HIT DEMAND MISMATCH.
3. Level Editor: draw a bent Snake, backtrack, try to cross it, Reverse,
   move and undo.
4. Play dev_snake: hits anywhere on the Snake shorten it from the head;
   the nest is hit last; freed Cells let rays through.
5. WebGL build: needed.

## Report format

Plain text: files created and modified, the path data shape and JSON,
the new event and validator codes, the editor drawing rules, named
constants, test count, owner steps in order, deviations with reasons.

## Resolved during implementation

- Plan answers: in a file with a Snake every element writes
  housingAtStart and path ("path": [] on non-Snakes); the path is the
  source of truth and the rectangle and hitCount are recomputed on read
  (no throw on mismatch; an empty path throws); a diagonal drag step
  inserts the horizontal step first, vertical if refused; no hit number
  on a Snake.
- ElementType.Snake = 5. BoardElement.Snake(id, color, path) with a
  private constructor; the rectangle constructors throw for Snakes.
  ElementRules.HasColorAndHitCount split into HasColor and
  HasStoredHitCount; SnakeHeadIndex returns the current head (the plan's
  SnakeFreedIndex). BoardView.SnakeLength(id).
- JSON mirrors: the full element shape is reused for Snake files; new
  ElementWithoutPathDto, LevelWithoutPathDto and
  LevelWithoutLockedOrPathDto for Door files without Snakes. The old
  byte-identity test now includes a Snake.
- Editor: SnakePathBuilder (pure, tested) holds the drawing rules;
  CreateSnake, Reverse; RequirePlaceable, ClearCubesUnder, selection
  touch tests and erasing work Cell by Cell for Snakes. BoardSelection
  names an element by its rectangle plus its top-most, then left-most
  Cell. Resize drops a Snake if any Cell is cut; mirrors keep the head
  first. DraftElement's rectangle constructor and WithHitCount throw
  for Snakes.
- Constants: SnakeRetractSeconds 0.1, SnakeNestDarken 0.55 (game) and
  0.45 (canvas), SnakeHeadMarkFraction 0.4, SnakeHeadMarkColor #1A1A1E,
  SnakeBandFraction 0.7, Sorting.SnakeNest 11, Sorting.SnakeHead 12.
- dev_snake: 14x14 flower (pink 30, yellow 10 Cubes), green Snake of 30
  Cells (head (8, 6), nest (5, 12)), blue Snake of 10 Cells with one
  bend (nest (8, 12)); 3 columns of 8 Shooters of 10.
- Super Shooter on a Colour with only Snakes is rejected
  (ColorNotOnBoard); Snakes are never swept (D40, ASSUMED until seen).
- 1249 tests green; WebGL checked with and without Development Build.
