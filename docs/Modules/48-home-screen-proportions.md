# Module 48 - Home screen proportions

Phase 8 (docs/ROADMAP.md, D83; docs/ART-STYLE.md). Resizes the map
screen so its parts read at the size of a finished mobile puzzle game:
larger top bar text and icons, larger side buttons with one label,
larger and more widely spaced level nodes, a taller Play button and a
taller tab bar that no longer clips at the bottom. Behaviour does not
change.

Read first: docs/ART-STYLE.md; docs/DECISIONS.md D43, D61, D78, D79,
D82, D83; docs/LESSONS.md; the Resolved sections of Modules 43 and 47;
UiConfig, UiLayout, TopBarLayout and TopBarView, MapView and the map
node layout, the side event buttons, the tab bar, the Play button,
SafeArea handling; the toy import and toy_kit_manifest.txt; the capture
tool; the Play Mode smoke tests.

## Responsibility

- Apply the target sizes in section 1 through UiConfig.
- One label per side event button (section 2).
- The settings button without its gloss dot (section 3).
- The tab bar and its selected tab fully on screen (section 4).

## Out of scope

- No top bar background band; the map stays visible behind the bar.
- The settings button keeps its navy round shape and white gear.
- No new screens, no behaviour or reward changes; dialogs keep their
  sizes unless a moved anchor needs a follow-up, which the plan names.

## 1. Target sizes

Pixels on the 1080 x 1920 reference (60 px per unit), sizes scaled by
width. Current values are approximate, measured on the captures.

Top bar:
- Pill height stays about 92 px.
- Pill text from about 46 px to about 60 px.
- Heart and coin icons from about 100 px to about 115 px; the "+"
  buttons grow in step.
- Avatar button about 140 px (now 128 to 134 px).
- Settings button from about 120 px to about 100 px.
- The text keeps its size; a longer value shrinks only through the
  existing fitting, never below its minimum.

Side event buttons (Win Streak, Pixel Pass, Daily and the like):
- The disc from about 150 px to about 200 px.
- One label chip under it, about 170 x 57 px, text about 40 px.

Map:
- Level nodes from about 210 px to about 225 px across.
- Node to node spacing along the path from about 220 px to about 415 px,
  so three to four nodes show at once.
- The current node's glow and the Hard and Very hard tags scale with
  the node.

Play button:
- From about 490 x 150 px to about 470 x 195 px; its text grows in step
  (about 100 px tall letters).

Tab bar:
- From about 110 px to about 230 px tall, the bottom safe area included.
- Tab icons from about 110 px to about 140 px.
- The selected tab's plate rises a little above the bar.

All values become UiConfig fields (or existing fields changed) with
defaults and Apply Defaults. The plan lists every field it changes with
its old and new value.

## 2. Side button labels

Each side button carries one label:
- Win Streak: the streak count.
- Pixel Pass: the time left. The star count is shown on its page, not
  on the button.
- Daily: "Daily".
- Others: their one existing label.
The alert badge (the red "!") stays at the top right of the disc.

## 3. Settings button

The round navy toy button loses its top-left gloss dot, which reads as
part of the gear. Tools/ToyKit/toy_kit.py draws the part without it
(done on the planning side before this module starts); the import picks
it up. Every other user of the same part loses the dot too.

## 4. Fit

- Nothing on the map screen leaves the screen or overlaps at the D61
  aspects, with the top and bottom safe areas applied:
  - the top bar items;
  - the side buttons and their labels;
  - the Play button;
  - the tab bar with the selected tab's plate, lip and shadow, at
    least 24 px above the bottom edge of the safe area.
- The Play button keeps its Module 43 clearance to the tab icons.
- Validate checks these, and a layout test runs them on every D61
  aspect.

## Tests

- Edit Mode: TopBarLayout, the side button layout with one label, the
  map node spacing and size, the Play button, the tab bar fit on the
  D61 aspects with safe areas, UiConfig defaults and Validate; any
  existing layout test whose numbers change is updated, not removed.
- Play Mode: the map smoke tests still pass; the current node is in
  view after opening the map.

## Exit check (owner)

1. Zero compile errors and warnings; Run Tests And Save Results green;
   CI green on the PR.
2. Import UI Kit and Apply UI Config Defaults run clean.
3. Capture All Dialogs: the map at the new sizes, nothing clipped at the
   bottom; the dialogs over the map still in place.
4. A WebGL development build looks right in a desktop browser.

## Report format

Plain text, also written to Claude outputs/report.md: files changed,
every UiConfig field changed with old and new values, the side label
change, the tab bar fit, test counts, owner steps in order with exact
menu paths, deviations with reasons.
