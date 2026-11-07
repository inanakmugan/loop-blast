# Module 27 - Tall-screen layout and Hand rows

First module of Phase 8 (docs/ROADMAP.md). Phones taller than the 9:16
reference (20:9, 19.5:9) show empty bands above and below the play area
today (Module 24, Later). This module anchors the screen to the safe
edges, gives the extra height to the Queue, lets Hand mode show about
five full rows on every phone, and moves the development buttons off
the title row. The menus of Phase 8 will use the same anchoring. Rules,
the simulation and its events do not change.

Read first: docs/DECISIONS.md D18, D29, D49-D52, D54, D55; docs/LESSONS.md;
the Resolved sections of Modules 09 (Hand mode), 21 (layout, camera),
22, 23 (mute button) and 24 (readout, Auto, Later); the current Layout,
CameraFraming, GameBootstrap, GameView, BoardRenderer, QueueView,
SlotsView, BoosterBarView, HudView, LevelsButtonView, the FPS readout and
autoplay views, TapInput, the background view and the Setup Game Scene
command.

## Responsibility

- A pure screen layout helper: from the screen size and the safe area it
  gives the camera framing, the anchors of the top row, the board block
  and the booster strip, the Queue area and the number of Queue rows to
  show, in normal and in Hand mode.
- Every gameplay view placed from that result instead of fixed
  positions for the 9:16 reference.
- Hand mode with about five full Queue rows on every supported aspect.
- A single development "Dev" button with a small panel for Levels and
  Auto.

## Out of scope

Menus and their screens (later Phase 8 modules, which reuse the
helper); landscape play; the itch.io page template and embed size
(Phase 9); new art; any change to the board block's size or to firing
alignment.

## Aspect rules

Reference area 18 x 32 world units (9:16), as today.

- Taller than 9:16 (most phones): the width fits 18 units; the visible
  height grows (20:9 about 40 units, 21:9 about 42).
  1. The top row (Level N, mute; coins and hearts later) sits against
     the top safe edge.
  2. The board block (Board, Conveyor, Gate, Tray stack, Slots) keeps
     its size and sits under the top row with the same gap as on 9:16.
  3. The booster strip sits against the bottom safe edge.
  4. All the remaining height goes to the Queue area between the Slots
     and the booster strip.
- 9:16 exactly: the result matches today's layout (no visible change).
- Shorter or wider than 9:16 (tablets, desktop browser windows): the
  height fits 32 units and the area is centred with side bands, as
  today.
- The background gradient always fills the whole screen, safe area or
  not, at any aspect.
- Preferred approach (report if another is chosen): the board block
  keeps its world position, the camera moves so the top row meets the
  top safe edge, and only the Queue area and the booster strip move with
  the bottom edge. This keeps the Conveyor path, lap mapping and every
  board view untouched.

## Queue rows

- Normal mode: the Queue shows as many full rows as fit in its area,
  plus the next row peeking above the booster strip as on 9:16 today
  (Module 21: about 0.4 of a row). The row count is computed by the
  helper, never hard-coded; the Queue view pools enough row views for
  the tallest supported aspect.
- Hand mode (D29): the Queue area grows upward over the Slots and the
  lower Board edge as today, far enough to show HandFullRows (default 5)
  full rows plus a partial one; deeper rows stay reachable by scrolling.
  On tall screens it needs to cover less of the Board. If 5 rows cannot
  fit at some aspect, show as many as fit and report it.
- Row spacing, Bot size and dimming of back rows do not change.

## Development buttons

- One small "Dev" button at the top left, under the top safe edge,
  clear of "Level N" and the mute button. Tapping it opens a small panel
  with Levels and Auto; tapping outside or on Dev again closes it.
- The FPS readout sits under the Dev button and never overlaps the top
  row or the Board.
- Same visibility rule as Module 24: development builds always; the
  Editor only with Loop Blast > Dev > Show Perf Tools; release builds
  create none of these objects.
- Auto keeps its Module 24 behaviour; the panel only moves where it is
  started from.

## Screen changes

- The layout is computed at level build and again whenever the screen
  size or the safe area changes (browser window resize, phone rotation,
  the mobile browser bar showing or hiding). A rebuild of the layout
  never restarts the level or touches the simulation.
- No per-frame allocation from the change check (compare cached values).
- Taps are routed through the same helper result, so hit areas follow
  the views.

## Configuration

- Gaps, HandFullRows, the peek fraction and any new anchor offsets are
  named fields on the existing layout config (or Layout constants where
  the value is a fixed part of the 9:16 reference), not call-site
  numbers.
- Layout's hard-coded animation durations found by the code review move
  to the config they belong to in this module, since the file is open.

## Tests

- Helper, pure Edit Mode tests at 9:16, 19.5:9, 20:9, 21:9, 3:4 and a
  landscape 16:9 window, each with and without a safe area inset:
  - 9:16 equals today's positions;
  - top row and booster strip touch their safe edges on tall screens;
  - board block size unchanged at every aspect;
  - the Queue row count grows with height, normal and Hand mode;
  - Hand mode shows at least 5 full rows on 19.5:9 and 20:9;
  - side bands on wide screens, nothing outside the visible area.
- Existing tests stay green.

## Exit check (owner)

1. Zero compile errors and warnings; tests green, count reported.
2. Editor Game view presets 9:16, 19.5:9, 20:9, 21:9 and 3:4: no empty
   bands above or below on the phone ratios, the top row and booster
   strip on the edges, more Queue rows on the taller ones; 3:4 as
   today with side bands.
3. Hand mode on each preset: about five full rows, scrolling works.
4. Resize the Game view while a level plays: the layout follows, the
   level keeps running.
5. Development build: Dev button opens Levels and Auto, readout under
   it, nothing overlaps "Level N" or mute; release build shows none.
6. WebGL on the iPhone 13 Pro (Safari) and the Galaxy A72 (Chrome):
   screenshots in normal and Hand mode, bar shown and hidden.

## Report format

Plain text: files created and modified, the helper's inputs and outputs,
the approach for the camera and the board block, the Queue row counts
per tested aspect (normal and Hand), the new config fields with
defaults, where the Dev button and readout sit, how screen changes are
detected, test count, owner steps in order, deviations with reasons.

## Resolved during implementation

- Plan answers: ScreenLayout.Compute(screen size, Screen.safeArea) in
  Runtime (Unity value types, no scene access) returns every anchor;
  GameView.ApplyLayout and GameBootstrap pass it to the views, and each
  hit test uses its stored values. Layout.CameraFraming and the
  CameraFramingTests were replaced by ScreenLayoutTests. Unity 6000.3
  has no screen resize event: GameBootstrap compares Screen.width,
  Screen.height and Screen.safeArea each frame and relayouts on change
  without allocating or touching the simulation. Development builds log
  the screen and safe area at level start and on change.
- Camera: the safe area holds the 18 x 32 reference as before; the
  camera moves, the Board, Conveyor path, lap mapping and firing keep
  their world positions. BoardBlock now means the Conveyor's outer rect
  (Board, Conveyor, Gate, Tray stack); the Slot row is its own rect and
  moves with the Slot gap.
- Layout rule, settled over three play-test rounds (D61 principle: on
  tall screens every value that grows is a fixed share of the screen,
  never a leftover). With S the safe height and E = max(0, S - 32):
  booster strip StripSafeHeightFraction x S (about 0.091, derived from
  9:16), buttons centred as a group; top gap 0.1 x E; Slot gap 0.08 x E;
  Queue gap 0.15 x E; the Queue shows whole rows and the peek row takes
  the rounding (from 0.4 of a row up to the whole Bot), anything beyond
  split equally between the Slot and Queue gaps. 9:16, 3:4 and wider
  screens are unchanged.
- Rejected on the way: all extra height to the Queue with the leftover
  in the strip (the strip height jumped between aspects); a 0.3 top gap
  taking the leftover (the board sat too low); a 0.15 Slot gap taking
  half the leftover (the Slots floated far from the Conveyor).
- Values with a full safe area: 19.5:9 top 0.70, Slot gap 0.70, Queue
  gap 1.19, 3 rows with the 4th fully shown; 20:9 top 0.80, Slot gap
  1.07, Queue gap 1.63, 3 rows with the 4th fully shown; 21:9 top 1.00,
  Slot gap 0.80, Queue gap 1.50, 4 rows and 0.81 of the 5th.
- Hand mode: rows placed up from the strip, 5 full rows plus an exact 0.4
  partial row on every tested aspect (the 9:16 panel top rose from -2.4
  to 1.73); the panel top is clamped at the top of the moved Slot row;
  the booster strip, buttons, tray flight and banners draw above the
  Hand Queue layers. Peek rows stay non-tappable.
- Dev menu: one Dev button at (-7.6, 14.9) on the title row with a panel
  for Levels and Auto; Auto keeps the panel open and turns Dev green; an
  outside tap closes it and is consumed; the FPS readout sits under it.
  LevelsButtonView and AutoButtonView were removed.
- The eight view durations the code review listed (belt tween, refill
  flight, shuffle lerp, reject shake, Hand pulse, Tube and Key fades,
  auto-restart) moved from Layout to EffectsConfig with the same
  defaults.
- The continue flow's temporary Slot row is still not drawn; it comes
  with the continue screen.
- Device check deferred: the owner tested in the Editor (Game view
  presets and Device Simulator); the phone pass is done once with the
  menus (ROADMAP Phase 8 exit).
- Fix found in Unity: a Vector2 compared with exact equality failed by
  float rounding; layout tests compare per component with a tolerance.
- Tests green in Unity.
