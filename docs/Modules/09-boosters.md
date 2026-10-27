# Module 09 - Boosters

Phase 6 of docs/ROADMAP.md, first module. The four boosters in the
simulation and in the game view, with counts from a development
setting. Board elements (Modules 10 and 12-16) do not exist yet; the rules
that involve them (Locks for Hand and Shuffle, elements for Super
Shooter) are noted where they will plug in.

Read first: docs/MECHANICS.md section 9; docs/DECISIONS.md D16, D17,
D19, D23, D29, D32, D34; the current SimInput, SimEvent, SimState,
QueueState, Sim (launch path), StallDetector (only to confirm boosters
are not moves), GameView, QueueView, TapInput, HudView.

## Responsibility

- Simulation: four booster inputs, deterministic, each emitting events
  the view animates. Invalid uses are rejected without spending.
- View: a booster bar with counts, Hand mode, Super Shooter colour pick,
  simple placeholder animations (real juice is Phase 7).
- Development booster counts (D34).

## Out of scope

Meta inventory, unlock levels, purchases, the "Claim!" intro dialogs
and tutorials (Phase 8); board elements and Locks; final art and VFX.

## Queue state change (needed by Hand, Shuffle and Super Shooter)

Today QueueState is a front-index cursor over the immutable layout, so
only the front of a column can leave. Make each column a mutable,
ordered list of queue entries (cell data, link group, hidden flag,
revealed flag), with the front at index 0. Launching, picking and
removing take entries out of a column; Shuffle reorders entries.
QueueRules.IsGroupLaunchable keeps working on the entries' current
(column, row) positions. Links refer to entries, not to layout cells.
Report how the existing event QueueAdvanced is kept (or replaced by a
more general QueueChanged event) and which views and tests change.

## Simulation

New input kinds (SimInput gains a second argument where needed):
- UseAddTray: Tray total +1 for this level. Rejected when the Tray
  total is already at a cap (named constant, equal to the validator's
  MaxTrayCount). Event TraysAdded(total).
- UseHand(column, row): launches the entry at that position as if it
  were at the front (D29). Linked: the whole group launches, whatever
  its shape; rejected if free Trays < group size. Hidden entries reveal
  first (ShooterRevealed). Column entries behind close up. Locked
  entries (Module 12) will be rejected here with a dedicated reason;
  add the reject reason now (EntryLocked) and leave a test marked for
  Module 12.
- UseShuffle: permutes all unlinked entries across the whole Queue
  (all columns, all depths); linked entries and, later, locked entries
  keep their positions (D17, MECHANICS 9). Hidden entries take part and
  stay hidden; an entry that lands in the front row reveals as usual.
  Deterministic: System.Random seeded from a level-independent constant
  combined with the tick and the number of shuffles used so far, so a
  replay gives the same result. Event Shuffled(moves) listing old and
  new positions. Rejected when fewer than two movable entries exist.
- UseSuperShooter(color): removes every Cube of that Color and every
  Shooter of that Color from the Queue (hidden included), the Slots and
  the Conveyor, returning their Trays (D16). Linked groups: a member of
  that Color is removed; if a group is left with one member it becomes
  unlinked; if a Slot group loses members the remaining ones stay
  parked. Events: SuperShooterUsed(color), CubeDestroyed per Cube (with
  ShooterId -1), ShooterRemoved per Shooter. Rejected when the Color has
  no Cubes. After it, win, Finale and stall checks run as usual in the
  same tick. D32 (elements) plugs in with the element modules.
- All four are rejected in phases Won and Lost. They are allowed in
  Finale. A rejected use emits InputRejected and spends nothing.
- Booster counts are not simulation state: the runtime owns them and
  only sends an input when the count is above 0; the count drops when
  the simulation accepts the input (the view learns acceptance from the
  events of that tick).
- Determinism: replay tests with every booster in the input log.
- StallDetector: unchanged; boosters are not moves (D23).
- Solver: unchanged; policies do not use boosters.

## View

- Booster bar under the Queue: four buttons with icon placeholder
  (letter in a circle is fine), name and count; disabled at 0 or while
  the level is over.
- Add Tray: button press sends the input; the tray counter updates.
- Hand mode:
  - Press enters Hand mode (the simulation keeps running, as in the
    reference); a "HAND" banner with a close button; the Queue area
    grows upward over the Slots and lower board edge, shows every row at
    full alpha and scrolls vertically if the Queue does not fit;
    pickable entries pulse (outline); later, Locks will not.
  - Tapping an entry sends UseHand and leaves Hand mode on acceptance;
    on rejection a short shake of that entry, Hand mode stays.
  - Close leaves Hand mode and spends nothing.
- Shuffle: entries move to their new cells with a short lerp
  (~0.5 s, named constant).
- Super Shooter:
  - Press enters colour-pick mode: banner "Pick a color", the camera
    pulls back slightly (named constant), the booster bar hides.
  - Tapping a Cube picks its Colour and sends the input; close cancels
    and spends nothing.
  - Placeholder animation: a gold Bot appears at the bottom centre of
    the Conveyor and the Cubes of that Colour flash and disappear in a
    left-to-right sweep over ~2 s (named constant); removed Shooters
    flash and disappear. The simulation has already removed them; the
    sweep only delays their disappearance on screen.
- Tap routing: in Hand mode taps go to the Queue first; in colour-pick
  mode only Cubes and the close button react.
- Development counts: a "Booster Counts" field on a small ScriptableObject
  or on SimConfig's runtime side (Runtime assembly, not Simulation),
  default 3 each, reset on level start and on restart. Unlock levels are
  ignored.

## Tests

- QueueState rework: launch, pick from the middle, removal, link
  positions after closing up, reveal on reaching the front.
- Add Tray: +1, cap rejection, finale rule unchanged (D19: Slots).
- Hand: middle entry, deep entry, linked diagonal group launches whole,
  not enough Trays rejected and nothing spent, hidden reveals on pick,
  rejected in Won/Lost, EntryLocked reason exists (Module 12 test
  placeholder marked ignored with a reason).
- Shuffle: linked entries fixed, unlinked permuted across columns and
  depths, deterministic per seed inputs, hidden stay hidden and reveal
  at the front, fewer than two movable rejected.
- Super Shooter: Cubes, Queue, Slot and Conveyor Shooters of the Colour
  removed, Trays returned, link groups split correctly, win in the same
  tick when it clears the board, colour without Cubes rejected, I1
  (Hit Demand vs Ammo) holds after use.
- Replay determinism with all four boosters.
- View pieces with non-GUI logic (Hand mode state, scroll range, sweep
  timing) tested where practical; the rest checked by hand.

## Exit check (owner)

1. Zero compile errors and warnings; Edit Mode tests green, count
   reported.
2. Play level_001 and dev_links with the booster bar visible, 3 of
   each:
   - Add Tray raises the counter to 6/6 and then 7/7.
   - Hand: pick a back-row Shooter; pick a member of dev_links' diagonal
     pair: both launch; close Hand without picking: count unchanged.
   - Shuffle: unlinked Shooters move, linked ones stay.
   - Super Shooter: pick a colour by tapping a cube; its cubes sweep
     away and its Shooters disappear from Queue, Slots and Conveyor;
     cancel once: count unchanged.
3. Solver Report All Levels: unchanged results (policies use no
   boosters).
4. WebGL build: needed (runtime code changes).

## Report format

Plain text: files created and modified, the QueueState rework and event
changes, the Shuffle seeding scheme, named constants with values, test
count, owner steps in order, deviations with reasons.

## Resolved during implementation

- QueueState: per-column lists of QueueEntry (stable Id = layout cell
  index, Shooter, LinkId, IsRevealed, current Column and Row); links
  refer to entries and dissolve at one member; FrontGroup and
  IsFrontGroupLaunchable keep their signatures; StallDetector snapshots
  through an internal ToLayout(). QueueAdvanced replaced by
  QueueChanged(Tick, Column). ShooterRevealed reports the current row.
- SimInput gained Arg2. New events: TraysAdded, HandUsed, Shuffled
  (value equality over its moves), SuperShooterUsed, ShooterRemoved
  (ShooterId or EntryId). New reject reasons: TrayCapReached,
  NoQueueEntry, EntryLocked (unused until Module 12), NotEnoughMovable,
  ColorNotOnBoard.
- Shuffle seed: unchecked((0x5EEDB1A5 * 31 + tick) * 31 + ShufflesUsed);
  Fisher-Yates over movable entries in (column, row) order; an identity
  result is rotated by one. A shuffled entry that was revealed stays
  revealed.
- Super Shooter: CubeDestroyed with ShooterId -1 in x order; launched
  groups drop removed members, a Pending follower follows the removed
  member's leader; a group left with only 0-Ammo members vanishes
  (Trays or Slots freed); a group completed at lap end by the removal
  resolves at once; movement is skipped if the input step ended the
  level; StallDetector skips empty groups.
- Runtime: BoosterCounts reserves on send, spends on the booster's own
  event, releases on InputRejected. BoosterModeState (None, Hand,
  ColorPick). Hand taps count on release without drag; dragging or the
  wheel scrolls; booster bar inactive while a mode is open. Buttons are
  a letter in a square. Removal flash only for on-screen entries.
- Constants: MaxTrayCount 10, MinShuffleMovable 2; DevBoosterCounts 3;
  ColorPickZoom 1.12, ShuffleLerpSeconds 0.5, SuperSweepSeconds 2.0,
  RemovedFlashSeconds 0.3, reject shake 0.3 s, Hand pulse 0.8 s.
- One test ignored on purpose until Module 12 (Locks). WebGL build
  checked. Build output: C:\Users\inan\Loop Blast Builds (outside the
  repository).
