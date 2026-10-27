# Module 12a - Development build level picker

Phase 6 of docs/ROADMAP.md, a small development tool between Modules 12
and 13. In Development Builds the game opens on a level list, so any
level (dev_ levels included) can be tested in WebGL or on Android
without changing the Bootstrap level. Release builds are unchanged.

Read first: docs/Modules/04 and 05 (with their Resolved sections);
GameBootstrap, LevelLoader, LevelSelection, OverlayView, TapInput,
HudView, the Editor LevelCatalog and DevLevelWindow.

## Responsibility

- Decide at startup whether the picker is shown: only when
  `Debug.isDebugBuild` is true in a player build. In the Editor, Play
  keeps today's behaviour (serialized level or the Play Level...
  override); the picker can be forced in the Editor with a SessionState
  flag set from `Loop Blast > Dev > Play Level...` (a "Start with level
  list" button), so it can be checked without a build.
- List every level JSON under Resources/Levels at runtime (the Editor
  LevelCatalog reads the file system and cannot be used in a player).
- Start the chosen level; return to the list from the game.

## Out of scope

The real level map, menus, progression and locking (Phase 8); any
change to release builds; level thumbnails; search.

## Runtime

- `RuntimeLevelCatalog` (pure part testable): names of the TextAssets
  under Resources/Levels, ordered: level_ names by number, then dev_
  names alphabetically, then anything else alphabetically. The ordering
  is a pure function on a list of names.
- `LevelPickerView`: placeholder list in the existing view style (the
  same text and tappable-square approach as OverlayView, or the
  existing canvas if the HUD already uses one; report which). One row
  per level with its name; vertical scrolling by drag or wheel when the
  list is longer than the screen; tap starts the level. A title line
  "Levels (development build)".
- GameBootstrap: when the picker is active, start on the list instead
  of the serialized level; starting a level builds the game view as a
  normal start does; returning tears it down cleanly (pools, events,
  subscriptions) and shows the list again. No scene reload unless that
  is already the restart path; report which.
- In-game: a small "Levels" button in a top corner, only when the
  picker is active, and the same button on the win and loss overlays.
  It must not overlap the HUD or the booster bar; taps on it never reach
  the game input.
- A level that fails to load or validate shows its error line in the
  list (red) instead of starting.
- Release builds: no picker object, no button, no behaviour change.
  The picker code may compile into release builds but must not run.

## Tests

- Ordering function: level_002 before level_010, dev_ after level_,
  others last, stable for equal prefixes.
- Startup decision: debug build on/off, Editor flag on/off.
- Anything else non-GUI that is extracted (row hit testing, scroll
  clamp).

## Exit check (owner)

1. Zero compile errors and warnings; tests green, count reported.
2. Editor: Play Level... with "Start with level list": the list shows
   all levels; tap dev_keys, play, press Levels, pick level_001.
3. Normal Play in the Editor still starts the Bootstrap level directly.
4. WebGL build with Development Build checked: the list appears; every
   level starts; Levels returns from game, win and loss screens.
5. WebGL build without Development Build: starts level_001 as before,
   no Levels button.
6. Bootstrap level stays level_001; nothing to revert before commit.

## Report format

Plain text: files created and modified, how the picker decides it is
active, how a level is torn down and rebuilt, test count, owner steps
in order, deviations with reasons.
