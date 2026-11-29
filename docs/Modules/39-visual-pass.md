# Module 39 - Visual pass

Phase 8, closing polish before the device pass (docs/ROADMAP.md, D26,
D51, D73). Imports the nine UI icons and puts them on the menus,
polishes the win screen and the map nodes, and fixes the event screen
items left by Module 37. Gameplay rules do not change.

Read first: docs/DECISIONS.md D26, D51, D65, D67, D70, D71, D73;
docs/LESSONS.md; the Resolved sections of Modules 31, 32, 33, 36 and
37; SpriteLibrary and the existing art import commands under
Assets/Editor/Art; TopBarView, TabBarView, MapView, MenuLayout,
DailyRewardsDialogView, EconomyDialogs, ResultDialogs (win screen and
event cards), EventMedallionsView, PixelPassPageView,
WinStreakPageView, EventRewardsDialogView, CoinBurstView, UiConfig and
the Play Mode tests.

## Responsibility

- Import the nine icons.
- Use them on every menu screen in place of the placeholders.
- Tab bar icons, win screen polish, map node states, event screen
  fixes.

## Out of scope

Gameplay art; booster icons (already images); menu music; new
screens; layout changes beyond what this spec names.

## 1. Icon import

- Sources: coin.png, heart.png, chest.png, star.png, streak.png,
  gift.png, tab_shop.png, tab_map.png, tab_leaderboard.png, 1254 px
  RGBA PNGs in a folder outside the repository (the owner's
  Pictures/Loop Blast UI Icons).
- A menu command, Loop Blast > Art > Import UI Icons, asks for the
  source folder (remembered in EditorPrefs), and writes each icon to
  Assets/Art/UI/Icons at 256 px with alpha below a threshold set to 0
  (the sources carry a faint haze). Sprite import settings: Single
  sprite, no mipmaps, bilinear, compression suited to WebGL, the
  project's pixels per unit rule. It compares before it saves and
  reports what changed; a missing source is an error naming the file.
- Threshold, size and import settings come from config, not the call
  site.

## 2. Icons on screen

- coin: top bar, win screen coin card, shop packs and the coin-pack
  card, calendar boxes, tier reward cards, the coin burst.
- heart: top bar, calendar boxes, the loss warning heart line, the
  unlimited hearts reward.
- chest: Win Streak screen checkpoints and the "Chest earned!" note on
  the win screen card.
- star: Pixel Pass medallion, screen header and tier badges, the win
  screen card; it replaces SpriteLibrary.StarIcon in those places.
- streak: Win Streak medallion and win screen card.
- gift: the map Daily button (the red dot stays).
- The icons load through SpriteLibrary or one icon set reference
  built once; nothing is loaded during play.

## 3. Tab bar

- Each tab shows its icon with a small label under it. The current
  tab's icon is larger and raised, as the button is now. Sizes in
  UiConfig.

## 4. Win screen

- The coin amount and the "Completed" line are larger and bolder.
- On the event cards, a check mark never overlaps a count or label.
- The coin and the tier rewards have no card panel. Each sits on a
  soft code-drawn glow (a radial gradient in a warm colour, built
  once), the coin larger than now and its amount under it; tier
  rewards smaller, same treatment.

## 4a. Follow-up after the owner's check

- Tab labels larger.
- Reward amounts under icons larger: calendar boxes, Win Streak chest
  rewards, Pixel Pass rows, the "Pass unlocked" dialog.
- Calendar day 7: its three rewards never overlap.
- Win Streak medallion number as large as the Pixel Pass one.
- The Win Streak map card text follows D71: "A loss, or leaving a
  level, resets the streak to 0."
- A flame icon on the Win Streak screen's "Streak N" line and on the
  loss warning's Win Streak line.

## 5. Map nodes

- Won: green with a check. Current: larger, a yellow ring and a gentle
  pulse. Locked: grey. Hard and Very Hard labels stay. Colours, sizes
  and the pulse in UiConfig.

## 6. Event screens

- Win Streak screen: close the gap left where the round line was.

## Configuration

Icon sizes, the tab icon and label layout, text sizes, node states and
the pulse in UiConfig; import size, alpha threshold and settings in an
Editor config; all with defaults and covered by Apply Defaults. No
magic numbers.

## Tests

- Unity only: the import command on a fixture folder (size, alpha
  cleanup, settings, compare before save, a missing file); layout
  tests for the tab bar, the win screen rows and the map node sizes;
  UiConfig defaults and validation.
- Play Mode: the menu and win screen smoke tests still pass and the
  icons are present on the top bar, the tab bar and the win screen.

## Exit check (owner)

1. Zero compile errors and warnings; Edit Mode and Play Mode tests
   green, counts reported; CI green on the PR.
2. Loop Blast > Art > Import UI Icons writes nine 256 px icons; a
   second run changes nothing.
3. The icons show on the top bar, tab bar, map Daily button,
   medallions, calendar, shop, event screens, win screen and loss
   warning.
4. The win screen reads well: large amount on a glow, no overlapping
   check marks, tier rewards on glows.
5. Map nodes show won, current and locked states clearly.

## Report format

Plain text: files created and modified, the import command and its
settings, where each icon is used, the tab bar, win screen, map node
and Win Streak screen changes, new config fields with defaults, test
counts, owner steps in order with exact menu paths, deviations with
reasons.
