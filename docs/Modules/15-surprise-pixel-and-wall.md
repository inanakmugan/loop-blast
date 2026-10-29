# Module 15 - Surprise Pixel and Wall

Phase 6 of docs/ROADMAP.md. Two small additions: the Surprise Pixel, a
Cube whose Colour is hidden from the player until a straight line to an
edge clears, and the Wall, a permanent colourless element (D39).

Read first: docs/MECHANICS.md section 3.1 (Surprise Pixel, Wall) and
13; docs/DECISIONS.md D21, D32, D35, D38, D39; the Resolved sections of
Modules 10, 12, 13 and 14; the current Board, LevelData, ElementType,
BoardElement, ElementRules, HitDemand, LevelValidator, LevelDto,
LevelMapper, LevelJson, Sim (Key release, Pipe refill), SimState,
SimEvent, BoardView, ExposureMap, StallDetector, StaticMetrics, the
Super Shooter colour pick in the runtime, the Level Editor core and
window, BoardRenderer and ElementView.

## Responsibility

- Surprise flag on Cubes: data, JSON, reveal in the simulation, hidden
  presentation, editor tool.
- Wall element: data, rules, JSON, validator reachability check,
  editor, view.

## Out of scope

Snakes (Module 17), Pipe colour chains (Module 20), final art.

## Surprise Pixel

Core
- The Board gains a Surprise flag per Cell (only meaningful on a Cube),
  e.g. `Board.IsSurprise(x, y)`; report the shape. Immutable like the
  rest of the Board. A Surprise Cube is a normal Cube everywhere in
  Core: same Colour, same Hit Demand 1.
- Validator: SurpriseOnEmpty (a flag on a Cell without a Cube).

Serialization
- Optional `surprise` list of cells (x, y), written only when not
  empty, so existing files stay byte-identical (mirror classes as in
  Modules 10, 12, 13). Report the JSON shape.

Simulation
- SimState keeps a revealed flag per Surprise Cell, false at the start.
- Reveal test (D39): after the removals of a tick, in the same pass as
  Key release (Module 12) and with the same "straight line to an edge
  holds no Cube or element" test, every unrevealed Surprise Cube that
  passes is revealed. Event SurpriseRevealed(Tick, Cell, Color). A
  Surprise Cube free at the start is revealed on the first tick.
- Reveal is for good. Destroying a Surprise Cube needs no reveal first
  (it can only be hit when it is first on a ray, which means its line
  is clear, so it is revealed in that tick anyway; confirm the order
  so the view never shows a hidden Cube being destroyed).
- A Pipe refill keeps the Cell's Surprise flag and revealed state.
- Hit rules, Hit Demand, exposure, the stall check and the solver use
  the true Colour; no change expected. Super Shooter removes Surprise
  Cubes of its Colour, hidden or not (D32).

Runtime
- A hidden Surprise Cube is drawn grey with a "?" (placeholder); on
  SurpriseRevealed it flashes and shows its Colour.
- Super Shooter colour pick: tapping a hidden Surprise Cube is rejected
  with the existing shake; nothing is spent and colour-pick mode stays.

Editor
- A "Surprise" tool in the Tools grid (shortcut: propose one that does
  not clash): click or drag over Cubes toggles the flag (a drag sets or
  clears according to the first Cell), one undo step per stroke; empty
  Cells are skipped. Painting a different Colour on a Surprise Cube
  keeps the flag; erasing clears it.
- Module 11 selection: move, copy and paste carry the flag.
- Canvas: Surprise Cubes keep their Colour with a "?" overlay, so the
  designer still sees the picture.
- Text grid and PNG import/export ignore the flag (note in the message
  line when a draft has any, like elements).

## Wall

Core
- `ElementType.Wall` appended. A Wall is a rectangle of any size with
  no Colour (nullable Colour as for Keys) and no hit count.
- ElementRules: blocks every ray, accepts none, Hit Demand 0,
  HasColorAndHitCount false.
- Validator: UnreachableBehindWalls for every Cube or element (Keys
  included) whose four straight lines to the edges each meet a Wall
  Cell. Only Walls count for this test, since everything else can be
  removed.

Serialization
- Element type "wall" with x, y, width, height; colour and hitCount
  written as for Keys (color -1, hitCount 0) and ignored on read.

Simulation
- A Wall is never hit and never removed. Win, exposure, the stall check,
  Super Shooter and Pipes need no special case; confirm. Key release and
  Surprise reveal treat Wall Cells as blocking.

Editor
- Wall in the Element tool type dropdown: drag a rectangle (click = 1x1);
  colour and hit count fields hidden. Cubes under it are cleared in the
  same undo step.
- Canvas: dark grey blocks.

View
- Dark grey placeholder blocks, cell-aligned, never hidden.

## Test levels

- Assets/Resources/Levels/dev_surprise.json: inspired by Level 85. A
  picture whose inner part is Surprise Cubes behind an outer ring of
  normal Cubes, three or four colours, plus one Surprise Cube free at
  the start.
- Assets/Resources/Levels/dev_walls.json: inspired by Level 120. Walls
  that leave a region open from only one or two directions, and one Key
  behind a gap in the Walls.
- I1 holds; all default policies win both with HitDemandMatches. dev_
  levels are test fixtures; do not save edits to them.

## Tests

- Surprise: SurpriseOnEmpty; JSON round trip and old files
  byte-identical; reveal on the tick a line clears (each direction);
  free at start revealed on the first tick; not revealed while every
  line is blocked; refill keeps the revealed state; Super Shooter
  removes hidden Surprise Cubes of its Colour; editor toggle, paint
  keeps the flag, erase clears it, selection carries it.
- Wall: rules; JSON round trip; UnreachableBehindWalls for a Cube, a
  Hard Pixel and a Key; a Wall blocks Key release and Surprise reveal
  on its side only; win with Walls left; editor create and undo.
- Solver: dev_surprise and dev_walls with HitDemandMatches.

## Exit check (owner)

1. Zero compile errors and warnings; tests green, count reported.
2. Validate All Levels: all OK, including the two new levels. Solver
   Report: no HIT DEMAND MISMATCH.
3. Level Editor: mark Cubes as Surprise with the new tool, paint over
   one, erase one, undo; place a Wall that fully encloses a Cube and
   see UnreachableBehindWalls, then open a gap.
4. Play dev_surprise: "?" Cubes turn to their Colour as each line to an
   edge clears; Super Shooter colour pick on a "?" Cube shakes and
   spends nothing.
5. Play dev_walls: rays stop at Walls, the Key flies when the open side
   clears, the level is won with the Walls still there.
6. WebGL build: needed.

## Report format

Plain text: files created and modified, the Surprise flag shape and
JSON, where the reveal happens in the tick, the Wall data shape and
JSON, the reachability check, new events and validator codes, the
editor shortcut, test count, owner steps in order, deviations with
reasons.

## Resolved during implementation

- Plan answers: the "surprise" key is spliced in from a one-field
  wrapper, proven byte-identical to JsonUtility.ToJson of a full
  LevelDto (plus a mirror LevelWithoutSurpriseDto so files with
  elements and Locks gain no empty key); a hidden Cube hit in the same
  tick its line clears gets SurpriseRevealed right before CubeDestroyed;
  Super Shooter reveals hidden Cubes of its Colour before the sweep;
  StaticMetrics treats Walls as impassable (WallCell -3, a fully walled
  Cube reads depth 0); imports keep flags on Cells that are still Cubes;
  Surprise tool shortcut S, no symmetry, the first Cube entered decides
  set or clear; Pipes are excluded from UnreachableBehindWalls; a new
  BoardRenderer.ShakeCube uses the reject shake constants.
- Board: constructor with bool[,] surprise, IsSurprise, SurpriseCount,
  WithSurprise (throws for off-board or duplicate cells). Revealed
  state lives in BoardView (IsHidden, HiddenCount), owned by SimState.
  Sim.RevealSurprises runs after ReleaseKeys and before ServeKeys, row
  by row, skipped when a BoardView change counter has not moved; the
  first tick always runs.
- ElementType.Wall = 4, colour null, hit count 0, any rectangle; JSON
  "wall" with color -1 and hitCount 0. UnreachableBehindWalls uses four
  prefix scans over a Wall grid; one error per enclosed Cube or element.
- Editor: LevelDraft keeps a surprise grid; setting a Cell empty clears
  its flag (erase, cut, right-button erase, selection holes); resize and
  mirror move flags, Clear drops them; DraftSnapshot stores them. The
  editor has no PNG export, so only the text-grid export notes that
  flags are not included.
- Constants: SurpriseHiddenColor #9A9AA2, WallColor #3A3A40,
  SurpriseMarkFontSizePerUnit 5, Sorting.SurpriseMark 12.
- dev_surprise: 12x13, green ring two Cells thick around 64 hidden
  Cubes (yellow, red, blue centre) and one hidden Cube free at the
  start. dev_walls: 12x12, 8 Walls, a pink vault open only from the
  bottom, a blue area open from two sides, a Key in a walled pocket at
  (1, 9) with its Lock on pink.
- Claude Code used a shell heredoc only for its scratchpad project
  outside the repo. 1135 tests green; WebGL checked with and without
  Development Build.
