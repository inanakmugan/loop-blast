# Module 14 - Pixel Pipe (single colour)

Phase 6 of docs/ROADMAP.md. The fourth element type on the Module 10
layer: a 3x3 block of one Colour that puts destroyed Cubes of its Colour
back in place until its capacity runs out (D22, D38). Colour chains are
Module 20.

Read first: docs/MECHANICS.md section 3.1 (Pixel Pipe); docs/DECISIONS.md
D21, D22, D32, D38; the Resolved sections of Modules 10, 12 and 13; the
current ElementType, BoardElement, ElementRules, HitDemand,
LevelValidator, LevelDto, LevelMapper, LevelJson, Sim (Cube destruction,
element removal, Key release), SimState, SimEvent, BoardView,
ExposureMap, StallDetector, StaticMetrics, SuperShooterSweep, the Level
Editor core and window (Element tool, element fields), BoardRenderer,
ElementView, GameView.

## Responsibility

- Pipe data, rules, JSON, validator, simulation, editor and view.
- Refill: a destroyed Cube of the Pipe's Colour comes back in the same
  Cell at once, capacity -1; the Pipe disappears at 0.

## Out of scope

Colour chains and the refill of earlier destroyed Cells after a
recolour (Module 20, OQ13); Surprise Pixels, Walls, Snakes (Modules
15 and 17); final refill effects (Phase 7).

## Core

- `ElementType.Pipe` appended (explicit value).
- A Pipe is always 3x3, has a Colour, and its capacity is stored in the
  existing hit count field (report the property name used in code; a
  `Capacity` alias is fine).
- ElementRules: blocks every ray, accepts no Colour (never a hit
  target), Hit Demand = capacity, added to its Colour.
- Validator, new codes: PipeShape (not 3x3), PipeColorTwice (two Pipes
  of one Colour), PipeWithoutCubes (no Cube of its Colour on the Board).
  Capacity < 1 uses ElementHitCountInvalid.
- ExposureMap: a Pipe adds no Colour to the exposed set (it cannot be
  hit).

## Serialization

- Element type "pipe" with color, x, y, width 3, height 3 and hitCount
  as the capacity. No new field; files without Pipes stay
  byte-identical.

## Simulation

- Refill: when a Cube of Colour C is destroyed by a Shooter's hit and a
  live Pipe of Colour C exists, the Cube is put back in the same Cell
  in the same step, before Key release, the win check and any other
  check of that tick; the Pipe's capacity drops by 1. CubeDestroyed is
  emitted as today, followed by CubeRefilled(Tick, Cell, Color,
  PipeElementId, CapacityLeft).
- One shot per Cell crossing still applies: the refilled Cube is not
  hit again in the same crossing; a later crossing can hit it.
- At capacity 0 (after the last refill) the Pipe is removed in the same
  tick: ElementRemoved, its 3x3 Cells become empty, and they count for
  Key release in that tick.
- Only Cubes are refilled; Hard Pixels, Doors and other elements of the
  Colour are not.
- Super Shooter (D32, D38): Pipes of the chosen Colour are removed
  first (ElementRemoved), then the sweep runs, so swept Cubes are not
  refilled.
- Win: Hit Demand includes the capacity, so the Board is clear only
  after the Pipe is gone; confirm the win check needs no change.
- StallDetector: no special case expected (a Pipe is never hit; its
  Colour drains through exposed Cubes); confirm or describe.
- StaticMetrics: Pipe Cells block like any element and add no Colour.

## Solver

- PlayResult.Hits already counts CubeDestroyed, which includes refilled
  Cubes destroyed again, so HitDemandMatches covers capacity. dev_pipes
  won by the default policies.

## Level Editor

- Element tool type dropdown gains Pipe: a click places a 3x3 Pipe with
  the clicked Cell as its top-left corner (rejected with a message if
  it does not fit or overlaps another element; Cubes under it are
  cleared, one undo step). A drag does the same at the press Cell.
- Element fields for a selected Pipe: colour and capacity (the hit
  count field labelled "Capacity"). Default capacity: a named constant,
  10.
- Module 11 move, copy and paste work as for other elements.
- Canvas: a 3x3 block in its Colour with a darker border and the
  capacity centred.
- Live panel: the new validator codes.

## View

- ElementView or a new PipeView: a 3x3 placeholder block in the Pipe's
  Colour with a darker border and a TMP number for the capacity.
- On CubeRefilled: the capacity number updates; a small Cube sprite
  flies from the Pipe's centre to the Cell (named constant, about
  0.2 s) and the Cube appears when it lands. The simulation has already
  refilled the Cell; the flight is presentation only and must not delay
  hits on screen in a way that shows an empty Cell being hit.
- On ElementRemoved: the Pipe hides.

## Test level

Assets/Resources/Levels/dev_pipes.json: inspired by Level 70. A picture
of three or four colours with two 3x3 Pipes inside it and one outside
the picture, each a different Colour, capacities 10-20. I1 holds; all
default policies win. dev_ levels are test fixtures; do not save edits
to them.

## Tests

- ElementRules and HitDemand: capacity added to the Pipe's Colour.
- Validator: PipeShape, PipeColorTwice, PipeWithoutCubes, capacity < 1.
- Serialization: Pipe round trip; old files byte-identical.
- Simulation: a destroyed Cube of the Colour is refilled in the same
  Cell and tick; capacity drops; no refill for another Colour or for a
  Hard Pixel of the Colour; not hit twice in one crossing; Pipe removed
  at 0 and its Cells free; a Key behind a refilled Cube is not
  released; a Key behind the Pipe is released when the Pipe goes; Super
  Shooter removes the Pipe before the sweep; win only after the Pipe is
  gone.
- Solver: dev_pipes with HitDemandMatches.
- Editor core: place a Pipe (fit and overlap checks), capacity edit,
  undo.

## Exit check (owner)

1. Zero compile errors and warnings; tests green, count reported.
2. Validate All Levels: all OK, including dev_pipes. Solver Report: no
   HIT DEMAND MISMATCH.
3. Level Editor: place a Pipe with the Element tool, change its
   capacity, try a second Pipe of the same Colour (validator line),
   move and undo.
4. Play dev_pipes: destroyed Cubes of a Pipe's Colour come back with a
   small flight, the Pipe's number drops, the Pipe disappears at 0 and
   its Cells let rays through; Super Shooter on a Pipe Colour removes
   the Pipe and its Cubes for good.
5. WebGL build: needed.

## Report format

Plain text: files created and modified, the Pipe data shape and JSON,
where the refill happens in the tick, the new event, named constants,
test count, owner steps in order, deviations with reasons.

## Resolved during implementation

- Plan answers: the Pipe hides on the CubeRefilled with CapacityLeft 0
  (same tick as its ElementRemoved, keeping GameView's Super Shooter
  rule); a hit on a Cell whose refill flight has not landed snaps the
  flight into the Cell first; Super Shooter order is SuperShooterUsed,
  Pipe ElementRemoved, the CubeDestroyed sweep, other ElementRemoved,
  ShooterRemoved; capacity lives in HitCount with no Capacity alias.
- ElementType.Pipe = 3, ElementRules.PipeSize 3. BoardView keeps a
  Colour-to-live-Pipe table (public LivePipeOf, internal RefillCube).
  The refill is a private Sim.RefillFromPipe inside Fire, right after
  CubeDestroyed and before the vanish check; the tick order did not
  change. Win check, StallDetector, ExposureMap, StaticMetrics and the
  solver needed no change.
- JSON: type "pipe", no new field; a level with Pipes and no Door
  writes no housingAtStart key.
- Editor: CreatePipe at the press Cell (click or drag), DefaultPipeCapacity
  10, a hint replaces the New hit count field, the selected Pipe's field
  is labelled Capacity; canvas drawing unchanged.
- View: own PipeView (fill plus darker border) and a plain C#
  RefillFlights helper; DestroyCube cancels a Cell's flight first.
  Constants PipeRefillFlightSeconds 0.2, PipeFlightCubeScale 0.6,
  PipeBorderDarken 0.55, PipeBorderCells 0.25, Sorting.PipeFill 11
  (shared with DoorHousing, never on the same Cells), RefillFlight 13.
- dev_pipes: 14x14 flower in a pot, pink 50 / yellow 30 / green 40 /
  brown 10 Hit Demand, Pipes pink 13 outside the picture, yellow 14 and
  green 13 inside; an easy fixture (at most one Slot used). Saved LF;
  git normalises.
- 1059 tests green; WebGL checked with and without Development Build.
