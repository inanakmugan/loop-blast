# Loop Blast - Mechanics

Reference: the genre's reference title (not named in this repository),
build 0.36.3 (600), Turkish locale, as played by the project owner.
Secondary evidence: a Levels 1-10 walkthrough video of a slightly older
English build; where the two differ, 0.36.3 wins.

Status legend used throughout this document:
- VERIFIED: observed directly in the reference game (screenshots or video).
- MEASURED: extracted from video frames; starting values, tune in Unity.
- ASSUMED: best reading of the evidence; confirm before relying on it.
- OPEN: not yet observed; must be answered by the owner or by design.

## 1. Terminology

- Board: the pixel-art picture in the middle of the screen, a grid of Cubes.
- Cube: one grid cell with exactly one Color. Destroyed by one hit.
- Color: a palette entry. Colors are exact; two shades of red are two
  different Colors with two different Shooter types.
- Shooter: the unit the player launches, a Bot (D18). Has one Color
  and an Ammo count.
- Ammo: number of hits a Shooter can still make, shown above its head.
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
- Finale: the end-of-level mode entered when the Queue is empty.

## 2. Invariants

These hold for every valid level and the whole engine is built on them.

- I1. For every Color: total Ammo of Shooters of that Color == number of
  Cubes of that Color on the Board. VERIFIED on Level 1 (pink 90/90,
  cyan 90/90).
- I1a. Corollary: because Queue Ammo values are 10/20/30/40, the Cube
  count of every Color is a multiple of 10. Pixel art must be drawn to
  this constraint; the validator reports the per-color remainder.
- I2. A Shooter never fires at a Cube of another Color and never wastes a
  shot, so every unit of Ammo destroys exactly one Cube. VERIFIED.
- I3. Consequently "all Ammo spent", "Board empty" and "level won" are the
  same event. A level cannot end with Cubes left and no Ammo. VERIFIED by
  the owner over ~20 levels.
- I4. The simulation is deterministic: given a level and a timestamped
  list of player taps, the outcome is fixed. Animation is presentation
  only. ASSUMED as a design rule for Loop Blast (it is how the reference
  behaves as far as can be observed).

## 3. Board

- Rectangular grid of variable size per level. Level 1 is 16 columns by
  15 rows (MEASURED). Later levels are roughly 20x20; some use irregular
  silhouettes with empty cells (Level 5 remainder, Level 18 side strips).
- In the reference every level is authored pixel art (snowman, avocado,
  paw print, fish, crown...); boards are pictures, not random
  distributions. VERIFIED. How Loop Blast produces its own pictures is a
  pipeline question, see ARCHITECTURE section 8.
- Empty cells are allowed anywhere; a Cube row can have gaps.
- Color count grows with level: 2 (L1-2), 3 (L3-7), 4-6 (L8+). VERIFIED.
- Cubes are destroyed one at a time; there is no chain or cascade.
- Cubes do not fall or shift when a neighbour is destroyed. VERIFIED (holes
  stay where they are, see Level 5 and Level 19 mid-level screenshots).

## 4. Shooting Rule

- A Shooter on the Conveyor continuously casts a ray perpendicular to the
  edge it is on, into the Board: bottom edge fires up, right edge fires
  left, top edge fires down, left edge fires right. VERIFIED.
- The ray stops at the first Cube it meets in that column/row.
  - If that Cube has the Shooter's Color: the Cube is destroyed, Ammo -1.
  - Otherwise: nothing happens, no Ammo is spent. VERIFIED.
- Exactly one shot opportunity per grid column (on horizontal edges) or
  per grid row (on vertical edges) that the Shooter passes; the ray does
  not continue to the next Cube in the same crossing. MEASURED: pink
  40 -> 32 while passing 8 columns whose first Cube was pink, i.e. one
  hit per column even though each column held several pink Cubes. A
  line of one Color is therefore peeled one Cube per lap per column.
- The hit is decided at fire time; the projectile is visual. ASSUMED, and
  adopted as the Loop Blast rule (see I4).
- Because rays stop at the first Cube, the Board is a layered peeling
  problem from four sides: a Color hidden behind other Colors cannot be
  hit until the outer layers are cleared. This is where all level
  difficulty comes from.
- Two Shooters never share a firing line: Shooters on the same edge are
  at different positions, and Shooters on opposite edges hit opposite
  ends of the same line.

## 5. Queue

- Layout: 2, 3 or 4 columns (L1: 2, L2-L7: 3, L9: 4), rows extend
  downward off-screen. VERIFIED.
- Only the front (top) row is selectable; every column's front Shooter is
  selectable at once. Rows behind are dimmed and not tappable. VERIFIED
  (Level 1 tutorial hand points at the second column's front Shooter).
- When a front Shooter is launched, the column shifts up by one.
- Ammo values in the Queue are multiples of 10: 10, 20, 30, 40 in early
  levels, 50 seen on Level 24 (Hard). VERIFIED.
  Values in Slots are whatever is left after a lap (1, 2, 11, 37...).
- Queue composition per Color follows I1.

### 5.1 Surprise Shooter ("?")

- Unlocked as a feature at Level 8 ("Surprise Shooter unlocked - a shooter
  with hidden properties"). VERIFIED.
- Shown as a purple "?" unit: Color and Ammo hidden.
- Revealed when it reaches the front row of its column. VERIFIED by the
  owner. (The Level 18 screenshot shows "?" in the front row; this is
  taken to be the moment before the reveal animation.)
- Behaves as a normal Shooter once revealed.

### 5.2 Linked Shooters

- Unlocked as a feature at Level 14 ("Linked Shooter unlocked - they move
  together"). VERIFIED.
- Two or three Shooters joined by a bar. Links can be horizontal (within
  one row), vertical (within one column) or diagonal. VERIFIED (Level 16
  and 19 screenshots show all three).
- A linked group can only be launched when all its members are in the
  front row, i.e. when the link is horizontal and fully exposed. Vertical
  or diagonal links cannot be launched until the Queue has advanced enough
  to make them horizontal. VERIFIED by the owner.
- Launching the group takes one Tray per member; the members ride on
  consecutive Trays. VERIFIED by the owner.
- Members keep their own Color and Ammo and fire independently.
- On exit the group parks as a group and occupies one Slot per member. A
  member at 0 Ammo does not vanish while a linked partner still has Ammo;
  the whole group stays parked. VERIFIED (Level 19 loss: white 0 linked to
  black 10 held a Slot).
- A member can itself be a Surprise Shooter (Level 19: a fully "?" chain).

## 6. Conveyor and Trays

- The Conveyor is a loop; Shooters enter at the Gate, travel
  counter-clockwise (bottom, right, top, left), and return to the Gate
  after exactly one lap.
- Tray stack shows free Trays, "free/total". Default total is 5. Launching
  a Shooter takes one Tray (counter -1); leaving the Conveyor returns it
  (counter +1). Shooters parked in Slots hold no Tray. VERIFIED (Level 1:
  cyan 12 parked, counter 5/5; Level 4: 5 Slots full + 3 on Conveyor,
  counter 2/5).
- With 0 free Trays, taps on the Queue and Slots do nothing; the player
  waits. Running out of Trays is never a loss. VERIFIED.
- Tutorial text, Level 2: "Five shooters can travel on the conveyor at the
  same time."
- Lap time at normal speed: ~5.5 s, constant speed, no slowdown in
  corners. MEASURED (Level 1, two laps: 4.6-10.0 s and 11.2-16.8 s).
- No minimum spacing or launch cooldown: Shooters can be launched as
  fast as the player taps, back to back. VERIFIED by the owner. (Rapid
  blind launching is usually how a Hard level is lost, but that is
  design, not a rule.)
- Time from parking in a Slot to being relaunchable: ~1.2 s including the
  landing animation. MEASURED.

## 7. Slots and the Lose Condition

- Five Slots, left to right. A Shooter that finishes its lap with Ammo > 0
  parks in the leftmost free Slot. A Shooter at 0 Ammo pops and vanishes
  at the Gate and never needs a Slot. VERIFIED.
- When a Slot empties, Shooters to its right shift left. VERIFIED.
- Tapping a parked Shooter relaunches it (takes a Tray). VERIFIED.
- Slots full: the Slot row flashes red and the game shows "Slots are full!
  Pick a shooter to send back, or lose!". The game keeps running. This is
  a last-chance state, not a loss: if a Tray is free, relaunching a parked
  Shooter frees a Slot. VERIFIED.
- LOSS: a Shooter (or linked group) finishes its lap with Ammo > 0 and
  there is no free Slot (not enough free Slots for the group). VERIFIED by
  the owner and by the Level 8 and Level 19 loss screens. This is the only
  loss seen in the first ~20 levels; later levels may add others (OQ8).
- On loss the game offers a continue ("Out of space! Clear the conveyor
  and open the slots to continue"): first time free, afterwards 900
  coins. Declining shows "Level N - Defeated, -1 heart, Retry". VERIFIED.
  What the continue actually does to the board state is OPEN (the dialog
  text says it clears the Conveyor and opens the Slots).
- "Give up" from the pause menu also costs 1 heart. VERIFIED.

### 7.1 Stall state (soft-lock)

- The reference can reach a state that is neither won nor lost and cannot
  progress: every Tray is held by a Shooter on the Conveyor, none of those
  Shooters can see a Cube of its own Color (their Colors are fully behind
  other Colors), and the Slots are full enough that each landing Shooter
  must be relaunched at once to avoid the loss. The Queue still holds the
  Shooters that could open the Board, but no Tray ever frees up. The
  player can keep tapping forever; nothing changes. VERIFIED by the owner
  on a Hard level after launching several wrong Shooters in quick
  succession. The reference shows no message and does not end the level.
- Formal condition: freeTrays == 0 AND for every Shooter on the Conveyor
  its ray cannot reach a Cube of its Color from any edge AND the player
  cannot leave a landing Shooter parked without triggering the loss on
  the next landing. Weaker form (detectable without look-ahead): a full
  lap passes with zero hits while freeTrays == 0.
- Loop Blast detects this exactly (reachability over Trays, Slots and
  Queue advancement) and treats it as a loss with a reason line and the
  usual Continue offer; see DECISIONS D15 and ARCHITECTURE section 3.
  The solver's Pressure output reports stall events per policy.

## 8. Finale Mode

- Trigger: the number of remaining Shooters (Queue + Slots + Conveyor)
  becomes <= the Tray count, i.e. everything left can ride the Conveyor
  at once, so Slots are no longer needed. VERIFIED by the owner in play;
  video evidence (Levels 1, 4, 7) is consistent, including the ~0.7 s
  gap between the Queue emptying and the speed-up on Level 7. The
  simulation keeps the trigger rule as a SimConfig choice (default
  RemainingAtMostTrays; QueueEmpty kept for experiments).
- Effect: Conveyor speed doubles (~200 -> ~400 px/s on the video; lap
  ~5.5 s -> ~2.7 s). MEASURED.
- Shooters on the Conveyor no longer park: the exit is closed and they
  keep lapping until their Ammo hits 0. MEASURED (Slots stay empty for
  1.5-2 laps while Shooters keep circling).
- Shooters already parked in Slots do not auto-launch; the player taps
  them. VERIFIED by the owner.
- Speed transition is instant as far as the eye can tell (owner saw no
  acceleration). Implement as instant in the simulation with an
  optional short view-side tween (default 0.25 s, tunable). VERIFIED.
- Because of I3, Finale always ends in a win. There is no loss path in
  Finale.

## 9. Boosters

Each Booster is unlocked at a fixed level, granted once for free with a
"Claim!" dialog, then shown on the Booster bar at the bottom with a count
badge and a "+" to buy more. Booster bar shows locked entries as "Lv N".

Unlock levels in 0.36.3 (the video build differs: 6 / 8 / 14 / 18):
- Level 7: Add Tray - "Add an extra tray to the conveyor!" Raises the Tray
  total by one for the current level: counter 5/5 -> 6/6. VERIFIED
  (video build and 0.36.3, Level 24 screenshot). Slots are unchanged.
- Level 12: Hand - "Pick any shooter or item in the queue." Removes the
  front-row restriction for one pick (also usable on a linked group or a
  "?"). ASSUMED scope: one pick per use.
- Level 15: Shuffle - "Shuffle the shooters in the queue!" Permutes the
  positions of all unlinked Shooters across the whole Queue (not only the
  visible rows: Shooters from deeper rows came to the front). Linked
  groups keep their cells and their shape; a diagonal link stays
  diagonal, so Shuffle does not help make a link launchable. VERIFIED
  (Level 15 video, before/after). Loop Blast rule (D17): unlinked hidden
  "?" Shooters take part in the shuffle and stay hidden in their new
  cells until they reach the front row. Animation: the Shooters fly up,
  swirl and land in their new cells, ~0.5 s.
- Level 18: Super Shooter - "Pick a color and destroy it with super
  powers!" Flow (VERIFIED, Level 18 video): tap the booster; the camera
  pulls back and the Board slides up; a launcher appears inside the
  Conveyor at the bottom centre; a tooltip asks for a Color; the game
  waits for the pick (no time limit observed, ~4 s in the video). On the
  pick, the caped Shooter flies in and sits in the launcher, then sprays
  a fan of 3-5 parallel projectiles upward, sweeping left to right for
  ~2 s; every Cube of the chosen Color flies off in that sweep. The
  launcher then disappears and the camera returns. Finally every Shooter
  of that Color in the Queue is removed with a sparkle (the row behind
  moves up and reveals), so I1 still holds afterwards. Simulation rule:
  remove all Cubes of Color C, remove all Shooters of Color C from Queue,
  Slots and Conveyor (Trays returned). The Color is picked by tapping a
  Cube of that Color on the Board. VERIFIED by the owner. Design note,
  not a rule: this input works because the reference's boards use large
  contiguous Color regions; on a board where Colors are finely
  interleaved (single Cubes scattered among others) tapping the intended
  Color is hard, especially with the camera pulled back. Loop Blast
  should either keep the input and let the level editor warn when the
  largest region of a Color is small, or add a palette strip as a second
  input; to be decided when the booster is implemented (Phase 6).
  Loop Blast rule (D16): Shooters of that Color are removed from
  everywhere - Queue (hidden ones included), Slots and Conveyor - and
  their Trays are returned. Not observed in the reference for Slots and
  Conveyor; owner's decision on design grounds.

Boosters are consumables; counts persist across levels (meta inventory).

## 10. Level Flow and Meta Hooks

- HUD in play: pause, "Level N", coin counter with "+".
- Win: "Level N Completed! Rewards: 40 coins. Continue." From Level 10 a
  second button offers "80 coins x2" for watching an ad. VERIFIED.
- Lose: see section 7. Hearts: 5 max ("MAX" shown when full). Below max
  a countdown to the next heart is shown next to the count; one heart
  regenerates every 30 minutes (countdown starts at 29:55). VERIFIED.
  Tapping the heart opens "Refill your hearts!": watch an ad for +1
  heart, or pay 900 coins to refill fully. VERIFIED.
  Unlimited hearts for a timed period is also a thing: the HUD shows an
  infinity heart with a countdown after a daily reward (owner received 1
  hour; the screenshot shows "29d 53sn" remaining). VERIFIED.
- Starting coins: 500. Continue cost: 900. VERIFIED.
- Level map (main screen): vertical path of hexagonal level nodes; the
  next level is highlighted; some levels are marked "Zor" (Hard) with a
  purple node (Level 24 is the first). Side medallions preview upcoming
  features with their unlock level: Level 23 (gift box), 31 (unknown
  icon), 36 (key), 41 (unknown), 71 (chocolate/goo cube), 76 (padlocked
  cube). These are most likely new cube or obstacle types, and are the
  prime candidates for OQ8. VERIFIED that they exist; contents OPEN.
- Daily rewards: 7-day calendar (Day 1..7, Day 7 larger), rewards hidden
  until claimed; a cumulative-days track with milestones at 8 (unlimited
  hearts for 3 h), 15 (200 coins), 23 (1 Super Shooter) and a bonus gift
  at the end. Entry via a "Bonus" gift button on the map, which is shown
  only while today's reward is unclaimed and disappears once claimed
  (returns the next day). VERIFIED.
- No-ads IAP ("Reklamsiz", 399,99 TRY): removes interstitials, allows
  offline play, keeps rewarded ads. VERIFIED. So the reference has
  interstitial ads between levels; not seen in the first 20 levels.
- Pause menu (Settings): sound slider, vibration toggle, privacy, contact,
  Restart, Return to main menu.
- Main menu: profile (avatar grid, name), hearts, coins, Play button,
  bottom tabs Shop / Play / Leaderboard.
- Shop: coin packs 1,000 / 5,000 / 10,000 / 25,000 / 50,000 / 100,000.
- Leaderboard: Monthly and Master tabs, World / Turkey filters, podium for
  top 3, score roughly equals levels completed ("Complete levels to earn
  score"). Monthly reset timer shown.
- Defeat offer after a loss: bundle of 2,700 coins + 1 of each Booster,
  shown as a paid pack.
- Tutorial lines (TR, with EN from the video build) are kept in
  docs/STRINGS.md once that file exists; the key ones:
  - L1: "Pick a shooter and start clearing pixels!" /
        "Tap shooter to place into the conveyor"
  - L1: "Wait for shooter to travel"
  - L1: "The shooter has ammo left. You can use it!" /
        "Shooters go back to slots. Be careful to not fill up the slots!"
  - L2: "Five shooters can travel on the conveyor at the same time!"
  - L4: "Slots are full! Pick a shooter to send back, or lose!"
  - L7/L12/L15: "Tap the booster!"

Meta scope for Loop Blast is a separate decision (see DECISIONS); this
section records what the reference has, not what will be cloned.

## 11. Measured Reference Values

All from the 576x1280 @ 30 fps walkthrough video unless noted.

- Lap time, normal: 5.5 s. Lap time, Finale: ~2.7 s (x2 speed).
- Conveyor speed, normal: ~400 px/s on a 576 px wide frame, i.e. the
  Shooter crosses ~70% of screen width per second.
- Bottom edge traversal: ~1.2 s. Side edge traversal: ~1.6 s.
- Park -> relaunchable: ~1.2 s.
- Level 1 board: 16x15 cells, cell pitch 25 px at 576 px width, 180
  Cubes (90 pink, 90 cyan), queue 2 columns: P40 C40 / C40 P40 / P10 C10.
- Fire cadence: one shot per cell passed (~20 cells/s at normal speed).
- Projectile flight: ~0.1-0.15 s, visual only.

## 12. Level Progression Reference (0.36.3)

- L1: 2 colors, 2-column queue, tutorial.
- L2: 2 colors, 3-column queue, "five shooters at once" tutorial.
- L3-L5: 3 colors, nested patterns.
- L6: 3 colors (cyan/black/white), first picture-like board.
- L7: Add Tray booster unlocked.
- L8: Surprise Shooter feature unlocked; 4+ colors.
- L9: 5 colors, "?" in second row.
- L10: ad-doubled reward appears on the win screen.
- L11: 6 colors (avocado).
- L12: Hand booster unlocked.
- L13: 3 colors, large blue/yellow picture.
- L14: Linked Shooter feature unlocked.
- L15: Shuffle booster unlocked.
- L16: 2- and 3-member horizontal links in the queue.
- L18: Super Shooter booster unlocked; irregular board with side strips.
- L19: fully hidden linked chains; owner's first "real" loss.
- L23: first previewed feature (gift box icon) - contents OPEN.
- L24: first level marked "Zor" (Hard): purple HUD theme, ~24x24 board,
  8 colors, 4-column queue, ammo values up to 50; Trays/Slots unchanged.

## 13. Level Design Patterns

Observed ways the reference turns the same rules into difficulty. They
are a toolbox for the level editor and the Pressure metrics to expose,
not a recipe: no pattern is required on any level, Hard or otherwise,
and a level that uses the same trick as the previous one is a worse
level for it.

- Remainder trap (Hard levels, VERIFIED by the owner). A Color's Cubes
  are split so that most sit on the outside and a few sit deep inside
  (e.g. 38 outside, 2 behind other Colors). The Shooter of that Color is
  in the front row, so the player must launch it to reach the Shooters
  behind; it clears the outside, comes back with 2 Ammo and occupies a
  Slot until the inner Cubes are exposed, often for most of the level.
  Several such traps at once eat the Slots. Counter-play: delay that
  Shooter (advance other columns first), or use Hand to pick behind it.
  Same Cube and Ammo totals as an easy level; only depth distribution and
  Queue order differ.
- Layer peeling. Colors nested in rings (Levels 4-5) force an order: the
  inner Color's Shooters are useless until the ring outside is gone.
- Queue width and hidden/linked density raise information and geometry
  pressure on top of the above.

## 14. Open Questions

Answer these in play; each answer becomes a DECISIONS entry.

- OQ1. Closed: Add Tray -> 6/6 Trays (Level 24 screenshot).
- OQ2. Closed by D17.
- OQ3. Closed by D16.
- OQ4. What exactly does the paid/free Continue do to the board state?
- OQ5. Closed: "Hard" is a purple theme plus a bigger board, more
  colors and a wider queue; Trays and Slots are unchanged (Level 24:
  5 Slots, 6/6 with Add Tray). Reopen if a Hard level shows otherwise.
- OQ6. Closed: no spacing, no cooldown.
- OQ7. Closed: instant (view may tween).
- OQ8. Are there other loss conditions or new board elements in later
  levels? The map previews features at Levels 23, 31, 36, 41, 71 and 76
  (gift box, key, padlocked cube...). Only the slot-overflow loss has
  been seen in the first ~20 levels. Record each as it unlocks.
- OQ9. Closed: remaining Shooters <= Trays.
