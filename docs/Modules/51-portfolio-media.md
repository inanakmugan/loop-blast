# Module 51 - Portfolio media

Phase 9 (docs/ROADMAP.md, D85). Makes the still media for the README
and the itch.io page: a GIF, a set of screenshots and the itch.io cover.

Read first: docs/ROADMAP.md (Phase 9); docs/DECISIONS.md D82, D85;
docs/ART-STYLE.md; the capture tool (Assets/Editor/Capture) and its
save guard; the Dev hooks the capture tool uses; the display font
(Assets/Fonts/LoopBlastDisplay-Regular.ttf); the media folder.

## Decisions taken with the owner

- No gameplay video. The README and the itch.io page use a GIF and
  screenshots.
- The GIF comes from the owner's own play, recorded with Unity
  Recorder in the Editor; no scripted demo. It is done:
  media/loopblast_finale.gif, the Finale of level 39 (Hot Air Balloon),
  12.5 s at 15 fps, 480x853, 4.8 MB.
- The cover is an AI illustration in the glossy illustration style that
  D82 allows, made from a game screenshot as the reference, so it shows
  the real robots, track and pixel picture. The title is not drawn by
  the AI: it is set in the game's display font by a script. The source
  is media/cover_source.png (1402x1122).
- Level 39 is the showcase level for the screenshots of play.

## Responsibility

- A menu command that captures the portfolio screenshots from the
  running game, at 1080x1920, into media/screens/, without changing the
  owner's save.
- A script that makes the itch.io cover from the source illustration
  and the display font.

## Out of scope

- The README, the itch.io page text and the public repository checks
  (Module 52).
- New gameplay, art or UI changes. A screenshot that shows a visual
  bug is reported, not fixed here.
- A video, a scripted demo, Unity Recorder settings in code.

## 1. Portfolio screenshots

Loop Blast > Capture > Portfolio Shots, built on the existing capture
tool and its save guard. Each shot is a PNG at the reference resolution
1080x1920, named with a two-digit order:
- 01_map: the home screen with level 39 as the current level, a few
  levels won below it, the top bar with coins and hearts.
- 02_level: level 39 in the middle of play: several robots on the
  track, the picture partly cleared, the slots partly used.
- 03_finale: level 39 in the Finale, while the picture breaks apart.
- 04_super_bot: the Super bot in the middle of its sweep over level 39.
- 05_profile: the profile dialog with the avatar grid.
- 06_level_select: Level Select with the tier colours.
The moment of each play shot (a tick, or a number of robots sent) is a
value in the capture config, so the owner can move it and run the
command again. How the play shots get there (Dev hooks, autoplay, a
fixed input list) is decided in the plan; the result must be the same
on every run.
Not captured by the command: the Level Editor window. The owner takes
that screenshot by hand (landscape) and puts it in
media/screens/07_level_editor.png.

## 2. The cover

Tools/Media/make_cover.py (Python, Pillow), run from the repository
root; not part of Unity. It reads media/cover_source.png and the
display font and writes:
- media/cover.png at 630x500 (the itch.io cover size);
- media/cover@2x.png at 1260x1000.
The source is cropped to 630:500 from the centre of its height, then
scaled. The title "Loop Blast" is set on the empty left side in two
lines ("Loop" above "Blast"), white with a dark indigo outline and a
soft drop shadow, in the manner of the in-game title plates, with a
margin from the left and top edges. Sizes, colours, outline width and
positions are named values at the top of the script. Running the script
twice gives the same files.

## Tests

- Edit Mode: the shot list (names, order, resolution), the config
  defaults, and that the command refuses to run outside Play mode or
  without the save guard.
- The cover script has no Unity test; the report shows its output
  sizes.

## Done when

- The six shots and the cover are in media/, checked by the owner and
  by the planning chat.
- media/screens/07_level_editor.png is added by the owner.

## Resolved during implementation

- The command starts from Edit Mode and refuses while Play Mode runs,
  as the capture tool always did, because the save must be set aside
  before the game loads it; the capture half refuses outside Play Mode
  or without a verified save backup. This replaces "refuses to run
  outside Play mode" above.
- The play shots replay a recorded run of level 39 by the solver's
  RandomPolicy at a fixed seed, chosen from about 110,000 headless runs
  because it wins and enters the Finale with the most Cubes left. The
  level runs at one tick per rendered frame and time is frozen at the
  chosen moment; the runner checks that the tick did not move during
  the image and skips the shot otherwise.
- Moments in DialogCaptureConfig: the level shot at tick 705, the
  Finale shot 50 ticks after the Finale starts, the Super Shooter used
  on red at tick 480 and shot 1.0 s into its flight; the map is centred
  on level 39, as a player sees it on opening. A later Finale moment
  shows almost no more of the picture, because the Finale starts with
  only 93 Cubes, and loses the shots on screen.
- 01_map is a new player with level 39 current; the Pixel Pass clock is
  moved to the start of a season so its text is the same on every run.
- One development hook, DevPrepareMapShot, hides the Dev button, holds
  the node pulse and centres the map; it is inside the development
  guard and absent from release builds.
- The capture tool's shared parts moved to CaptureRun (Edit Mode) and
  CaptureRunner (Play Mode); Capture All Dialogs keeps its behaviour,
  and a scenario's cleanup now runs after a timeout too.
- Images are written first to Library and copied to media/screens only
  when they are complete 1080x1920 PNGs.
- The cover: font size 130 in the 1260x1000 copy, outline 11 px, a
  24 px gap between "Blast" and the nearest robot or track; 630x500 and
  1260x1000 files.
- The Level Editor shot is level 18 (Penguin), by the owner's choice:
  it shows the validator, the live panel and the solver's warning on a
  level no policy wins.
- Edit Mode 4784 and Play Mode 27 tests green. ImportUiKitTests failed
  twice on a Windows file lock on a .meta in its temporary folder and
  passed on a rerun; it is to be made robust in Module 52.
