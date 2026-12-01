# Module 41 - Dialog kit

Phase 8 (docs/ROADMAP.md, D51, D67, D73, D74, D75). Moves every dialog
and overlay to the image kit. Behaviour, flow and layout rules do not
change.

Read first: docs/DECISIONS.md D51, D65, D67, D69, D70, D71, D73, D74,
D75; docs/LESSONS.md; the Resolved sections of Modules 32, 33, 35, 36,
37, 39 and 40; the Module 40 kit import (ImportUiKit, UiKitRecipe,
UiKitImportConfig, UiKitSet, KitSlice, UiButton's image form,
SpriteLibrary.MakeDisplayText); MenuDialogs (DialogView and the Dev
panel), SettingsDialogs, EconomyDialogs, ResultDialogs, LevelDialogs,
IntroCardViews, DailyRewardsDialogView, PixelPassPageView,
WinStreakPageView, EventRewardsDialogView, RewardCardRow, UiSlider,
UiConfig, UiLayout; GameBootstrap (the Game scene's dialogs) and the
Play Mode tests.

## Responsibility

- Import the dialog kit images.
- One shared dialog frame, title ribbon, close button, button family,
  inner card, progress bar and slider, used by every dialog.
- Move each dialog listed in D75 onto them.

## Out of scope

The level screen itself (frame, Slots, booster bar, top area), the
Shop and Leaderboard pages (Module 42), the profile (Module 43). No
behaviour changes.

## 1. Kit import

- New sources in Pictures/Loop Blast UI Kit: dialog_panel.png,
  dialog_title.png, card_inner.png, progress_track.png,
  progress_fill.png, slider_knob.png, button_blue.png, button_red.png,
  button_grey.png, button_round_red.png, icon_close.png,
  icon_resume.png, icon_restart.png, icon_home.png, icon_sound.png,
  icon_sound_off.png, icon_music.png, icon_vibration.png.
- Same command, rules and config as Module 40, with slice borders for
  the panel, ribbon, card, track, fill and the buttons. The kit set
  gains the new sprites.
- The Game scene now needs the kit too (its dialogs use it): Setup
  Game Scene assigns it, as Setup Menu Scene does.

## 2. Shared pieces

- Dialog frame: dialog_panel sliced to the dialog's size, the dim
  behind unchanged.
- Title: dialog_title sliced across the top edge, overlapping the
  frame, the title in the display font with the outline.
- Close: button_round_red with icon_close at the top right, where the
  close button is today.
- Buttons: the image form of UiButton with button_green (main),
  button_blue (second), button_red (leave, give up), button_grey
  (disabled), button_play orange (special or paid); labels in the
  display font, optional icon left of the label.
- Inner cards: card_inner sliced for rows, reward boxes and the event
  cards.
- Progress bar: progress_track with progress_fill tinted per use
  (streak orange, pass purple, others green).
- Slider: progress_track and progress_fill with slider_knob.
- Sound toggle: a round button showing icon_sound or icon_sound_off.

## 3. Dialogs

- Pause: title "Paused"; Resume (green, icon_resume), Restart (blue,
  icon_restart), Map (blue, icon_home); sound toggle, music and effects
  sliders with icon_music; version line.
- Settings and Credits: the same frame, toggles and sliders, haptics
  with icon_vibration where it exists.
- Win, lose, continue and the Defeated card: frame and ribbon (the
  Hard and Very Hard tier tint stays on the frame and ribbon, D67),
  reward rows and event cards on card_inner, buttons from the family.
- Heart refill, loss warning, intro and map cards, the reward dialog:
  frame, ribbon, cards and buttons.
- Daily calendar: day boxes on card_inner, today's box highlighted;
  Claim green.
- Pixel Pass and Win Streak: rows on card_inner, the progress bar,
  Unlock orange with its Demo label.
- The Dev panel may stay as it is.

## Configuration

Slice borders and sizes in the kit config; frame, ribbon, button,
card, bar and slider sizes, colours and text sizes in UiConfig; all
with defaults and Apply Defaults. No magic numbers.

## Tests

- Unity only: the kit import with the new files; UiConfig defaults and
  validation; layout tests for the ribbon on the frame, the close
  button, button rows and slider rows.
- Play Mode: the menu, result and tutorial smoke tests still pass; the
  Pause and win screens use the kit sprites.

## Exit check (owner)

1. Zero compile errors and warnings; Edit Mode and Play Mode tests
   green; CI green on the PR.
2. Import UI Kit, Setup Menu Scene and Setup Game Scene run clean; a
   second run changes nothing.
3. Every dialog in D75 shows the blue frame, the ribbon, image buttons
   and icons, and reads as part of the same game as the map.

## Report format

Plain text: files created and modified, the import additions and slice
borders, the shared pieces, each dialog's changes, new config fields
with defaults, test counts, owner steps in order with exact menu
paths, deviations with reasons.
