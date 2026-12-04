# Module 44 - Level screen on the toy kit

Phase 8 (docs/ROADMAP.md, D77, D78, D79; docs/ART-STYLE.md). Moves the
level screen to the toy style: the indigo level colours, the pause
button, the title plate, recessed Slots and the booster tiles. Gameplay
rules, booster rules and the flow do not change.

Read first: docs/ART-STYLE.md; docs/DECISIONS.md D61, D67, D76, D77,
D78, D79; docs/LESSONS.md; the Resolved sections of Modules 27, 42 and
43; the toy import (UiKitRecipe.ProcessToy, UiKitImportConfig.toyParts,
UiKitSet, ToyFace, SpriteLibrary.MakeToy); Layout (the level colours,
the Slot, booster and pause values), ScreenLayout, GameView,
ConveyorView, SlotsView, QueueView, HudView, PauseButtonView,
BoosterBarView, BoosterButtonLayout, BoosterStripPresenter, UiConfig;
the capture tool; the level Play Mode tests;
Tools/ToyKit/toy_kit.py (read only).

## Responsibility

- Import the level toy parts listed in section 1.
- Level colours: background, Board well, Conveyor, Trays and the Tube
  pocket.
- The pause button, the title plate, the Slots (normal and the
  temporary continue row), the booster row.

## Out of scope

Cubes, Bots, elements and their effects keep their look (ART-STYLE
section 6). Dialogs over the level (Module 45). No rule or flow
changes: booster states, counts, locks and taps behave as now.

## 1. Toy parts

Drawn by Tools/ToyKit/toy_kit.py into Pictures/Loop Blast UI Kit, with
toy_kit_manifest.txt; imported by the Module 43 toy rules (as drawn, a
kit config entry each with size, border, room and lip). Pixels at the
1080 x 1920 capture size; border in Unity order (left, bottom, right,
top).

- toy_button_pause: 168 x 170; face 112 x 104, the two white bars drawn
  in; room 28, lip 10.
- toy_plate_purple, toy_plate_red, toy_plate_magenta: 416 x 154, border
  64, 0, 64, 0; face 360 x 88; room 28, lip 10.
- toy_slot: 162 x 162; face 150 x 150 (the Slot size), a 6 px rim in
  the level background colour around it; room 6, lip 0. No outline and
  no shadow: it reads as a hole.
- toy_socket: 193 x 168; flat dark socket under a booster tile; room 0,
  lip 0.
- toy_tile_orange, toy_tile_blue, toy_tile_green, toy_tile_purple,
  toy_tile_grey: 231 x 204; face 175 x 138; room 28, lip 10.
- toy_badge_count_red, toy_badge_count_green: 70 x 65, border 32, 0,
  32, 0; face 56 x 46; room 7, lip 5 (no shadow). Sliced so a two-digit
  count widens the middle.
- toy_fade_dark: 8 x 256, clear at the top to 0A081E at the bottom;
  stretched behind the booster row; room 0, lip 0.

## 2. Level colours

Values replace the current Layout colours (they stay code constants or
move to config; say which in the plan):

- Background gradient: 2E2C7A at the top to 1C1850 at the bottom; the
  camera background 25226A (also the colour Queue back rows mix
  toward).
- Board well (BoardPanelColor): 242963.
- Conveyor: TrackColor A7B7F8, TrackLaneColor 6A7ADA, ChevronColor
  8697EC; the finale wave colour is unchanged.
- Trays (TrayTint): B4C2F9. Tube pocket 12143A, its rim 9CACF4.
- Other level colours that read lilac or grey against the new indigo
  (the opening, the link connector, the Tube label): the plan lists
  them with a proposed value from the same mapping, or leaves them with
  a reason.
- Hard and Very Hard levels use the same colours.

## 3. Top

- Pause: toy_button_pause at the top left, face about 112 x 104 px,
  where the pause button is now (D61 safe area); the press squash as
  now; the same tap area rule (the face).
- Title: the toy plate centred at the top, face 360 x 88 px, "Level N"
  in the display font, white with the outline, about 60 px. Normal
  levels toy_plate_purple, Hard toy_plate_red, Very Hard
  toy_plate_magenta (D79); the text is white on every tier. The plate
  widens for long numbers through its slice.

## 4. Slots

- Every Slot frame is toy_slot instead of the lit Slot sprite, at the
  Slot size and pitch as now; the row keeps its place and centring for
  any Slot count (D61, Module 27).
- Parked Bots sit in the well as now. The Slots-full warning pulse
  stays and still reads on the dark well (the plan says how it is
  drawn on the new frame).
- The temporary continue row (Module 33) uses toy_slot at its scale,
  with its own tint from UiConfig chosen to read apart from the normal
  row on indigo.
- The lit Slot sprite stays in GameplaySprites until Module 46 if no
  other reader remains; the report lists it.

## 5. Booster row

- No bar: tabbar_bg and the round kit buttons are no longer drawn on
  the level.
- Each booster is a toy tile on a toy_socket: Add Tray toy_tile_orange,
  Hand toy_tile_blue, Shuffle toy_tile_green, Super Shooter
  toy_tile_purple (D79). Tile face about 175 x 138 px; the four tiles
  centred across the screen at a pitch of about 260 px; the socket
  centred under the tile, a little lower so its dark edge shows below
  the lip.
- The booster icon fills about 80 percent of the face, lifted a little
  above the face centre.
- Count: toy_badge_count_red at the tile's lower right corner with the
  count in white display font (about 38 px). Empty (count 0):
  toy_badge_count_green with icon_plus, as the Module 42 rule.
- Locked: toy_tile_grey, the game's lock sprite above a large "Lv N"
  (about 42 px) in the display font, no badge. Disabled (a booster that
  cannot be used now): the tile dimmed as today's rule.
- Behind the row: toy_fade_dark from about 60 px above the sockets'
  top down to the screen bottom (and the bottom safe inset), so the
  Queue fades out under the row.
- A safe margin under the sockets (D61), from UiConfig.
- The row's top (the sockets' top) is the Queue's lower limit, as the
  bar's top was; the Queue keeps its rows and scroll rules.
- Taps: a tile's face is its tap area; badges and sockets add nothing.

## 6. Capture tool

The existing level captures (level, level_hard, level_very_hard,
level_boosters_locked, level_boosters_empty, tutorial_level_1 and the
continue offer with the temporary row) show the new screen; no new
captures unless the plan finds a state not covered.

## Configuration

Toy part sizes, borders, room and lip in the kit config; sizes, pitch,
offsets, text sizes, the temporary row tint and margins in UiConfig;
all with defaults and Apply Defaults. No magic numbers.

## Tests

- Edit Mode: the kit import with the level parts; UiConfig defaults and
  Validate; layout tests for the title plate per tier, the pause face,
  the Slot row on toy_slot at every Slot count, the booster tiles
  (pitch, centring, the badge corner, the lock stack, the socket under
  the tile, the fade behind the row and the safe margin), and the
  Queue's lower limit at the row's top on the D61 layouts.
- Play Mode: the level smoke tests still pass; the level uses the toy
  sprites for the pause, title, Slots and booster tiles; booster taps,
  counts and locks behave as before.

## Exit check (owner)

1. Zero compile errors and warnings; Run Tests And Save Results green;
   CI green on the PR.
2. Import UI Kit, Apply UI Config Defaults and the scene setup commands
   run clean; a second run changes nothing.
3. Capture All Dialogs: the level screens match the approved draft
   (Claude outputs/mockups/level_belt3_small.png, with the D79 choices):
   indigo colours, yellow pause, the tier plate, dark recessed Slots,
   the four coloured tiles with red badges, grey locked tiles with
   "Lv N".
4. Boosters work as before in play.

## Report format

Plain text, also written to Claude outputs/report.md: files created and
modified, the level colours (old and new), each part of the screen and
how it is placed, new config fields with defaults, old sprites and
fields left without a reader, test counts, owner steps in order with
exact menu paths, deviations with reasons.
