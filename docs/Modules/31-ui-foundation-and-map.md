# Module 31 - UI foundation, map and level loop

Phase 8, first of the menu modules (docs/ROADMAP.md, D65). Builds the
frame every later screen uses and the shortest full loop: map, Play,
level, back to the map. Every number and unlock comes from the Meta
core (MetaConfig, UnlockSchedule, LevelTierTable); every state change
goes through MetaSession. Gameplay rules do not change.

Read first: docs/DECISIONS.md D24, D25, D26, D27, D34, D51, D57, D60,
D61, D64, D65; docs/ARCHITECTURE.md sections 1, 5, 6, 7 and 9;
docs/CONVENTIONS.md; docs/STRINGS.md (tone only); docs/LESSONS.md; the
Resolved sections of Modules 12a, 21, 27 and 30; Claude
outputs/meta-core/SPEC-DRAFT.md and UI-FLOW-DRAFT.md (drafts: where they
differ from D65, D65 wins); the current Meta and Platform sources
(MetaConfig, UnlockSchedule, LevelTierTable, Progression, Hearts,
Wallet, MetaState, ISaveStore, IClock, MetaSession) and their tests;
GameBootstrap, SceneSetup, ScreenLayout, HudView, OverlayView,
ResultReveal, LevelPickerView, DevMenuView, RuntimeLevelCatalog,
SpriteLibrary, BuildGameplaySprites, EffectsConfig, SimConfig and the
Play Mode smoke test.

## Responsibility

- A menu scene and the game scene, loaded additively, with one app root
  that owns the clock, the save store and MetaSession for the whole run.
- A screen stack for full screens and dialogs; screen logic in UI-free
  presenter classes (Runtime/UI) that read MetaSession and return what
  to show; thin views.
- The map with its top bar, the Play flow with the heart check, the
  Heart refill dialog, the win and loss return to the map, the tier
  tint in a level.
- The Runtime IClock, the save store and the MetaState JSON DTO.

## Out of scope

Booster inventory in the level, booster purchase, coin-pack card, shop,
x2 and reward cards, continue and the temporary Slot row, the loss
warning, pause and settings (Module 32); tutorials and intro cards
(Module 33); daily rewards, events, leaderboard and map medallions
(Module 34); image art (placeholders only, D65); menu music.

## 1. Scenes and app root

- A Menu scene and the existing Game scene. The app root lives in the
  first loaded scene and is not destroyed; it creates the IClock, the
  ISaveStore, loads or creates MetaState and builds MetaSession. The
  Game scene is loaded additively on Play and unloaded on return.
- Both scenes are built or repaired by menu commands under Loop Blast >
  ... that compare before they save (as Setup Game Scene does), and the
  Build Settings scene list is set by command. Report the scene order.
- Starting the Game scene directly in the Editor (Play Level..., the
  Play Mode smoke test) keeps working: without an app root the game
  runs as today with an in-memory session.
- Development builds keep the level picker (Module 12a) and the Dev
  panel, reachable from a Dev button on the map; release builds open on
  the map.

## 2. Save store and clock

- Runtime IClock: UtcNow and the device's LocalUtcOffset; no wall-clock
  reads anywhere else.
- MetaState JSON DTO in Serialization with a round-trip test; missing
  keys read as their defaults (the Module 29 sentinel lesson).
- ISaveStore for WebGL and the Editor. The plan names the storage
  (PlayerPrefs, which is IndexedDB on WebGL, or another way that needs
  no file writes in runtime code) and when it is flushed. An unreadable
  save starts a fresh state, keeps the bad text under a backup key and
  logs once; it never throws.
- A separate settings record (D65) is prepared but has no screen yet.
- Loop Blast > Dev > Clear Saved Data (Editor) and a Clear Saved Data
  button in the Dev panel of development builds.

## 3. Screen system and look

- A screen stack: full screens replace each other, dialogs stack on top
  with a dim backdrop, the back action closes the top dialog. Input
  below the top dialog is blocked.
- Presenters are plain classes with Edit Mode tests using the Meta
  core's FakeClock and InMemorySaveStore; a view only forwards taps to
  its presenter and draws what it returns.
- Look (D51): rounded chunky buttons with a soft shadow and a press
  squash, rounded panels with a darker inner panel, the Fredoka font,
  large numerals. Panels and buttons are code-drawn shapes like the
  gameplay sprites; illustrations are placeholders.
- A UiConfig asset holds every UI tunable: colours as tokens (Normal,
  Hard and Very Hard tints, panel, button, text), dialog in and out
  durations and overshoot, press squash, map spacing and scroll speed.
  An Apply UI Config Defaults command like the Effects one.
- The plan names the UI technology (uGUI Canvas or the sprite approach
  of the game HUD) and why, and how it follows ScreenLayout and the D61
  rule on tall screens and safe areas.

## 4. Map

- Top bar: hearts (count, "MAX" or the countdown to the next heart, a
  "+" below max that opens Heart refill) and coins (count). The coin
  "+" and the settings button come in Module 32.
- A vertical path of level nodes for the whole campaign: rounded
  squares in the Slot pad look (D65), won with a check, the current
  one larger and pulsing, later ones dimmed with their number. Hard
  and Very Hard nodes use the tier colour and show "Hard" or "Very
  Hard" under the node. The path opens scrolled to the current level.
- A Play button with the current level number. A won node replays its
  level. Locked nodes do nothing.
- After a win the map opens on the previous node and the current
  marker moves to the next one (short animation from UiConfig).

## 5. Level loop

- Play: MetaSession.TryStartLevel. On success the Game scene loads the
  level; on failure Heart refill opens.
- Heart refill dialog: heart count, "MAX" or countdown, "+1" with a
  representative ad wait (UiConfig), Refill with the MetaConfig price;
  Refill is disabled with a short note when coins are short (the
  coin-pack card is Module 32). After a refill from Play the level
  starts.
- Win: the existing win presentation, then RecordWin once (no x2 yet),
  then the map.
- Loss: the existing lose presentation, then RecordLoss, then the map
  or a retry (which goes through Play and the heart check). No continue
  yet.
- Restart in a level records a loss, except on levels 1 to 3 (D65). The
  loss warning comes in Module 32.
- Tier tint (D65): on Hard and Very Hard levels the level label, the
  HUD buttons, the booster strip and the result dialogs take the tier
  colour from UiConfig.
- Booster counts stay the D34 development counts in this module.

## 6. Campaign size

- LevelTierTable and UnlockSchedule must cover the campaign's 50 levels
  (D60); the Meta core default was written for 40. The plan lists the
  current tiers and proposes tiers for levels 41 to 50 from the
  Lookahead difficulty measure; a test checks that the table, the
  schedule and the level catalog agree on the level count.

## Configuration

Every new value is a UiConfig, MetaConfig or SimConfig field with a
default, validated, and covered by an Apply Defaults command. No magic
numbers in views or presenters.

## Tests

- Presenters: node states and tier labels for a progression; the start
  scroll index; Play gating on hearts and unlimited hearts; heart text
  for MAX, a count and a countdown across a regen boundary; Heart
  refill button states; the win and loss calls happen once.
- Save: MetaState DTO round trip, missing keys, unreadable text gives a
  fresh state and a backup; Clear Saved Data.
- Campaign size test (section 6).
- Play Mode: the smoke test extended to start from the Menu scene,
  play level_001 to Won, return to the map with level 2 current and
  the coins credited; the direct Game scene start still passes.
- New engine-free test files go into the CI list; existing tests green.

## Exit check (owner)

1. Zero compile errors and warnings; Edit Mode and Play Mode tests
   green, counts reported; CI green on the PR.
2. The scene commands run clean twice (second run saves nothing).
3. In the Editor from the Menu scene: map on level 1, Play, win, back
   on the map with level 2 current and coins up; lose a level and see a
   heart go with the countdown; spend all hearts and get Heart refill
   from Play; refill with coins and with the ad button.
4. A Hard and a Very Hard level: node label and tint on the map, tinted
   level UI.
5. Stop and start Play mode: progress, coins and hearts are kept; Clear
   Saved Data resets them.
6. A development WebGL build opens on the map and the Dev panel still
   reaches the level picker.

## Report format

Plain text: files created and modified, the scene and app root setup,
the UI technology and why, the save storage and its failure path, the
screen stack, every presenter with its tests, UiConfig fields with
defaults, the tiers for levels 41 to 50, test counts, owner steps in
order with exact menu paths, deviations with reasons.

## Resolved during implementation

- UI technology: code-drawn sprites with hand-written hit tests, not
  uGUI: one input path, the tier tint and D51 shapes written once, the
  shared material and atlas kept. Menu text uses a second static TMP
  font (Fredoka-Bold UI SDF, printable ASCII).
- Scenes: Menu (0) and Game (1) in Build Settings through one helper
  (BuildSceneList) used by both setup commands. The Menu scene is never
  unloaded; AppRoot owns SystemClock, the save store, the settings store
  and MetaSession. The Game scene loads additively; in sceneLoaded
  (after Awake, before Start) AppRoot hands GameBootstrap the level
  request and an ILevelHost. Without a host the Game scene runs as
  before with an in-memory session.
- Presenters and the screen stack are a new engine-free assembly,
  LoopBlast.UI (Assets/Scripts/Runtime/UI), tested in CI; views, AppRoot
  and stores are in Runtime/Menu.
- Save: PlayerPrefs (IndexedDB on WebGL) behind ITextStorage; written
  and flushed on every MetaSession commit. Missing keys read as
  new-player values through sentinels; an unreadable save goes to a
  backup key, is logged once and replaced. The settings record holds
  only the mute setting for now and survives Clear Saved Data.
- Pending attempt: TryStartLevel saves it; the win is recorded at the
  Won event, the loss on the result tap; a leftover attempt costs one
  heart when the next session starts. Free restarts on levels 1 to 3
  keep the attempt pending. A level whose file fails to load also keeps
  it (cancelled in Module 32).
- Map: 50 nodes built once, node spacing 4.4, three connector dots
  placed only in the gap between pad edges (re-placed after the marker
  move), the heart "+" badge placed after the drawn text. The map is
  anchored to the 18-unit reference column inside the safe rect.
- Tiers: 50-level table with the D60 tiers. A rerun of the difficulty
  measure after Modules 29 and 30 puts 043 (26 percent, Normal), 045
  (54 percent, Hard) and 048 (36 percent, Very Hard) outside their bands
  and 047 on the upper Hard edge; left for level tuning (Module 37,
  D66).
- Editor Play starts from the Menu scene (EditorSceneManager
  playModeStartScene, event-driven) unless a Play Level override, the
  level list flag or a test run is active. The cached Menu scene asset
  is the one mutable static, Editor-only.
- Map frame cost in the Editor: 13 Frame Debugger events, 5 SetPass
  calls, 36 batches.
- The default WebGL page template centres a canvas taller than the
  window and crops its top; a full-window portrait template is Module
  32.
- Edit Mode 2854 and Play Mode 2 tests green; CI green.
