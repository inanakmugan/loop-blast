# Module 24 - WebGL performance check

Phase 7 of docs/ROADMAP.md, last module of the phase. Measures the game
where reviewers will play it, in a desktop browser and a phone browser,
and fixes only what the numbers show (D54). Haptics and Android builds
are deferred (D54).

Read first: docs/DECISIONS.md D52, D53, D54; docs/LESSONS.md (WebGL
performance, Audio on WebGL, Learned here); the Resolved sections of
Modules 21, 22 and 23; the current GameBootstrap, GameView, ShotEffects,
BoardRenderer, LevelsButtonView, TapInput, Layout, RuntimeLevelCatalog,
LevelPickerView and the Dev menu commands.

## Responsibility

- A dense 20x20 development level for measuring.
- An FPS readout and a development autoplay, both in development builds
  only, so heavy firing can be reproduced and read on a phone.
- A measured baseline, and fixes for whatever misses the targets.

## Out of scope

Android builds and haptics (D54); new effects or art; the itch.io page
and its custom WebGL template (Phase 9); any rule, timing or event
change.

## Targets

- 60 fps in the desktop browser during heavy firing (all Trays used) on
  dev_perf; the phone browser (Galaxy A72, Chrome) at 60 fps or as close
  as the device allows, reported as average and worst 2 s.
- No GC allocation per frame during play (Profiler, GC Alloc column),
  DOTween's own pooling excepted as in Module 22.
- Draw events in the Frame Debugger stay near the Module 22 figures
  (about 25 idle, 42 heavy firing).

## 1. dev_perf level

- Assets/Resources/Levels/dev_perf.json: a 20x20 picture, dense (at
  least 340 Cubes), 6 Colours, 5 Queue columns, with one Pixel Pipe and
  two Hard Pixels so refills and element hits are part of the load.
- Must pass Validate All Levels and play to Won under Greedy in the
  Solver Report. Shows in the development level list like the other
  dev_ levels.

## 2. FPS readout (development builds only)

- A small text in the top-left corner under the Levels button: frames
  per second averaged over 0.5 s, the worst frame time in ms over the
  last 2 s.
- Created only when Debug.isDebugBuild (and in the Editor); release
  builds have no object for it.
- Updates its text at most twice a second, through TMP SetText with
  format arguments (no string allocation).

## 3. Development autoplay (development builds only)

- A small "Auto" button next to the Levels button toggles autoplay.
- While on, whenever a Tray is free it taps the front-row Shooter of the
  next launchable column (round robin), and relaunches parked Shooters
  first; it sends ordinary SimInputs through the same path as a tap.
  It never uses boosters.
- Off by default; stays off after a restart. Its rule lives in a pure
  helper with Edit Mode tests.
- Purpose: reproducible heavy firing while the owner watches the
  readout or holds the phone; it is not a solver and need not win.

## 4. Measurement

Owner steps, with exact numbers reported back:
1. Editor: Frame Debugger draw events on dev_perf, idle and during
   autoplay.
2. Desktop: a WebGL Development Build with Autoconnect Profiler, run in
   Chrome; dev_perf on autoplay for 30 s. Record CPU main thread
   average and worst ms, GC Alloc per frame, rendering ms, WebGL heap.
3. Phone: a development build uploaded to a restricted (draft) itch.io
   page with Decompression Fallback on, opened in Chrome on the A72;
   dev_perf on autoplay for 60 s, readout average and worst noted at 10,
   30 and 60 s.
4. Release build size (Brotli, total of the Build folder).

## 5. Fixes

- Only for a target that is missed, from the Profiler data. Claude Code
  proposes each fix with the measured cause and waits for approval; no
  speculative optimisation.
- Typical suspects to check first: per-frame text rebuilds, per-shot
  allocations, sprite sorting or material breaks during heavy firing,
  Update loops over all Cells.

## Tests

- dev_perf: validates and Greedy plays it to Won (through the existing
  level tests if they cover every level; otherwise one test).
- Autoplay helper: picks the next launchable column round robin, parked
  Shooters first, nothing when no Tray is free, skips locked and
  unlaunchable groups.
- FPS readout math (averaging window, worst frame) as a pure helper.
- Existing tests stay green.

## Exit check (owner)

1. Zero compile errors and warnings; tests green, count reported.
2. dev_perf in Validate All Levels and the Solver Report.
3. Readout and Auto button in a development build, absent in a release
   build.
4. Numbers from section 4 reported; targets met or the remaining gap
   accepted by the owner; numbers recorded in DECISIONS (D55).

## Report format

Plain text: files created and modified, dev_perf summary (size, Cube
count, Colours, elements, solver result), where the readout and Auto
button sit, the autoplay rule, test count, owner steps in order,
deviations with reasons. After the measurement round: each number, each
proposed fix with its cause.

## Resolved during implementation

- Plan answers: the autoplay restarts a finished level after the result
  overlay has shown for AutoRestartDelaySeconds (1.0) and stays on; the
  player's Restart and the level list turn it off. Greedy means
  GreedyExposed; FrontFirst times out on dev_perf, accepted. In the
  Editor the readout and Auto are hidden unless Loop Blast > Dev > Show
  Perf Tools is checked (EditorPrefs); development builds always show
  them, release builds create neither. Overlap of Auto with long dev
  level names accepted (development only).
- dev_perf: a house under a sun, 387 Cubes, a yellow single-stage Pipe
  of 22 as the sun, two sky Hard Pixels of 5 and 6 as windows, 21
  Shooters in 5 columns; won by GreedyExposed, Patient and Random.
- The worst frame is the worst of the last four 0.5 s blocks.
- The WebGL Profiler connection was unreliable and a browser tab in the
  background is throttled; GC was measured in the Editor with Deep
  Profile, speed in the browser with the readout.
- Fix round 1: PipeView, ElementView (Hard Pixel) and DoorView counts set
  through SetText("{0}", value) instead of int.ToString. BotView's
  allocation in the Editor is TMP's Editor-only text copy; no fix.
- Measured numbers in D55. 1713 tests green.
- Later (Phase 8): tall screens (20:9 phones) show empty bands above and
  below the 9:16 reference area; pin the top row to the top safe edge,
  the booster strip to the bottom one, and give the extra height to the
  Queue. Move the development Levels and Auto buttons off the level
  title row.
