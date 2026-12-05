# Module 46 - Pages on the toy kit and the old kit cleanup

Phase 8 (docs/ROADMAP.md, D77, D78, D80, D81; docs/ART-STYLE.md).
Finishes the toy look on the pages: the Daily calendar, the Pixel Pass
and Win Streak screens, the Shop and the Leaderboard. Then removes the
old kit images and the config fields nothing reads any more. Behaviour,
flow, rewards and the layout rules do not change.

Read first: docs/ART-STYLE.md; docs/DECISIONS.md D70, D71, D75, D76,
D77, D78, D80, D81; docs/LESSONS.md; the Resolved sections of Modules
42, 43, 44 and 45; the toy import (UiKitRecipe.ProcessToy,
UiKitImportConfig.toyParts, UiKitSet, ToyFace, SpriteLibrary); DialogKit,
DialogLayout, DialogButtonStyle, FixedDialogRows, the cream and panel
text styles; the Daily calendar view, the Pixel Pass and Win Streak
views, EventCardLayout, RewardCardRow, RewardStrip, the Shop and
Leaderboard pages; UiConfig, UiLayout, UiKit.asset, the UiKit,
UiKitTiers and UiKitToy atlases, GameplaySprites; Import UI Kit; the
capture tool; the Play Mode tests; Tools/ToyKit/toy_kit.py (read only).

## Responsibility

- Import the two new toy parts in section 1.
- Restyle the five pages in section 2 with the shared pieces and the
  text rule.
- Remove the old kit images and the unused fields (section 3) through
  a menu command.

## Out of scope

- Illustrations and icons (coins, chests, gifts, coin packs, medals,
  booster pictures, the white button icons, tab icons): unchanged until
  Module 47. They are not deleted.
- Avatar pictures, the player name and the profile page (Module 48).
  Module 46 only adds the avatar slot with an initial disc.
- The Super bot effect (Module 49).
- No behaviour, reward, flow or layout rule changes; the Dev panel may
  stay as it is.

## 1. Toy parts

Drawn by Tools/ToyKit/toy_kit.py into Pictures/Loop Blast UI Kit and
listed in toy_kit_manifest.txt; imported by the Module 43 toy rules.
Pixels at 1080 x 1920; border in Unity order (left, bottom, right, top).

- toy_card_yellow: 314 x 220, border 44, 50, 44, 44; face 300 x 200;
  room 7, lip 6. The cream card's shape in yellow (FFE270 face), sliced
  both ways like it; placed with ToyFace.StretchBoth. Used for the
  player's own Leaderboard row and today's Daily card.
- toy_avatar_disc: 98 x 103; face 84 x 84; room 7, lip 5. A white toy
  disc with a gloss dot, tinted per player; placed with ToyFace.Fit.

## 2. Pages

Text follows ART-STYLE section 2 and the Module 45 minimums (headline
56 px, panel line 40 px, card text 38 px, notes 34 px): on the blue
panel white Lilita One with the outline, on cream and yellow cards navy
Fredoka Bold without outline. No page keeps its own text colour or
font: every label uses the panel text style or the cream text style.

Daily calendar:
- Day cards: today's day on toy_card_yellow, collected days on
  toy_card_cream faded (as locked rewards are now) with the check
  icon, days ahead on toy_card_cream.
- "Day N" labels and the amounts are cream text (navy Fredoka, 38 px);
  they are white today and unreadable.
- The Claim button is a toy button with the standard 128 px face (it is
  126 px today); the note under it is a panel note (34 px).

Pixel Pass:
- The header lines ("Ends in ...", the star count, "Free", "Pass",
  "Demo") are panel text in white, not the purple TextColor; "Demo" a
  panel note.
- Row amounts ("50", "x1") are cream text at least 38 px.
- The tier star keeps its picture; its number is white display text
  with the outline, centred on the star.
- Locked Pass rewards stay faded; the lock and the claimed check keep
  their pictures.

Win Streak:
- "Streak N" and the tick labels over the bar (3, 6, 10) are panel
  text in white.
- The chest step number on each chest is white display text with the
  outline, at least 38 px; reward amounts on the cards are cream text.
- The bar keeps toy_track and the orange fill.

Shop:
- Already on the shared pieces. Check the pack amounts are cream text,
  the prices yellow buttons, the "Popular" and "Best" tags readable
  (white text on their plate, at least 34 px), the note a panel note.

Leaderboard (D81):
- The page is a blue toy panel like the Shop, with the purple title
  plate "Leaderboard"; "Demo" is a panel note under the plate. The
  orange ribbon header and the grey band are no longer drawn.
- Rows are toy_card_cream, at least 150 px high (ART-STYLE section 5),
  with even gaps (cards reserve their lip as in Module 45). The
  player's row is toy_card_yellow.
- Row content, left to right: the rank (navy cream text; the top three
  keep their medal pictures), the avatar slot, the name, and "N levels"
  right aligned. All cream text, 38 px.
- Avatar slot: toy_avatar_disc tinted from a colour list in UiConfig,
  picked by a stable hash of the name (the same name always gets the
  same colour; no Random, no string.GetHashCode); the name's first
  letter, upper case, in white display text with the outline centred
  on it. Module 48 replaces the initial with the avatar picture in the
  same slot.
- The list scrolls inside the panel as now, and opens with the
  player's row in view as now.

Shared:
- DialogLayout parameters still named Ribbon* are renamed to the title
  plate (TitlePlate*), with their callers and tests.

## 3. Old kit cleanup

- Fields: remove the UiKitSet, UiKit.asset, UiConfig and kit config
  fields that nothing reads after section 2 (the frame, ribbon and
  close fields, the old button, card, bar, knob, node, path, menu
  background, badge and tab bar sprites, GameplaySprites.Slot and the
  like), with their Apply Defaults and Validate entries.
- Images: a menu command Loop Blast > Art > Remove Unused Kit Images
  finds every image under Assets/Art/UI/Kit, plus Assets/Art/Sprites/
  slot.png, that no asset field and no atlas still needs. It shows the
  list in one confirmation dialog and, on yes, moves them to the trash
  with AssetDatabase.MoveAssetsToTrash, removes them from the atlases
  and the kit config, and logs the names. An atlas left empty
  (UiKitTiers) is removed the same way. A second run finds nothing and
  changes nothing. The command never touches toy_ images, icons,
  coin packs, medals, booster pictures or gameplay art.
- Import UI Kit imports only the names its config lists, so the old
  source files in Pictures/Loop Blast UI Kit are no longer imported;
  the report lists those source files so the owner can delete them.
- Before the command exists, the plan lists every image and field it
  will remove, with the reason (no reader), for the owner's approval.

## Configuration

Part sizes, borders, room and lip in the kit config; row height and
gaps, avatar disc size and offset, the avatar colour list, the initial's
size, the Daily card states, the Pixel Pass and Win Streak label sizes
in UiConfig; all with defaults and Apply Defaults. No magic numbers.

## Tests

- Edit Mode: the kit import with the two new parts; UiConfig defaults
  and Validate (including the avatar colour list not empty); the avatar
  colour pick is stable and spreads names over the list; the initial
  from a name (letters, digits, an empty name); the Leaderboard row
  layout (rank, slot, name, levels inside the card, rows at least
  150 px, even gaps, the player's row yellow); the Daily card state to
  sprite map; the page labels use the panel or cream text style and
  meet their minimums; the cleanup's candidate finder (keeps toy_,
  icons, packs, medals and anything referenced; a second run finds
  nothing).
- Play Mode: the menu smoke tests still pass; the Leaderboard and
  Daily pages use the toy sprites.

## Exit check (owner)

1. Zero compile errors and warnings; Run Tests And Save Results green;
   CI green on the PR.
2. Import UI Kit, Apply UI Config Defaults and the scene setup commands
   run clean; a second run changes nothing.
3. Remove Unused Kit Images lists the approved images, removes them,
   and a second run finds nothing; the game still builds and runs.
4. Capture All Dialogs: the five pages show the toy look of section 2,
   with readable labels everywhere.

## Report format

Plain text, also written to Claude outputs/report.md: files created,
modified and removed, the parts and import, each page's changes, the
avatar slot, removed fields and images (and the Pictures source files
left for the owner), new config fields with defaults, test counts,
owner steps in order with exact menu paths, deviations with reasons.

## Resolved during implementation

- Parts: toy_card_yellow and toy_avatar_disc are drawn by toy_kit.py and
  imported as drawn; the UiKitToy atlas holds 38 sprites. Import UI Kit
  loads only the names its config lists (22 kit sprites, 39 toy parts).
- Text: every page label uses the panel or the cream text style at its
  kind's minimum, checked by PageTextTests and Validate. Numbers on
  pictures (tier star, chest, medal, avatar initial) are white display
  text with the panel outline.
- Daily: today on toy_card_yellow, claimed days faded to 0.45 with the
  check, the Claim button at the standard 128 px face. Single-reward
  icons are 120 px; Day 7 keeps its three smaller icons. Boxes grew to
  5.5 units high so icons and 38 px amounts fit.
- Pixel Pass: the rows scroll, so the screen is sized to whole rows
  (6 at the defaults) with dialogPadding under the last; header gaps
  follow the stack gap rule and eventScreenHeaderHeight was removed. A
  float tolerance in the whole-row test fixed a dropped last row.
- Win Streak: no tick on the last step; labels and fill share the bar's
  inner range. The orange pill went; reward icons are 111 px, the chest
  cards 3.4 units high, every gap the stack gap. More than 4 chests
  would exceed eventScreenSize; the shipped event has 3.
- Shop: tags on toy_plate_navy; amount and price text raised to the
  minimums; tag width 3.4 units.
- Leaderboard: a UiDialogFrame the size of the Shop with the purple
  plate and no close; 150 px cream rows, the player's row yellow,
  medals with outlined numbers for the top three, the avatar slot
  tinted by 32-bit FNV-1a over the name from seven colours. Covers were
  dropped: a row is drawn only while its whole card is inside the list
  area and the list settles on whole rows, so rows appear and vanish at
  the edges while dragging. A scroll mask was not added.
- DialogLayout Ribbon names became TitlePlate; the Ribbon geometry
  helpers went.
- Cleanup: Remove Unused Kit Images moved 31 kit images, Sprites/slot.png
  and the empty UiKitTiers atlas to the trash, with their atlas and
  config entries. Removed with them: 31 UiKitSet fields and their
  methods, GameplaySprites.Slot and the slot pad shapes, the tier
  import, the old pill and slice helpers and the old frame, ribbon,
  close, row, Leaderboard header and Daily colour config fields. Icons,
  coin packs, medals and booster pictures stay for Module 47.
- The new engine-free test file is listed in the CI test project.
- Edit Mode 4353 and Play Mode 16 tests green; CI green.
