# Module 07 - Level editor core

Phase 5 of docs/ROADMAP.md, third module. The UI-free half of the Level
Editor (ARCHITECTURE section 8, D6): an editable level model and every
operation the window will call. Module 08 builds the EditorWindow on top
of it. Nothing here draws GUI.

Read first: docs/ARCHITECTURE.md section 8; docs/DECISIONS.md D6, D7,
D10, D20, D21; docs/MECHANICS.md sections 2, 3, 5; the public surface of
LevelData, Palette, PaletteEntry, Board, QueueLayout, QueueCell,
ShooterDef, LevelValidator, HitDemand, QueueRules, LevelMapper,
LevelJson, LevelCatalog (Module 05), StaticMetrics and ColorMetrics.

## Responsibility

- Hold a level being edited in a mutable form that can be half-finished
  (invalid) without throwing.
- Board, palette and queue operations, each a single undoable step.
- Import a picture from a PNG (pixels) or a text grid, against the
  designer's palette, flagging anything that does not match (D10).
- Generate a queue from the board's Hit Demand.
- Build a LevelData from the draft when it is structurally sound, and
  save / load level files.

## Out of scope

The EditorWindow, live panel and play-this-level (Module 08); board
elements (Phase 6: the model must not prevent adding them, nothing
more); Locks; any change to Core, Simulation, Serialization or the JSON
format.

## Placement

All new code in the LoopBlast.Editor assembly under
Assets/Editor/LevelEditing/, namespace LoopBlast.EditorTools.LevelEditing.
Classes in this module use no UnityEditor API and no UnityEngine API
except where stated (PNG decoding and file IO wrappers), so they are
testable from Edit Mode without a window.

## Model

`LevelDraft` (mutable, sealed class):
- Id, Name, TrayCount, SlotCount.
- Palette: an ordered list of `DraftColor` (Name, Symbol, Hex). The
  index is the ColorId.
- Board: Width, Height and an int grid, -1 for empty, otherwise a
  palette index. Row 0 is the top row, as in the file.
- Queue: a list of columns, each an ordered list of `DraftShooter`
  (ColorIndex, Ammo, Hidden, LinkId as int? ). Row 0 is the front.
- `Clone()` (deep), `static LevelDraft FromLevel(LevelData)`,
  `static LevelDraft NewEmpty(string id, int width, int height)` with a
  two-color starter palette.
- `BuildResult TryBuild()`: returns either a LevelData or a list of
  structural problems (messages naming the element), never throws. It
  constructs through the Core constructors and catches their exceptions
  into messages. Validator errors are not part of BuildResult; the
  caller runs LevelValidator on the built level.

`DraftHistory`: undo / redo of whole-draft snapshots (Clone), capped at
a named constant (100). Every operation below is applied through
`DraftEditor.Apply(string label, Action<LevelDraft> change)`, which
snapshots first; a change that throws leaves the draft and history as
they were. Undo here is an editor feature; it is not the in-game undo
the hard rules forbid.

## Board operations (BoardTools, static, on LevelDraft)

- Pencil(x, y, color), Erase(x, y).
- Fill(x, y, color): 4-neighbour flood of the region with the same value
  (empty counts as a value).
- Rectangle(x0, y0, x1, y1, color, filled).
- Resize(newWidth, newHeight, anchor): anchor is one of nine
  (top-left .. bottom-right); new cells empty, cut cells dropped.
- MirrorHorizontal(), MirrorVertical(): flip the whole board.
- SymmetricPencil(x, y, color, axis): paints the cell and its mirror
  (vertical axis, horizontal axis or both) for drawing symmetric
  pictures.
- ReplaceColor(from, to): every cell of one color becomes another.
- Bounds: operations outside the board are ignored, not thrown.

## Palette operations (PaletteTools)

- Add(name, symbol, hex), Rename, SetHex, SetSymbol: names and symbols
  unique, symbol never `.`, hex `#RRGGBB`; violations throw (so Apply
  rolls back) with a message.
- Remove(index): refused while any board cell or shooter uses it (the
  message says how many); otherwise removes it and renumbers every
  higher index in board and queue.
- Move(index, newIndex): reorders and renumbers consistently.

## Import

`PixelImport` (pure): input width, height, an RGBA byte array (row 0 =
top), the palette, a tolerance (max RGB Euclidean distance, named
default) and an alpha cutoff (named default 128).
- Pixel below the alpha cutoff -> empty.
- Nearest palette entry within tolerance -> that color.
- Otherwise -> left empty and reported as an outlier with its pixel
  color, position and nearest entry with distance. Outliers are grouped
  by pixel color in the report. Never merged silently (D10).
- `AcceptNearest(report)` applies the nearest entry to every outlier,
  as an explicit separate step.
- `PaletteFromPixels(...)`: distinct opaque colors, most frequent
  first; fails with a message above a named maximum (12). Names
  default to "color1".., symbols to A, B, C...

`PngReader` (UnityEngine): reads a PNG file into width, height and RGBA
bytes (Texture2D.LoadImage, readable copy), flipping rows so row 0 is
the top; destroys the texture. Verify the API in this Unity version.

`TextGrid` (pure): Import(string) where each line is a board row, `.`
empty, other characters palette symbols; unknown symbols are reported
by symbol and position and left empty. Lines are right-padded with `.`
to the longest. Export(draft) gives the same format. This is the format
used to exchange drafts in chat (ARCHITECTURE 8).

## Queue operations (QueueTools)

- SetColumnCount(n) within QueueLayout limits; shrinking moves the
  removed columns' shooters to the end of the remaining columns in
  order.
- Insert, Remove, Move (column, row) -> (column, row), SetColor,
  SetAmmo, SetHidden.
- Link(cells): gives the selected cells a fresh LinkId; Unlink(cell)
  removes its group's id (all members). LinkIds are renumbered 0..n-1
  in (column, row) order of each group's first member after every
  change, so files stay stable.
- Clear().

`QueueGenerator` (pure, deterministic): input the draft, column count,
a profile, a seed, a hidden percentage (0 by default) and a link count
(0 by default). Output a queue that satisfies I1 and I1a exactly.
- Demand per color comes from HitDemand. A draft without a queue cannot
  become a LevelData, so add a board-level overload in Core,
  `HitDemand.PerColor(Board board, int paletteCount)`, and make the
  LevelData version call it. This is the one allowed Core change; report
  it.
- A color whose demand is not a multiple of 10 makes the generator fail
  with a message naming the color and remainder; it never rounds.
- Chunking profiles (named constants): ManySmall (10 and 20), FewLarge
  (40 and 50, then smaller only to finish), Mixed (10..50). Chunks are
  multiples of 10 that sum exactly to the demand.
- Order: colors that are exposed earlier come earlier in the queue. Use
  the Solver's board-only layer depth per color (if StaticMetrics only
  works on a full LevelData, add a board-only entry point in Solver and
  report it). Ties broken by palette index. Within that order, chunks
  are interleaved across colors, then dealt to columns round-robin.
- Hidden: that percentage of shooters (rounded down), chosen by the
  seed, excluding the front row.
- Links: that many pairs of horizontally adjacent shooters in the same
  row, chosen by the seed, never a pair that QueueRules could never
  launch.
- Same input and seed -> same queue (test).

## Save and load (LevelFiles)

- Load(name): reads Assets/Resources/Levels/<name>.json, parses with
  LevelJson + LevelMapper (no validation needed to load), then
  LevelDraft.FromLevel. A file that fails to
  parse returns an error message, not an exception.
- Save(draft): TryBuild must succeed (structural problems block the
  save, listed); validator errors do not block it but are returned so
  the window can warn. Writes LevelJson text to
  Assets/Resources/Levels/<id>.json with File.WriteAllText, then
  AssetDatabase.ImportAsset on that path (the one UnityEditor call
  allowed here, in this class only).
- Round trip: Load then Save of level_001 and dev_links with no edits
  produces byte-identical files (test).

## Tests (Edit Mode)

- LevelDraft: FromLevel/TryBuild round trip for level_001; TryBuild on a
  half-finished draft (empty queue, bad link) returns messages and does
  not throw; Clone is deep.
- DraftHistory: apply, undo, redo; a throwing change leaves draft and
  history unchanged; cap respected.
- BoardTools: each operation, including Fill on empty regions, Resize
  with three anchors, both mirrors, SymmetricPencil on an odd and an
  even width, out-of-bounds ignored.
- PaletteTools: duplicate symbol rejected; Remove refused while used;
  Remove and Move renumber board and queue.
- PixelImport: exact match, within tolerance, outlier left empty and
  reported, alpha cutoff, AcceptNearest, PaletteFromPixels ordering and
  maximum.
- TextGrid: import/export round trip, unknown symbol reported, ragged
  lines padded.
- QueueTools: link renumbering, unlink removes all members, column
  shrink keeps every shooter.
- QueueGenerator: I1 holds for level_001's board under each profile;
  determinism by seed; non-multiple-of-10 demand fails with the color;
  hidden never in the front row; generated links always launchable at
  some point (QueueRules).
- LevelFiles: round trip byte-identical for level_001 and dev_links
  (use a temp copy, do not rewrite the real files in tests).

## Exit check (owner)

1. Zero compile errors and warnings; Edit Mode tests green, count
   reported.
2. No visible change in the Editor yet; the window is Module 08.
3. WebGL build: not needed (Editor assembly only).

## Report format

Plain text: files created, any Core or Solver entry point added (with
the reason), the named constants and their values, the PNG API used and
its version check, test count, deviations with reasons.

## Resolved during implementation

- Core gained `HitDemand.PerColor(Board, int paletteCount)`; the
  LevelData version calls it. Solver gained
  `StaticMetrics.LayerDepthPerColor(Board, int colorCount)`, equal to
  ColorMetrics.LayerDepth, tested against Compute.
- Constants: DraftHistory.MaxEntries 100; LevelDraft.EmptyCell -1,
  default Trays and Slots 5; starter palette color1/A/#F063B0 and
  color2/B/#4FD8F0 with one empty queue column; PixelImport tolerance 24
  (RGB Euclidean, compared squared), alpha cutoff 128, max palette 12;
  generator profiles ManySmall 10-20, FewLarge 40-50 (remainder last),
  Mixed 10-50.
- Save keeps the line endings and final-newline state of the file it
  overwrites; new files get LF and a final newline; unchanged text is
  not rewritten or reimported.
- Apply returns an EditResult; ArgumentException and
  InvalidOperationException become the message, other exceptions are
  rethrown; draft and history are untouched on failure. No-op edits
  record no undo step (LevelDraft.ContentEquals).
- Added: BoardTools.SetCells, QueueTools.SetColumns (import and
  generator results as one step), DraftEditor.Reset, folder overloads
  of LevelFiles for tests, InternalsVisibleTo("LoopBlast.Tests") in
  LevelDraft.cs.
- Queue tools unlink any group left with one member. SetColumnCount
  deals removed shooters round-robin onto the remaining columns from
  column 0. Hidden percentage counts shooters outside the front row.
  Generator returns messages for bad arguments too.
- Centred Resize puts the odd extra row or column on the right or
  bottom; equal-distance pixels pick the lower palette index; palette
  frequency ties break by first appearance; TextGrid drops trailing
  blank lines and reports spaces as unknown.
- 103 new tests, 423 total green.
