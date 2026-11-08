# Module 29 - Rules and correctness fixes

Phase 8, before the screens (docs/ROADMAP.md). Closes the Core,
Simulation, Solver and Serialization findings of the two independent
code reviews (docs/portfolio/CODE-REVIEW-2.md and the first review's
list in the ROADMAP). Every fix lands with a regression test. Runtime
and Editor findings are Module 30.

Read first: docs/DECISIONS.md D15, D19, D20, D21, D23, D28, D35, D36,
D41, D47, D56, D59, D60, D63; docs/portfolio/CODE-REVIEW-2.md sections 1
to 4; docs/LESSONS.md; the Resolved sections of Modules 02, 03, 12, 18,
19, 20 and 25; the current Sim, QueueState, BoardView, StallDetector,
LevelValidator, BoardElement, LevelMapper, LevelDto, LevelJson, Coord,
SimConfigData, the solver policies, PolicyCandidates, LevelSolver,
StaticMetrics and ExposureMap.

## Responsibility

Correct rules and invariants in the pure assemblies; no visible change in
play except where a rule was wrong.

## Out of scope

Runtime and Editor findings (Module 30); splitting Sim.cs or LevelJson.cs
(record a proposal in the report if a fix makes one obvious); level
content.

## 1. Pipe chain refill (D59)

- When a chain moves to a stage of Colour C, it first refills, one per
  tick in the order they were destroyed, the Cells whose Cube of C was
  destroyed earlier and that are still empty, until the stage capacity is
  used or no such Cell is left; then it refills as before.
- The simulation keeps, per Colour, the destroyed Cells in destruction
  order (deterministic, integer data, no allocation per tick beyond what
  the review accepted). A refilled Cell is removed from the list; a Cell
  refilled or filled by anything else is skipped.
- Events as for a normal refill (the view already animates them); the
  first refill happens on the tick after the stage change, then one per
  tick.
- Validator: reject a chain stage whose Colour has no Cube on the Board
  at the start (code PipeStageColourWithoutCubes).
- The stall check treats the pending refills as progress (a Pipe with
  pending refills is not a dead state).
- Regression test: the review's H1 repro now wins. Check every shipped
  level's Solver result; report any that change.

## 2. Serialization

- QueueCellDto.linkId initialised to -1 so a missing key means "not
  linked" (H2). Check every other DTO int whose 0 is a real value
  (element color, stage color, Tube member color) and initialise it to a
  sentinel that LevelMapper rejects with a message naming the element.
- Tube members after the first keep their Hidden and Locked flags and
  round trip (L4); a Hammer as a later Tube member is reported by the
  validator, not thrown by ColorId.
- Shipped level files stay byte-identical (test).

## 3. Validator (never throws)

New error codes, each with a test:
- LinkGroupLargerThanTrays: a linked group with more members than the
  level's Tray count (D63).
- LinkGroupLargerThanSlots: more members than the Slot count (it can
  never park).
- LinkDeadlock: no launch order empties the Queue. Static check that
  ignores Colours, Ammo and Locks: repeatedly launch any launchable
  front group or single Shooter (D20 rule); if entries remain and nothing
  is launchable, report the groups involved.
- TooManyLocks: more Locks than the stall detector supports (64, a named
  constant shared with StallDetector).
- QueueColumnTooDeep, or lift the limit: StallDetector.MaxAdvance caps a
  column's advance at 31. Either raise the encoding so the limit cannot
  be reached by any valid level, or reject deeper columns with this
  code; report the choice.
- Element bounds checked from X, Y, Width and Height before any Cell
  array is allocated (M2); an element larger than the Board or with a
  non-positive size is an error naming it, never an exception.
- A level that passes the validator never throws during construction or
  play (test: a fuzz-style set of malformed levels, each giving errors,
  none throwing).

## 4. Stall detector

- No park move while the snapshot is in the Finale (M1). Test the
  review's QueueEmpty scenario.
- Search bound: a named constant MaxStallSearchStates. When the search
  visits that many states without a verdict it returns "not stalled"
  (D63: the game goes on rather than ending a level wrongly). Measure the
  largest visited count over every shipped level with every default
  policy and set the constant at least ten times higher; report both
  numbers. Test with a worst-case snapshot that the bound holds.
- Reduce per-state allocation where it is cheap (MembersOf, the group
  list rebuilt per state); report the before and after allocation per
  search on the worst shipped level.
- One shared Key release order comparer used by Sim and StallDetector
  (D35); test that both give the same order.

## 5. Smaller simulation fixes

- L1: a hidden back member of a vertical pair gets ShooterRevealed when
  it launches.
- L2: a Tube's shown Shooter that vanishes at 0 Ammo sends its events in
  an order a view keyed by entry id can follow (report the order chosen;
  test it).
- L7: Coord.GetHashCode is a fixed function of X and Y.
- R2: the static readonly Edge arrays become immutable (ReadOnlyCollection
  or a switch).
- Sim's input switch: an explicit case per InputKind; default throws.
- Launch path allocations (R6): reuse scratch lists and member arrays as
  releasedThisTick does; method-group Sort delegates cached. Report
  allocation per launch before and after.
- Dead code removed: KeyInstance.ReleaseOrder and
  SimState.NextReleaseOrder, the unused EncodeAfterLaunch parameter, the
  unreachable link-dissolve block in QueueState, the redundant CubeCount
  check, PatientPolicy.IsWaitingForParkDelay.
- SimConfigData.TrayCount and SlotCount and the Runtime SimConfig fields
  that mirror them are removed (D63); defaults stay in LevelData.

## 6. Solver

- L3: a parked group is scored only by members with Ammo above 0.
- LevelSolver's default tick budget derived from TicksPerSecond, not a
  literal.
- FrontFirst stays in the default policies and is labelled a baseline
  (D63): its Name or report line says "baseline", and a Timeout under
  FrontFirst is shown as "baseline timeout", not as a level problem.
- RandomPolicy.Name includes the act probability.
- StaticMetrics counts a Hard Pixel by its hit count for the trapped
  remainder (report the effect on shipped levels).

## 7. Tests

- A regression test per fix above.
- PatientPolicy: waits while free Slots are below N; launches when they
  return.
- RandomPolicy: same seed gives the same event list; different seeds
  differ on a level with choices.
- PolicyCandidates and ColorMetrics get direct tests.
- Note in the report that Sim is covered by feature test classes
  (FiringTests, ParkAndLossTests...) instead of one SimTests class.
- Every new engine-free test file is added to the CI compile list
  (ci/LoopBlast.Ci.Tests); the CI level helper gets any new level
  accessor; tests that read level files find the folder in Unity and in
  CI.

## Exit check (owner)

1. Zero compile errors and warnings; Edit Mode tests green, count
   reported; CI green on the PR.
2. Validate All Levels: all OK. Solver Report: Lookahead, GreedyExposed
   and Patient results unchanged except where the report names a level
   changed by D59; FrontFirst shown as baseline.
3. Play a Pipe chain level (dev_pipe_chain and dev_pipe_sizes): a
   recoloured Pipe refills earlier destroyed Cells of its new Colour one
   by one.
4. Level Editor: a link group of 6 on a 5-Tray level shows
   LinkGroupLargerThanTrays.

## Report format

Plain text: files created and modified, each fix with its test, the new
validator codes, the stall search numbers (largest visited count, the
bound, allocation per search before and after), allocation per launch
before and after, levels whose Solver result changed, test count, owner
steps in order, deviations with reasons.

## Resolved during implementation

- D59 refill: RefillBacklog keeps, per later-stage Colour, the destroyed
  Cells in destruction order in fixed arrays (no allocation per tick); a
  serial per Cell skips Cells refilled by anything else. A Pipe catching
  up is not live; RefillPending runs after the inputs and before
  movement, one Cell per Pipe per tick. Cubes of the Colour destroyed
  during the catch-up are appended to the list. Same CubeRefilled events.
- PipeStageColourWithoutCubes was not added: PipeWithoutCubes already
  checks every chain stage (D47); a regression test covers a later stage.
- Sentinels: linkId and every Colour field default to -1; coordinates
  and ids to LevelMapper.MissingValue (int.MinValue), since a negative x
  is a real out-of-bounds case. LevelMapper names the element in every
  rejection. Tube members carry Hidden, Locked and Hammer, written only
  when a later member uses them. Every shipped level file round trips
  byte-identical (test, in CI).
- Element size below 1 or larger than the Board: LevelMapper throws a
  named ArgumentException before any allocation; every owner load path
  (Validate All Levels, Solver Report, Level Editor, level picker, Play
  Level) shows it as a failed level. An element that only sticks out
  still loads and gets ElementOutOfBounds.
- LinkDeadlock: QueueRules.FindDeadlockedLinks launches any unlinked
  front or launchable front group until nothing changes; a greedy order
  is enough because two launchable groups cannot share a column front.
- MaxAdvance: lifted, not rejected. Each column advance has 32 bits; no
  QueueColumnTooDeep code. Search time +3.5 percent on the worst level.
- Stall search: largest visited count over every level file, the default
  policies and Lookahead is 19 (level_024, Random(3)). MaxStallSearchStates
  is 1000, chosen so a search at the bound stays near 2 ms on desktop.
  The worst synthetic snapshot needed 6.6 million states and 26 s before
  the bound. Per state allocation fell from about 2,500 B to 320 B; per
  search on the worst shipped level it rose from 10,400 B to 11,872 B
  (per-cell table, wider state key). The Finale snapshot has no park move.
- Key release order: KeyReleaseOrder.Instance, used by Sim and
  StallDetector. TooManyLocks uses LevelValidator.MaxLockCount = 64.
- L2: a Tube whose shown Shooter vanishes at 0 Ammo and shows its next one
  sends only TubeAdvanced; ShooterRemoved is sent only when the entry
  leaves the Queue. The view lost the vanish flash for that case
  (Module 30).
- Launch allocation per launch tick roughly halved (for example level_001
  721 to 385 B). ShooterGroup owns a member array allocated per group.
- Solver: tick budget TicksPerSecond x 600 s (36,000, unchanged).
  FrontFirst implements IBaselinePolicy; reports print "baseline" and
  "baseline timeout". The parked-group fix (L3) changed GreedyExposed and
  Patient outcomes: level_024, 030 and 043 now lose with SlotOverflow,
  level_036 now wins. D59 alone changed ticks only (level_040, 047,
  dev_pipe_sizes, dev_big40_elements). Lookahead wins all 50 campaign
  levels. Hard Pixel trapped remainder changed on dev_hard, level_012 and
  level_046.
- Exit check 2: Solver Report All Levels does not run Lookahead; its
  results come from the CI level guard.
- Known gaps kept: the Sim constructor's link-span check can still throw
  under an extreme config; a Normal-phase stall search under the
  QueueEmpty trigger does not model the Finale starting during its own
  launches.
- Edit Mode: 2609 tests green; CI green.
