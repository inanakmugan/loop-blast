# Module 40 - UI kit and map screen

Phase 8 (docs/ROADMAP.md, D26, D51, D73, D74). Imports the image UI
kit and the display font, and rebuilds the map screen with them as the
pilot for the other screens. Gameplay rules and menu behaviour do not
change.

Read first: docs/DECISIONS.md D26, D51, D61, D65, D70, D71, D73, D74;
docs/LESSONS.md; the Resolved sections of Modules 31, 32, 36, 37 and
39; the Module 39 icon import (ImportUiIcons, UiIconRecipe,
UiIconImportConfig, UiIconSet, the UiIcons atlas); SpriteLibrary;
MapView, MapPath, MenuLayout, TopBarView, TabBarView, TabBarLayout,
EventMedallionsView, MapNodeStyle, UiConfig, UiLayout; the menu Play
Mode tests; CreditsText.

## Responsibility

- Import the UI kit images and set their slicing.
- Add the display font.
- Rebuild the map tab with the kit: background, nodes, path, Play
  button, top bar, side buttons, tab bar.

## Out of scope

Every other screen (Shop, Leaderboard, dialogs, win and lose screens,
level screen): they keep their current look until later modules. No
behaviour, layout rule or flow changes beyond what this spec names.

## 1. UI kit import

- Sources in the owner's Pictures/Loop Blast UI Kit, RGBA PNGs unless
  noted: menu_bg.png (1024 x 1536, opaque), node_current.png,
  node_won.png, node_locked.png, path.png, button_play.png,
  topbar_pill.png, button_round.png, medallion_frame.png,
  badge_alert.png, tabbar_bg.png, tab_selected.png, icon_gear.png,
  icon_plus.png, icon_check.png, node_hard.png, node_veryhard.png.
- Extend the Module 39 import, or add a sibling command (Loop Blast >
  Art > Import UI Kit), with the same rules: remembered source folder,
  every file checked before anything is written, alpha haze cleared,
  crop to the shape, resample to a size from config, write only changed
  bytes, compare importer settings before setting them, a second run
  changes nothing.
- Per-sprite settings in an Editor config: output size and the slice
  borders (Sprite.border) for the stretchable parts (button_play,
  topbar_pill, path, tabbar_bg, tab_selected); full rect mesh for the
  sliced ones. The background keeps its aspect and is not cropped.
- The kit sprites go into the UI atlas, or a second atlas if the first
  would grow past its maximum size; the background stays out of any
  atlas.
- The sprites reach the views through one asset reference (as
  UiIconSet does), assigned by Setup Menu Scene; nothing is loaded
  during play.

## 2. Display font

- Assets/Fonts/LilitaOne-Regular.ttf and its licence text
  (LilitaOne-OFL.txt) are in the repository. Create the TMP font asset
  through a menu command (SDF, the characters the game uses), and a
  material with a dark outline and a soft shadow; values in config.
- Use it on the map screen for numbers, titles, button labels and tab
  labels. Fredoka stays for small body text.
- Add the font to the credits text with its licence.

## 3. Map screen

- Background: menu_bg fills the screen behind the map and the bands,
  fixed while the map scrolls, cropped to fill any aspect without
  stretching.
- Nodes: node_current, node_won and node_locked replace the drawn pads,
  larger than now. The level number in the display font, white with
  the dark outline; won nodes show icon_check instead of the number.
  The current node keeps a gentle pulse; the code-drawn ring is
  removed. Hard and Very Hard labels in the display font under the
  node, on a small topbar_pill.
- Path: path.png segments join consecutive nodes, rotated and
  stretched, replacing the dots.
- Play button: button_play sliced, larger, the label in the display
  font with the outline.
- Top bar: the heart with its count and timer, and the coin with its
  amount, each sit in a topbar_pill with the icon overlapping the left
  end; the "+" is button_round with icon_plus; Settings is button_round
  with icon_gear. The bar is aligned on one centre line with even
  spacing; no band behind it, the background shows through.
- Side buttons: the Win Streak and Pixel Pass medallions and the Daily
  button use medallion_frame with their icon inside; numbers and the
  time left sit on a small topbar_pill under the frame; the red dot
  becomes badge_alert with a white "!". The Dev button keeps its place
  and only gets button_round.
- Tab bar: tabbar_bg across the bottom; the selected tab is
  tab_selected raised above the bar with its icon and label; the other
  tabs show their icon only, larger, without a button face.
- Sizes, spacing, outline and pulse values in UiConfig; the D61 layout
  rules (safe area, tall screens) still hold.

## Configuration

Kit import sizes and slice borders in an Editor config; font asset and
material values in config; map layout values in UiConfig; all with
defaults and Apply Defaults commands. No magic numbers.

## Tests

- Unity only: the kit import on a fixture folder (slicing borders,
  sizes, compare before save, a missing file); the font asset command
  compares before it saves; layout tests for the top bar line, the
  node sizes and path segments, the tab bar and the side buttons;
  UiConfig defaults and validation.
- Play Mode: the menu smoke tests still pass; the map uses the kit
  sprites for the nodes, Play button, top bar and tab bar.

## Exit check (owner)

1. Zero compile errors and warnings; Edit Mode and Play Mode tests
   green; CI green on the PR.
2. Import UI Kit and the font command run clean; a second run changes
   nothing.
3. The map screen reads as a finished casual game screen: background,
   nodes, path, Play button, top bar on one line, side buttons with
   badges, tab bar with the raised selected tab, all text in the
   display font with outlines.

## Report format

Plain text: files created and modified, the import and font commands
and their settings, the slice borders, how the kit reaches the views,
the map screen changes, new config fields with defaults, test counts,
owner steps in order with exact menu paths, deviations with reasons.

## 3a. Changes after the owner's first check

- The Play button is removed with its area; the map viewport takes the
  space down to the tab bar. Tapping the current node starts the level
  as the button did. The current node carries a PLAY pill under it in
  the display font, more prominent than the tier label.
- Hard and Very Hard nodes use node_hard (red) and node_veryhard
  (magenta) in every state: locked, current and won. A won Hard or Very
  Hard node keeps its tier colour and shows the check. The current Hard or Very Hard node keeps
  its tier colour, the pulse and the PLAY pill.

## 3b. Second check: depth and flow

- Background: menu_bg.png is now a soft blurred turquoise with light
  blobs, no square grid, so the square nodes stand out. A new kit file,
  button_green.png, is the green version of button_play.
- Edges: a soft fade from the background colour to clear under the top
  bar and above the tab bar, so the map fades out at both edges instead
  of being cut.
- Path: thicker, following a smooth curve between nodes instead of
  straight segments. The part between won nodes, up to the current
  node, is tinted gold; the part ahead stays cream.
- Nodes: a soft dark shadow under every node; node spacing reduced so
  four to five nodes show on a 9:16 screen.
- PLAY pill: button_green sliced, white text with the outline, a gentle
  bounce.
- Side buttons: slightly larger, the left and right columns aligned on
  the same top line and spacing.
- All values in UiConfig.

## 3c. Side buttons without the ring

- medallion_frame is replaced by medallion_disc.png, a navy disc with
  the same thin light rim as topbar_pill. The event icon is larger and
  overflows the disc's top edge; the count and time pills stay under
  the disc. The same for Win Streak, Pixel Pass and Daily (the badge
  stays at the top right). The Dev button is unchanged.

## Resolved during implementation

- Kit: Loop Blast > Art > Import UI Kit (UiKitRecipe, threshold 16,
  128 px per unit, FullRect, slice borders per file in
  UiKitImportConfig) shares UiSpriteImport with Import UI Icons. A
  second atlas, UiKit, holds the kit; the background stays out of any
  atlas. UiKitSet reaches the views through AppRoot and SpriteLibrary;
  the Game scene passes none. path.png is cut to its plain middle
  (isBorderCut) so no round ends show at the joints.
- Kit images: node_hard and node_veryhard were made by shifting the
  hue of node_current, so all five nodes share one shape; menu_bg is
  the mosaic heavily blurred with soft light blobs (the mosaic is kept
  outside the repository); button_green is button_play recoloured;
  medallion_disc is the topbar_pill cap mirrored. medallion_frame was
  dropped.
- Font: Loop Blast > Art > Build Display Font (StaticFontBuilder, also
  used for Fredoka) builds LilitaOne SDF and a display material asset
  with outline and shadow (keywords compiled as shader features, so
  the material must be an asset). The swap clears the temporary font's
  texture and material references before destroying it, so a rebuild
  keeps the GUID and never destroys the saved sub-assets.
- Map: the Play button and its band were removed; the current node
  (or its bouncing green PLAY pill) starts the level. Nodes 3.2 with
  shadows, spacing 5.2 so five fit on 9:16; Hard red and Very Hard
  magenta in every state with the check once won. The path follows
  the nodes' sine curve in 12 pieces per gap, gold up to the current
  node. Edge fades under the top bar and above the tab bar. Top bar
  pills on one line; side columns share one top line and spacing, the
  icon at 0.95 of the disc with a small lift. Tier labels use FFB03A and
  FF6B6B on navy pills.
- The other screens keep their look until Modules 41 and 42.
- Neither Lilita One nor Fredoka has the infinity sign; TMP's fallback
  draws it as before.
- Edit Mode 3870 and Play Mode 13 tests green; CI green.
