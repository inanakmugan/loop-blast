# Module 53 - Web save and update round

Phase 10 (docs/ROADMAP.md, D88 to D91). The first update after release:
progress survives a new upload, the page's loading screen names the
game, and a few small faults are fixed.

Read first: docs/DECISIONS.md D65, D66, D88 to D91;
docs/ARCHITECTURE.md sections 6 and 7; TextSaveStore, SettingsStore,
ITextStorage, SaveKeys, PlayerPrefsTextStorage; AppRoot, GameBootstrap,
TapInput, LevelDialogs, SettingsDialogs; the page template in
Assets/WebGLTemplates/LoopBlast and the plugins in Assets/Plugins/WebGL.

## Decisions taken with the owner

- D88 to D91.
- No package, engine module or stripping setting changes in this module.
- The SRP Batcher stays on; it is measured another time.

## 1. The web save (D88)

- An ITextStorage over the browser's localStorage with another
  ITextStorage behind it. The class is engine-free code in
  Serialization, so its tests run in CI; the browser is behind a small
  interface (read, write, remove, each telling whether it worked).
- Reading: the browser first, then the fallback.
- A write the browser refuses goes to the fallback, and the older copy
  in the browser is removed. When it cannot be removed, a marker for
  that key in the fallback says that the fallback is the newer one. The
  next write the browser accepts clears the marker and the fallback's
  copy. Markers are kept per key.
- Deleting removes the key from both places. A key whose removal the
  browser refuses must still read as absent.
- The browser storage never throws into the game: a call that throws
  counts as refused. One warning is logged for a session's first refusal.
- Flush reaches the fallback only when something was written there.
- A new .jslib holds the three browser calls, each inside a try, with
  names prefixed LoopBlast_.
- AppRoot and GameBootstrap get their storage from one place that picks
  localStorage in a WebGL player and PlayerPrefs elsewhere. Editor
  commands, the capture tools and the Play Mode tests stay on
  PlayerPrefs.
- Comments that say the web save is PlayerPrefs or IndexedDB are
  updated.

## 2. The page (D89)

- A script in Tools/Media writes the title as a transparent PNG with the
  cover's font, outline and shadow and one colour per letter.
  make_cover.py's output must not change. The picture goes to the
  template's TemplateData folder; it is shown above the bar and scales
  with the frame.
- A loader script that does not arrive, and an error before the game has
  started, show one plain sentence with the advice to reload. Errors
  after the start behave as they do now.
- When the phone keyboard closes, the page returns to its place if the
  browser scrolled it.
- The rest of the template stays: the frame, the pixel ratio cap and the
  keyboard bar rules of Module 50.

## 3. Leaving levels 1 to 3 (D90)

- MetaSession drops a leftover attempt on a level whose restart is free:
  no heart, no recorded loss, no streak change, and it reports no
  recovered loss. From level 4 on nothing changes.

## 4. Small faults

- A press held in Hand mode when the pause panel opens (Escape, a hidden
  page) is dropped. After Resume no Bot launches and no booster is
  spent.
- A volume changed by a slider is saved however the panel closes,
  Escape during the drag included, in a level and on the map.
- A level that fails to start for any catchable reason returns to the
  map with the existing notice, and AppRoot does not hide the menu for a
  Game scene whose bootstrap failed. The release build catches only
  explicitly thrown exceptions; that setting stays.

## 5. HDR (D91)

- A menu command under Loop Blast > Config turns HDR off in the pipeline
  asset. It compares before it saves and can be run any number of
  times. A test checks the asset.

## 6. Unused kit icons

- icon_close, icon_pause and icon_vibration leave the recipe, the import
  config, UiKitSet and the tests in one change. Import UI Kit and Remove
  Unused Kit Images then clean the atlas and the files.

## Tests

- Storage: accepted, refused and throwing reads, writes and removals;
  the marker across a new session; two keys with one refused; delete
  with a refused removal; an unreadable save backed up through the new
  storage.
- Meta: a leftover attempt on level 3 and on level 4.
- Input: a held Hand press across a pause.
- Settings: a panel closed during a drag saves the volume.
- Plugin: the new .jslib is imported for WebGL and defines the calls.
- The new engine-free tests are added to the CI project's list.

## Done when

1. Zero compile errors and warnings; Run Tests And Save Results green;
   CI green on the PR.
2. The dialog captures and portfolio shots show no visible change with
   HDR off.
3. In a WebGL Test build on a desktop browser and a phone: the title
   shows while loading; progress and settings survive a reload; typing
   the name leaves the page in place.
4. The release build is on itch.io. A second upload of it keeps the
   progress made in the first; only then does the page say that progress
   is kept across updates.
5. The Level Editor shot in media/screens is retaken with a level whose
   live panel shows won runs.

## Report format

Plain text, also written to Claude outputs/report.md: files changed,
test counts, the owner's Unity steps in order with exact menu paths,
deviations with reasons.

## Resolved during implementation

- The storage is LocalStorageTextStorage over IBrowserStorage, both in
  Serialization; WebLocalStorage holds the DllImports and
  GameTextStorage is the one place that picks the storage. The .jslib
  returns nothing both for a missing key and for a failed read, so the
  two are treated alike: the fallback is asked.
- Tools/Media/make_logo.py makes the title, 782 x 612. Its letters have a
  darker lower edge and a lighter top.
- Unused kit icons: Remove Unused Kit Images protected every file that
  starts with "icon_" and would never have found the three. The prefix
  is no longer protected; an icon stays when the config lists it or an
  asset references it. The command takes the icons out of the atlas
  itself, so Import UI Kit was not needed.
- SliderVolumes holds the one rule for saving the volumes, for the pause
  panel and the map's settings. Letting go of a slider that did not move
  no longer rounds the saved volume to a slider step.
- A failed level start tears the level down, logs the whole exception
  and always tells the host, also for the next level in free play.
- HDR off: 20 of the 64 dialog captures and the six portfolio shots were
  compared by pixel with those made before. No visible change; the shots
  in media/screens stay as they are.
- ImportUiKitTests also recognises Unity's second log line for a locked
  .meta ("Failed to write meta file"), so that case is tried again too.
- Edit Mode 4816 and Play Mode 32 tests green. The WebGL Test build was
  checked in a desktop browser and on a phone.
- The release, the check with a second upload and the new Level Editor
  shot move to the end of Module 54, so the game is built, played
  through and uploaded once for both modules.
