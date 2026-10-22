# Module 02 - Simulation

Phase 2 of docs/ROADMAP.md. The deterministic, fixed-step game loop in
LoopBlast.Simulation: conveyor movement, firing, trays, slots, queue
with hidden and linked shooters, finale, win, loss (slot overflow and
stall), and the event stream. Pure C#, no Unity.

Read first: docs/MECHANICS.md sections 2, 4-8 and 7.1; docs/DECISIONS.md
D7, D8, D9, D11, D15; docs/ARCHITECTURE.md section 3.

## Responsibility

Given a validated LevelData, a SimConfigData and a stream of player
inputs, advance the game one tick at a time and report everything the
view needs as events. Same level + same inputs = same events, always.

## Out of scope

Boosters (Phase 6; `SimInput` leaves room for them, nothing is
implemented). Continue after loss (OQ4). Any Unity type. Any rendering
concern. Solver policies (Phase 3) - but the test helper policy in this
module is the seed of the Greedy policy there.

## Files to create

Assets/Scripts/Simulation/
- Edge.cs (enum: Bottom, Right, Top, Left)
- LapSegment.cs
- LapGeometry.cs
- BoardView.cs (the sim's mutable board copy with a read-only public
  surface and FirstCube(edge, index) ray casts)
- ExposureMap.cs
- IsExternalInit.cs (internal shim so C# 9 positional records compile;
  events are records with compiler-generated value equality)
- SimPhase.cs (enum: Normal, Finale, Won, Lost)
- LossReason.cs (enum: SlotOverflow, Stall)
- InputRejectReason.cs (enum, see Inputs)
- SimInput.cs
- SimEvent.cs (all event records in one file, see Events)
- ShooterGroup.cs
- ShooterInstance.cs
- QueueState.cs
- SimState.cs
- StallDetector.cs
- Sim.cs
- SimConfigData.cs (modify: add the fields listed under Config)

Assets/Scripts/Runtime/
- SimConfig.cs (modify: mirror the new fields)

Assets/Tests/
- SimTestHelpers.cs (level fixtures, a scripted policy, a runner)
- LapGeometryTests.cs
- ExposureMapTests.cs
- SimConfigDataTests.cs (new fields); SimulationSmokeTests.cs keeps its
  two tests, only the constructor call is updated
- LaunchTests.cs
- FiringTests.cs
- ParkAndLossTests.cs
- QueueStateTests.cs (hidden reveal, links, launch rule)
- FinaleTests.cs
- StallDetectorTests.cs
- DeterminismTests.cs
- Level001PlaythroughTests.cs

## Config

Add to SimConfigData (and SimConfig), with consts and validation like
the existing fields:

- `CornerWeightCells` = 1.5 (double, >= 0): how long each of the four
  corners is, in cell-widths, relative to one board cell on the lap.
- `GateWeightCells` = 1.0 (double, >= 0): the gate stretch between the
  end of the left edge and the start of the bottom edge.
- `TraySpacingTicks` = 10 (int, >= 1): ticks between consecutive
  members of a linked group entering the conveyor.
- `StallCheckLaps` = 1.0 (double, > 0): run the stall detector after
  this many laps' worth of movement with zero hits.

## Time and position

- Time is `int Tick`. `TicksPerSecond` from config (60).
- The conveyor is screen-fixed in the reference; the board scales to fit
  inside it. So the lap takes the same time on every board: `LapTicks =
  round(LapDurationSeconds * TicksPerSecond)` = 330 at defaults.
- Positions use sub-units so that non-integer multipliers work:
  `UnitsPerTick = 10` (const), `LapUnits = LapTicks * UnitsPerTick`. A
  shooter's position is an `int` in `[0, LapUnits)`, advancing by
  `Speed` units per tick: `UnitsPerTick` in Normal,
  `round(UnitsPerTick * FinaleSpeedMultiplier)` in Finale. No floats
  anywhere in the loop; the multiplier is converted once at
  construction.
- From the gate at the bottom-left, counter-clockwise on screen: bottom
  edge left to right, right edge bottom to top, top edge right to left,
  left edge top to bottom, then the gate stretch back to the start.

### LapGeometry

Built once per level from Board.Width, Board.Height and the config.
Weights, in cell units: W cells on the bottom, corner, H cells on the
right, corner, W cells on the top, corner, H cells on the left, corner,
gate. Total weight `Wt = 2W + 2H + 4*CornerWeightCells + GateWeightCells`.
Segment i covers `[floor(LapUnits * cum_i / Wt), floor(LapUnits *
cum_(i+1) / Wt))` where `cum_i` is the cumulative weight before segment
i; computed in integer arithmetic (multiply then divide, no doubles at
the boundary). Segments are `LapSegment { Edge? Edge, int Index, int
Start, int End }` with `Edge == null` for corners and the gate; `Index`
is the column (Bottom, Top) or row (Right, Left) the ray enters:

- Bottom: columns 0..W-1, ray goes up from row H-1 to row 0.
- Right: rows H-1..0, ray goes left from column W-1 to 0.
- Top: columns W-1..0, ray goes down from row 0 to H-1.
- Left: rows 0..H-1, ray goes right from column 0 to W-1.

`LapGeometry.SegmentAt(int position)` returns the segment index (binary
search or a precomputed lookup array of length LapUnits; either is
fine, must be O(1) or O(log n)). Every position belongs to exactly one
segment; the last segment ends at LapUnits. The weights are converted
once to integer thousandths of a cell so the boundary arithmetic is
pure integer (long).

## Firing

When a shooter's position moves from segment a to segment b in a tick
(possibly skipping segments at finale speed: handle every segment
entered, in order), for each entered firing segment the shooter takes
one shot opportunity: cast the ray along the segment's column or row,
find the first cube; if its color equals the shooter's color and the
shooter's ammo > 0, destroy it (board cell becomes empty), ammo -1,
emit CubeDestroyed; else nothing. One opportunity per segment entry,
never more (MECHANICS section 4). A shooter launched at position 0
enters segment 0 on that same tick and takes its shot there.

Board inside the sim is a mutable copy (`ColorId?[,]`) taken from
LevelData.Board at construction; LevelData itself is never mutated.

## Queue

`QueueState` wraps the LevelData queue with per-column cursors:

- `FrontIndex[column]`: how many cells of that column have been
  launched. The front cell of a column is `(column, FrontIndex[column])`
  if it exists.
- `IsFront(column, row)`: row == FrontIndex[column].
- Hidden: a cell with `Hidden == true` is "revealed" the moment it becomes
  the front of its column (at construction for row 0, otherwise when the
  cell before it is launched). Emit ShooterRevealed(column, row, color,
  ammo) at that moment; reveals that happen at construction are exposed
  as `Sim.InitialEvents` (tick 0), not inside a Step. Revealed state is tracked in QueueState; the
  shooter is otherwise normal.
- Links: a group is launchable only when every member is the front of
  its column (which implies they are all in the same row and the link is
  horizontal). Launching any member launches the whole group and
  advances every member column by one.
- Remaining count: number of unlaunched cells.

## Shooters, groups, trays, slots

- `ShooterGroup { int GroupId, IReadOnlyList<int> MemberIds, int? LinkId }`
  - every shooter belongs to exactly one group; unlinked shooters are
  groups of one. GroupId is assigned at launch, increasing.
- `ShooterInstance { int Id, ColorId Color, int Ammo, int GroupId,
  ShooterLocation Location, int Position, int SlotIndex, int
  ParkedAtTick }` with `ShooterLocation` enum: Pending (launched, waiting
  its TraySpacing turn to enter), OnConveyor, Parked, Gone.
- Trays: `FreeTrays = TrayCount - (number of Pending + OnConveyor
  shooters)`. A group needs `MemberCount` free trays to launch. Trays are
  returned when a shooter leaves the conveyor (parks or vanishes).
- Slots: `SlotCount` slots indexed 0..n-1. A parking group takes the
  lowest free indices. When a slot empties, parked shooters with higher
  indices shift down by one (emit SlotsShifted). A parked shooter is
  relaunchable once `Tick - ParkedAtTick >= ParkDelayTicks`
  (`round(ParkDelaySeconds * TicksPerSecond)`).

## Inputs

`SimInput` is a readonly struct `{ InputKind Kind, int Arg }` with
`InputKind { LaunchFromQueue (Arg = column), LaunchFromSlot (Arg = slot
index) }`. Inputs are given per tick as a list and applied in order.
Invalid inputs are ignored and reported with `InputRejected(input,
reason)`, reasons:

- NoFrontShooter (column empty or out of range)
- GroupNotLaunchable (a link member is not at its column front)
- NotEnoughTrays
- SlotEmpty, SlotNotReady (park delay not elapsed)
- PhaseNotAccepting (Won or Lost)

Launching a group: members enter the conveyor in MemberIds order, the
first at this tick at position 0, each next one `TraySpacingTicks`
later (Pending until then; a Pending shooter holds its tray). No
cooldown between different launches: two LaunchFromQueue inputs in one
tick put two shooters at position 0 in the same tick (MECHANICS 6).

## Tick order (Sim.Step)

1. Apply inputs in order (launch / relaunch; rejections).
2. Promote Pending shooters whose entry tick has come to OnConveyor at
   position 0 (they take their segment-0 shot in step 3).
3. For each OnConveyor shooter in Id order: advance position by Speed;
   for each segment entered, fire (see Firing). A shooter promoted this
   tick enters at 0, fires segment 0 and ends the tick at position
   Speed, so a lap is exactly LapTicks ticks at normal speed. If position
   reaches or passes LapUnits: lap end (step 4) for that shooter.
4. Lap end. In Normal phase a group's lap ends when its LAST member
   reaches lap end (earlier members wait at LapUnits-1, still
   OnConveyor, not firing). Then:
   - every member at Ammo == 0: all vanish (Gone), trays returned,
     ShooterVanished per member.
   - otherwise: need `MemberCount` free slots. If available: park all
     members (Parked, SlotIndex, ParkedAtTick), trays returned,
     ShooterParked per member. If not: phase = Lost, LossReason =
     SlotOverflow, emit Lost; stop processing further shooters.
   In Finale there is no waiting: each member that reaches lap end
   wraps on its own to `position - LapUnits` (keeping the group's
   spacing) and immediately fires the segments its overflow covers; a
   member at Ammo 0 keeps riding with its group. Whenever any member
   passes the gate in Finale, check the group: if every member is at
   Ammo 0, the whole group vanishes at that moment (members anywhere
   on the lap included). Members that were waiting at lap end when
   Finale is entered wrap to position 0 on the next tick.
   A single-shooter group with Ammo == 0 vanishes; with Ammo > 0 parks
   (Normal) or wraps (Finale).
5. Slots-full warning: if FreeSlots == 0 and the warning is not active,
   emit SlotsFullWarning(true); when FreeSlots > 0 again and it was
   active, emit SlotsFullWarning(false).
6. Win: if the board has no cubes: phase = Won, emit Won. (Checked after
   firing so the winning hit and Won land in the same tick.)
7. Finale trigger (rule from config; default RemainingAtMostTrays:
   `Queue.Remaining + Parked + OnConveyor + Pending <= TrayCount`): if
   phase is Normal and the rule holds: phase = Finale, Speed =
   FinaleSpeedMultiplier, emit FinaleEntered. Checked every tick, fires
   once.
8. Stall check (D15): `TicksSinceLastHit` counts ticks with no
   CubeDestroyed; reset on any hit. When `TicksSinceLastHit * Speed >=
   StallCheckLaps * LapTicks` and phase is Normal or Finale, run
   `StallDetector.IsStalled(state)`; if true: phase = Lost, LossReason =
   Stall, emit Lost. Reset the counter after a check so it runs once per
   lap period, not every tick.
9. Tick++.

Events are appended to a per-step list returned by Step; the list is
cleared at the start of each Step. Event order is the order things
happened. SimState may expose small extras the view and policies need
(Groups, ParkDelayTicks, TicksSinceLastHit, CanRelaunch(slot)) and
QueueState may expose FrontGroup(column) and
IsFrontGroupLaunchable(column).

## ExposureMap

`ExposureMap.Compute(boardView)` returns, for each edge and index, the
first cube's color or null, and the set `ExposedColors`. Used by the
stall detector and (later) by the solver's metrics. Recomputed on demand,
not every tick.

## StallDetector

`StallDetector.IsStalled(SimState state)` - exact, per D15 and
MECHANICS 7.1. Definition: no sequence of inputs can make any shooter
whose color is in ExposedColors take a shot opportunity on the
conveyor. Movement is irrelevant (a shooter on the conveyor passes
every edge each lap), so this is a reachability search over resources:

Abstract state: per-column FrontIndex, and for each off-queue group
whether it is OnConveyor (Pending counts as OnConveyor) or Parked.
Moves:
- Park a conveyor group (needs free slots >= its size).
- Relaunch a parked group (needs free trays >= its size).
- Launch the front group of a column (link rule, needs free trays >=
  size); advances the member columns.
- Vanish: a conveyor group whose members are all at Ammo 0 is removed,
  freeing its trays (it will vanish on its own at the gate). Applying
  this once before the search is equivalent to a move.
Progress found (return false, not stalled) if at any reached state a
group OnConveyor contains a member whose color is in ExposedColors and
whose Ammo > 0, including the initial state. Return true if the search
exhausts.

Bounds: groups off-queue <= TrayCount + SlotCount (<= 20), columns <= 4,
so the state space is small. Use a HashSet of encoded states and a
queue; no recursion needed. Shortcut allowed: if no shooter anywhere
(queue included) has Ammo > 0 and a color in ExposedColors, return true
at once (unreachable from a valid level because of I1, kept as a guard).
ExposedColors is computed once per call. The detector works on an
internal snapshot type; expose an `internal` overload taking the
snapshot and add `[assembly: InternalsVisibleTo("LoopBlast.Tests")]` so
synthetic detector tests do not need a full Sim.

A level that is Won or already Lost is never checked.

## SimState read surface

`SimState` exposes read-only views for the view layer and tests:
`Tick`, `Phase`, `LossReason?`, `Speed`, `FreeTrays`, `TrayCount`,
`FreeSlots`, `SlotCount`, `SlotsFullWarningActive`,
`IReadOnlyList<ShooterInstance> Shooters` (all ever launched, by Id),
`ShooterInstance? ParkedAt(int slot)`, `BoardView` (`ColorId? this[int
x, int y]`, `TotalCubeCount`, `CubeCount(ColorId)`), `QueueState Queue`,
`LapGeometry Lap`, `SimConfigData Config`. Mutation only through
`Sim.Step`. SimState is a class; the sim owns it.

`Sim` is constructed with `(LevelData level, SimConfigData config)`;
the constructor throws if `LevelValidator.Validate(level)` returns
errors (the sim refuses invalid levels; message lists the codes).
`Sim.InitialEvents` holds the events produced at construction (row-0
reveals). After Won or Lost, Step rejects every input with
PhaseNotAccepting, moves nothing and still increments Tick; it never
throws. Trays and slots come from LevelData; the config's TrayCount and
SlotCount are editor defaults for new levels and are not read by Sim.
Relaunching from a slot keeps the shooter Ids and the GroupId; link
members are ordered left to right by column for MemberIds and entry.

## Events

Records (readonly structs or sealed classes, implementer's choice, with
value equality for tests) in SimEvent.cs, all carrying `Tick`:

- ShooterLaunched(ShooterId, GroupId, Color, Ammo, FromSlot: int? )
- ShooterEntered(ShooterId) - Pending -> OnConveyor
- CubeDestroyed(ShooterId, Cell, Color, AmmoLeft)
- ShooterParked(ShooterId, SlotIndex, Ammo)
- ShooterVanished(ShooterId)
- SlotsShifted(FromIndex, ToIndex, ShooterId) one per moved shooter
- ShooterRevealed(Column, Row, Color, Ammo)
- QueueAdvanced(Column, NewFrontIndex)
- SlotsFullWarning(Active: bool)
- FinaleEntered
- Won
- Lost(LossReason)
- InputRejected(SimInput, InputRejectReason)

## Tests

Fixtures in SimTestHelpers, built by a small text helper
`Level(rows, queueColumns, trays, slots, links)` whose palette is made
from the symbols used:
- `TinyLevel()`: 5x2 board of A (10 cubes), queue column 0: A10.
- `TwoColorLevel()`: 10x4 board, top two rows A, bottom two rows B (20
  each), queue column 0: A10 B10, column 1: B10 A10. Neither color is
  hidden; a plain two-color fixture.
- `RingLevel()`: 12x5 board, a ring of A (30) around an inner 10x3 of B
  (30); B is hidden from every edge until A is cleared. Queue column 0:
  B10 B20 A10 A10 A10, trays 1, slots 1 by default (overridable). The
  stall scenario: launch B10 (parks in the only slot), launch B20
  (tray gone, slot full) -> IsStalled true; with slots 2 -> false. The helper also has `Run(sim, policy, maxTicks)` with a
`Policy` delegate `(SimState) -> IReadOnlyList<SimInput>` and two ready
policies: `Idle` and `GreedyFront` (launch any relaunchable parked
shooter first, then the leftmost launchable front group, whenever a
tray is free).

Required cases (names indicative):

- LapGeometry: segments cover [0, LapTicks) exactly once; the bottom
  edge has W firing segments in column order; corners have Edge null;
  SegmentAt agrees with the table at every position.
- ExposureMap: first color per edge index on a layered board; empty
  columns give null.
- Launch: front shooter launches when a tray is free; NotEnoughTrays
  when trays are 0; two launches in one tick both enter at position 0;
  NoFrontShooter on an empty column; GroupNotLaunchable for a diagonal
  link; a horizontal link launches all members with TraySpacing
  between entries; QueueAdvanced and ShooterRevealed fire correctly.
- Firing: a shooter passing a column with a matching first cube
  destroys exactly one cube; a non-matching first cube is untouched and
  ammo unchanged; at finale speed a shooter entering two segments in
  one tick gets two opportunities; a shooter never fires in a corner.
- ParkAndLoss: ammo 0 at lap end vanishes and returns the tray; ammo > 0
  parks in the lowest free slot and returns the tray; SlotsFullWarning
  toggles; a group of 2 needs 2 slots and parks together; lap end with
  no free slot -> Lost(SlotOverflow); shifting after a relaunch emits
  SlotsShifted; SlotNotReady before ParkDelay, accepted after.
- Finale: RemainingAtMostTrays fires when remaining <= trays and not
  before; QueueEmpty rule fires on empty queue; speed doubles; a
  multiplier of 1.5 gives 15 units per tick; a parked shooter does not
  auto-launch; a shooter at lap end wraps instead of parking and fires
  its overflow segments on the wrap tick; a linked pair keeps its
  spacing across the wrap; an all-zero group vanishes when a member
  passes the gate.
- Win: the last CubeDestroyed and Won are in the same tick.
- StallDetector: the RingLevel scenario returns true; same with slots 2
  returns false; a level with an exposed color (Ammo > 0) on the
  conveyor returns false; an all-zero group on the conveyor does not
  cause a false stall (Vanish move); the shortcut case returns true via
  the internal snapshot overload; the detector is pure (state unchanged
  after the call).
- Determinism: run GreedyFront on TwoColorLevel twice from fresh sims,
  assert the full event lists are equal; run with inputs recorded to a
  list then replayed through Idle + injected inputs, assert equality.
- Level001Playthrough: load level_001.json (Resources), run GreedyFront
  with maxTicks = 60 * 600; assert phase Won, board empty, every
  shooter at Ammo 0 and none Parked (Won lands in the same tick as the
  last hit, so spent shooters may still be on the conveyor; removing
  them is the view's job), and that FinaleEntered occurred before Won. Also assert
  no InputRejected other than NotEnoughTrays / SlotNotReady (the policy
  may poll).

## Exit check (owner runs in the Editor)

1. Zero errors and warnings.
2. Test Runner, Edit Mode: all green; expect roughly 50-70 new tests.
3. Open Assets/Resources/SimConfig.asset: the four new fields show
   their defaults (1.5, 1, 10, 1).
4. Build Profiles: WebGL and Android still compile.

## Report format

Plain text, no tables: files created or modified, the public surface of
Sim, SimState, SimInput, SimEvent types, LapGeometry, StallDetector as
C# signatures, the exact tick order you implemented if it differs from
section "Tick order", test count per class, Level 1 playthrough stats
(ticks to Won, tick of FinaleEntered, number of parks), and deviations
with reasons.
