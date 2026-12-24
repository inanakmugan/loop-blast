# Loop Blast - Roadmap

Phases are executed in order. Each phase is split into modules with their
own spec in docs/Modules/ before implementation starts. A phase is done
when its exit check passes in the Unity Editor.

## Phase 0 - Project skeleton (Done)

- Folder layout and assembly definitions per ARCHITECTURE section 1, with
  noEngineReferences on the pure assemblies and Solver excluded from
  player builds.
- Test Runner wired; one smoke test per assembly.
- SimConfig ScriptableObject with the MEASURED defaults.
- Exit: project compiles for Editor, WebGL and Android targets with zero
  warnings from our code; Test Runner green.

## Phase 1 - Core data (Done)

- Coord, ColorId, Board, ShooterDef, QueueLayout, LevelData.
- LevelValidator: I1, I1a, link geometry, palette, bounds.
- JSON DTOs and round-trip serialization; level file format documented.
- Level 1 reference data entered from MECHANICS section 11 and validated.
- Exit: Level 1 loads from JSON, validates, round-trips byte-identical.

## Phase 2 - Simulation (Done)

- SimState, SimInput, Sim.Step with the tick order from ARCHITECTURE
  section 3: inputs, movement, firing, lap end, finale, win/lose, stall.
- Lap geometry precompute (cell crossing intervals per edge).
- Trays and slots as independent resources; slots-full warning; loss.
- Queue with hidden shooters (reveal on front row) and linked groups
  (horizontal-front-row launch rule, consecutive trays, group parking).
- Finale: speed x2, exit closed, parked shooters stay until tapped.
- Exact stall detection (D15) as a loss.
- Event stream.
- Tests for every VERIFIED rule in MECHANICS sections 4-8, plus the
  determinism replay test.
- Exit: a headless test plays Level 1 to Won with a scripted input log.

## Phase 3 - Solver (Done)

- Validate / Playable / Pressure APIs.
- Policies: Greedy, Patient, Random(seed).
- Static metrics: per-color layer depth and exposure.
- Exit: Level 1 is Playable under Greedy; metrics printed for it.

## Phase 4 - Runtime MVP (Done)

- Scene, camera, safe-area HUD (pause, level, coins).
- Board view: pooled cube sprites, single material, per-instance color.
- Conveyor spline and ShooterView following the lap parameter.
- Queue and Slot views; tap input routed to SimInput.
- Win / lose / slots-full presentation, restart.
- Exit: Level 1 playable end to end in the Editor and in a WebGL build.

## Phase 5 - Level Editor (Done)

- First: a `Loop Blast > Setup Game Scene` menu command that builds or
  repairs Game.unity (camera, GameBootstrap, references) by comparing and
  saving only on difference; replaces the manual steps from Phase 4.
- Developer commands under `Loop Blast > Dev`: play any level by name,
  validate all levels, solver report for all levels; added here because
  every later phase needs them for testing and screenshots. Spec:
  docs/Modules/05-scene-and-dev-tools.md.
- Rule and format update from the Level 20-129 observations, before the
  editor: Finale trigger on Slots and Slots <= Trays (D19); linked group
  launch rule, non-adjacent links, more than 4 Queue columns (D20); Hit
  Demand function with Cubes only, used by validator and solver (D21).
  Spec: docs/Modules/06-rules-update.md. Locks and board elements come
  in Phase 6 as optional JSON fields, so no format change is needed
  here.
- Editor core (UI-free model and operations), spec:
  docs/Modules/07-level-editor-core.md. Window and live panel: Module 08.
- Editor window: pixel paint tools, resize, mirror, palette.
- PNG import against a designer-defined palette with outlier flags.
- Queue auto-generation from Hit Demand, profiles and manual editing.
- Live panel: validator, Playable per policy, Pressure, play-this-level.
- Exit: a new level authored, validated and played without leaving Unity.

## Phase 6 - Boosters and board elements (Done)

- Module 09, Boosters: Add Tray, Hand (D29), Shuffle, Super Shooter
  (D16, D32 for later elements); simulation first, then presentation;
  presentation of hidden and linked Shooters tidied here. Booster counts
  from a development setting (D34).
- Module 10, Element layer and Hard Pixel: optional JSON element layer,
  the shared "blocks / accepts / Hit Demand" contract, editor element
  tool, Hard Pixel on top of it.
- Module 11, Editor selection tool: select, move, copy, paste and
  delete cubes and elements with any tool.
- Module 12, Key and Lock (D30).
- Module 12a, development build level picker: Development Builds open
  on a level list (dev_ levels included); release builds unchanged.
- Module 13, Door (D31). Module 14, Pixel Pipe, single colour (D22,
  D38). Module 15, Surprise Pixel and Wall (D39).
- Module 16, Super Shooter rework (D40): Cubes only, Ammo taken from
  the Colour's Shooters front first, 0-Ammo Queue Shooters keep their
  cells.
- Module 17, Snake (D31). Module 18, Shooter Tube (D41). Module 19, Ice
  Block (D42).
- Module 20, Pixel Pipe colour chains (D22, D47), last before Phase 7;
  Levels 99 and 119 re-watched for the chain order first.
- Each element module: Hit Demand test first (D21), simulation, editor
  tool, view, a reference-like test level. Egg Box is not included
  (D33).
- Exit: Levels 8, 14, 16 and 19 reference situations reproduced in tests
  and playable in the Editor; each element has a level that the solver
  plays to Won with the Hit Demand cross-check passing.
- Carried over: an editor pass for painting under Ice (Module 19,
  Later), to be scheduled with the next editor work.

## Phase 7 - Feel and performance (Done)

- Module 21, gameplay art (Done): sprites, lit Board pieces, track,
  layout and booster bar (D18, D26, D49, D50, D51).
- Module 22, juice (Done, D52): pass 1 shot, projectile, Cube pop and debris,
  Bot squash/stretch, antenna glow, Queue slide; pass 2 element
  animations, Finale wave, Super Shooter flyover with sequential bursts,
  Slots-full pulse, Tube rise, Add Tray flight. DOTween on pooled
  sprites, no particles or post-processing.
- Module 23, audio (Done, D53): 19 sound cues on events and Module 22 view
  moments through a pooled, rate-limited SoundPlayer; one music loop;
  mute button; PCM import for short clips (WebGL padding).
- Module 24, WebGL performance check (Done, D54, D55): a dense 20x20 dev level;
  Profiler on a desktop WebGL development build and an FPS readout in
  the phone browser (owner's Galaxy A72, Chrome); 60 fps during heavy
  firing, no GC allocations in play. Haptics and Android builds are
  deferred (D54).
- Exit: owner signs off on feel against the reference; measured numbers
  recorded in DECISIONS.

## Phase 8 - Meta and menus (Done)

- Before the phase: Module 25, Plank and Hammer (Done, D56), an element
  module in the Phase 6 pattern, added so the cloud level drafts can
  use it.
- First: Module 27, tall-screen layout and Hand rows (Done): on screens
  taller than 9:16 the strip and the gaps are fixed shares of the screen
  and the Queue gets the rest; Hand mode shows five full rows; one Dev
  panel for Levels and Auto. Menus use the same ScreenLayout and the
  same rule: values that grow are proportions, not leftovers.
- Already built ahead of the phase (cloud sessions, merged): Meta core
  and MetaSession with the owner's economy defaults, continue flow in
  the Simulation (D25), a UI flow draft (Claude outputs/meta-core).
- Next: Module 28, readable elements and Pipe sizes: counts sized by
  their element with a minimum screen size, Key, "?", Snake and Door
  marks with a floor, thicker Doors, square Pipes from 3 to 8 (D62),
  faster projectiles, dev_big30 and dev_big40 checked on desktop. Then
  Module 29, rules and correctness (the Core, Simulation, Solver and
  Serialization findings below, D59, D63), and Module 30, the Runtime
  and Editor findings below plus a world-size floor for projectiles on
  big Boards. The level 3 Slots-full
  tutorial comes with the tutorial system; levels with fewer Slots just
  draw fewer Slots. Modules 28 to 42 are Done.
- Module 30 (Done), Runtime and Editor cleanup (spec:
  docs/Modules/30-runtime-and-editor-cleanup.md, D64). Additions: a
  ceiling on count size (an element count never taller than it is on a
  4-Cell element; set in config next to the Module 28 count values;
  Pipes, Hard Pixels, Ice and Planks), the vanish flash for a Tube's
  shown Shooter at 0 Ammo (Module 29 sends only TubeAdvanced there),
  and the stall search cost at its 1000-state bound watched in the
  device pass.
- The two code review lists below: Module 29 closed the Core,
  Simulation, Solver and Serialization items; Module 30 (Done) closed
  the Runtime and Editor items.
- Code review fixes (Claude outputs/review): D59 Pipe refill; a missing
  linkId read as -1; validator for unlaunchable link groups and
  out-of-board elements; one shared Key release order; the stall check
  under the queue-empty Finale trigger; SpriteLibrary statics. (The
  hardcoded durations in Layout moved to EffectsConfig in Module 27.)
- Second code review (docs/portfolio/CODE-REVIEW-2.md), not covered
  above: the validator must never throw (StallDetector over 64 Locks,
  MaxAdvance over 31 columns); a bound on the stall search cost; Bots
  jumping back on the frame a level ends; sim time lost below 15 fps
  (MaxStepsPerFrame); a hidden vertical-pair member launching without
  ShooterRevealed; ShooterRemoved before TubeAdvanced on a Tube entry; a
  parked group scored by its spent members; Tube member flags lost on
  round trip; the number font deleted before its rebuild; DraftRecovery
  catch too narrow and PixelImport ties resolved silently; a stable
  Coord hash. Rule fixes: the solver's max ticks to config (the view
  durations moved in Module 27); view state diffs in QueueView and BoardRenderer; unused
  SimConfig TrayCount and SlotCount; launch allocations; ParseHex per
  frame; GameObjects created lazily during play. Dead code listed in the
  review removed. Tests: a Play Mode smoke test; PatientPolicy and
  RandomPolicy tests; FrontFirst labelled as a baseline in reports.
- Proposals, not scheduled: split Sim.cs (Pipe, boosters, Keys,
  overlays) and replace the LevelJson.cs mirror classes with one
  writer that drops unused optional keys, guarded by the round-trip
  test; split GameView and BoardRenderer; tests for the Editor menu
  commands; one level catalog for Editor and Runtime; Undo history
  across a domain reload; image to level: thin details (a mast) lost
  at small Boards, a dark-detail colour when brown is already taken,
  background removal per pixel for cream subjects on white, varying
  Queue columns, an early stop for the difficulty measure, and the
  pure LevelEditing core as its own assembly so QueueGenerator runs in
  CI.
- Menus and meta screens (D65, D66, D70), on the Meta core and
  MetaSession: Module 31 (Done), UI foundation, map and level loop
  (spec: docs/Modules/31-ui-foundation-and-map.md). Module 32 (Done),
  shell and economy (spec: docs/Modules/32-shell-and-economy.md): a
  full-window portrait WebGL page template, SoundPlayer at the app
  root, pause and settings, the booster strip from BoosterInventory
  with the D34 counts behind a Dev toggle, booster purchase, coin-pack
  card, demo shop, cancelling the pending attempt of a level that
  fails to load. Module 33 (Done), result flow (D67, spec:
  docs/Modules/33-result-flow.md): win with coins, x2 from level 10
  and the reward queue; loss and continue with the temporary Slot row;
  the single loss warning; the Defeated card. Module 34 (Done), image
  to level (D68, spec: docs/Modules/34-image-to-level.md): any
  suitable image (illustration, icon, logo) turned into a playable
  level in the Level Editor: resampling to the Board size, automatic
  palette by colour quantisation, background removal, cleanup of stray
  pixels and small islands, queue generation and a solver loop until
  Lookahead wins inside the wanted difficulty band, a clear reason
  when an image is unsuitable, and a showcase set of generated levels
  with their metrics. Board Elements are added by hand afterwards,
  never automatically. Module 35 (Done), tutorials and intro cards
  (D69, spec: docs/Modules/35-tutorials-and-intro-cards.md). Module
  36 (Done), map tabs, daily rewards and the leaderboard (D70, spec:
  docs/Modules/36-daily-tabs-leaderboard.md). Module 37 (Done), Win
  Streak and Pixel Pass with their win screen cards and loss warning lines
  (D70, D71, spec: docs/Modules/37-win-streak-and-pixel-pass.md).
- Scope per D24: hearts, coins, booster inventory, continue flow (D25;
  its screen also draws the temporary Slot row, which no view draws yet),
  level map with difficulty tiers, tutorials and intro cards, settings,
  representative shop and leaderboard, daily rewards.
- Event framework with Pixel Pass and Win Streak; Pixel Race last and
  optional. One streak-loss warning, one reward queue.
- Art: panels, buttons and layout are built in Unity from code-drawn
  shapes in the D51 look; image prompts (D26) only for illustrations and
  icons (coins, chests, gift boxes, feature pedestals, avatars), written
  once the screens settle; placeholders until then. Module 39 (Done), visual
  pass (D73, spec: docs/Modules/39-visual-pass.md): the nine UI icons,
  tab icons, win screen polish, map node states and the event screen
  fixes. Menu music separate from gameplay music
  (Module 23, Later).
- `Loop Blast > Dev > Clear Saved Data`, once the save system exists
  (Module 31).
- Module 38 (Done), level tuning (D72, spec:
  docs/Modules/38-level-tuning.md): Door and Snake hit counts in the
  trapped remainder, a Difficulty Report command, tier moves for 045
  and 048, the level_036 retune, Readability fixes, and the Slots-full
  step shown once in any level. Accepted: 012 and 017 at 4% (noise);
  Readability warnings on 024, 046 and 047.
- Exit: full session loop from main menu through several levels. The
  device check is done by playing the itch.io build on a phone once it
  is published (Phase 9); no separate development device pass.
- Module 40 (Done), UI kit and map screen (D74, spec:
  docs/Modules/40-ui-kit-and-map.md): image-based nodes, path, bars and
  side buttons on the map screen, with the Lilita One display font.
- Module 41 (Done), dialog kit (D75, spec:
  docs/Modules/41-dialog-kit.md): every dialog on the image kit,
  content-sized, with the Capture All Dialogs and Run Tests And Save
  Results review tools.
- Module 42 (Done), level screen and pages (D76, spec:
  docs/Modules/42-level-screen-and-pages.md): kit pause button, title
  and booster bar, the Shop with pack art and demo prices, and the
  Leaderboard with medals. Its look is replaced by D77.
- Art direction reset (D77, docs/ART-STYLE.md), in this order:
- Module 43 (Done), toy kit and map (D78, spec:
  docs/Modules/43-toy-kit-and-map.md): the script that draws the UI
  parts, the new menu background, top bar, side buttons, toy nodes,
  path, the returning Play button (the PLAY pill goes) and tab bar.
- Module 44 (Done), level screen (D79, spec:
  docs/Modules/44-level-screen.md): indigo level colours, the pause
  button and the tier-coloured title plate, recessed slots and the
  booster icons on discs over a half-height band.
- Module 45 (Done), dialogs (D80, spec: docs/Modules/45-dialogs.md): every
  dialog on a blue toy panel with the title plate, cream cards and the
  toy buttons with a yellow main action.
- Module 46 (Done), pages and cleanup (D81, spec:
  docs/Modules/46-pages-and-cleanup.md): Shop, Leaderboard, Pixel Pass,
  Win Streak and the Daily calendar on the toy kit; the Leaderboard on a
  blue panel like the Shop, with cream rows and an avatar slot that
  shows an initial disc until Module 47; old kit images and unused
  fields removed through a menu command.
- Module 47 (Done), profile and avatars (D82, spec:
  docs/Modules/47-profile-and-avatars.md): the player's avatar at the far
  left of the map top bar, a profile page with the avatar picker, the
  name through an in-game dialog and two stats, and 12 AI-generated
  robot avatars on the Leaderboard. The other illustrations keep their
  glossy look.
- Module 48 (Done), home screen proportions (D83, spec:
  docs/Modules/48-home-screen-proportions.md): larger top bar text and
  icons, side buttons with one label, larger and wider spaced level
  nodes, a taller Play button and a taller tab bar that no longer clips;
  the settings button without its gloss dot.
- Module 49 (Done), Super bot effect (D84, spec:
  docs/Modules/49-super-bot-effect.md): the Super bot flies over the
  board and fires at the cubes it clears. View only: it follows the simulation
  events and never changes the outcome.

## Phase 9 - Content and release (Done)

- 50 levels (D60): drafted in cloud sessions (Module 26, D57), 10-40
  revised and 41-50 added against the Lookahead measure, all played by
  the owner; further tuning on the Slot congestion principle.
- CI on GitHub Actions with a test badge and coverage (done ahead).
- WebGL build on itch.io with the portrait page template (Module 32).
  An Android build only if a studio asks (D54).
- Module 50 (Done), release check (D85, D86, spec:
  docs/Modules/50-release-check.md): an audit of what a player build
  contains, a release build command, an owner play-through of the
  release build, and a public Level Select with free play.
- After Module 50 (Done): a tutorial step closes with a tap (D87), and
  the WebGL builds save the settings they restore.
- Module 51 (Done), portfolio media (D85, spec:
  docs/Modules/51-portfolio-media.md): a GIF from the owner's own play
  (no video, no scripted demo), capture-tool screenshots of the map,
  level 39, the Finale, the Super bot, the profile and Level Select, a
  hand-taken Level Editor shot, and the itch.io cover with its title
  set by a script.
- Module 52 (Done), README, itch.io page and public repository (D85, spec:
  docs/Modules/52-readme-and-release.md): a scan of every file, the MIT
  licence, the README for reviewers, the itch.io text, and making the
  page and the repository public.
- Exit: public link live; portfolio material ready.

## Phase 10 - Updates after release

- Module 53 (Done), web save and update round (D88 to D91, spec:
  docs/Modules/53-web-save-and-update.md): the save in localStorage so
  an update keeps it, the title on the loading page and a message when
  loading fails, free leaving on levels 1 to 3, HDR off, and small fixes
  to interrupted input, the volume sliders and a level that fails to
  start. Its release comes with Module 54.
- Module 54 (Done), a lighter web build (D93, D94, spec:
  docs/Modules/54-lighter-web-build.md): a command that measures frame
  times and draw calls, the SRP Batcher chosen by it, and unused
  packages, engine modules, code and textures out of the build, and a
  gzip release build. Live on itch.io since 24 December 2026; a second
  upload kept the progress made in the first.
- Not scheduled: splitting UiConfig, AppRoot and GameBootstrap; removing
  members only their own file names.
- Exit: the new build is live, and a second upload keeps the progress
  made in the first.
