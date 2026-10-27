# Module 11 - Editor selection tool

Phase 6 of docs/ROADMAP.md. An editor-only module: one selection model
for Cubes and Board Elements, so the designer can click, move, copy,
paste and delete without switching tools first. No simulation, solver,
runtime or file format change.

Read first: docs/Modules/07 and 08 (core, window, Resolved sections),
docs/Modules/10 (Element tool, DraftElement, ElementTools, Resolved
section); LevelDraft, BoardTools, ElementTools, DraftEditor,
StrokeBuilder, BoardCanvasLayout, LevelEditorWindow (Canvas, Palette
partials, shortcuts).

## Responsibility

- A selection on the board: a set of Cells (Cubes, possibly empty
  Cells) and a set of elements.
- Clicking an element with any tool selects it.
- A Select tool for clicks, rectangles, moving, nudging, copy and paste.
- Delete removes what is selected, wherever the keyboard focus is in
  the canvas or the left panel (not while a text field is edited, and
  not while the queue grid has focus, where Delete keeps deleting
  Shooters).

## Out of scope

Anything outside the editor; queue selection (exists already); lasso or
free-form selection; rotate or flip of a selection.

## Model (UI-free, tested)

- `BoardSelection`: a rectangle of Cells (or empty), the element ids
  fully inside it plus any element clicked directly, and an anchor for
  drags. Cleared on New, Open, undo and redo when it no longer matches
  the draft (elements removed, board resized).
- `SelectionTools` (static, each operation one DraftEditor.Apply step,
  throwing on invalid input so it rolls back):
  - Delete(selection): empties the Cells' Cubes and removes the
    selected elements.
  - Move(selection, dx, dy): moves Cubes and elements together. Target
    Cells outside the board: rejected. Whatever the target holds that is
    not in the selection is overwritten: Cubes are replaced, and an
    element touched by even one target Cell is removed whole (elements
    are rectangles and are never cut). The operation returns the removed
    element count; the window shows it in the message line, e.g.
    "2 elements removed". Move and removals are one undo step.
  - Copy(selection) returns a clipboard (Cube colours by relative
    offset, empty Cells kept as holes, elements by relative rectangle,
    colour, type, hit count). The clipboard lives in the window for the
    session; it is not the system clipboard.
  - Paste(clipboard, x, y): places it with its top-left at (x, y);
    the same overwrite rules as Move (off-board rejected, Cubes
    replaced, touched elements removed whole). Pasting palette colour
    indices that are no longer in the palette is rejected with a message.
- Hit testing: element under a Cell (existing LevelDraft.ElementAt),
  Cells in a rectangle.

## Window

- Tool "Select" added to the Tools grid, shortcut V.
- Any tool: a left click on an element selects it (and does not paint,
  since painting already skips element Cells). Its fields (colour, hit
  count) appear under the tools as today, independent of the active
  tool. Clicking an empty or Cube Cell with a painting tool paints as
  today and clears the element selection. With a painting tool, a drag
  that starts on an element does nothing (no paint, no move); moving is
  done only with the Select tool.
- Select tool:
  - Click on a Cube or empty Cell: selects that Cell. Click on an
    element: selects the element.
  - Drag on empty or Cube Cells: rectangle selection with a dashed
    outline preview; releases into a selection of those Cells plus the
    elements fully inside.
  - Drag starting inside the current selection: moves it, with a
    preview of the moved content; elements that the drop would remove
    get a red outline during the drag; release applies Move.
  - Ctrl+C copies, Ctrl+V pastes at the cursor Cell (or at the
    selection's top-left when the cursor is outside the board; with no
    selection either, at the clipboard's original position), Ctrl+X
    cuts (Copy then Delete, one undo step for the delete).
  - Arrow keys nudge the selection by one Cell (one undo step each).
  - Escape clears the selection.
- Delete: removes the current selection (any tool). Today's Element
  tool "Delete" button stays and does the same.
- The Element tool keeps only creating elements (click or drag on empty
  or Cube Cells); clicking an existing element with it selects it like
  any other tool.
- Drawing: selected Cells get a dashed outline in the existing
  selection colour; selected elements get the existing element outline.
- Shortcuts are window-context ShortcutAttribute entries as today
  (Module 08); Ctrl+C / Ctrl+V / Ctrl+X / arrows / Escape must not reach
  Unity's scene while the window has focus. Verify the shortcut ids do
  not clash with the existing ones.

## Tests

- BoardSelection: rectangle selection includes only elements fully
  inside; cleared or clamped after resize and undo.
- SelectionTools: delete Cubes and elements; move with overwrite of
  Cubes, whole removal of a foreign element touched by one Cell (and
  the removed count), rejection of off-board targets; copy and
  paste round trip including holes and elements; paste rejected for a
  missing palette index; every operation is one undo step and a failed
  one leaves the draft and history unchanged.
- Window input split (which tool reacts to a click on an element)
  tested through a small non-GUI decision helper if one is extracted.

## Exit check (owner)

1. Zero compile errors and warnings; tests green, count reported.
2. With Pencil active, click a Hard Pixel: it is selected and its
   fields show; press Delete: it is gone; Ctrl+Z brings it back.
3. Select tool (V): drag a rectangle over Cubes and a Hard Pixel; drag
   the selection to another place; nudge with arrows; Delete; undo
   each step.
4. Drag a selection so it touches a corner of another Hard Pixel: that
   element shows a red outline; release: it is gone and the message
   line says so; Ctrl+Z brings back both the move and the element.
5. Copy a half of a symmetric drawing with Ctrl+C, paste it with Ctrl+V
   elsewhere, then Mirror if needed.
6. Ctrl+Z, Ctrl+C, Ctrl+V and arrows do nothing in the Scene view while
   the Level Editor has focus.
7. Use a new draft or a copy for these checks; do not save edits to the
   dev_ levels (they are test fixtures).
8. WebGL build: not needed (Editor assembly only).

## Report format

Plain text: files created and modified, the selection model, the
shortcut ids added, test count, owner steps in order, deviations with
reasons.

## Resolved during implementation

- BoardSelection: an optional Cell rectangle plus element rectangles
  (elements are named by rectangle, not index, so colour and hit-count
  edits and index shifts keep them). Clamp clears the whole selection
  when the board size changed or a selected element is gone;
  DropMissingElements removes only erased elements after a right
  stroke. SelectionClipboard is plain data; BoardSelection.SelectPasted
  builds the selection after a paste. MatchesDraft guards tools and
  drawing.
- Plan answers: empty Cells in a moved or pasted rectangle erase what
  they land on; Copy, Cut, Paste, arrows and Escape work with any tool;
  a left paint, fill or create clears the selection (right erase keeps
  it); pasted content becomes the selection; the "Delete Shooters"
  shortcut id is now "Delete".
- Follow-ups after the owner's test: elements and the selection drag
  with any tool (a click inside the selection selects, it never
  paints; Eraser included); the click/drag split is by Cell, as the
  canvas always did. Right-button strokes remove the elements they
  touch whole, with the red outline preview (BoardTools.ElementsOnCells
  and EraseWithElements; Symmetry applies). Left-button Eraser still
  erases Cubes only. Element tool shortcut U.
- Queue: a "+" cell after the last column header adds a column through
  the same path as "Columns +" (QueueTools.SetColumnCount, limits 1..6;
  dimmed at 6). Right-click on a column header opens "Delete column":
  QueueTools.DeleteColumn removes the column and its Shooters, links
  go through NormalizeLinks (a pair dissolves, larger groups renumber),
  QueueSelection.RemoveColumn shifts the selection. The queue panel
  width is derived from MaxColumnCount, cell size, gap and scrollbar
  widths (floor 300, taken from the centre column, which keeps 240);
  a too-narrow window scrolls the grid horizontally.
- Undo labels: Move selection, Nudge, Delete selection, Cut, Paste,
  Erase, Column count, Delete column. Copy shows "Copied WxH.".
- Claude Code edited one test file with sed (rule 8 breach, result
  correct). 853 tests green, one ignored until Module 12.
- Later fix (Module 12a branch): Escape cannot be a ShortcutAttribute
  binding; it is handled in OnGUI instead.
