# Module 42 - Level screen top and booster bar, Shop and Leaderboard

Phase 8 (docs/ROADMAP.md, D74, D75, D76). Moves the level screen's top
area and booster bar, the Shop page and the Leaderboard page to the
image kit. Behaviour and flow do not change.

Read first: docs/DECISIONS.md D51, D67, D70, D74, D75, D76;
docs/LESSONS.md; the Resolved sections of Modules 32, 36, 40 and 41;
the kit import (ImportUiKit, UiKitRecipe, UiKitImportConfig, UiKitSet,
KitSlice); DialogKit and DialogLayout; HudView, PauseButtonView,
FpsReadoutView, BoosterBarView, BoosterStripPresenter; AppRoot (the
Shop and Leaderboard tabs), ShopDialogView, ShopPresenter,
CoinPackCardPresenter, LeaderboardPageView, LeaderboardPresenter;
SettingsDialogs; UiConfig, UiLayout, Layout; the capture tool
(DialogCaptureList, DialogCaptureRunner).

## Responsibility

- Import the new kit images.
- Level screen: the pause button, the level title, the fps readout and
  the booster bar.
- The Shop page and the coin-pack card.
- The Leaderboard page.
- The Effects icon in Settings and Pause.

## Out of scope

The Board frame, the conveyor, the Slots and the queue keep their look.
The profile and avatars (Module 43). No behaviour changes: purchases
stay free, the leaderboard stays a local demo.

## 1. Kit import

- New sources in Pictures/Loop Blast UI Kit, all RGBA with real alpha
  and not sliced: coin_pack_1.png to coin_pack_6.png (smallest to
  largest pack), medal_gold.png, medal_silver.png, medal_bronze.png,
  icon_pause.png, icon_effects.png, badge_blue.png, badge_green.png.
- Same command and rules as Modules 40 and 41; output sizes in the kit
  config. The kit set gains the new sprites. A second run changes
  nothing.

## 2. Level screen

- Pause button: button_round with icon_pause, in the current place and
  size; the press squash as now.
- Level title: the display font with its outline and shadow (as the map
  and the dialogs). Normal levels white; Hard and Very Hard levels in
  their tier colours, the same colours the map's tier labels and the
  dialog tints use.
- Fps readout: hidden in a player build and by default in the Editor;
  shown only while the Dev panel's fps option is on (add the option if
  there is none). It never appears in captures unless asked.
- Booster bar: tabbar_bg sliced across the bar's full width instead of
  the flat strip. If the bar is tinted for Hard and Very Hard levels
  today, keep that tint as a multiply on the image with a strength from
  config; otherwise no tint.
- Booster buttons: button_round as the button, the booster icon on it.
  The count in the display font on badge_blue at the button's top
  right. Empty: badge_green with icon_plus instead of the count.
  Locked: the button dimmed, the lock and "Lv N" in the display font,
  no badge. The states and their rules stay as they are.

## 3. Settings and Pause

- The Effects row shows icon_effects (Module 41 left the speaker there
  as a placeholder).

## 4. Shop

- The page keeps its place under the top bar and above the tab bar.
  Its body becomes a kit panel (dialog_panel) with the dialog_title
  ribbon reading "Shop", no close button (it is a tab).
- Six pack cards in two columns on card_inner. Each card, top to
  bottom: the pack's art (coin_pack_N for the Nth pack by amount), the
  amount with a coin icon in the display font, and an orange price
  button (button_play) showing the pack's demo price.
- Demo prices: one display string per pack in UiConfig, in pack order
  (defaults $0.99, $4.99, $9.99, $19.99, $39.99 and $79.99); Validate
  checks one string per pack. The press grants the pack exactly as
  today; nothing is charged.
- A note line at the bottom of the panel, body font: "Prices are for
  demo only. Purchases are free." It replaces "Free demo".
- "Popular" and "Best" stay on the same packs, as small orange tags
  (a small dialog_title or the button_play image) on the card's top
  edge, display font.
- The coin-pack card ("Not enough coins") shows the same art, amount
  and demo price on its rows, and the same note line.

## 5. Leaderboard

- Header: the dialog_title ribbon reading "Leaderboard" with the small
  "Demo" label kept near it.
- Rows on card_inner. Rank, name and level count in the display font
  (name may stay in the body font if the display font hurts
  readability at that size). The player's row keeps its yellow
  highlight (card_inner tinted, colour from config).
- Ranks 1, 2 and 3 show medal_gold, medal_silver and medal_bronze in
  place of the rank number, with the rank number drawn on the medal's
  centre in the display font. Other ranks show the number.
- The list keeps opening around the player's row; the medals are seen
  by scrolling up. Scrolling, sizes per row and the band under the top
  bar stay as they are unless a row needs to grow for the medal.

## 6. Capture tool

- Add captures: level_hard and level_very_hard (title colour and bar),
  level_boosters_locked (an early level with locked boosters),
  level_boosters_empty (a booster at 0 showing the green plus badge),
  leaderboard_top (the leaderboard scrolled to the top, medals in
  view). shop, leaderboard and level stay.

## Configuration

Output sizes in the kit config; button, badge, title, tag, card,
medal and row sizes, colours, text sizes and the demo prices in
UiConfig; all with defaults and Apply Defaults. No magic numbers.

## Tests

- Edit Mode: the kit import with the new files; UiConfig defaults and
  Validate (one price per pack); layout tests for the Shop grid, the
  tags, the medal rows and the booster badges; the title colour per
  tier; the fps readout hidden by default; the new capture names.
- Play Mode: the menu, level and events smoke tests still pass.

## Exit check (owner)

1. Zero compile errors and warnings; Run Tests And Save Results green;
   CI green on the PR.
2. Import UI Kit, Apply UI Config Defaults and the scene setup commands
   run clean; a second run changes nothing.
3. Capture All Dialogs: the level screen, Shop and Leaderboard read as
   the same game as the map and the dialogs.

## Report format

Plain text, also written to Claude outputs/report.md: files created
and modified, the import additions, each screen's changes, new config
fields with defaults, test counts, owner steps in order with exact
menu paths, deviations with reasons.

## Resolved during implementation

- Kit: the 13 new images are imported unsliced into the kit atlas;
  UiKitSet gives the pack art by index, the medal by rank, the pause
  and effects icons and the two count badges.
- Level title: the display font; Hard and Very Hard use the map tier
  label colours (hardLabelColor FFB03A, veryHardLabelColor FF6B6B).
- Fps readout: a Dev panel "Fps: Off/On" option (off at start) for
  campaign and level-list runs; Loop Blast > Dev > Show Perf Tools for
  direct Editor runs; never in a release build or a capture.
- Booster bar: the tab bar image, white on every tier. The old tier
  tint fields (normalTint, hardTint, veryHardTint, tierTintStrength)
  had no reader and were removed. Round kit buttons with no squash and
  no tint; the count on badge_blue, badge_green with the plus when
  empty, the game's lock sprite above "Lv N" when locked.
- Shop: a kit panel with six cards in two columns (ShopLayout, separate
  column and row gaps), pack art, amount, an orange demo price button
  (UiConfig coinPackPrices, one per pack, checked by
  ValidateCoinPacks) and Popular and Best tags on the navy pill in gold
  text. The note reads "Prices are for demo only. Purchases are free."
- "Not enough coins": rows share CoinPackParts with the Shop; their
  places come from ShopLayout.CoinCardStack so tags clear the row
  above; CoinPackCardPresenter.MaxOffers is 2.
- Leaderboard: the ribbon header with the Demo label, cream rows,
  medals for ranks 1 to 3 at 0.9 of the row pitch with the rank number
  on the medal face; names in the body font.
- Settings and Pause use icon_effects.
- Captures added: level_hard, level_very_hard, level_boosters_locked,
  level_boosters_empty, leaderboard_top.
- The Play Mode test assembly references Unity.TextMeshPro.
- Edit Mode 4074 and Play Mode 14 tests green; CI green.
- The look of these screens is replaced by D77 (Modules 43 to 46); the
  structure, layouts and config stay.
