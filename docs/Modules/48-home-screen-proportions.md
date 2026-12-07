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

## Resolved during implementation

- Top bar: topBarFontSize 10 (60 px), topBarIconSize 2.0, the plus 1.37,
  avatar 2.333, settings 1.4 (84 px face); the pill height and the bar
  height are kept. Up to four digits fit at full size.
- Side buttons: medallionSize 3.33 (200 px), one chip of 170 x 57 px with
  40 px text. Pixel Pass shows only its time left; StarsText and
  sidePillGap were removed.
- Map, after a first pass at 225 px nodes 415 px apart read crowded with
  the winding path: nodeSize 3.0 (about 190 px drawn), currentNodeScale
  1.1 (about 210 px), mapNodeSpacing 5.0 (300 px), PathSwing 2.6 kept.
  Tier plates have a minimum and a maximum width (a longer label
  shrinks); the widest part keeps 34 px from the side discs.
- The current node rests currentNodeRestGap (0.6) above Play, measured
  from its face or tier plate at the pulse's largest scale; coming
  levels show above it and passed levels fade behind Play, unpickable.
  Four nodes are pickable at 9:16. mapScrollPadding was removed.
- Play: face 8.0 x 2.77 units, font 15.
- Tab bar: 3.83 units on the bottom safe edge with the strip at its
  drawn 2.1 units and a solid below; the solid also fills a home bar.
  Icons 2.55 units, labels font 9 (54 px), the selected plate's lowest
  pixel 29 px above the safe edge.
- Pages: PageArea starts above the selected tab; ShopSize 16 x 22.07.
  The Leaderboard shows 6 rows, the Shop 3 rows of 2 packs.
- The round navy toy button (settings, Dev) was redrawn without its
  gloss dot.
- MapScreenFit checks the top bar, side columns, nodes and tier plates,
  the resting node, Play, the tab bar and the page area on every D61
  aspect with and without safe insets; Validate runs it on 9:16.
- A passed level's faded tier tag can show just under Play; accepted.
- Edit Mode 4548 and Play Mode 21 tests green.
