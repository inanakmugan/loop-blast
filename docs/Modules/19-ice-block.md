# Module 19 - Ice Block

Phase 6 of docs/ROADMAP.md. A rectangle of Ice over Cubes with a
count. Every Cube destroyed anywhere lowers every Ice count by 1; at 0
the Ice breaks and the Cubes under it become ordinary (D42, D46).

Read first: docs/MECHANICS.md section 3.1 (Ice Block); docs/DECISIONS.md
D21, D38, D39, D40, D42, D43, D46; the Resolved sections of Modules 10,
14, 15, 16 and 17; the current ElementType, BoardElement, ElementRules,
HitDemand, LevelValidator, LevelDto, LevelMapper, LevelJson, Sim (Cube
destruction, Pipe refill, Super Shooter sweep, Key release, Surprise
reveal), SimEvent, BoardView, ExposureMap, StallDetector, StaticMetrics,
the Level Editor core and window (Element tool, selection, mirror,
resize), BoardRenderer, ElementView.

## Responsibility

- Ice data, rules, JSON, validator, simulation, editor and view.
- The shared count: each Cube destruction lowers every unbroken Ice by
  1; at 0 the Ice breaks.

## Out of scope

Pipe colour chains (Module 20); final art and VFX.

## Core

- `ElementType.Ice` appended. A rectangle of any size, no Colour, a
  count stored in the hit count field (report the property name; a
  `Count` alias is fine).
- Unlike other elements, Ice shares its Cells with the Cubes under it.
  Report how the board model allows this (for example Ice is an overlay
  that does not take the Cell in the element occupancy, while the
  simulation treats covered Cells as blocked).
- ElementRules: blocks every ray, accepts none, Hit Demand 0. The Cubes
  under it keep their own Hit Demand.
- Validator, new codes: IceOverElement (any element Cell under or
  across Ice; Surprise Cubes are fine), IceUnbreakable (D46: sort Ice by
  count, start from Cubes outside all Ice plus all Pipe capacities, each
  Ice must be reachable in order and then adds its Cubes). Count < 1
  uses ElementHitCountInvalid.

## Serialization

- Element type "ice" with x, y, width, height and hitCount as the count;
  colour written as for Keys (-1). Files without Ice stay
  byte-identical.

## Simulation

- While unbroken, every covered Cell is blocked: rays stop at the Ice
  (no hit, no Ammo spent), and Key release and Surprise reveal treat it
  as occupied. Exposure adds nothing for Ice or the Cubes under it.
- Count: every CubeDestroyed (Shooter hit, refill-then-hit, Super
  Shooter sweep) lowers every unbroken Ice by 1. Event IceCountChanged
  (Tick, ElementId, CountLeft) per Ice, once per tick with the final
  value (report if per destruction reads better).
- At 0 the Ice breaks in the same tick: IceBroken(Tick, ElementId); its
  Cells open before Key release and Surprise reveal of that tick.
- Super Shooter (D42, D40): Cubes under unbroken Ice are not swept and
  their Ammo stays with the Shooters; swept Cubes elsewhere count for
  the Ice and can break it in the sweep tick.
- Win: needs every Cube gone, so every Ice must break first; confirm no
  change is needed.
- StallDetector: Ice breaks only through Cube destructions, which come
  from launches, so no extra move; the exposed set ignores covered
  Cubes. Confirm or describe.
- StaticMetrics: covered Cells block like any element for layer depth;
  the Cubes under Ice count as their Colours behind it.

## Solver

- dev_ice won by the default policies with HitDemandMatches.

## Level Editor

- Element tool type dropdown gains Ice: drag a rectangle (click = 1x1).
  Cubes under it stay; a rectangle that touches an element is refused
  with a message. Count field, default 20 (named constant).
- Canvas: translucent light blue over the Cubes with the count centred,
  so the picture stays visible.
- Module 11 selection: move, copy and paste carry the Ice; moving Ice
  without its Cubes moves only the Ice (report the rule chosen).
  Mirror and resize transform it.

## View

- An opaque light blue block over its Cells with the count; the Cubes
  under it are not visible.
- IceCountChanged updates the number; IceBroken plays a short shatter
  flash (named constant, about 0.25 s) and shows the Cubes.

## Test level

Assets/Resources/Levels/dev_ice.json: inspired by Level 201. Two Ice
Blocks with the same count over parts of a picture, a ring of mixed
colours around them with enough Cubes to break both, and one Surprise
Cube under one Ice. I1 holds; all default policies win. dev_ levels are
test fixtures; do not save edits to them.

## Tests

- Rules and validator: IceOverElement, IceUnbreakable (including a case
  where a small Ice must break first to reach a larger one, and one
  where Pipe capacity makes it possible), count < 1.
- Serialization: round trip, old files byte-identical.
- Simulation: rays stop at Ice; the count drops on every Cube
  destruction anywhere, for every Ice; refill-then-hit counts; break at
  0 opens Cells; a Key under Ice released when it breaks and its line
  is clear; a Surprise Cube under Ice revealed after the break; Super
  Shooter skips covered Cubes and its sweep can break Ice; win only
  after all Ice breaks.
- Solver: dev_ice with HitDemandMatches.
- Editor core: create over Cubes keeps them, refuse over an element,
  count edit, move, mirror, undo.

## Exit check (owner)

1. Zero compile errors and warnings; tests green, count reported.
2. Validate All Levels: all OK, including dev_ice. Solver Report: no
   HIT DEMAND MISMATCH.
3. Level Editor: draw Ice over a picture (Cubes stay visible through
   it), change its count, set a count too high to see IceUnbreakable,
   undo.
4. Play dev_ice: both counts drop together on every Cube destroyed;
   at 0 the Ice shatters and its Cubes appear and can be hit; Super
   Shooter on a Colour under Ice leaves those Cubes.
5. WebGL build: needed.

## Report format

Plain text: files created and modified, how Ice shares Cells with Cubes,
the JSON, the new events and validator codes, when in the tick the
count drops and the Ice breaks, named constants, test count, owner
steps in order, deviations with reasons.

## Resolved during implementation

- Plan answers: the Key test uses a Key whose only clear line runs
  through Ice (no element may lie under Ice); Super Shooter is rejected
  with ColorNotOnBoard when a Colour has no uncovered Cube (a live Pipe
  of that Colour then stays); overlapping Ice reports IceOverElement on
  the later one; Ice with no Cube under it is rejected with a new code,
  IceWithoutCubes.
- ElementType.Ice = 6, count in HitCount (no alias). New
  ElementRules.SharesCellsWithCubes. BoardView keeps an Ice overlay grid
  (Occupant reports unbroken Ice first) and a public IsCovered; the
  indexer still returns the Cube under Ice, so RevealSurprises and the
  Super Shooter reveal and sweep check IsCovered.
- Tick order: inputs (Super Shooter sweep included), movement and
  firing, SettleIce, ReleaseKeys, RevealSurprises, ServeKeys, slots
  warning, win, Finale, stall. SettleIce lowers every unbroken Ice by
  the tick's destruction total, in id order, one IceCountChanged per Ice
  per tick, then IceBroken at 0. A Cube freed by a break can first be
  hit on the next tick.
- StaticMetrics: a covered Cube is never exposed and counts its Ice as
  one Cell in front; a covered Cell blocks the Cells behind it.
- Editor: clicking an Ice selects it alone and moves only the Ice; a
  rectangle selection with the Ice moves its Cubes too; a moved or
  pasted Cell rectangle never removes an Ice; moved elements keep the
  overwrite rule. Constants: DefaultIceCount 20, canvas IceFillColor
  (alpha 0.45), Layout.IceColor #BFE6F5, IceShatterSeconds 0.25,
  Sorting.Ice 11. The game count uses the standard white outlined text.
- dev_ice: 12x12, an 80-Cube red/yellow/green ring, two 4x4 Ice of
  count 40 over blue and white Cubes, a row of blue and white outside,
  a Surprise Cube at (3, 4) under the first Ice; 12 Shooters of 10.
- 1363 tests green; WebGL checked with and without Development Build.

## Later (editor)

- Painting under an existing Ice: Pencil, Fill and Surprise skip Ice
  Cells and any tool click selects the Ice, so the Cubes under it can
  only be changed by moving the Ice aside. Proposed for a later editor
  pass: painting tools paint and erase the Cubes under Ice, the right
  button erases those Cubes but not the Ice, and only Select (V) and
  Element (U) select an Ice.
