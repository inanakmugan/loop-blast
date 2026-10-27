# Module 08 - Level editor window

Phase 5 of docs/ROADMAP.md, last module. The EditorWindow on top of the
Module 07 core, the live panel, and play-this-level. Phase 5's exit
check (a new level authored, validated and played without leaving
Unity) is this module's exit check.

Read first: docs/ARCHITECTURE.md section 8; docs/Modules/05 (Play Level
override), 07 (the whole public surface, including Resolved during
implementation); LevelValidator, LevelSolver, PressureReport.

## Responsibility

A thin window: it draws the draft and turns mouse and keyboard input
into calls on DraftEditor and the Module 07 tools. Everything that can
be computed without GUI lives in small testable classes listed below;
the window class holds no rules.

## Out of scope

Board elements and Locks (Phase 6 adds their tools), any change to the
Module 07 core beyond bug fixes, the runtime game.

## Menu and layout

`Loop Blast > Level Editor` opens one window (GetWindow, dockable,
title "Level Editor"). Layout, top to bottom:

1. Toolbar: New, Open (dropdown of LevelCatalog names), Save, Undo,
   Redo (with the history label, e.g. "Undo Fill"), Play; then Id, Name,
   Trays and Slots fields (each change is one Apply). A dirty marker
   ("*") after the id while unsaved.
2. Main row, three panels:
   - Left, Palette and tools: the palette as swatches with symbol and
     name; select a swatch as the current color; Add, Edit (name,
     symbol, hex), Remove, Move up/down. Tool buttons: Pencil, Eraser,
     Fill, Rectangle (filled / outline toggle), Symmetry (off, vertical,
     horizontal, both). Board actions: Resize (width, height, anchor
     grid of nine), Mirror H, Mirror V, Replace color (from, to).
   - Centre, Board canvas: the grid scaled to fit the panel, square
     cells, thin grid lines, empty cells drawn dark; the board's
     coordinate shown under the cursor.
   - Right, Queue: columns side by side, front row at the top, each cell
     a swatch with its ammo, "?" corner mark when hidden, link lines
     between members of the same group. Below the columns, the selected
     cell's fields (color dropdown, ammo, hidden) and buttons: Insert
     before / after, Remove, Move left / right / up / down, Link
     selected, Unlink, Column count (+ / -), Clear queue.
3. Import and generate (foldout): Import PNG (file dialog), Palette from
   PNG, Accept nearest (enabled when the last import had outliers),
   Text grid (multi-line field with Import and Copy export buttons),
   Generate queue (column count, profile, seed, hidden %, link count,
   Generate button).
4. Live panel (foldout, open by default): see below.

All edits go through DraftEditor.Apply; an EditResult failure is shown
in a single message line above the live panel (not a dialog) until the
next successful edit.

## Input

- Canvas: left drag paints with the current tool (Pencil, Eraser and
  Symmetry paint per cell entered; Fill on click; Rectangle on release
  with a preview while dragging). Right drag always erases. One mouse
  stroke is one undo step: collect the cells during the drag and apply
  once on release (Pencil and Eraser preview on the canvas while
  dragging).
- Queue: click selects a cell; Ctrl-click adds to the selection (for
  Link).
- Keyboard while the window has focus: Ctrl+Z undo, Ctrl+Y and
  Ctrl+Shift+Z redo, Ctrl+S save, B pencil, E eraser, G fill,
  R rectangle. The window uses the events so Unity's own Undo does not
  also run. Verify the event handling API for this Unity version.

## Live panel

Updates after every successful edit:
- Build problems (TryBuild messages), if any; then validator errors
  (LevelValidator codes and messages, one per line, the I1 delta per
  color visible).
- Hit Demand per color next to queue ammo per color (a small two-column
  readout), so the designer sees what the generator will produce.

Solver, only when the draft builds and validates:
- Runs LevelSolver.Pressure with the default policies and the
  SimConfig asset's data.
- Not on every edit: after edits stop for a debounce delay (named
  constant, 0.75 s) via EditorApplication.update, or immediately on a
  "Run solver" button. An "Auto" toggle (on by default) controls the
  debounce. A result is shown with the draft version it was computed
  for; a stale result is marked "outdated" until the next run.
- Shows one line per policy (outcome, ticks, Finale tick, parks, max
  Slots used, loss reason) and the static metrics per color, i.e. the
  PressureReport text split into readable rows. A failing run lists its
  loss reason; a HIT DEMAND MISMATCH line is shown in red.
- Runs synchronously; if a run takes longer than a named threshold
  (300 ms), the panel says so, so slow levels are visible. No threads.

## Play this level

Play: refuse (message line) when the draft does not build or has
validator errors. Otherwise save (same rules as Save), set the Module 05
SessionState override to the draft's id, open Game.unity if needed with
the usual save prompt, and enter Play mode.

## Session rules

- Dirty state: the draft differs from what was last loaded or saved
  (ContentEquals against a saved snapshot).
- New, Open and closing the window with unsaved changes ask
  "Save changes to <id>?" with Save / Don't Save / Cancel.
- Save of a draft whose id differs from the file it was opened from
  writes a new file and never deletes the old one; overwriting a
  different existing level asks for confirmation.
- The last opened level name is remembered in EditorPrefs and reopened
  when the window opens; a missing file is ignored silently.

## Testable classes (Assets/Editor/LevelEditing/Window/ or alongside)

- BoardCanvasLayout: given panel rect and board size, the cell size,
  the board rect, cell-at-point and rect-of-cell. Pure math, tests for
  fit, centring and edges.
- StrokeBuilder: collects the cells of one drag for Pencil, Eraser and
  Symmetry (no duplicates, mirror cells added) and the rectangle for
  Rectangle; tested without GUI.
- EditorSession: owns DraftEditor, the saved snapshot, the current file
  name and dirty state, and answers New / Open / Save / Close decisions
  as values the window turns into dialogs. Tests for dirty tracking,
  save-as-new-id and overwrite confirmation.
- LivePanelModel: given a draft version, produces build problems,
  validator lines and the demand readout; holds the last solver result
  with its version and computes "outdated". The debounce timing is
  passed in as time values so tests need no clock.
- The EditorWindow itself has no tests; it is checked by hand.

## Exit check (owner) - also Phase 5's exit check

1. Zero compile errors and warnings; Edit Mode tests green, count
   reported.
2. `Loop Blast > Level Editor`: Open level_001; the board, palette,
   queue and live panel match the file; no validator errors; the solver
   shows six winning runs.
3. New level, 12x12: add a third color, draw a simple two- or
   three-color picture with Pencil, Fill and Rectangle using symmetry
   once; make each color's cube count a multiple of 10 with the demand
   readout; Generate queue (3 columns, Mixed, any seed); link one pair
   by hand; the live panel shows no errors and the solver at least one
   win. Undo and redo a few steps with Ctrl+Z / Ctrl+Y.
4. Save as `dev_editor_test`; Validate All Levels lists it as valid.
5. Play: the level opens in Play mode and is playable; stop, Clear
   override in the Play Level window.
6. Text grid: Copy export of the new level, paste into a new draft,
   Import; the board is identical.
7. PNG: import a small PNG (any pixel picture, e.g. exported from the
   text grid or drawn in any paint tool) against the palette; outliers,
   if any, are listed; Accept nearest fills them.
8. Close the window with unsaved changes: the save prompt appears.
9. Delete dev_editor_test afterwards (or keep it as a dev level; say
   which in the PR).
10. WebGL build: not needed (Editor assembly only).

## Report format

Plain text: files created and modified, the event and EditorPrefs APIs
verified, the named constants and values, a short description of the
window layout as built, test count, owner steps in order, deviations
with reasons.

## Resolved during implementation

- Keyboard through window-context shortcuts (ShortcutAttribute), so
  Ctrl+Z, Ctrl+S, B, E, G and R act on the editor only; letter shortcuts
  are ignored while a text field is edited.
- Closing with unsaved changes uses hasUnsavedChanges and SaveChanges
  with Unity's own dialog; New and Open ask Save / Don't Save / Cancel.
  The toolbar shows "Save*" while dirty; Undo and Redo show the history
  label as a tooltip.
- LevelDraft.TryBuildBoard is shared by QueueGenerator and the live
  panel (Module 07 change). Helper classes added beyond the spec:
  QueueSelection, PaletteSuggestions, CentreSplit, QueueGridLayout,
  ShooterPopupModel, ColorPickBuffer, DeferredCommand, DraftSnapshot,
  DraftRecovery, MasterPalette, MasterImport, PaletteActions.
- Layout reworked after the owner's check: Unity-style toolbar, full-
  height left (palette, tools, board) and right (queue) columns of fixed
  width, centre column split into canvas and a bottom area (import,
  generate, live panel) by a draggable splitter; 1-pixel separators;
  board border; drawn cell size capped at 40 px; window minSize.
- Live panel: bold coloured validator status, demand vs ammo table, a
  solver summary line ("N/6 runs won"), level header, colour metrics and
  runs as tables built from PressureReport data.
- Master palette (Assets/Editor/LevelEditing/MasterPalette.json, 16
  colours): click to add to the level palette; Remove unused; new
  drafts start with pink and cyan from it; colour picker next to Hex.
- Queue: add with a popup from the "+" cell (colour and ammo 10-50),
  edit by double click, drag and drop to move, context menu (Delete,
  Hidden, Unlink); the Insert and Move buttons were removed.
- Board: Clear board button; symmetry applies to Pencil and Eraser.
- Imports: text grid and PNG add missing colours from the master
  palette; a colour whose hex already exists maps to that entry; only
  colours near nothing remain outliers. New and Open clear the text grid
  and the outlier report. Validator gained DuplicatePaletteHex.
- Draft safety: the draft is written only before a domain reload and
  restored after it; a fresh open starts a new draft (reopen-last-level
  removed); closing after save or discard leaves nothing to restore.
  Deferred commands are non-serialized and cleared before reloads and
  Play mode changes; Play is refused while Unity compiles.
- Play Level window: Edit button per level, active override row
  highlighted.
- Found in play, fixed here: park delay default 0 (D28).
- Test fixtures give each colour its own hex. dev_stripes kept as the
  first hand-made level. 614 Edit Mode tests green.
