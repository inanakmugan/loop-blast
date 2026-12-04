# Module 44 - Level screen on the toy kit

Phase 8 (docs/ROADMAP.md, D77, D78, D79; docs/ART-STYLE.md). Moves the
level screen to the toy style: the indigo level colours, the pause
button, the title plate, recessed Slots and the booster discs. Gameplay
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
- toy_disc: 172 x 172; face 144 x 144, a flat indigo disc (rim 36348A,
  face 403E9C) with a soft shadow baked in, no outline and no lip; room
  14, lip 0.
- toy_badge_count_navy, toy_badge_count_green: 70 x 65, border 32, 0,
  32, 0; face 56 x 46; room 7, lip 5 (no shadow). Sliced so a two-digit
  count widens the middle.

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

- No bar and no tiles: tabbar_bg and the round kit buttons are no
  longer drawn on the level (D79).
- Each booster is its coloured icon on a toy_disc (face about 144 px),
  the four discs centred across the screen at a pitch of about 240 px.
  The icon fills about 78 percent of the disc, lifted a little above
  its centre.
- Behind the row: a dark band (16143E) from the discs' centre line down
  to the visible screen bottom (safe inset included), with a light top
  edge (4648AA, about 5 px). Both are code-drawn quads from config
  colours; no art. Above the band nothing covers the Queue: the Bots of
  the peek row show between the upper halves of the discs and are cut
  by the band.
- Count: toy_badge_count_navy at the disc's lower right (about 50 px
  right and 50 px down from the centre) with the count in white display
  font (about 30 to 34 px). Empty (count 0): toy_badge_count_green with
  icon_plus, as the Module 42 rule.
- Locked: the same disc with the booster's own icon greyed (a tint, no
  new art), the game's lock sprite small at the disc's upper right, and
  "Lv N" (about 30 px) under the disc. No badge. Disabled (a booster
  that cannot be used now): the disc and icon dimmed as today's rule.
- The discs' top sits on the strip top (the Queue's lower limit, as the
  bar's top was), and the "Lv N" label stays above the safe bottom; a
  safe margin from UiConfig.
- Taps: the disc face (a circle or its square) is the tap area; badges
  and the band add nothing.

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
  the Slot row on toy_slot at every Slot count, the booster discs
  (pitch, centring, the badge corner, the lock and "Lv N", the band
  from the discs' centre with its edge, and the safe margin), and the
  Queue's lower limit at the row's top on the D61 layouts.
- Play Mode: the level smoke tests still pass; the level uses the toy
  sprites for the pause, title, Slots and booster discs; booster taps,
  counts and locks behave as before.

## Exit check (owner)

1. Zero compile errors and warnings; Run Tests And Save Results green;
   CI green on the PR.
2. Import UI Kit, Apply UI Config Defaults and the scene setup commands
   run clean; a second run changes nothing.
3. Capture All Dialogs: the level screens match the approved drafts
   (Claude outputs/mockups/level_belt3_small.png for the top, Slots and
   colours; Claude outputs/mockups/booster_d2.png for the booster row;
   with the D79 choices):
   indigo colours, yellow pause, the tier plate, dark recessed Slots,
   the booster icons on indigo discs over the half-height band with
   navy badges, greyed locked icons with "Lv N".
4. Boosters work as before in play.

## Report format

Plain text, also written to Claude outputs/report.md: files created and
modified, the level colours (old and new), each part of the screen and
how it is placed, new config fields with defaults, old sprites and
fields left without a reader, test counts, owner steps in order with
exact menu paths, deviations with reasons.

## Resolved during implementation

- Parts: toy_kit.py draws 8 level parts (toy_button_pause, the purple,
  red and magenta plates, toy_slot, toy_disc, toy_badge_count_navy and
  toy_badge_count_green), imported as drawn by the Module 43 rules. The
  UiKitToy atlas holds 25 sprites, about a quarter of its room.
- Colours stay Layout constants with the spec's values; the camera and
  the WebGL page colour (Use Page Template, PAGE_COLOR) are 25226A. The
  Tube label and link connector took values from the same mapping;
  element colours (Door and Snake insides and the like) were left as
  they are.
- Top: LevelTopLayout places the pause face and the plate face centred
  102 px from the top, moving with the title row on tall screens. The
  FPS readout moved to the top edge; its test checks it stays inside
  the visible top and clear of the Dev button, the pause and the plate
  on every D61 aspect.
- Slots: toy_slot at the Slot size and pitch. The Slots-full warning is
  a pulsing red rounded rect over the well face, under parked Bots. The
  temporary row keeps the FFC86E tint; it reads as darker cells and was
  accepted as it is.
- Booster row: first built as coloured square tiles on sockets with red
  badges and a dark fade; after the owner's review it became the D79
  disc row. Discs 144 px at a 240 px pitch, their top on the strip top
  (the Queue's lower limit is unchanged); icons fit 112 x 100 px, 6 px
  up; the band (16143E) runs from the discs' centre line to the visible
  bottom with a 5 px edge (4648AA), sorted above every Queue and
  Hand-mode layer so link connectors are cut too. Navy badges at +50,
  -50 px; the empty state keeps the green plus. Taps use the disc
  circle; the tutorial target is the face's square.
- Locked and disabled: BoosterDiscStyle holds the rules. The disc is
  always opaque, darkened by boosterDiscOffTint (B4B4C8) when locked or
  disabled. A locked icon takes boosterLockedIconTint (9094B8) at alpha
  0.5; a multiply cannot fully remove its hue, and that faint colour was
  accepted. The lock (36 px) and "Lv N" (30 px) stay at full alpha;
  "Lv N" sits 80 px under the disc centre, not the draft's 86, to keep
  the 6 px safe margin on 9:16.
- The "Out of space" picture in the continue offer and the loss overlay
  is toy_slot (SpriteLibrary.ShowLossArt). GameplaySprites.Slot has no
  reader left and stays until Module 46, with tabbar_bg and the round
  kit buttons.
- Capture: a new level_temporary_row capture replays a real "Out of
  space" loss (the continue_offer capture does not lose the level, so
  its continue is refused); the wait now expects the level screen.
- New UiConfig fields that are not yet in UiConfig.asset on disk load
  with their code defaults; the asset gets them at its next save.
- Edit Mode 4218 and Play Mode 16 tests green; CI green.
