# Module 50 - Release check

Phase 9 (docs/ROADMAP.md, D54, D85). Makes the game ready for its public
WebGL build: an audit of what a player build contains and how it
starts, a release build profile, and an owner play-through checklist
whose findings are fixed in this module.

Read first: docs/ROADMAP.md (Phase 9); docs/DECISIONS.md D54, D85;
docs/LESSONS.md; the Module 32 page template and shell; the Dev panel,
the Dev level list and every development-only control; the save store
and first-run defaults; the tutorial flow; the build settings and
build profiles; CREDITS.md and the Credits page; the capture tool.

## Responsibility

- Audit (code, read only first): list everything that differs between a
  development build and a release build, and every development-only
  control, menu or log, and confirm each is excluded or hidden from a
  release build.
- A release build profile and a menu command that makes the release
  WebGL build.
- A first-run check: a clean browser starts at level 1 with the
  tutorial, the default name and avatar, the starting coins and hearts.
- Fix what the audit and the owner's play-through find.

## Out of scope

- New features, new levels, balance changes beyond fixing a broken
  level found in the play-through.
- The recording tool and media (Module 51).
- The README and the itch.io page (Module 52).
- Android (D54).

## 1. Audit

The plan lists, with file and line:
- development-only UI: the Dev button and panel, the Dev level list,
  Auto, the Dev booster counts toggle, test hooks, Debug drawing; how
  each is gated (UNITY_EDITOR, DEVELOPMENT_BUILD, a config flag) and
  whether a release build can reach it;
- logs: Debug.Log calls that run in a release build on a normal path;
- assets that should not ship: dev levels (dev_big30, dev_big40 and the
  like), test scenes, editor-only resources under Resources;
- Resources size: what Resources loads at startup and its size;
- the WebGL settings: compression (Brotli or Gzip, with the
  decompression fallback that itch.io needs), code stripping,
  exceptions, the template, the memory size, the data caching, the
  company and product name, the version shown in Settings;
- the save: the key, the format, and what a first run writes.

Anything that a release build can reach and should not is fixed in this
module and listed in the report.

## 2. Release build

- A build profile for the release WebGL build: Development Build off,
  the page template from Module 32, compression with the decompression
  fallback, the settings the audit settles.
- A menu command Loop Blast > Build > WebGL Release that builds it into
  a folder outside Assets (Builds/WebGL-Release, ignored by git), then
  writes a short build report: the build size, the data size, the
  compressed sizes, and the Unity version. The command never uploads.
- The version shown in Settings comes from one place (PlayerSettings
  bundle version) and the report states it.

## 3. Owner play-through

Done by the owner in the release build, in a desktop browser (Chrome
and one other), and on an Android phone browser if one is at hand.
Each step names what to look for:
1. A clean start (a private window): the first level and its tutorial,
   the default name "Player", hearts and coins at their defaults.
2. Levels 1 to 10 in order, including the Add Tray and Slots-full
   tutorials, a loss, a continue and the Defeated card.
3. The map: the Daily, Win Streak and Pixel Pass buttons, their pages,
   the Shop, the Leaderboard, the profile and the name dialog with a
   Turkish name.
4. A Hard and a Very Hard level, the Super Shooter flight, a win with x2.
5. Settings: sound, music and effects sliders, Credits, the version.
6. A reload in the middle of a level and on the map: the save holds.
7. The window resized to a narrow and a wide shape: nothing clips.
The owner reports findings in chat; the planning side turns them into
fixes for this module.

## Tests

- Edit Mode: the development-only controls are absent or inert when the
  development flag is off (through the existing gating, tested with the
  flag forced off where the code allows); the release build profile's
  settings match the audit; the first-run save state.
- Play Mode: a first-run smoke test from an empty save reaches level 1
  with the tutorial.

## Exit check (owner)

1. Zero compile errors and warnings; Run Tests And Save Results green;
   CI green on the PR.
2. Loop Blast > Build > WebGL Release makes the build and its report.
3. The play-through checklist passes in the release build.

## Report format

Plain text, also written to Claude outputs/report.md: the audit with
each item's state and fix, the build profile settings, the build
command and a sample build report, the first-run state, files changed,
test counts, owner steps in order with exact menu paths, deviations
with reasons.

## Resolved during implementation

- Audit: every development control (the Dev button and panel, the Dev
  level list, Auto, the fps readout, Dev booster counts, the Dev clock,
  the test hooks' callers) was already unreachable in a release build.
  DevGate wraps the AppRoot gates so tests can force the flag off. The
  "left unfinished" startup log now runs only in development builds.
- Dev levels: Unity packs all of Resources, so the 19 dev_ levels
  (about 0.12 MB) ship inside the data. No release path can request
  them; ReleaseLevelsTests guards the campaign ids and the build report
  counts them. This replaces "absent" in D85.
- Release build: the profile is defined in code (ReleaseBuildSettings),
  because Unity 6000.3 has no public API to create or configure a Build
  Profiles asset. Loop Blast > Build > WebGL Release applies Development
  off, Brotli with the decompression fallback off (as on Gate Rush's
  itch.io page), explicitly thrown exceptions, data caching, the page
  template, company Inan Akmugan and product Loop Blast, and Disk Size
  LTO for the build only; it writes Builds/WebGL-Release-report.txt.
  The first build took 43 minutes and downloads 15.85 MB (wasm 8.1 MB,
  data 7.6 MB). Stripping stays Minimal.
- Tools/Serve/serve-webgl.ts serves the build locally with
  Content-Encoding br and the right content types.
- First run: level 1 with its tutorial, Player, 500 coins, 5 of 5
  hearts, no boosters, one snapshot written. Version 1.0.
- The owner's play-through of the release build found no problems. It
  added a request: reviewers must reach any level, which became Level
  Select with free play (D86).
- Level Select: a Settings button in every build opens levels 1 to 50
  as tier-coloured nodes (the current level yellow with the glow, won
  levels checked) in a scrolling 5-column grid, 16 x 21 units.
- Free play: a LevelMode on the LevelRequest, never saved. LevelModeRules
  is the one table every meta write on the level path asks. No heart
  gate or heart loss, no coins, rewards, continue, events, progress or
  pending attempt; 3 free boosters per unlocked booster, nothing saved;
  tutorial steps and New Feature cards save their seen flags, booster
  intro cards do not. Win and loss cards (Next level, Try again, Level
  Select); Next level loads the next level inside the running Game
  scene, so a camera renders on every frame; Pause returns to Level
  Select; a Free play tag beside the title plate. The tier tags on the
  Level Select nodes stay small by the owner's choice.
- Edit Mode 4683 and Play Mode 26 tests green.

## Device fixes after the itch.io test

The release build was uploaded to itch.io as a draft and tested on a
desktop browser, an iPhone 13 Pro (Safari) and a Samsung S24 FE
(Chrome). The fixes were made on one branch.

- Fullscreen: with Run In Background off, Unity paused the player on the
  blur that itch.io's fullscreen button causes, and the resized canvas
  stayed empty until a tap. The release and test builds now turn Run In
  Background on. A page plugin suspends audio while the page is hidden,
  and a running level opens the pause panel when the page becomes
  hidden; there is no pause on blur.
- Phone keyboard: Unity's mobile keyboard input sat at the bottom of the
  page, so the browser scrolled the game up to show it and the name
  field left the screen. The page template moves that input to the top,
  transparent, with a 16 px font so iOS does not zoom; the name dialog
  moves to the top of the safe area while the keyboard is open.
- Generated sounds: launch, vanish and refill get short raised-cosine
  fades, which remove the click at their start.
- iOS audio: a general crackle remains in iOS Safari. Other Unity WebGL
  games crackle on the same phone; Unity's audio context runs at the
  device rate and Safari resamples the clips. No simple fix that is safe
  on every platform exists, so it stays a known platform limit. Android
  and desktop are clean.
- Super bot: a looping jet (Kenney thrusterFire_000) plays on its own
  source through the whole flight, rising over the launch and fading
  over the exit, under the shots. It replaces the one-shot at the sweep
  start.
- Music: a 48-bar loop of "Midnight Drive" by congus-bongus (CC0)
  replaces the previous track, loudness matched; the download grows by
  about 0.27 MB.
- Loop Blast > Build > WebGL Test builds without LTO and with gzip for
  device testing only; the serve script can serve on the local network.
- Tests compare sprites by asset identity through a shared helper, so
  reimports and a Play Mode run on its own no longer fail them.
- Edit Mode 4724 and Play Mode 26 tests green.
