# Module 28 - Readable elements and Pipe sizes

Phase 8 polish before the screens (docs/ROADMAP.md). On big Boards
(30x30, 40x40) a Cell is about a third of its size on an 18x18 Board,
and every element drawn at Cell scale (counts, Keys, "?", Door bars,
Snake heads) becomes unreadable. This module sizes element marks by the
element and by a minimum screen size (the D61 principle: values that
grow are proportions, with a floor), lets Pipes be any square from 3x3
to 8x8 (D62), and speeds up projectiles. Simulation rules do not change
apart from the Pipe size rule.

Read first: docs/DECISIONS.md D21, D31, D37, D38, D44, D47, D49-D51, D56,
D61, D62; docs/LESSONS.md; the Resolved sections of Modules 10, 12-15,
17-22, 25 and 27; the current ElementRules, LevelValidator, LevelMapper,
LevelJson, the Level Editor core and window (Element tool, Plank drag),
BoardRenderer, ElementView, DoorView, PipeView, SnakeView, KeyView,
SurpriseView (or wherever "?" is drawn), ShotEffects, RefillFlights,
LitShapes, SpriteLibrary, EffectsConfig, the Build Gameplay Sprites
command, dev_perf, dev_big30 and dev_big40.

## Responsibility

- One sizing rule for element counts and one for element icons, both
  view-only and read from EffectsConfig.
- Thicker Doors with a minimum thickness.
- Pipes of any square size from 3 to 8 Cells: rules, validator, JSON,
  editor and view.
- Faster projectiles.

## Out of scope

The level 3 Slots-full tutorial (comes with the tutorial system); any
cue for levels with fewer than 5 Slots (the Slot row already draws only
the level's Slots; confirm in the plan); rectangular Pipes; Cube size;
new art files.

## 1. Counts (Hard Pixel, Ice, Plank, Pipe, Door housing)

- The count text is fitted inside a box of CountBoxWidthFraction
  (default 0.7) of the element's width and CountBoxHeightFraction
  (0.3) of its height, whichever limits first; a one-digit count is
  limited by the height, a three-digit count by the width.
- It is never shorter than CountMinWorldHeight (0.9 world units) on
  screen; at that floor the text may extend past the element.
- For a Door the element box is the housing; for a 1x1 Hard Pixel the
  box is its Cell, so the floor decides on big Boards.
- Style: the Fredoka number font, white with a thick dark outline
  (outline colour and width in EffectsConfig), as one TMP material
  preset shared by all counts.
- Counts draw above Cubes, neighbouring elements, Keys and projectiles,
  below the HUD and overlays.
- Count changes keep allocation-free SetText (Module 24).
- Replaces PlankCountMaxScale and any per-element count scale; report
  what is removed.

## 2. Icons and marks

Each is drawn at a multiple of the Cell, never below a minimum world
size, and draws above Cubes and neighbouring elements where it
overflows its Cell:
- Key: KeyCellScale 1.5, KeyMinWorldSize 1.0. It keeps that size when
  it leaves the Board and shrinks to the Lock icon size as it lands.
- Surprise "?" mark: SurpriseCellScale 1.0, SurpriseMinWorldSize 0.6
  (the grey Cube itself stays Cell-sized; only the mark grows).
- Snake head and nest: SnakeMarkMinWorldSize 0.8 (the body stays on its
  Cells).
- Door housing: DoorHousingMinWorldSize 0.9.
- Lock icons in the Queue are Queue-sized and unchanged.

## 3. Doors

- Bar thickness DoorBarCellFraction 0.8 of a Cell (today 0.7), never
  below DoorBarMinWorldThickness 0.35; at the floor the bar may cover
  part of the next Cell row behind it. Its length rule (D37) is
  unchanged.

## 4. Pipe sizes (D62)

- A Pipe is a square of N x N Cells, PipeMinSize 3 to PipeMaxSize 8
  (named constants in ElementRules). Every other Pipe rule (D38, D47,
  D59) is unchanged; the refill flight starts from the Pipe centre.
- Validator: PipeShape now rejects a non-square Pipe or a side outside
  3..8. Existing levels (all 3x3) stay valid and byte-identical.
- JSON: width and height already exist; no format change.
- Level Editor: the Element tool places a Pipe by dragging a square
  (the drag's longer side, clamped to 3..8; a click places 3x3), with a
  size field next to the capacity field; resize, mirror, selection and
  undo carry it as today. A Pipe that would overlap an element or leave
  the Board is refused with a message.
- View: the Pipe body is drawn at any size from the same LitShapes look
  (generated per size or sliced; report the choice and its atlas
  cost), with the stage Colour and the count of section 1.
- Stall check, exposure, StaticMetrics and the solver already work on
  the Pipe's Cells; confirm in the plan, with a test.
- dev_pipe_sizes.json: a 24x24 test level with Pipes of 3, 5 and 8 and
  one Colour chain; validates and all default policies win.

## 5. Projectiles

- ProjectileSeconds 0.15 to 0.10 (EffectsConfig default). The Cube pop
  waits for the landing as today. Owner tunes in play.

## Configuration

Every new value above is a named EffectsConfig field (view) or
ElementRules constant (Pipe sizes), validated, with Apply Effects Config
Defaults covering the new fields.

## Tests

- Count fit helper (pure): the box limits per digit count; the floor
  wins on a 1x1 element on a 40x40 Board; result is the same on every
  screen aspect.
- Icon size helper (pure): Cell multiple above the floor, floor below.
- Pipe rules: validator accepts 3..8 squares, rejects 2, 9 and
  rectangles; JSON round trip of a 6x6 Pipe; refill and break on a 6x6
  and an 8x8 Pipe; stall check and exposure with a big Pipe; editor
  core place, refuse, resize and undo.
- dev_pipe_sizes validates and is won by the default policies.
- Existing tests stay green; level files byte-identical.

## Exit check (owner)

1. Zero compile errors and warnings; tests green, count reported.
2. Validate All Levels and the Solver Report: all OK.
3. Play dev_big40 and level 40 (or the largest campaign Board): every
   count, Key, "?", Door and Snake readable; desktop FPS readout noted
   for dev_big30 and dev_big40.
4. Play a 16x16 and a 20x20 level: the look stays close to today.
5. dev_pipe_sizes: place, resize and undo a Pipe in the Level Editor;
   play it and watch refills from each size.
6. Projectile speed feels right; tune ProjectileSeconds if not.

## Report format

Plain text: files created and modified, the count fit rule and its
helper, every new config field with its default, what replaced
PlankCountMaxScale, how the Pipe body is drawn at any size, the editor
Pipe tool, dev_pipe_sizes summary, test count, owner steps in order,
deviations with reasons.

## Resolved during implementation

- Counts: ElementMarks.CountFitRule (pure) holds the fit for the view and
  the Level Editor. Ice, Plank and Pipe counts fit 0.7 of the element
  width and 0.3 of its height, never below countMinWorldHeight 0.3.
  Hard Pixel counts have no floor: digits and outline fit 0.35 of the
  height and 0.6 of the width, so a count never leaves its element. The
  size is fixed at Show from the starting digit count; count changes stay
  allocation-free. One shared outlined material (CountStyle, owned by
  SpriteLibrary); the TMP outline scales with each label.
- Rejected on the way: a 0.9 and then 0.45 world floor for every count
  (counts covered small elements); a Door housing grown until its count
  fits (it overflowed the Board corner, covered Cubes and looked broken
  next to the bar); badges behind counts. Owner decision: on big Boards
  the designer uses bigger elements, and the editor says when one is too
  small.
- Marks: Key max(1.5 Cells, 1.0 world), shrinking to the Lock icon on
  landing; Surprise mark floor 0.6; Snake head and nest floor 0.8.
- Doors: bar max(1.2 Cells, 0.35 world) with a darker edge; housing 1.6 x
  the bar; the count sits on the housing face and is hidden when it would
  fall below the floor (the bar length shows progress). Stacked Doors are
  ordered by camera distance, the outer Door on top.
- Hard Pixels: a darker edge of 0.1 Cell inside the element, one batch
  for all edges.
- Pipes (D62): squares of 3 to 8 Cells; PipeShape in the validator;
  square drag and a Size field in the Level Editor; NearestLivePipe
  measures from the true centre in doubled integer coordinates (same
  result as before for odd sides and every shipped level); one 256 px
  sprite scaled uniformly.
- Level Editor Readability warnings (never errors): an element whose
  count falls below the floor (Hard Pixel threshold
  hardPixelCountWarnMinWorldHeight 0.2) with the smallest size that
  fits; a Door with a busy neighbouring line or Cells past its housing
  (parallel Doors exempt); a hidden Door count.
- Sorting: Hard Pixel edge 8, Board 9, Ice and Plank 10, Door edge 11,
  housing and nest 12 up to counts 20, Conveyor Bots 21; counts draw
  above the Board, Keys and projectiles and below the Bots.
- Projectiles 0.10 s. Levels with fewer Slots already draw only their
  Slots.
- Test levels: dev_pipe_sizes (24x24, Pipes of 3, 5 and 8 with a chain);
  dev_big40_elements (dev_big40's picture with 4x4 Pipes, 2x2, 3x3 and
  6x2 Hard Pixels and the Door's column cleared; Lookahead, GreedyExposed
  and Patient win). dev_big40 stays the performance fixture.
- Frame rate: no change; the low readings in the owner's screenshots came
  from the screen capture tool. About 270 fps in the Editor on dev_big40.
- Campaign levels flagged by the Readability warnings are listed in the
  ROADMAP for level tuning.
- Tests green in Unity.
