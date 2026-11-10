# Module 32 - Shell and economy

Phase 8, second menu module (docs/ROADMAP.md, D65, D66). Puts the game
in a page that fits any browser window, moves sound to the app root, and
adds pause, settings, the booster inventory, booster purchase, the
coin-pack card and the demo shop. The result flow (win x2, continue,
loss warning, Defeated) is Module 33. Gameplay rules do not change.

Read first: docs/DECISIONS.md D23, D24, D25, D29, D34, D51, D53, D54,
D57, D61, D65, D66; docs/ARCHITECTURE.md sections 1, 7 and 10;
docs/CONVENTIONS.md; docs/STRINGS.md (tone only); docs/LESSONS.md; the
Resolved sections of Modules 09, 23, 24, 27 and 31; Claude
outputs/meta-core/UI-FLOW-DRAFT.md (draft only: D65 and D66 win); the
current AppRoot, ILevelHost, ScreenStack, ScreenHost and the presenters
in LoopBlast.UI, TopBarView, MapView, MenuDialogs, UiWidgets, UiConfig,
UiLayout, MenuLayout, GameBootstrap, GameView, HudView, BoosterBarView,
BoosterKind, BoosterCounts, DevBoosterCounts, BoosterModeState,
MuteButtonView, SoundPlayer, SoundConfig, MusicDuck, SimDriver,
FrameClock, TapInput, SettingsStore, MetaSession, BoosterInventory,
MetaConfig, UnlockSchedule and the WebGL Player Settings.

## Responsibility

- The game fills the browser window on desktop and phone.
- Sound lives for the whole run; settings persist.
- Pause in a level; settings on the map.
- Boosters in a level come from the inventory and can be bought with
  coins; coins can be topped up from a demo shop.

## Out of scope

Win x2, reward cards, continue and the temporary Slot row, the loss
warning and the Defeated card (Module 33); tutorials and intro cards
(Module 35); daily rewards, events, leaderboard and map tabs (Module
36); image art (placeholders, D65); menu music as its own track.

## 1. WebGL page template (D66)

- A custom template under Assets/WebGLTemplates, selected in Player
  Settings by a menu command that compares before it saves.
- The canvas fills the browser window at all times (resize and
  orientation change included); the game's ScreenLayout handles every
  aspect, so the page adds no letterbox of its own.
- Rendering resolution follows the device pixel ratio, capped at 2
  (config value in the template, documented).
- A plain loading bar in the UiConfig background colour; no Unity logo,
  no footer, no fullscreen button; the page background matches the
  game so no white edge shows.
- Safe areas on phones (notch, home bar) still reach Screen.safeArea;
  the plan says how the template makes that true (viewport-fit=cover
  and the CSS env insets, or another way).
- A development build still shows the development console overlay.

## 2. Sound at the app root

- SoundPlayer and music belong to the app root and live for the whole
  run; the Game scene uses them instead of its own. Music does not
  restart when a level starts or ends.
- Menu buttons play a tap sound (an existing cue or a new one from
  SoundConfig).
- A direct Game scene start (no app root) still has sound, as today.
- The settings record gains musicVolume and effectsVolume (0 to 1,
  default 1, validated) next to isMuted; volumes apply at start and on
  change.

## 3. Pause and settings

- A pause button in the level HUD (the tier tint applies). It opens
  the pause panel and pauses the simulation: no ticks run, the
  FrameClock does not accumulate, view animations that follow the sim
  hold; real-time timers (heart regen) are not affected.
- Pause panel in a level: Resume, Restart, Return to map, music and
  effects sliders, the version string. Restart on levels 1 to 3
  restarts at once (D66); elsewhere it records a loss through
  MetaSession.RecordRestart and restarts, with the loss warning added
  in Module 33. Return to map records a loss (warning in Module 33).
- Settings panel on the map: the gear right of the coins (D66) opens
  the same panel without Restart and Return, plus a Credits page (plain
  text from CREDITS.md content, kept in a data file, not hard-coded).
- Sliders are code-drawn widgets in the D51 look; values snap to 0.05.
- Any open dialog (pause, settings, purchase, shop, coin-pack card)
  pauses the simulation; closing the last one resumes it (D66).
- Back (Escape) closes the top dialog; in a level with no dialog open
  it opens the pause panel.

## 4. Booster strip from the inventory

- Each booster button shows its count from BoosterInventory. A booster
  not yet unlocked (UnlockSchedule) shows "Lv N" and does nothing. A
  booster at 0 shows a green "+" that opens Booster purchase.
- A use is taken from the inventory only after the simulation accepts
  it (MetaSession.TryUseBooster after the accepted event), never
  before.
- The D34 development counts stay available behind a Dev toggle in
  development builds and the Editor (Dev panel item "Dev boosters");
  off by default; direct Game scene starts keep today's counts.
- The first booster of an intro level is added silently (D66).

## 5. Booster purchase, coin-pack card, shop

- Booster purchase dialog: icon, name, one line on what it does, "x3"
  and the price (MetaConfig pack size and price), the coin balance,
  close. TryBuyBooster; with too few coins the coin-pack card opens.
  Opened only at 0 (D65).
- Coin-pack card (D25, D66): "Not enough coins", the missing amount,
  the smallest demo pack that covers it and the next larger one. Buying
  credits the coins and returns to the dialog that opened it; the
  player taps the original purchase again. Closing leaves that dialog
  open.
- Demo shop (D66): packs 1,000, 5,000, 10,000, 25,000, 50,000 and
  100,000 with "Popular" and "Best" ribbons and a "Free demo" label;
  tapping credits the coins at once with a short coin burst into the
  top bar counter. Pack data in a config asset or MetaConfig, not in
  code. Opened from a "+" next to the map's coins.
- The Heart refill dialog of Module 31 now opens the coin-pack card
  when coins are short instead of a disabled button.
- The level HUD shows no coin balance (D66); dialogs that spend coins
  show it.

## 6. Failed level load

- When the Game scene cannot load the requested level, the pending
  attempt is cancelled without a loss (a MetaSession call for it), the
  map shows a short message and the Console logs the reason once.

## Configuration

Every new value is a UiConfig, MetaConfig, SoundConfig or settings
field with a default, validated and covered by an Apply Defaults
command, or a documented constant in the page template. No magic
numbers in views or presenters.

## Tests

- Presenters (CI): pause panel model per level (free restart on 1 to 3,
  paid elsewhere), settings model, booster strip per inventory and
  unlocks (count, Lv N, "+"), booster purchase with enough and too few
  coins, coin-pack card pack choice for several missing amounts and the
  return path, shop credits, Heart refill opening the coin-pack card,
  failed load cancelling the attempt without a heart.
- Settings DTO round trip with the volumes and missing keys.
- Pause: no ticks while paused and the same events after resume as a
  run without the pause (determinism).
- Play Mode: the menu smoke test still passes; a new step opens pause
  in a level, resumes, and finishes the level.
- New engine-free test files join the CI list.

## Exit check (owner)

1. Zero compile errors and warnings; Edit Mode and Play Mode tests
   green, counts reported; CI green on the PR.
2. WebGL build in a desktop browser: the game fills the window at any
   size, nothing is cropped, no logo or footer, resizing keeps it
   filled.
3. Music keeps playing from the map into a level and back; mute and the
   sliders persist after a reload.
4. Pause in a level: the Bots stop and resume; Restart on level 2 is
   free, on level 4 costs a heart; Return to map costs a heart.
5. Boosters: counts from the inventory, Lv N on locked ones, "+" at 0
   opens purchase; buying with too few coins goes through the coin-pack
   card and back; the shop credits coins.
6. Dev boosters toggle gives the old counts in a dev run.

## Report format

Plain text: files created and modified, the template and how it fills
the window and reaches the safe area, the sound move, pause and how the
sim is held, the booster strip rules, the purchase, card and shop
flows, new config fields with defaults, test counts, owner steps in
order with exact menu paths, deviations with reasons.

## Resolved during implementation

- Page template (Assets/WebGLTemplates/LoopBlast), selected by Loop
  Blast > Build > Use Page Template. CSS only: a fixed outer container
  with env(safe-area-inset-*) padding and viewport-fit=cover, and an
  inner frame at full height whose width is at most MAX_ASPECT (9/16)
  times the height, centred. Phones in portrait are filled; wide
  windows and phones in landscape get a centred portrait frame. Filling
  the whole window was tried first and spread the portrait layout
  across desktop windows. Pixel ratio capped at 2 and updated on
  resize; loading bar, error banner and the development Profile button
  sit on the canvas. Screen.safeArea on the Web is the full canvas, so
  the insets are applied by the page.
- Sound: one SoundPlayer at the app root for the run; a hosted Game
  scene uses it, a direct start makes its own. Music starts on the map.
  The HUD mute button was removed; a Sound toggle row sits in the pause
  and settings panels next to the Music and Effects sliders (snap 0.05,
  live while dragging, saved on release).
- Pause: SimDriver.SetPaused returns before FrameClock.BeginFrame, the
  view animation is skipped and level tweens are paused by id;
  Time.timeScale is not used. Any in-level dialog (LevelDialogs, built
  once per run) holds the sim. Paused and unpaused runs give the same
  event lists, also in the Finale and with Hand mode open.
- Restart and Return to map are free on levels 1 to 3 (Return cancels
  the pending attempt); elsewhere each records one loss.
- Booster strip from the inventory through BoosterStripPresenter (no
  separate source interface); TryUseBooster on the accepting event. Dev
  boosters toggle for the run only.
- Economy: coin-pack card shows the smallest covering pack and the next
  one (only the largest when it alone covers or none does); demo shop
  packs in MetaConfig with 5,000 Popular and 100,000 Best; MaxCoins
  9,999,999 disables packs that would pass it and CreditCoins clamps.
  Heart refill opens the card instead of a disabled button.
- The reward queue keeps every applied grant for the run: the silent
  booster intro grants and one 40-coin LevelWin entry per win (15
  entries after level 11). Module 33 decides how it is shown and
  emptied.
- Failed level load or a scene missing from the build cancels the
  attempt and shows a notice on the map.
- MuteButtonView was deleted with a shell command; later prompts require
  the file tools for deletes too.
- Edit Mode 2964 and Play Mode 3 tests green; CI green.
