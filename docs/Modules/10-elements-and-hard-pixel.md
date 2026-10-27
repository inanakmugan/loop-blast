# Module 10 - Element layer and Hard Pixel

Phase 6 of docs/ROADMAP.md, second module. Adds the Board Element layer
every later element module builds on, and the first element on top of
it: the Hard Pixel. Modules 12-16 add one element type each through the
contract defined here, without changing the layer again.

Read first: docs/MECHANICS.md sections 2, 3, 3.1 (Hard Pixel), 4;
docs/DECISIONS.md D21, D32; the current Board, LevelData, HitDemand,
LevelValidator, LevelDto, LevelMapper, Sim (firing), RayGeometry,
ExposureMap, StallDetector (exposed set), StaticMetrics, the Level
Editor core (LevelDraft, BoardTools, QueueGenerator) and window
(canvas, palette panel), BoardRenderer.

## Responsibility

- One data model for Board Elements alongside Cubes, in Core, with one
  rule table per element type: which rays it blocks, which Color it
  accepts, its Hit Demand.
- Optional JSON field; levels without it load unchanged.
- Simulation: rays meet Cubes and Elements through one occupancy view;
  an element that accepts the Shooter's Color takes the hit.
- Every consumer that today looks only at Cubes (HitDemand, validator,
  exposure, stall detector, static metrics, win check, Super Shooter,
  editor, view) goes through the same layer.
- Hard Pixel: a rectangle of Cells (1x1 up to any size) of one Color
  with a hit count N, decremented per hit, removed at 0.

## Out of scope

Keys, Locks, Doors, Pipes, Surprise Pixels, Walls, Snakes (Modules
12-16); final art.

## Core

- `ElementType` enum, starting with HardPixel. Later modules append
  members; values are explicit and never renumbered.
- `BoardElement` (immutable): Id (index in the level's element list),
  Type, Color (ColorId; elements without a Colour come later and will
  use a nullable), Cells (IReadOnlyList<Coord>), HitCount (int).
  For HardPixel the Cells are a full rectangle; store the rectangle
  (x, y, width, height) and derive the Cells.
- `ElementRules` (static, pure): `BlocksRay(type)`, `Accepts(element,
  color)`, `HitDemand(element)` as a switch over ElementType. HardPixel:
  blocks every ray, accepts its own Colour, Hit Demand = HitCount.
- `LevelData` gains `IReadOnlyList<BoardElement> Elements` (empty by
  default; existing constructor overloads keep working).
- `HitDemand.PerColor` adds `ElementRules.HitDemand` for every element
  to its Colour. The Board-only overload used by the editor gains an
  elements parameter (or a second overload); report the shape.
- `LevelValidator`, new codes:
  - ElementOutOfBounds (a Cell outside the board),
  - ElementOverlap (a Cell shared with a Cube or another element),
  - ElementColorNotInPalette,
  - ElementHitCountInvalid (HitCount < 1),
  - EmptyBoard and UnusedColor now count elements too (they still
    counted Cubes only, see Module 06 notes).
  I1 and I1a already use HitDemand and need no change.

## Serialization

- `LevelDto.elements`: array of `ElementDto` { type (string, e.g.
  "hardPixel"), color (int), x, y, width, height, hitCount }. Absent or
  empty means no elements. Later types reuse fields or add optional
  ones (cells list for Snakes, for example) without breaking files.
- Unknown type strings fail loading with a message naming the type and
  the element index.
- Round trip: existing level files must stay byte-identical when loaded
  and written (no "elements" key written when the list is empty).

## Simulation

- Occupancy: the mutable board view resolves a Cell to empty, a Cube of
  a Colour, or an element id. Rays stop at the first occupied Cell
  (MECHANICS 4).
- Hit: if the first occupied Cell is an element that accepts the
  Shooter's Colour, the element takes one hit and the Shooter loses one
  Ammo. One shot per Cell crossing still applies, so a 3-wide Hard
  Pixel takes three hits from one pass along that edge (VERIFIED).
- Remaining hits live in SimState per element. At 0 the element is
  removed from every Cell it covers.
- Events: ElementHit(Tick, ShooterId, ElementId, Cell, HitsLeft,
  AmmoLeft) and ElementRemoved(Tick, ElementId). CubeDestroyed is
  unchanged.
- Win: Board empty means no Cubes and no elements with Hit Demand > 0.
- ExposureMap / exposed set: an element that accepts Colour C and is
  the first occupied Cell of some ray counts as C being exposed.
- StallDetector: uses the exposed set; no other change expected; say so
  or describe what changed.
- Super Shooter (D32): also removes every Hard Pixel of the chosen
  Colour (ElementRemoved per element, after the CubeDestroyed events of
  the sweep). ColorNotOnBoard means neither Cubes nor elements of that
  Colour.
- Solver: PlayResult.Hits counts CubeDestroyed plus ElementHit; the
  Hit Demand cross-check (D21) then covers elements. StaticMetrics
  layer depth treats an element Cell as a Cell of the element's Colour
  (for blocking, any element blocks).

## Level Editor

- LevelDraft gains an element list (DraftElement: type, colour, x, y,
  width, height, hitCount) with Clone, ContentEquals, FromLevel,
  TryBuild, snapshot DTO for domain reload.
- Canvas: elements drawn over the Cube grid as one rectangle in their
  Colour with a darker border and the hit count centred in it.
- Tool "Element" in the Tools section with a type dropdown (HardPixel
  only for now). Drag a rectangle on the canvas to create a Hard Pixel
  of the selected palette Colour; the hit count field next to the tool
  sets N (default named constant 6). Cells under the new element that
  hold Cubes are cleared in the same undo step.
- Select an element by clicking it (with the Element tool active): its
  fields (colour, hit count) show under the tools and can be edited;
  Delete removes it; dragging moves it. Pencil, Fill and Rectangle do
  not paint over element Cells (they skip them).
- Live panel: Hit Demand per colour already includes elements through
  HitDemand. Validator lines show the new codes.
- QueueGenerator uses the element-aware HitDemand; nothing else.
- Text grid and PNG import/export ignore elements; Copy export writes
  only Cubes and the message line notes "elements not included" when
  the draft has any.

## View

- BoardRenderer: one pooled sprite per element covering its rectangle
  (cell-aligned, slightly smaller like Cubes), the Colour a little
  darker than its Cubes, a TMP number with HitsLeft. On ElementHit the
  number updates with the existing one-frame flash; on ElementRemoved
  the sprite hides. Rebuild on restart.
- Super Shooter sweep includes Hard Pixels of the Colour.

## Test level

Assets/Resources/Levels/dev_hard.json, made with the editor or by
hand: a small board inspired by Level 30, with a 3x1 Hard Pixel on the
bottom edge, a 1x3 on a side, a 3x3 inside, and some 1x1, two or three
colours; I1 holds with Hit Demand; all default policies win.

## Tests

- ElementRules and HitDemand: Hard Pixel demand added to its colour.
- Validator: each new code; EmptyBoard / UnusedColor with elements only.
- Serialization: element round trip; files without elements unchanged
  byte for byte; unknown type message.
- Simulation: ray stops at a Hard Pixel of another colour; Hard Pixel
  of the Shooter's colour takes one hit per crossed column; removal at 0
  frees its Cells and exposes what is behind; win requires elements
  gone; Super Shooter removes Hard Pixels of the colour; exposure and
  stall with a Hard Pixel as the only exposed element.
- Solver: dev_hard won by the default policies with HitDemandMatches.
- Editor core: create, move, delete, edit an element; painting skips
  element Cells; TryBuild with overlapping element reports it; snapshot
  round trip with elements.

## Exit check (owner)

1. Zero compile errors and warnings; tests green, count reported.
2. Validate All Levels: all OK, including dev_hard. Solver Report: no
   HIT DEMAND MISMATCH.
3. Level Editor: open dev_hard; elements show with their numbers; add a
   Hard Pixel with the Element tool, change its hit count, move it,
   delete it, undo each step; the demand readout follows.
4. Play dev_hard: a 3-wide Hard Pixel loses 3 per pass along its edge;
   numbers drop; it disappears at 0 and what was behind gets hit.
5. Super Shooter on a Hard Pixel colour removes those Hard Pixels.
6. WebGL build: needed.

## Report format

Plain text: files created and modified, the element model and JSON
shape, the HitDemand overload shape, how exposure and the stall
detector see elements, named constants, test count, owner steps in
order, deviations with reasons.

## Resolved during implementation

- ElementType enum (HardPixel = 0), BoardElement (Id, Type, Color,
  rectangle, derived Cells, HitCount), ElementRules switches that throw
  on unknown types. LevelData stays lenient on element colour and
  bounds so the validator codes can fire.
- JSON: "elements" after slotCount (type, color, x, y, width, height,
  hitCount; type "hardPixel"). Files without elements are written
  through a private mirror class without the field; a reflection test
  keeps it in step with LevelDto.
- HitDemand.PerColor(Board, IReadOnlyList<BoardElement>, int) replaced
  the Board-only overload. StaticMetrics.LayerDepthPerColor gained an
  element-aware overload, used by QueueGenerator.
- BoardView.FirstCube renamed FirstOccupied; Occupant(x, y);
  ExposureMap.HittableColor shared with the solver; StallDetector code
  unchanged. PolicyCandidates.ExposedCubes keeps its name and counts
  element cells. EmptyBoard means total Hit Demand 0.
- The view tells a Super Shooter removal from a hit removal by whether
  the element is still shown. SuperShooterSweep removes elements at
  their left column.
- Editor: Element tool (click = 1x1, drag = rectangle), moving clears
  cubes under the new position, BoardTools.Clear, whole-board edits and
  imports keep elements (Q1 answers). Selecting and deleting elements
  only works with the Element tool active; replaced by the editor-wide
  selection in Module 11.
- dev_hard: 12x12, pink 50 / cyan 70 / yellow 40 Hit Demand, six Hard
  Pixels (3x1 of 6, 1x3 of 6, 3x3 of 10, 1x1 of 3, 2 and 7). dev_
  levels are test fixtures: do not save edits to them.
- Claude Code wrote HitDemand.cs once with a shell heredoc (rule 8
  breach, content correct). 778 tests green, one ignored until Locks.
