# Module 04 - Runtime MVP

Phase 4 of docs/ROADMAP.md. The first playable build: Level 1 rendered
and controlled in Unity, driven by the Module 02 simulation, with win
and lose screens and restart. Placeholder visuals (D18: Bots are
colored squares with a number for now). No boosters, no meta, no
menus beyond the two overlays.

Read first: docs/ARCHITECTURE.md section 7; docs/MECHANICS.md section
1 (screen layout), 6, 7, 8 and 10 (HUD); docs/DECISIONS.md D18; the
public surface of Sim, SimState, QueueState, LapGeometry, LapSegment,
SimEvent (Module 02) and LevelJson / LevelMapper (Module 01).

## Responsibility

Turn SimState and the event stream into what the player sees, and turn
taps into SimInput. No game rules live here: if the view needs to know
something, it reads SimState or listens to an event; it never
recomputes a rule.

## Out of scope

Boosters, hearts, coins, level select, settings, ads, audio, haptics,
real sprites, VFX beyond a one-frame flash, animation tweens beyond
simple lerps, Android-specific work. Performance tuning (Phase 7) -
but the structure must not fight it: pooled views, one material.

## Approach: code-first scene

The scene `Assets/Scenes/Game.unity` contains a camera and ONE empty
GameObject named `GameBootstrap` with the `GameBootstrap` component and
a reference to `Assets/Resources/SimConfig.asset`. Everything else
(canvas, board, conveyor, bots, queue, slots, HUD, overlays) is created
by code at startup from primitives: sprites made from a generated 1x1
white texture (`Sprite.Create`), colors applied per renderer, text via
TextMeshPro. No prefabs, no hand-edited scene YAML, no .meta files
written by Claude Code. The owner creates the scene and the one
GameObject by hand (steps at the end).

## Files to create

Assets/Scripts/Runtime/
- GameBootstrap.cs - MonoBehaviour; the only scene object. Serialized
  fields: SimConfig, level name (default "level_001"), and the sprite
  material (Sprite-Unlit-Default from the URP package, assigned by the
  owner; Shader.Find is not reliable in WebGL builds). Loads the level
  and config, builds the view tree, owns the SimDriver and the restart
  cycle.
- LevelLoader.cs - static: loads `Levels/level_NNN` TextAsset from
  Resources, parses with LevelJson + LevelMapper, runs LevelValidator
  and throws with the codes on failure.
- SimDriver.cs - plain class (no MonoBehaviour): accumulates
  Time.deltaTime, calls Sim.Step at TicksPerSecond with a cap of
  MaxStepsPerFrame (const 4) to avoid spiral of death, pulls pending
  inputs from TapInput, forwards events to GameView. Exposes `Sim`,
  `Alpha` (0..1 fraction of the current tick elapsed, for
  interpolation; optional in this module, can be 0).
- Layout.cs - static consts in world units for the 9:16 reference:
  conveyor outer rect, conveyor thickness, board inner rect, gate
  position, slot row rect, queue area rect, HUD positions, camera
  orthographic size and how it adapts to other aspects (contain: the
  18x32 reference area is always fully visible).
- SpriteLibrary.cs - static: the shared white square sprite and a
  rounded variant is not needed; one `Square` sprite, one material
  (`Sprite-Unlit-Default`), helper `MakeSquare(parent, name, color,
  size, sortingOrder)`.
- GameView.cs - plain class: receives events from SimDriver and routes
  them to the sub-views; holds references to all sub-views; `Rebuild
  (SimState)` for restart.
- BoardRenderer.cs - creates one pooled CubeView per non-empty cell;
  maps cell (x, y) to world; on CubeDestroyed hides the cube and spawns
  a one-frame flash square; on Rebuild shows all.
- CubeView.cs - SpriteRenderer wrapper; color via SpriteRenderer.color
  (per-vertex, keeps batching); pooled.
- ConveyorPath.cs - plain class, pure math: maps a lap position in
  [0, LapUnits) to a world point and a facing direction, using
  LapGeometry segments and Layout. Firing segments map linearly onto the
  board's extent on that edge (so a Bot in segment (Bottom, c) sits
  exactly below column c); corner and gate segments map onto the
  conveyor stretch between the board extent and the conveyor corner.
  Unit-testable.
- ConveyorView.cs - draws the conveyor as four stretched squares plus a
  gate marker and the tray counter anchor.
- BotView.cs - a square + a TextMeshPro number child; `Apply(
  ShooterInstance)` sets color, number, hidden look (grey + "?"),
  position from ConveyorPath when OnConveyor, slot anchor when Parked,
  hidden when Pending or Gone; pooled by ShooterId.
- QueueView.cs - renders the queue columns from QueueState: front row
  bright, rows behind dimmed, hidden cells as grey "?", link bars as
  thin squares between linked members; re-laid out on QueueAdvanced
  and ShooterRevealed; exposes `HitTest(worldPoint) -> column?`.
- SlotsView.cs - five slot frames, a red tint while
  SlotsFullWarningActive; `HitTest(worldPoint) -> slot?`; parked bots
  are positioned by BotView using `SlotAnchor(index)`.
- HudView.cs - level label ("Level N", N parsed from the trailing digits
  of LevelData.Id, falling back to Name), tray counter "free/total", a small phase
  label ("FINALE" when in Finale) using TextMeshPro on a world-space
  canvas or plain TMP world text; owner's choice is not needed, use
  TextMeshPro (not TextMeshProUGUI) world-space text objects to avoid
  a canvas entirely.
- OverlayView.cs - a full-screen dark square + text + one tappable
  button square for Won ("Level complete" / "Play again") and Lost
  ("Out of space" or "No shooter can reach its color" / "Retry");
  tapping the button calls GameBootstrap.Restart().
- TapInput.cs - plain class using the Input System package:
  `Pointer.current` press this frame -> screen point -> world point via
  the camera; hit-tests in order: overlay button, slots, queue columns;
  enqueues SimInput for the driver. Dedupe: at most one input per
  frame.
- LoopBlast.Runtime.asmdef: add `Unity.TextMeshPro` to references
  (name as Unity lists it in this version; if the TMP assembly is part
  of `Unity.ugui`, reference that instead and say so).

Assets/Tests/
- ConveyorPathTests.cs: segment (Bottom, 0) start maps to the board's
  left x at the bottom conveyor y; (Top, W-1) maps to the right x at
  the top; position 0 and LapUnits-1 are both at the gate side; the
  path is continuous (consecutive positions are closer than one cell).
  Requires adding `LoopBlast.Runtime` to the Tests asmdef references.
- LevelLoaderTests.cs: loads level_001, throws on a missing level name
  with a message containing the name.

## Visual spec (placeholder)

- Background: dark blue-grey (#2B2F4A).
- Conveyor: lighter grey band (#8C93B0), thickness Layout.ConveyorWidth;
  gate: a small white square at bottom-left; tray counter text below it.
- Board: cubes are squares of 90% cell size in the palette hex color;
  cell size = inner rect width / max(Width, Height) so any board fits
  and stays centered.
- Bot: square of 1.4 cells in its color, number centered in white with
  a dark outline; hidden Bot: #7A7A8A with "?"; Pending: not shown;
  a parked Bot sits in its slot frame.
- Queue: columns centered under the slots; queue Bots have a fixed
  size (1.8 world units) independent of the board's cell size; row 0 at
  full alpha, rows 1+ at 45% alpha; a vertical gap of 0.15 of the Bot
  size between rows.
- Slots: five rounded-looking squares (plain squares are fine) in
  #3A3F5E with a #FF4D4D tint while the warning is active.
- Overlays: 70% black full-screen square at sorting order 100; text and
  button above it.
- Sorting orders: background 0, conveyor 5, board 10, flash 15, bots 20,
  queue 20, slots 18, HUD 30, overlay 100+.

## Game flow

- Startup: GameBootstrap.Awake loads SimConfig (serialized field),
  LevelLoader.Load("level_001"), builds Sim, builds views, applies
  Sim.InitialEvents, starts the driver.
- Update: TapInput polls; SimDriver steps; after stepping, views that
  depend on continuous state (BotView positions, tray counter) refresh
  from SimState once per frame; event-driven views update on events.
- Won: Won event -> OverlayView shows "Level complete"; driver stops.
- Lost: Lost event -> OverlayView shows the reason; driver stops.
- Restart: GameBootstrap.Restart() builds a fresh Sim from the same
  LevelData, calls GameView.Rebuild, applies InitialEvents, resumes.
- Pause: not in this module (no app-lifecycle handling beyond Unity's
  default).

## Owner steps in the Editor (do these before the first Play)

1. Window > Package Manager > Unity Registry: confirm "Input System"
   and "TextMeshPro" (in Unity 6: part of "Unity UI" / "com.unity.ugui")
   are installed. The template already has Input System.
2. Window > TextMeshPro > Import TMP Essential Resources (one click,
   adds Assets/TextMesh Pro).
3. File > New Scene > Basic 2D (Built-in) or "2D (URP)" template >
   save as Assets/Scenes/Game.unity.
4. In the Hierarchy: right-click > Create Empty > rename to
   `GameBootstrap`. With it selected: Inspector > Add Component >
   type "GameBootstrap" > add. In the component's `Sim Config` field,
   drag Assets/Resources/SimConfig.asset.
5. Main Camera: Projection Orthographic (default in 2D), Background
   color #2B2F4A (the bootstrap also sets it).
6. File > Build Profiles > Scene List: add Game.unity, remove
   SampleScene (or keep it unticked).
7. Press Play.

## Exit check (owner)

1. Zero errors and warnings on compile and on entering Play mode.
2. Level 1 is playable with the mouse in the Editor: tap a front Bot,
   it rides the conveyor and destroys pink/cyan cubes one per column,
   parks in a slot with its remaining number, relaunches on tap, the
   tray counter moves 5/5 -> 4/5 -> ..., FINALE label appears when the
   trigger fires and bots speed up, the win overlay appears when the
   board is empty, "Play again" restarts.
3. Lose path: Level 1 cannot be lost (six shooters, five trays: the
   finale fires as soon as a 10-ammo shooter is spent, and nothing
   parks in Finale). Use Assets/Resources/Levels/dev_lose.json (10x5,
   A20 / B20 / A10, 2 trays, 1 slot): set Level Name to dev_lose,
   launch A20 (parks with 4), then B20 without relaunching A20 -> it
   returns with 6 and finds no slot -> "Out of space" overlay -> Retry
   works. Set Level Name back to level_001 afterwards.
4. Edit Mode tests green (ConveyorPath, LevelLoader).
5. File > Build Profiles > Web > Build And Run: the level plays in the
   browser. Report the frame rate roughly and any console errors.

## Report format

Plain text: files created and modified, the Layout constants chosen,
the ConveyorPath mapping description, the asmdef reference names used,
anything the owner must do in the Editor beyond the steps above, and
deviations with reasons.
