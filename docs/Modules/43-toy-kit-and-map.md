# Module 43 - Toy kit and map screen

Phase 8 (docs/ROADMAP.md, D74, D77, D78; docs/ART-STYLE.md). Imports the
first toy kit parts drawn by the kit script and moves the map screen to
the toy style. Gameplay rules and menu flow do not change, except that
the Play button returns and the node's PLAY pill goes (D78).

Read first: docs/ART-STYLE.md; docs/DECISIONS.md D61, D74, D77, D78;
docs/LESSONS.md; the Resolved sections of Modules 40, 41 and 42; the
kit import (ImportUiKit, UiKitRecipe, UiKitImportConfig, UiKitSet,
KitSlice, UiSpriteImport); MapView, MapPath, MapNodeStyle, MenuLayout,
TopBarView, TabBarView, TabBarLayout, EventMedallionsView, UiButton,
UiConfig, UiLayout; the capture tool (DialogCaptureList,
DialogCaptureRunner); the menu Play Mode tests;
Tools/ToyKit/toy_kit.py (read only).

## Responsibility

- Import the toy parts listed in section 1 as drawn, with their slice
  borders.
- Rebuild the map tab on them: background, top bar, side buttons,
  nodes, path, Play button and tab bar.

## Out of scope

The level screen (Module 44), every dialog (Module 45), the Shop,
Leaderboard and event pages (Module 46), the profile (Module 47). They
keep the current kit images until their module. The kit script itself:
the owner's planning chat writes and runs it; this session does not edit
it. No behaviour changes beyond section 3.

## 1. Toy parts and import

Tools/ToyKit/toy_kit.py (D78) draws the parts with the ART-STYLE section
3 recipe into the owner's Pictures/Loop Blast UI Kit, next to the
existing kit images, and writes toy_kit_manifest.txt there with each
part's size and border. The planning chat runs it; the PNGs are in the
folder before this module starts.

Parts (pixels, at the 1080 x 1920 capture size; border is left, bottom,
right, top in Unity's Sprite.border order):

- toy_menu_bg: 1080 x 1920, opaque, the gradient with the motif pattern.
- toy_pill_navy: 232 x 96, border 52, 0, 52, 0 (top bar pills).
- toy_button_square_orange: 128 x 134 (coin plus button).
- toy_button_round_navy: 156 x 166 (Settings, Dev).
- toy_button_round_blue: 204 x 214 (side buttons).
- toy_plate_navy: 136 x 62, border 26, 0, 26, 0 (side button labels,
  tier labels).
- toy_badge_red: 60 x 64 (alert badge).
- toy_button_yellow: 556 x 198, border 80, 0, 80, 0 (Play).
- toy_path_gold, toy_path_cream: 54 x 64, a vertical strip like
  path.png (width across, length along the height), cut so the ends
  join.
- toy_tabbar: 8 x 126 (a navy top edge and the dark bar), stretched
  across the screen.
- toy_tab_selected: 306 x 216, border 64, 0, 64, 0.
- toy_glow: 256 x 256, soft white glow for the current node.
- toy_node_current, toy_node_won, toy_node_locked, toy_node_hard,
  toy_node_veryhard: 256 x 256 each.

Each shadowed part carries its soft shadow inside the image: 28 px of
room on every side, and the lip under the face. The pill, plate and
badge have no shadow: 6 px of room. Layout places and hit-tests the
face, not the whole image: the face is the image minus that room and
minus the lip (pill 0, plate 4, badge 4, square button 6, Play 14,
selected tab 10, round buttons 10, nodes 12; the exact lip per part is
in toy_kit.py).

Import rules for toy parts (every file whose name starts with toy_):

- Imported as drawn: no alpha haze clearing (it would cut the soft
  shadow), no crop, no resample; the output size in the kit config is
  the source size above. The other import rules stay: every file
  checked before anything is written, only changed bytes written,
  importer settings compared before they are set, a second run changes
  nothing.
- The borders above are the kit config defaults. Sliced parts stretch
  horizontally only; their height is always the drawn height.
- toy_menu_bg stays out of any atlas; the other toy parts go into the
  kit atlas, or a new atlas if it would grow past its maximum size.
- toy_kit_manifest.txt is not imported. A missing toy part is an error
  like any missing kit file.
- UiKitSet gains the toy sprites; they reach the views as the kit does
  today.
- The old kit images stay while any screen still uses them. The report
  lists the old sprites that no longer have a reader after this module;
  they are removed in Module 46 (D78).

## 2. Map screen

All sizes below are at 1080 x 1920 and become UiConfig fields; the D61
rules (safe area, tall screens) still hold.

- Background: toy_menu_bg fills the screen behind the map, fixed while
  the map scrolls, cropped to fill any aspect without stretching. The
  edge fades under the top bar and above the tab bar use the gradient's
  top (28CEEC) and bottom (226EE2) colours.
- Top bar, on one centre line as now: the hearts pill and the coin pill
  are toy_pill_navy (84 px face height), the icon overlapping the left
  end, the count in the display font (about 46 px). The coin plus is
  toy_button_square_orange (72 px face) with icon_plus, sitting on the
  coin pill's right end. Settings is toy_button_round_navy (100 px face)
  with icon_gear.
- Side buttons (Win Streak, Pixel Pass, Daily): toy_button_round_blue
  (148 px face) with the event icon at about 0.8 of the face; under it
  toy_plate_navy (124 x 46 face) with the count, timer or label in the
  display font (30 px minimum); the alert is toy_badge_red (48 px face)
  at the button's top right with a white "!". The columns keep one top
  line and spacing. The Dev button uses toy_button_round_navy.
- Nodes: toy_node_won, toy_node_current and toy_node_locked by state;
  Hard levels use toy_node_hard and Very Hard toy_node_veryhard in every
  state, as now. The current node is drawn larger (about 200 px face
  against 164 px, a UiConfig scale), with toy_glow behind it and the
  gentle pulse kept. The level number in the display font at about 0.36
  of the face height; won nodes show icon_check at about 0.55 of the
  face instead. The code-drawn node shadow is removed (the image has
  its own). The Hard and Very Hard labels under the node sit on
  toy_plate_navy, in their tier colours.
- PLAY pill: removed with its bounce (D78).
- Path: the same curve, about 54 px wide; toy_path_gold from the first
  node up to the current node, toy_path_cream ahead of it.
- Play button: toy_button_yellow (500 x 128 face), centred above the
  tab bar with a gap from config, "Play" in the display font (about
  84 px). It floats over the map; the bottom fade reaches up behind it,
  and the map's scroll padding lets the current node scroll clear of it.
  A press does exactly what a tap on the current node does (same
  handler: the heart check and its dialog, the intro cards, starting
  the level). Tapping the current node still works. With no current
  level (every level won) the button is hidden. The press squash as the
  other buttons.
- Tab bar: toy_tabbar across the bottom (126 px including its top
  edge). The other tabs show their icon only, about 120 px, no disc and
  no label. The selected tab is toy_tab_selected (250 x 150 face)
  raised about 40 px above the bar, its icon about 140 px overflowing
  the plate's top, the label in the display font (about 44 px) on the
  plate.
- Sizes, gaps, scales, the glow and pulse values in UiConfig. Smallest
  text 30 px (ART-STYLE section 5).

## 3. Behaviour changes

- The Play button returns (section 2), replacing the PLAY pill.
  Nothing else in the menu flow changes.

## Configuration

Toy part sizes and borders in the kit config; map layout, sizes, text
sizes and colours in UiConfig; all with defaults and Apply Defaults
commands. No magic numbers.

## Tests

- Edit Mode: the kit import of toy parts on a fixture folder (no haze
  clearing, no crop or resample, the borders, a missing toy part, a
  second run changes nothing); UiConfig defaults and validation; layout
  tests for the top bar line, the side columns, the node sizes and the
  current node scale, the path pieces and their colour split at the
  current node, the Play button above the tab bar and the scroll
  padding, the tab bar and the raised selected tab; face rects exclude
  the shadow room and lip; the Play button is hidden with no current
  level.
- Play Mode: the menu smoke tests still pass; the map uses the toy
  sprites; a Play press starts the current level as a node tap does.

## Exit check (owner)

1. Zero compile errors and warnings; Run Tests And Save Results green;
   CI green on the PR.
2. Import UI Kit, Apply UI Config Defaults and Setup Menu Scene run
   clean; a second run changes nothing.
3. Capture All Dialogs: the map matches the approved draft
   (Claude outputs/mockups/toy_map_v2.png): the gradient background,
   the toy top bar, blue side buttons with plates and badges, toy nodes
   with the glowing current node, the gold and cream path, the yellow
   Play button and the raised purple tab.
4. Play and the current node both start the level; the other screens
   look as before.

## Report format

Plain text, also written to Claude outputs/report.md: files created and
modified, the toy import rules and settings, how the face rects are
found, the map changes, new config fields with defaults, the old
sprites left without a reader, test counts, owner steps in order with
exact menu paths, deviations with reasons.

## Resolved during implementation

- Kit script: Tools/ToyKit/toy_kit.py draws the 18 parts and the
  manifest; the output is deterministic. After the first check the
  lower tone was softened (LOWER_BLEND 0.5: drawn halfway toward the
  upper tone) and toy_glow became a radial fall-off that reaches zero
  before the image edge, so no box shows behind the current node.
- Import: UiKitRecipe.ProcessToy takes every toy_ file as drawn (no
  haze clearing, crop or resample); a wrong size is refused by name
  before anything is written. UiKitImportConfig holds toyPixelsPerUnit
  (60, 1:1 at the capture size) and toyParts (size, border, room and
  lip per part). The 17 toy sprites go into a new UiKitToy atlas with
  the kit atlas settings (the kit atlas would have been about 87
  percent full); toy_menu_bg is in no atlas. UiKitSet carries each part
  as a ToySprite (sprite, room, lip). UiKitImportConfig.asset keeps no
  toy fields on disk until it is next saved; Unity loads them with the
  code defaults, so a clean clone and CI see the same values.
- Placement: ToyFace and ToyPlacement give the face rect without the
  shadow room and lip; SpriteLibrary.MakeToy and SetToyFace place every
  part by its face (unsliced parts by width, sliced parts by height so
  only the middle widens); UiButton.MakeToy and the node hit test use
  the face only.
- Map: toy_menu_bg behind every menu tab. Both top bar pills carry the
  orange plus. Side buttons keep their content on navy plates (Win
  Streak count; Pixel Pass stars and time), with a new "Daily" plate
  (STRINGS daily_map). Nodes 164 px, the current node x 1.22 with
  toy_glow behind it; tier plates overlap the node's lower edge (drop
  1.45, spacing 3.65, about six nodes on 9:16; nodeFaceHeight 2.57 for
  the clearance rule). The PLAY pill, the node shadow and the path
  tint fields were removed. The tab bar is 2.1 units (was 3.2), so the
  Shop and Leaderboard pages are 1.1 units taller.
- Play button: its place is derived, not a gap. The lip's bottom sits
  playIconClearance (0.33, 20 px) above the selected tab's icon top
  (TabBarLayout.SelectedIconTop, measured as drawn), with playButtonLip
  0.23 tied to the kit by a test; playButtonGap was removed. The bottom
  fade reaches 4.7 above the bar, past the button. The path centres
  its focus node between the button and the top bar.
- Faded edges: MenuLayout.PickBand and MapPath.PickLevel. A node tap
  counts only between the Play button's face top (or the bottom fade's
  top when the button is hidden) and the top fade's lower edge; the
  nodes outside still show. Dragging starts anywhere.
- Old kit sprites with no reader (menu_bg, node_*, path, badge_alert,
  tab_selected; UiKitSet.NodeOf and the old Background, Path,
  BadgeAlert and TabSelected properties; KitSlice.ByWidth and AtScale)
  stay until Module 46. The Leaderboard band under the top bar keeps
  its old colour until Module 46.
- Edit Mode 4152 and Play Mode 16 tests green; CI green.
