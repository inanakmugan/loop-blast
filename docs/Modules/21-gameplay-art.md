# Module 21 - Gameplay art

Phase 7 of docs/ROADMAP.md, its first module. Replaces the coloured
squares of the code-built view with the sprites in Assets/Art/Source
(D18, D26, D49). Gameplay rules, events and the simulation do not
change.

Read first: docs/DECISIONS.md D18, D26, D31, D37, D44, D49; the
Resolved sections of Modules 04, 09, 13, 14, 17, 18 and 19; the current
SpriteLibrary, Layout, GameBootstrap, the Setup Game Scene command,
BoardRenderer, CubeView, ElementView, DoorView, PipeView, SnakeView,
KeyView, BotView, QueueView, SlotsView, ConveyorView, ConveyorPath,
BoosterBarView, SuperShooterSweep, RefillFlights, GameView.

## Responsibility

- An editor command that turns the source PNGs into clean game sprites
  and one asset that references them.
- Every gameplay view draws those sprites instead of squares.
- Parts drawn in code: Bot screen and Ammo text, "?" labels, numbers on
  elements, link cable, board panel and background, Tube stripe and
  counter.

## Out of scope

Juice and VFX (Module 22); the Level Editor canvas (keeps its
placeholder drawing); menus and HUD art (Phase 8); new animations
beyond what the views already do.

## Source images

All in Assets/Art/Source, generated in ChatGPT and reviewed in chat.
They are inputs only: never edit or move them. "Tinted" means drawn in
white and grey and coloured through SpriteRenderer.color (per vertex);
"fixed" means drawn in its own colours.

- bot_body.png: tinted Bot, top-down, treads left and right, empty
  screen. bot_hidden.png: fixed grey Bot with a static-noise screen.
  bot_super.png: fixed gold Bot with cape and jetpack. All three share
  the same 1254 px canvas and Bot placement; keep the canvas (do not
  trim) so the variants line up.
- cube.png: tinted Cube.
- hard_pixel.png: tinted armoured block, 9-slice.
- wall.png: fixed steel block with an X brace, one per Cell.
- ice.png: fixed light blue slab, 9-slice.
- pipe.png: tinted 3x3 block with a round hole.
- door_bar.png: tinted bar with rounded ends, sliced along its length.
  door_housing.png: tinted housing, slot on its right side.
- snake_body.png: tinted scaly tube, the scale pattern repeats every
  139 px along x. snake_head.png: tinted head facing right, its left
  edge cut straight at body thickness. snake_nest.png: tinted nest
  block, opening on its left.
- key.png, lock.png: fixed.
- tray.png: fixed light grey Tray.
- tube_sleeve.png: fixed Tube sleeve: pocket on top, flat label area
  below.
- conveyor_belt.png: fixed straight belt segment with rails and ridges.
  conveyor_corner.png: fixed corner, belt entering from the left and
  leaving at the bottom.
- booster_add_tray.png, booster_hand.png, booster_shuffle.png,
  booster_super.png: fixed booster icons.

## Import command

`Loop Blast > Art > Build Gameplay Sprites`, safe to run any number of
times (compare before save), writes processed PNGs to
Assets/Art/Sprites and creates or updates one ScriptableObject,
Assets/Art/GameplaySprites.asset, that holds every sprite the game
uses. The image processing lives in a UI-free class working on pixel
arrays so it can be tested in Edit Mode.

- Cleanup: remove stray specks and fringe left by the generator (small
  alpha islands separate from the main shape, very low alpha pixels).
  Report the thresholds as named constants.
- Trim to the alpha bounds, except the three Bots.
- Cube: after trimming, the sprite fills the Cell edge to edge; the gap
  between Cubes comes from CubeFillFraction (below).
- Conveyor belt: crop the straight segment to whole ridge periods
  (measured from the image, not hard-coded), dropping the rounded rail
  ends, so it tiles.
- Conveyor corner: measure the thickness of both arms, scale the corner
  so both arms match the straight segment, and cut it where the turn
  ends so it joins the straight pieces with no step. Measure every
  time; the source may be regenerated.
- Snake body: crop to whole scale periods so it repeats.
- Importer settings per sprite (Sprite mode Single, centre pivot, no
  mipmaps, a max size per sprite, borders for the 9-slice ones).
  Report the sizes and the border values. Never write .meta files by
  hand; set importer settings through the AssetImporter API.
- A Sprite Atlas for everything drawn as a sprite, so the board and the
  Queue batch. The belt and snake body textures stay out of the atlas
  with Repeat wrap mode (see Conveyor and Snake).
- Setup Game Scene assigns GameplaySprites to GameBootstrap; the game
  throws with a clear message if it is missing, like the sprite
  material today.

## Views

Every size, fraction, colour and duration below is a named constant in
Layout (or the config the view already uses), not a call-site number.

### Board

- Background: flat colour, BackgroundColor (#2B2F4A, the current
  value if one exists). Board panel: a rounded rectangle behind the
  Board that fills the Conveyor's inner area, BoardPanelColor slightly
  darker than the background. Code-drawn (a generated sliced texture,
  like the Tube sleeve today).
- Cube: cube sprite, tinted, CubeFillFraction 0.96 of the Cell.
  Surprise Cube: the same sprite tinted SurpriseColor with the "?"
  label as today.
- Hard Pixel: hard_pixel sliced over its rectangle, tinted, number
  centred as today.
- Wall: one wall sprite per Cell at CubeFillFraction.
- Ice: ice sliced over its rectangle, opaque; count text as today; the
  Cubes under it are not drawn (Module 19).
- Pipe: pipe sprite over its 3x3 area, tinted with the current stage
  Colour; the number centred in the hole. Refill flights start from the
  hole.
- Door: door_bar sliced along its length and tinted; DoorBarThickness
  0.7 of a Cell. door_housing tinted, at most one Cell in size
  (DoorHousingFraction), mirrored or rotated so its slot faces the bar
  (housingAtStart, D37); number on the housing (D31). The bar stays
  plain, no stripes (D49). Vertical Doors rotate both parts.
- Snake (D49): the body is one mesh strip along the path from the head
  to the nest, SnakeBodyThickness 0.7 of a Cell, with texture
  coordinates running continuously along the path so the scales flow
  around corners. A corner is a quarter turn inside its Cell, made by
  bending the same texture (no corner image). The head sprite sits on
  Cells[0] facing the next direction, its back part over the body; a
  short soft blend hides the seam where the head's scales meet the
  body's (SnakeHeadBlendCells). The nest sprite is on the last Cell,
  tinted the Snake Colour darkened by SnakeNestDarken (the existing
  constant), rotated so its opening faces the body; the body passes
  under it. Retraction moves the head along the path as today and the
  strip shortens; the scales slide toward the nest.
- Key: key sprite on its Cell and during its flight.

### Conveyor and Trays

- Straight belt sections: the belt texture repeated along each edge
  (Repeat wrap), rails on the outer and inner side as in the image.
  Corners: the processed corner, rotated for each of the four corners.
- The ridges scroll in the direction Bots travel at the view-side lap
  speed, so they speed up in the Finale with the existing tween; the
  corners do not scroll. Report how the scroll is done.
- A tray sprite under every Bot on the Conveyor (TrayOnBeltFraction of
  the belt width); linked members each on their own Tray.
- Gate: a short stack of tray sprites (GateTrayStackCount) at the
  current gate position with the free/total counter as today.

### Bots

- Body: bot_body tinted with the Shooter Colour. Screen: a dark rounded
  rectangle drawn in code over the image's screen area (BotScreenRect,
  in fractions of the 1254 px canvas: x 392-862, y 480-905 from the top,
  corner radius about 60 px), Ammo text on it as today.
- Hidden ("?"): bot_hidden, untinted, "?" text on the screen.
- Super Shooter: bot_super in the launcher and the sweep.
- On the Conveyor the body turns to face the direction of travel
  (treads along the belt); the screen and the Ammo text stay upright.
  BotFacesTravel can turn the rotation off. Queue and Slot Bots face
  up.
- Hand-mode outline: the bot_body silhouette tinted HandOutlineColor
  and slightly larger behind the Bot, instead of the square.
- Link cable: code-drawn as today, adjusted to the new Bot size.
- Locked: lock sprite over the Queue cell instead of the current
  placeholder.
- Tube: tube_sleeve behind the shown Bot, which stays full size over
  the pocket; the next member's Colour stripe and the "xN" counter
  drawn in code in the label area. If the label overlaps the next row
  of the column, report it with a proposal; do not move the Queue rows
  without asking.

### Slots and boosters

- Slot: tray sprite tinted SlotTint (darker than the Conveyor Trays);
  the Slots-full warning tints it SlotWarningColor as today.
- Booster bar: the four icons in their buttons; counts, "+" and "Lv N"
  as today.

## Performance

- The board and the Queue keep batching (one atlas, one material, colour
  per vertex). Report the draw call count in the Frame Debugger for
  dev_ice and for a 20x20 level before and after.
- No per-frame allocations from the new code (Bot rotation, belt
  scroll, Snake strip rebuild only when it changes).

## Tests

- Image processing: speck removal keeps the main shape and removes a
  separate small island; trim bounds; ridge or scale period measured
  from a synthetic striped image; corner arm thickness measurement.
- Snake strip: vertex count and texture coordinates continuous along a
  bent path; length after a retraction step.
- Existing tests stay green.

## Exit check (owner)

1. Zero compile errors and warnings; tests green, count reported.
2. Run `Loop Blast > Art > Build Gameplay Sprites` twice: the second run
   changes nothing. Then `Loop Blast > Setup Game Scene`.
3. Play Level 1, dev_links, dev_keys, dev_doors, dev_pipes,
   dev_pipe_chain, dev_snake, dev_tube, dev_ice and a Hard Pixel and
   Wall level: every element shows its sprite; Cubes sit almost edge to
   edge; the belt scrolls and speeds up in the Finale; Bots face their
   direction with upright numbers; Snakes bend smoothly and shorten
   from the head.
4. Use every booster once: icons, Hand outline, Super Shooter Bot.
5. Frame Debugger draw calls reported; WebGL build checked.

## Report format

Plain text: files created and modified, the processed sprite list with
sizes and borders, cleanup thresholds, how the belt scrolls, how the
Snake strip is built, named constants added, draw call counts, test
count, owner steps in order, deviations with reasons.

## Resolved during implementation

- Plan answers: processed sprites in Assets/Art/Sprites, one
  GameplaySprites asset reached through SpriteLibrary.Art, a Sprite
  Atlas V2 for the sprites and Repeat textures for the strips; Conveyor
  Bots turn smoothly through corners; the Tube label crop (option b);
  a 20x20 measure moves to Module 24.
- Fix found in play: Setup Game Scene loaded GameplaySprites before
  opening the scene, and opening the scene unloaded the unreferenced
  asset, so the compare saw None against a destroyed object and saved
  nothing. Assets now load after the scene opens; SaveScene's result
  and the scene file on disk are checked. Build Gameplay Sprites ends
  with SaveAssets and Refresh; atlas sprites import uncompressed.
- Restyle after the first playtest (D51): lighter background with a
  vertical gradient, darker board panel with an inner shadow; the
  belt and corner sprites replaced by a code-drawn rounded track with
  chevrons moving at the view-side speed (eased, Finale speed-up, stop
  on Won or Lost); Bots and chevrons follow a view-only rounded path
  mapped from the lap (column and row boundaries keep their position,
  so firing alignment holds); the "FINALE" label removed; "Level N" in
  bold; booster bar as a light strip with round code-drawn buttons and
  count badges (names removed).
- Sizes: Queue Bots 2.25, Slot Bots 2.0, Conveyor Bots 2.0 on a wider
  lane (ConveyorWidth 1.89, ConveyorOuterSize 17.6) with Trays at 1.1
  of the lane; the play area raised 0.865 so Queue row 2 peeks 0.4
  above the strip; the camera fits the 18 x 32 reference area inside
  the safe area (CameraFraming); booster buttons 2.1, centred in the
  strip with 0.4 margins.
- Bots face the Board on the Conveyor (front perpendicular to the lane),
  screen and Ammo text upright; Fredoka Bold (Assets/Fonts) as a static
  TMP font asset for every number.
- Colour: in Linear space mesh vertex colours are converted explicitly
  (ViewColor.ForVertex), so the Snake strip matches its Colour; nest
  and Door housing undarkened. Tinted sprites use one shader (tint x
  shade, mixed toward white by a gloss channel) and one material;
  drop shadows under Board elements and Bots.
- Lit height field (D51): Cube, Hard Pixel and Pipe generated from code
  by LitShapes, a C# port of Claude outputs/lit-art/lit_reference.py,
  matching the reference dumps exactly; Wall, Ice, Door, Snake, Bots,
  Tray, Key and Lock keep their ChatGPT images (relighting washed out
  their painted shading). The Wall was tried lit and reverted.
- Slot: its own sprite, not the Tray: a code-drawn, lit metal pad with a
  lilac frame #8E94CF and a light steel floor #C4C9DC
  (slot_clean.py); hazard stripes and weathering were tried and
  dropped as off-style.
- Snake: one strip with continuous scales around corners, neckless head
  turned to the path, tapering into the nest; the lone nest hides the
  head. Door bar enters the slot over the housing with a dark fade.
- Tube: a dark pocket behind the shown Bot with an "xN" pill.
- Linked groups: a rigid connector bar in the Queue, on the Conveyor
  and in the Slots; on the Conveyor followers keep a fixed straight
  distance (view only); TrayGapUnits 150 (D50) so Trays keep a gap.
- Lock open: the Bot keeps its Colour; a white silhouette glow fades
  behind it. Queue back rows are darkened toward the background (0.35),
  not made transparent.
- Gate: Tray stack and Conveyor Trays tinted TrayTint #A8AEC0; counter
  in Fredoka at 6.5.
- Draw calls: no before figure was taken; batching kept by one atlas
  and one tinted material; measured on the device in Module 24.
- Tests: 1507 at the end (estimated by Claude Code, run green by the
  owner at each round).
