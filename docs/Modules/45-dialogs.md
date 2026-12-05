# Module 45 - Dialogs on the toy kit

Phase 8 (docs/ROADMAP.md, D75, D77, D78, D80; docs/ART-STYLE.md). Moves
every dialog and overlay to the toy recipe: a blue toy panel (red or
magenta on Hard and Very Hard), the title plate instead of the ribbon,
cream cards, the toy button family with a yellow main action, a toy
close button and toy bars and sliders. Behaviour, flow and the layout
rules do not change.

Read first: docs/ART-STYLE.md; docs/DECISIONS.md D65, D67, D75, D77,
D78, D79, D80; docs/LESSONS.md; the Resolved sections of Modules 41, 43
and 44; the toy import (UiKitRecipe.ProcessToy,
UiKitImportConfig.toyParts, UiKitSet, ToyFace, SpriteLibrary.MakeToy
and SetToyFace); DialogKit (UiButtonKind, UiDialogFrame, UiCard,
UiProgressBar, UiSwitch), DialogLayout, DialogTint, UiSlider,
UiWidgets (UiButton), MenuDialogs, SettingsDialogs, EconomyDialogs,
ResultDialogs, LevelDialogs, OverlayView, IntroCardViews,
EventRewardsDialogView, RewardCardRow, EventCardLayout, UiConfig,
UiLayout; the capture tool; the Play Mode tests;
Tools/ToyKit/toy_kit.py (read only).

## Responsibility

- Import the dialog toy parts listed in section 1.
- Move the shared pieces (frame, title, close, buttons, cards, bar,
  slider, switch) to them.
- Every dialog and overlay below uses the shared pieces.

## Out of scope

- The Daily calendar, the Pixel Pass and Win Streak screens, the Shop
  and Leaderboard pages (Module 46). They keep the old kit until then,
  except where they use a shared piece that changes here (a button, a
  card, a bar): those change with it, and the report lists what that
  touches on those screens.
- Illustrations and icons (coin, chest, booster pictures, the white
  button icons): unchanged until Module 46.
- The Dev panel may stay as it is.
- No behaviour, flow or layout rule changes.

## 1. Toy parts

Drawn by Tools/ToyKit/toy_kit.py into Pictures/Loop Blast UI Kit, with
toy_kit_manifest.txt; imported by the Module 43 toy rules (as drawn, a
kit config entry each with size, border, room and lip). Pixels at the
1080 x 1920 capture size; border in Unity order (left, bottom, right,
top).

- toy_panel_blue, toy_panel_red, toy_panel_magenta: 496 x 470, border
  86, 100, 86, 86; face 440 x 400 as drawn; room 28, lip 14. Sliced
  both ways: the face is one tone, the lower tone is only a 24 px band
  at the bottom inside the bottom border, so the panel stretches in
  height without moving the tone edge. A small fixed gloss dot.
- toy_card_cream: 314 x 220, border 44, 50, 44, 44; face 300 x 200;
  room 7, lip 6; no shadow, no gloss. Sliced both ways like the panel.
- toy_button_blue, toy_button_red, toy_button_grey: 556 x 198, border
  80, 0, 80, 0; face 500 x 128; room 28, lip 14. With the existing
  toy_button_yellow they are the button family; sliced horizontally
  only.
- toy_button_close: 144 x 148; face 88 x 84; room 28, lip 8; a red toy
  button with the white X drawn in.
- toy_track: 312 x 46, border 27, 0, 27, 0; face 300 x 34; room 6,
  lip 0; the dark recessed track of bars and sliders.
- toy_fill: 304 x 30, border 15, 0, 15, 0; face 300 x 26; room 2,
  lip 0; a white two-tone fill, tinted per use.
- toy_knob: 70 x 74; face 56 x 56; room 7, lip 4; the slider knob.
- Reused: toy_button_yellow, toy_plate_purple, toy_plate_red,
  toy_plate_magenta (titles), toy_slot (the "Out of space" picture).

## 2. Shared pieces

- Frame: toy_panel_blue sliced to the dialog's size; on Hard and Very
  Hard levels toy_panel_red and toy_panel_magenta (D67, D80). The dim
  behind is unchanged.
- Title: the title plate centred on the frame's top edge, overlapping
  it as the ribbon does now: toy_plate_purple, or toy_plate_red and
  toy_plate_magenta on the tiers; the title in white display font with
  the outline, about 60 px; the plate widens for long titles through
  its slice. The ribbon is no longer drawn.
- Close: toy_button_close at the frame's top right corner, where the
  close button is now; its face is the tap area.
- Buttons (D80): Main and Special are toy_button_yellow (Special keeps
  its price or coin and its label; only the colour changes), Second is
  toy_button_blue, Leave is toy_button_red, disabled is
  toy_button_grey. Face 128 px high, widths as now. Labels in white
  display font with the outline, 48 to 56 px; icons on buttons stay
  white.
- Cards: toy_card_cream for every row, reward box and event card. Text
  on cream is navy (161C3A); icons shown on cream that are white today
  (the Pause and Settings row icons and the like) are tinted navy.
- Text on the blue panel (headlines such as "Completed!", "+40", short
  lines): white display font with the outline, at least 30 px. Longer
  body text sits on a cream card in navy.
- Bar: toy_track with toy_fill tinted per use (streak orange, pass
  purple, others green, as now).
- Slider: toy_track, toy_fill (green) and toy_knob.
- Switch (Sound on/off): the slider parts as now.
- Sizes follow ART-STYLE section 5; every value in UiConfig.

## 3. Dialogs

All of these move to the shared pieces, keeping their content and
order:
- Pause, the Pause loss warnings (Restart?, Leave?), Settings,
  Credits (both pages), the notice.
- Heart refill, the coin-pack card, booster purchase.
- The continue offers ("Out of space", "Locked", paid), Give up?, the
  Defeated card, the loss result overlay.
- The win screens (plain, chest, Pixel Pass tier, several tiers, Hard,
  Very Hard) with their event cards on cream.
- The intro cards (new booster, new feature), the "Now unlocked" map
  cards, the reward dialog ("Pass unlocked").

## Configuration

Toy part sizes, borders, room and lip in the kit config; frame paddings,
title plate size and offset, close offset, button heights and label
sizes, card paddings, text sizes and colours, bar and slider sizes in
UiConfig; all with defaults and Apply Defaults. No magic numbers.

## Tests

- Edit Mode: the kit import with the dialog parts; UiConfig defaults
  and Validate; DialogTint (frame and title take the tier, nothing
  else); the button kind to sprite map (Main and Special yellow, Second
  blue, Leave red, disabled grey); layout tests for the title plate on
  the frame, the close button, button rows, card rows and slider rows;
  the face rects exclude room and lip.
- Play Mode: the menu, result and tutorial smoke tests still pass; the
  Pause and win screens use the toy sprites.

## Exit check (owner)

1. Zero compile errors and warnings; Run Tests And Save Results green;
   CI green on the PR.
2. Import UI Kit, Apply UI Config Defaults and the scene setup commands
   run clean; a second run changes nothing.
3. Capture All Dialogs: every dialog in section 3 shows the blue toy
   panel (red or magenta on the tiers), the title plate, cream cards,
   the yellow main button and the toy close, as in the approved draft
   (Claude outputs/mockups/dialog_45.png).

## Report format

Plain text, also written to Claude outputs/report.md: files created and
modified, the parts and import, each shared piece and how it is placed,
each dialog's changes, what changed on the Module 46 screens through
shared pieces, new config fields with defaults, old sprites and fields
left without a reader, test counts, owner steps in order with exact
menu paths, deviations with reasons.
