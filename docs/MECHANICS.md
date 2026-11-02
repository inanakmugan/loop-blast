# Loop Blast - Mechanics

Reference: the genre's reference title (not named in this repository),
build 0.36.3 (600), Turkish locale, as played by the project owner up to
Level 129. Secondary evidence: a Levels 1-10 walkthrough video of a
slightly older English build; where the two differ, 0.36.3 wins.

This document records what the reference does. What Loop Blast clones,
changes or drops is decided in DECISIONS; where a section states a Loop
Blast rule it names the decision.

Status legend used throughout this document:
- VERIFIED: observed directly in the reference game (screenshots or video).
- MEASURED: extracted from video frames; starting values, tune in Unity.
- ASSUMED: best reading of the evidence; confirm before relying on it.
- OPEN: not yet observed; must be answered by the owner or by design.

## 1. Terminology

- Board: the pixel-art picture in the middle of the screen, a grid of
  Cells. A Cell is empty or holds one Board Element.
- Board Element: anything that occupies Cells on the Board. Cubes are the
  common case; the others are listed in section 3.1.
- Cube: one Cell with exactly one Color. Destroyed by one hit.
- Color: a palette entry. Colors are exact; two shades of red are two
  different Colors with two different Shooter types.
- Hit Demand: the number of hits of a given Color a Board Element needs
  before it is gone (a Cube: 1 of its Color). See I1 and D21.
- Shooter: the unit the player launches, a Bot (D18). Has one Color
  and an Ammo count.
- Ammo: number of hits a Shooter can still make, shown on the Shooter.
- Queue: the column-based waiting area below the Slots where unlaunched
  Shooters sit. Only the front row is selectable.
- Conveyor: the rectangular loop around the Board. Shooters ride it
  counter-clockwise as seen on screen (bottom edge left to right, up
  the right edge, top edge right to left, down the left edge), one full
  lap, from the Gate back to the Gate.
- Gate: the entry/exit point at the bottom-left corner of the Conveyor.
- Tray: the platform a Shooter rides on. The Tray stack at the Gate shows
  free Trays as "free/total" (5/5 at start). A Shooter takes a Tray when
  launched and returns it when it leaves the Conveyor.
- Slot: one of the five parking squares between the Conveyor and the
  Queue. A Shooter that finishes a lap with Ammo left parks in a Slot.
- Lap: one full circuit: bottom edge -> right edge -> top edge -> left
  edge -> Gate (counter-clockwise on screen).
- Finale: the end-of-level mode, section 8.

## 2. Invariants

These hold for every valid level and the whole engine is built on them.

- I1. For every Color: total Ammo of Shooters of that Color == total Hit
  Demand of that Color on the Board. With Cubes only this is "Ammo ==
  Cube count" (VERIFIED on Level 1: pink 90/90, cyan 90/90). Each Board
  Element type states its own Hit Demand (section 3.1); one function
  computes it for the validator, the editor and the solver (D21).
- I1a. Queue Ammo values are multiples of 10 (10..50 seen). VERIFIED for
  every level observed up to 129. Consequently the total Hit Demand per
  Color is a multiple of 10. Individual elements need not be (Hard Pixels
  of 6 and 11 exist). If a Queue Ammo value that is not a multiple of 10
  is ever seen, I1a is dropped and only I1 remains.
- I2. A Shooter never fires at an element that does not accept its Color
  and never wastes a shot, so every unit of Ammo removes exactly one unit
  of Hit Demand. VERIFIED.
- I3. Consequently "all Ammo spent", "Board cleared" and "level won" are
  the same event. A level cannot end with elements left and no Ammo.
  VERIFIED by the owner up to Level 129. Walls (section 3.1) have no Hit
  Demand and are not counted.
- I4. The simulation is deterministic: given a level and a timestamped
  list of player taps, the outcome is fixed. Animation is presentation
  only. ASSUMED as a design rule for Loop Blast (it is how the reference
  behaves as far as can be observed).

## 3. Board

- Rectangular grid of variable size per level. Level 1 is 16 columns by
  15 rows (MEASURED). Later levels are roughly 20x20, Hard levels up to
  ~24x24; some use irregular silhouettes with empty cells.
- In the reference every level is authored pixel art (snowman, avocado,
  owl, cactus...); boards are pictures, not random distributions.
  VERIFIED. How Loop Blast produces its own pictures is a pipeline
  question, see ARCHITECTURE section 8.
- Empty cells are allowed anywhere; a Cube row can have gaps.
- Color count grows with level: 2 (L1-2), 3 (L3-7), 4-6 (L8+), up to 8
  on Hard levels. VERIFIED.
- Cubes are destroyed one at a time; there is no chain or cascade.
- Cubes do not fall or shift when a neighbour is destroyed. VERIFIED.

### 3.1 Board Elements

Each element is introduced by a "New Feature" card at its unlock level.
For every element: what blocks the ray, which Color it accepts, its Hit
Demand.

- Cube. Blocks every ray. Accepts its own Color. Hit Demand 1.
- Hard Pixel (Level 30, "Hard Pixels unlocked! Needs more shots to
  destroy!"). A Cube with a number N on it; the number is the remaining
  hits and drops by 1 per hit; at 0 it is gone. Accepts only its own
  Color; blocks every other ray like a Cube. VERIFIED. Can span several
  Cells: 1x1, 3x1, 1x3 and 3x3 seen. A multi-cell Hard Pixel takes one
  hit per grid column or row the Shooter passes, so a 3-wide one takes 3
  hits from one pass along that edge. VERIFIED (Level 54: 12/11/10 ->
  5/5/4). Hit Demand N.
- Key and Lock (Level 40, "Release the keys to open the locks!"). A Key
  sits in a Board Cell (inside a pocket of Cubes, or ringed by Cubes); a
  Lock covers a Queue cell and hides the Shooter under it (Color and
  Ammo shown when unlocked). VERIFIED. Keys and Locks are equal in number
  on every level. VERIFIED. When a Key is released it flies to a Lock in
  the front row and opens it; if no Lock is in the front row the Key
  waits and flies when one arrives. VERIFIED. A locked Shooter cannot be
  launched. Key Hit Demand 0. A Key is released on the tick the last
  element between it and some Board edge is removed (any edge; no extra
  Shooter pass, no Ammo spent). VERIFIED (Level 40 and 98 videos).
  Released Keys fly to the free front-row Locks; with two Keys and two
  Locks released together, the left Key took the left Lock. Loop Blast
  rule (D30): each released Key goes to the free front-row Lock nearest
  to it horizontally (ties: left), Keys released on the same tick choose
  left to right; with no free front-row Lock the Key waits in its pocket.
  Measure, flight time, Key exposed at start and flag rules: D35;
  boosters and the stall check: D36.
- Door (Level 55, "Shoot to pull back the door!"). A straight bar of one
  Color along a Board edge (full edge length seen), with a housing at
  one end. It covers the Cells behind it and blocks every other Color's
  ray. A Shooter of its Color passing along it hits it once per column
  or row. The Door has a hit count independent of its length; its drawn
  length shrinks in proportion to the hits left, exposing the Cells
  behind as it retracts toward its housing. When the count reaches 0 the
  housing disappears too. VERIFIED (Level 82: ~20-cell Doors lose about
  2 cells per 10 hits; Level 55: an 11-cell Door needs ~20). The count
  is not shown in the reference. Several Doors can be stacked parallel
  on one edge (Level 82: three, opened from the outside in). Hit Demand
  = its hit count. Loop Blast shows the remaining count on the housing
  (D31). Nothing lies under a Door: the Cells it frees are empty. Shape,
  housing, hit rule and length formula: D37.
- Pixel Pipe (Level 70, "Puts new pixels in place of destroyed ones!").
  A block of one Color with a capacity number. Not shot at, and blocks
  every ray. While its capacity is above 0, every Cube of its Color that
  is destroyed anywhere on the Board is immediately refilled in the same
  Cell from the Pipe, capacity -1 per refill. At 0 the Pipe disappears.
  VERIFIED. Usually on the outside of the picture, but can sit inside it
  (Level 119: capacity 110 in the centre). Some Pipes change Color when
  empty and continue with a new capacity (several times in a row);
  once, a recoloured Pipe refilled Cells whose Cubes of the new Color had
  been destroyed earlier. VERIFIED but not understood (OQ13). Hit Demand
  of a single-color Pipe = its capacity, added to its Color. Loop Blast
  rule (D22): single-color Pipes only in the first version.
  Size 3x3 in every case seen (Levels 70, 99, 119). A refilled Cube
  flies from the Pipe to its Cell. Colour chains seen on Level 99
  (corner Pipes, starting green 70) and Level 119 (centre Pipe, yellow
  110 -> orange -> green). Chain: ordered stages of a Colour and a
  capacity; the number is the total left and only drops, the Colour
  changes when a stage is used up (Level 99 left Pipe: green 10, orange
  20, dark green 10, yellow 20, green 10). Two Pipes can show the same
  Colour. VERIFIED. Details: D38, D47; chains: Module 20.
- Surprise Pixel (Level 85, "Clear its front to reveal its color!"). A
  Cube drawn grey with "?" until it is exposed, then shown in its true
  Color. VERIFIED. Behaves as a Cube in every other way; the Color is in
  the level data and only hidden from the player. Hit Demand 1.
  Revealed when a straight line from it to some edge holds nothing
  (the Key release test). VERIFIED (Level 85: whole layers of "?"
  turn to their Colour as the layer in front is cleared; Level 125).
  Details: D39.
- Snake (Level 100, "Shoot to send the snake back to its nest!"). A
  bent body of one Color with a head at one end and a nest block at the
  other, laid through Board Cells. A ray of its Color that meets any
  body Cell counts as a hit; each hit pulls the Snake one step back
  toward its nest, one Cell per hit, from the head; vacated Cells stay
  empty; the nest disappears at the end. VERIFIED (Level 101: each
  20-Ammo Shooter removed about 20 body Cells). Blocks other Colors'
  rays like a Door; unlike a Door it bends. The nest is the last Cell
  and takes a hit too. VERIFIED (owner). Hit Demand = path length in
  Cells, nest included. Details: D44.
- Ice Block (Level 200, "Break the ice by destroying pixels!"). A
  rectangle over Cubes with a count; the Cubes under it are hidden and
  cannot be hit. Every Cube destroyed anywhere lowers every Ice count
  by 1 (Level 201: two Blocks of 60 dropped together to 20); at 0 the
  Ice breaks and its Cubes are ordinary. VERIFIED. Rules: D42.
- Plank and Hammer (Level 230, Turkish card "Tahtalar ve Cekicler": push
  the hammers to the front row to break the wooden blocks). A wooden
  Plank covers a rectangle of Cubes and shows a count; the Cubes under
  it are hidden and cannot be hit. Hammers sit in Queue cells between
  the Shooters; when a Hammer reaches the front row it flies to the
  Plank and hits it, count -1, and its column moves up. The number of
  Hammers always equals the count; when the last one lands the Plank
  breaks and its Cubes are ordinary. Only one Plank per level was seen.
  VERIFIED by the owner (no screenshot of a level yet). Like Ice, but
  opened by bringing Hammers forward instead of destroying Cubes. Rules:
  D56.
- Wall (Level 120, "Blocks the shooters' view."). Indestructible; no
  Color; blocks every ray; never removed. VERIFIED. Hit Demand 0. It is
  a design tool that restricts the angles from which a region can be
  hit (section 13). Shape not checked; Loop Blast allows any rectangle
  (D39).

## 4. Shooting Rule

- A Shooter on the Conveyor continuously casts a ray perpendicular to the
  edge it is on, into the Board: bottom edge fires up, right edge fires
  left, top edge fires down, left edge fires right. VERIFIED.
- The ray stops at the first occupied Cell it meets in that column/row.
  - If that element accepts the Shooter's Color: one hit, Ammo -1.
  - Otherwise: nothing happens, no Ammo is spent. VERIFIED.
- Exactly one shot opportunity per grid column (on horizontal edges) or
  per grid row (on vertical edges) that the Shooter passes; the ray does
  not continue to the next element in the same crossing. MEASURED: pink
  40 -> 32 while passing 8 columns whose first Cube was pink. A line of
  one Color is therefore peeled one Cube per lap per column.
- The hit is decided at fire time; the projectile is visual. ASSUMED, and
  adopted as the Loop Blast rule (see I4).
- Because rays stop at the first element, the Board is a layered peeling
  problem from four sides: a Color hidden behind other Colors cannot be
  hit until the outer layers are cleared. This is where all level
  difficulty comes from.
- Two Shooters never share a firing line: Shooters on the same edge are
  at different positions, and Shooters on opposite edges hit opposite
  ends of the same line.

## 5. Queue

- Layout: 2 to 5 columns seen (L1: 2, L2-L7: 3, L9+: 4, 5 from about
  Level 28). VERIFIED. The maximum is OPEN. Rows extend downward
  off-screen.
- Only the front (top) row is selectable; every column's front Shooter is
  selectable at once. Rows behind are dimmed but their Color and Ammo
  are readable. VERIFIED.
- When a front Shooter is launched, the column shifts up by one. An empty
  column leaves a dark round placeholder. VERIFIED.
- Ammo values in the Queue are multiples of 10: 10..50. VERIFIED.
  Values in Slots are whatever is left after a lap (1, 2, 11, 37...).
- Queue composition per Color follows I1.

### 5.1 Surprise Shooter ("?")

- Unlocked at Level 8 ("Surprise Shooter unlocked - a shooter with hidden
  properties"). VERIFIED.
- Shown as a purple "?" unit: Color and Ammo hidden.
- Revealed when it reaches the front row of its column. VERIFIED.
- Behaves as a normal Shooter once revealed.

### 5.2 Linked Shooters

- Unlocked at Level 14 ("Linked Shooter unlocked - they move together").
  VERIFIED.
- Two or more Shooters joined by a cable. Groups of 2, 3 and 5 seen (5:
  a full front row on a 5-column Queue, Level 99). No upper limit is
  known. Members can have different Colors and can be Surprise
  Shooters. VERIFIED.
- Members need not be neighbours: cables span several rows and columns
  (Level 54, 69). Horizontal, vertical and diagonal links all occur.
  VERIFIED.
- Launch rule (VERIFIED by the owner):
  - Horizontal: launchable when every member is in the front row.
  - Vertical pair: launchable when the front member is in the front row
    and the other is directly behind it in the same column.
  - Diagonal, or any member further back in another column: not
    launchable. The front member blocks its column until the other
    columns advance enough to bring all members into a launchable
    shape. This is a strong source of difficulty (Level 54: three of
    four front Shooters blocked by diagonal links).
  - Vertical groups of 3 or more, and mixed shapes: OPEN.
  - Loop Blast implements one rule that covers every verified case
    (D20): a group is launchable when each member is in the front row or
    directly behind another member of the same group in its column.
- Launching takes one Tray per member; the members ride on consecutive
  Trays, touching, as one rigid unit: the gap between them never opens
  or closes, at normal speed or in the Finale. VERIFIED by the owner.
  Loop Blast keeps a fixed lap-unit gap (one Tray length) from entry to
  park; members that finish the lap before the others keep moving
  (shown on a short exit stub toward the Slots) instead of waiting at
  the Gate. Order of a vertical pair on the Conveyor is OPEN; Loop Blast
  boards the front member first.
- Members keep their own Color and Ammo and fire independently.
- On exit the group parks as a group and occupies one Slot per member. A
  member at 0 Ammo stays with its group until all members are spent. Not
  enough free Slots for the whole group is a loss. VERIFIED.
- Tapping any member of a parked group relaunches the whole group, even
  when the group is split between the temporary Slot row and the normal
  Slots (section 7). VERIFIED.
- Shuffle never moves linked Shooters (section 9).

### 5.3 Locked Shooters

- See Key and Lock in section 3.1. A Lock occupies a Queue cell; the
  locked Shooter cannot be launched or picked until a Key opens it.

### 5.4 Shooter Tube

- Unlocked at Level 171 ("Shooter Tube unlocked! Rescue every shooter
  inside!"). A Queue cell holding several Shooters: only the front one
  is shown, with the number still inside below it (shown one not
  counted). When it leaves, the next comes out in the same cell (20 / 8
  became 10 / 7). Other Shooters can stand before and behind a Tube in
  its column; the last Shooter out is an ordinary one and the Tube
  disappears. VERIFIED. Rules and assumptions: D41.

## 6. Conveyor and Trays

- The Conveyor is a loop; Shooters enter at the Gate, travel
  counter-clockwise (bottom, right, top, left), and return to the Gate
  after exactly one lap.
- Tray stack shows free Trays, "free/total". Default total is 5. Launching
  a Shooter takes one Tray (counter -1); leaving the Conveyor returns it
  (counter +1). Shooters parked in Slots hold no Tray. VERIFIED.
- With 0 free Trays, taps on the Queue and Slots do nothing; the player
  waits. Running out of Trays is never a loss. VERIFIED.
- Lap time at normal speed: ~5.5 s, constant speed, no slowdown in
  corners. MEASURED.
- No minimum spacing or launch cooldown. VERIFIED.
- A Shooter that lands in a Slot can be relaunched at once; there is no
  lock while it lands. VERIFIED by the owner (the ~1.2 s once measured
  from video was the landing animation). Loop Blast park delay is 0
  (D28).
- Add Tray can be used several times in one level (7/7 seen); the cap is
  OPEN. Slots do not change, so more Trays means more Shooters returning
  to the same five Slots. VERIFIED by the owner.

## 7. Slots and the Lose Condition

- Five Slots, left to right. A Shooter that finishes its lap with Ammo > 0
  parks in the leftmost free Slot. VERIFIED.
- A Shooter vanishes on the Conveyor the moment its Ammo reaches 0, and
  its Tray returns at once; it never rides to the Gate. A linked group
  vanishes when its last member with Ammo reaches 0; until then a 0-Ammo
  member rides and parks with its group. VERIFIED by the owner (the
  older video build looked like a vanish at the Gate).
- When a Slot empties, Shooters to its right shift left. VERIFIED.
- Tapping a parked Shooter relaunches it (takes a Tray). VERIFIED.
- Slots full: while every Slot is taken and Shooters are on the Conveyor
  the Slot frames flash red. Every time. VERIFIED. The tutorial bubble
  "Slots are full! Pick a shooter to send back, or lose!" is shown only
  the first time (Level 4). VERIFIED.
- LOSS "Out of space": a Shooter (or linked group) finishes its lap with
  Ammo > 0 and there are not enough free Slots. VERIFIED.
- LOSS "Locked": no move is possible at all (every front-row Shooter is
  locked or in an unlaunchable link, Conveyor and Slots empty). The
  reference shows "Locked! Open the locks to continue!" with the same
  continue offer. VERIFIED (Level 112), although the owner held Hand
  boosters that could have resolved it; the reference does not take
  boosters into account. See 7.1.
- Continue offer, shared by both losses; title and body follow the loss
  reason; a fixed illustration, not the real board; "Tap to see the
  game" hides the dialog to look at the board. VERIFIED.
  - Price: the very first continue in the game is free (Level 4). After
    that 900 coins for the first continue of an attempt and 1900 for the
    second in the same attempt; the third is OPEN; a new attempt starts
    at 900 again. VERIFIED.
  - Effect after "Out of space" (OQ4, VERIFIED, Level 69): a temporary
    Slot row opens above the normal Slots and the excess parked Shooters
    move up into it, leaving 4 of the 5 normal Slots filled and 1 free.
    Shooters in the temporary row can be tapped and launched, but they
    return to the normal Slots; nothing is ever parked in the temporary
    row again. A linked group may be split between the two rows.
  - Effect after "Locked": not observed (OPEN).
  - The 900 button stays enabled with fewer coins; what happens on tap
    is OPEN.
  - Below the dialog, a swipeable strip of paid offers (Defeat Offer
    2,700 coins + 1 of each booster; Pixel Pass) and, when events are
    active, the streak the player is about to lose ("You will lose your
    streak in the Arena", "You will lose your checkpoint progress").
- Declining shows "Level N - Defeated, -1 heart, Retry". With unlimited
  hearts active the broken heart is replaced by the infinity heart and
  no heart is lost. VERIFIED.
- Give up: restart or leave from the pause menu shows "Give up - you will
  lose 1 heart" plus one extra warning per active streak event. VERIFIED.

### 7.1 Stall state (soft-lock)

- Besides the plain "Locked" case, the reference can reach a state that
  is neither won nor lost and cannot progress: every Tray is held by a
  Shooter on the Conveyor, none of those Shooters can see an element of
  its Color, and the Slots are full enough that each landing Shooter must
  be relaunched at once. The player can keep tapping forever; the
  reference shows nothing. VERIFIED by the owner on a Hard level.
- Loop Blast detects every dead state exactly (reachability over Trays,
  Slots, Queue advancement, link and lock rules) and ends the level
  through the "Locked" loss flow; boosters are not taken into account,
  as in the reference (D15, D23).

## 8. Finale Mode

- Reference trigger: the number of remaining Shooters (Queue + Slots +
  Conveyor) becomes <= the Tray count. VERIFIED by the owner; video
  evidence is consistent.
- Loop Blast trigger (D19): remaining Shooters <= Slot count. With the
  default 5/5 this is identical; Add Tray no longer moves the Finale
  earlier. The validator requires Slot count <= Tray count, so everything
  left can still ride at once and the Finale cannot lock.
- Effect: Conveyor speed doubles (lap ~5.5 s -> ~2.7 s). MEASURED.
- Shooters on the Conveyor no longer park: the exit is closed and they
  keep lapping until their Ammo hits 0, then vanish. MEASURED.
- Shooters already parked in Slots do not auto-launch; the player taps
  them. VERIFIED.
- Speed transition is instant; the view may tween (default 0.25 s).
  VERIFIED.
- Because of I3, Finale always ends in a win.

## 9. Boosters

Each Booster is unlocked at a fixed level and introduced by a dialog
(big icon, name, one line, "Claim!") that grants one for free, followed
by a forced tutorial step "Tap the booster!" with the hand on its
button. The Booster bar appears at Level 7; locked entries show "Lv N".
A count badge shows the inventory; at 0 a green "+" offers a purchase.
Inventory persists across levels. VERIFIED.

Unlock levels in 0.36.3 (the video build differs: 6 / 8 / 14 / 18):
- Level 7: Add Tray - "Add an extra tray to the conveyor!" Tray total +1
  for the current level only. VERIFIED. Repeatable (section 6).
- Level 12: Hand - "Pick any shooter or item in the queue." Removes the
  front-row restriction for one pick. While active the layout changes:
  the Queue area grows and shows the rows at full colour (about five
  rows fit; Shooters below are partly visible and also pickable), a
  "HAND" banner with a close button is shown, and every pickable
  Shooter pulses with an outline; Locks do not pulse and cannot be
  picked. Picking a member of a linked group launches the whole group
  whatever its shape (Level 149: a diagonal link with two "?" members);
  hidden "?" Shooters reveal on pick. VERIFIED. Loop Blast rules: D29.
- Level 15: Shuffle - "Shuffle the shooters in the queue!" Permutes all
  unlinked Shooters across the whole Queue; linked groups keep their
  cells. VERIFIED. Loop Blast rule (D17): hidden "?" Shooters take part
  and stay hidden. Locked Shooters stay in their cells. VERIFIED.
- Level 18: Super Shooter - "Pick a color and destroy it with super
  powers!" Camera pulls back, Board slides, booster bar hides, a caped
  Shooter appears in a launcher at the bottom centre of the Conveyor; the
  player taps a Cube of the Color; the Shooter sweeps the Board and every
  Cube of that Color flies off; Shooters of that Color leave the Queue
  with a sparkle. VERIFIED. Correction (owner, Door level): only Cubes
  are removed, Doors stay; the removed amount is taken from the
  Color's Shooters, front of the Queue first (front ones 0, one left
  with 5, those behind kept 20-30); Conveyor and Slot Shooters vanish;
  0-Ammo Queue Shooters, linked ones too, keep their cells showing "0"
  and vanish when they reach the front. VERIFIED. Rule: D40 (replaces
  D16's Shooter removal and D32).
- Design note (input): tapping a Cube to pick a Color works because the
  reference uses large contiguous regions; on finely interleaved boards
  Loop Blast may add a palette strip (decided in the boosters phase).

## 10. Level Flow and Meta (reference)

What the reference has; the Loop Blast scope is D24.

In level:
- HUD: pause, "Level N", coins with "+" (opens the shop).
- Difficulty tiers: normal (blue), Hard (purple, first Level 24), Very
  Hard (red, first Level 29). The tier recolours the whole level UI:
  pause button, level label, booster bar, every dialog, the loss dialogs
  (with a skull pattern). Rewards do not change (40 coins). VERIFIED.
- Tutorials are of two kinds: forced steps (dim overlay with a cut-out
  around the target, pointing hand, mascot speech bubble, only the
  target is tappable) and info cards (dim overlay, tap anywhere to
  continue). VERIFIED. Level 1: pick a Shooter; ammo left, use it from
  the Slot. Level 2: five Shooters at once (Tray counter highlighted).
  Level 4: Slots full bubble. Boosters: claim then "Tap the booster!".
- New element or Queue feature: "New Feature" card with a big render,
  name, "unlocked!", one line, "Continue". VERIFIED.
- Level-start offer: a booster bundle (e.g. Hand x3 for 1900 coins) can
  pop up when a level opens; the level waits behind it. VERIFIED.
- Win: "Level N Completed! Rewards: 40 coins. Continue." From about Level
  10 a second button doubles the reward for an ad. VERIFIED.
- Pause menu (Settings): sound slider, vibration toggle, privacy,
  contact, Restart, Return to main menu, version and user id. VERIFIED.

Economy:
- Starting coins 500; 40 per win. Hearts: 5 max, one every 30 minutes;
  refill dialog: +1 for an ad or full refill for 900 coins; below max a
  red "+" and a countdown show next to the heart. Unlimited hearts for a
  period come from rewards (15 min, 30 min, 1 h, 3 h seen). VERIFIED.
- Leaderboard score: +1 per level won. VERIFIED (~17 after ~18 levels).

Main screen:
- Vertical path of hexagon level nodes, "Play" button, bottom tabs Shop /
  Play / Leaderboard, profile avatar, hearts, coins, settings.
- Side medallions preview upcoming features with their unlock level and,
  once active, show a timer or a counter. VERIFIED.
- Rewards from events and side screens are handed out on the main screen
  in a dim overlay: "Congratulations! Rewards ... Tap to collect".
  VERIFIED.

Profile and social:
- Avatar grid (costumed mascots and game items), username with a
  confirmation step; the username prompt reappears when an event needs
  it. VERIFIED.
- Leaderboard: intro card, Monthly / Master tabs, World / Turkey filter,
  podium of 3, own row pinned at the bottom, monthly reset timer.

Shop and offers:
- Coin packs 1,000 / 5,000 / 10,000 / 25,000 / 50,000 / 100,000 (99,99 ..
  4999,99 TRY). Later the shop adds a "Popular" no-ads banner at the top
  and no-ads bundles at the bottom (no-ads + coins + boosters + unlimited
  hearts). The shop content grows with progress. VERIFIED.
- No-ads (399,99 TRY): removes interstitials (shown after every level
  otherwise), allows offline play, keeps rewarded ads; also a map
  medallion. VERIFIED.
- Defeat Offer after a loss (2,700 coins + 1 of each booster, 299,99
  TRY). VERIFIED.

Daily rewards (map "Bonus" medallion, shown while unclaimed): intro card,
7-day calendar with hidden rewards, a cumulative-days track with
milestones at 8 / 15 / 23. VERIFIED.

Events (each opens with an intro card and has a map medallion with a
timer):
- Pixel Arena (Level 31): ~5-player group, short timer, shields per win,
  streak multiplier x1 / x2 / x3 / x5 / x10, prizes for the top 5.
- Pixel Pass (Level 36): season pass; keys per win fill tiers; a free
  track and a paid track (499,99 TRY) with avatar, frame, coins,
  boosters, unlimited hearts.
- Cosmic Journey (Level 41): win streak with checkpoints; a loss resets
  progress to the last checkpoint; chests at checkpoints.
- Fairy Forest: side puzzle; each win grants Fairy Shots; a shot breaks a
  tile of a 5x5 grid revealing gems, flowers (clear a row and a column)
  or nothing; all gems complete a stage; stage and grand rewards.
- Pixel Race: 5 racers (simulated), be first to win 3 levels (stage II:
  5); a loss drops you out; grants 15 minutes of unlimited hearts once
  per day on joining.
- Fire Mission: 100 players, win 7 levels without a loss; survivors
  share 10,000 coins; player count shrinks as others fail.
- Temple Mission: 5 stages of tasks tied to other events (collect a
  shield, win a race stage, finish a Fairy stage, destroy 1000 pixels);
  each stage fills a chest.
- Medal Rush: 1-hour race of 5; medals per win; first-try wins raise a
  x1 / x25 / x100 multiplier; a loss resets it.
Every streak-based event adds its own warning to the give-up and continue
dialogs. VERIFIED.

## 11. Measured Reference Values

All from the 576x1280 @ 30 fps walkthrough video unless noted.

- Lap time, normal: 5.5 s. Lap time, Finale: ~2.7 s (x2 speed).
- Bottom edge traversal: ~1.2 s. Side edge traversal: ~1.6 s.
- Landing animation into a Slot: ~1.2 s (visual only; relaunch is
  immediate, D28).
- Level 1 board: 16x15 cells, 180 Cubes (90 pink, 90 cyan), queue 2
  columns: P40 C40 / C40 P40 / P10 C10 (confirmed in 0.36.3).
- Fire cadence: one shot per cell passed (~20 cells/s at normal speed).
- Projectile flight: ~0.1-0.15 s, visual only.

## 12. Level Progression Reference (0.36.3)

Reference only; the Loop Blast unlock schedule is D27.

- L1: 2 colors, 2-column queue, tutorial. L2: 3-column queue.
- L4: Slots-full tutorial; first continue (free).
- L7: Add Tray. L8: Surprise Shooter. L10: ad-doubled reward.
- L12: Hand. L14: Linked Shooter. L15: Shuffle. L18: Super Shooter.
- L19: hidden linked chains. L24: first Hard. L28: 5-column queue.
- L29: first Very Hard.
- L30: Hard Pixel. L31: Pixel Arena. L36: Pixel Pass.
- L40: Key and Lock. L41: Cosmic Journey.
- L54: diagonal links blocking most of the front row.
- L55: Door. L69: continue with the temporary Slot row.
- L70: Pixel Pipe; Fire Mission around this level.
- L82: three stacked Doors. L85: Surprise Pixel.
- L99: 5-member linked group; two Pipes of 70.
- L100: Snake. L112: "Locked" loss.
- L119: Pipe of 110 inside the picture. L120: Wall.
- L125: the hardest level the owner played (Very Hard, Surprise Pixel
  clusters, white majority).
- L140: Egg Box (corner box of four coloured eggs, two hits each; a
  front egg does not block the egg behind it, and of two eggs of the
  same Colour in line the back one is hit first). Recorded only; not in
  Loop Blast (D33).
- L230: Plank and Hammer.
- Map previews at 23, 71, 76 not yet matched to a feature.

## 13. Level Design Patterns

Observed ways the reference turns the same rules into difficulty. They
are a toolbox for the level editor and the Pressure metrics to expose,
not a recipe: no pattern is required on any level, and a level that
uses the same trick as the previous one is a worse level for it.

- Remainder trap (Hard levels). A Color's Cubes are split so most sit
  outside and a few deep inside; its front-row Shooter comes back with a
  few Ammo and holds a Slot for most of the level.
- Layer peeling. Colors nested in rings force an order.
- Link blocking. Diagonal or far links freeze a column until other
  columns advance; several at once leave one real choice (Level 54).
- Big groups. A 5-member group fills every Tray and needs every Slot if
  it returns with Ammo (Level 99).
- Lock gating. Keys placed behind Colors whose Shooters sit behind Locks
  make the order of play decide whether the level stays alive; a bad
  order ends in "Locked" (Level 112).
- Refill pressure. A Pipe keeps its Color's Cubes in place, so that
  Color's Shooters return with Ammo and hold Slots far longer than the
  Cube count suggests.
- Stacked Doors. Several Doors on one edge impose a fixed opening order.
- Walls. Restrict the angles a region can be hit from; the editor warns
  if any element cannot be reached from any edge with all Walls in place.
- Information hiding. "?" Shooters, Locks and Surprise Pixels hide what
  the player would plan with.

## 14. Open Questions

Answer these in play; each answer becomes a DECISIONS entry or a
VERIFIED line above.

- OQ4. Closed for "Out of space" (temporary Slot row); open for "Locked".
- OQ8. Partly closed: elements and losses up to Level 129 recorded in
  sections 3.1 and 7. Map previews at 23, 71, 76 unmatched.
- OQ10, OQ11, OQ12. Closed: Key release and pairing (3.1, D30); Door
  hit count and Snake one hit per Cell (3.1, D31).
- OQ13. Closed for the chain order (D47). The refill of previously
  destroyed Cells after a recolour is not understood and not taken.
- OQ14. Queue column maximum; vertical links of 3+; mixed link shapes;
  boarding order of a vertical pair.
- OQ15. Partly closed (Hand, Shuffle: section 9). Super Shooter on
  non-Cube elements still to be seen.
- OQ16. Add Tray cap; third continue price; Add Tray price.
- OQ17. Tutorial step 1: are other front-row Shooters blocked?
- Closed earlier: OQ1 (Add Tray 6/6), OQ2 (D17), OQ3 (D16), OQ5 (Hard
  tier), OQ6 (no spacing), OQ7 (instant), OQ9 (Finale trigger, D19).
