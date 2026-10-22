# Module 03 - Solver

Phase 3 of docs/ROADMAP.md. LoopBlast.Solver (editor and test only):
policies that play a level through the simulation, a runner that
records what happened, static board metrics, and a plain-text
difficulty report. This is what the level editor's live panel (Phase 5)
calls.

Read first: docs/ARCHITECTURE.md section 4; docs/MECHANICS.md section
13; docs/DECISIONS.md D5; the SimState and QueueState surfaces from
Module 02.

## Responsibility

Answer three separate questions about a level, each with its own API:
- Validate: is it well formed (delegates to LevelValidator).
- Playable: does a given deterministic policy reach Won, and how.
- Pressure: how hard is it, from static board structure and from the
  recorded runs.

No search over all tap sequences (D5). Policies are deterministic given
their constructor arguments; RandomPolicy takes a seed.

## Out of scope

Any Unity type. The editor UI (Phase 5). Boosters (Phase 6; policies
never use them). Changing the simulation; if a policy needs state the
sim does not expose, add a read-only property to SimState and say so.

## Files to create

Assets/Scripts/Solver/
- IPolicy.cs
- FrontFirstPolicy.cs
- GreedyExposedPolicy.cs
- PatientPolicy.cs
- RandomPolicy.cs
- PlayOutcome.cs (enum: Won, Lost, Timeout)
- PlayResult.cs
- PlayRunner.cs
- StaticMetrics.cs
- ColorMetrics.cs
- PressureReport.cs
- LevelSolver.cs
- SolverAssemblyInfo.cs: delete (and its test); the assembly has real
  types now. Tell the owner to delete the .meta.

Assets/Tests/
- SimTestHelpers.cs (modify: GreedyFront delegates to
  FrontFirstPolicy so the two never drift)
- SolverSmokeTests.cs: delete; replaced by the classes below
- PolicyTests.cs
- PlayRunnerTests.cs
- StaticMetricsTests.cs
- PressureReportTests.cs
- LevelSolverTests.cs

## Policies

```
public interface IPolicy
{
    string Name { get; }
    IReadOnlyList<SimInput> Decide(SimState state);   // may be empty; never null
}
```

A policy may return more than one input per tick; the runner passes
them to Step in order. Policies read only public SimState/QueueState
surface. "Launchable" below means the sim would accept the input now
(trays, link rule, park delay).

- FrontFirstPolicy: the Module 02 GreedyFront rule, unchanged. If
  FreeTrays == 0 or the phase is not Normal/Finale: nothing. Else the
  lowest slot with CanRelaunch; else the leftmost launchable front group
  that fits the free trays; else nothing. One input per tick.
- GreedyExposedPolicy: prefers shooters that can hit something now.
  Compute ExposureMap once per tick. Candidates = relaunchable parked
  shooters + launchable front groups. Score a candidate by the number
  of currently exposed cubes of its color (for a group, the max over
  members); candidates with score 0 are "blind". Pick the highest
  score; ties: parked before queue, then lower slot / lower column. If
  every candidate is blind: launch the leftmost blind front group only
  if FreeSlots >= 2 (so a parked return cannot overflow immediately),
  else nothing. One input per tick.
- PatientPolicy(int minFreeSlots = 2, int minFreeTrays = 1): like
  GreedyExposed, but it never launches a blind candidate unless
  FreeSlots >= minFreeSlots AND FreeTrays > minFreeTrays after the
  launch, and it never launches anything while a parked shooter with an
  exposed color exists and cannot yet be relaunched (it waits for the
  park delay instead of spending a tray).
- RandomPolicy(int seed, int actProbabilityPercent = 50): each tick,
  with the given probability (System.Random seeded once), picks a
  uniformly random launchable candidate; otherwise nothing. Must be
  deterministic for a given seed and input history.

Name values: "FrontFirst", "GreedyExposed", "Patient(2,1)",
"Random(seed)".

## PlayRunner and PlayResult

```
public static class PlayRunner
{
    public static PlayResult Run(LevelData level, SimConfigData config, IPolicy policy, int maxTicks);
}
```

Runs a fresh Sim to Won, Lost or maxTicks. PlayResult (immutable):
- PolicyName, Outcome, LossReason?, Ticks
- FinaleTick? , WonTick?
- Parks (count of ShooterParked), Launches, Relaunches, InputsRejected
  (count by reason, as IReadOnlyDictionary<InputRejectReason,int>)
- MaxSlotsUsed (peak occupied slots), MinFreeTrays (min over ticks),
  TicksAtZeroTrays, TicksSlotsFull
- StallChecks (how many times the detector ran; needs a counter on
  SimState or an event; add `StallChecked` event to the sim if you must
  and say so)
- Inputs: IReadOnlyList<(int Tick, SimInput Input)> for replay
- Events: IReadOnlyList<SimEvent> (all, in order) - may be large; keep
  it, the editor will show the failing run's timeline.

## StaticMetrics and ColorMetrics

`StaticMetrics.Compute(LevelData level)` returns one ColorMetrics per
palette color plus board-level numbers:

ColorMetrics:
- Color, CubeCount, AmmoTotal (equal by I1), ShooterCount
- ExposedAtStart: cubes of this color that are the first cube on at
  least one ray (any edge, any index) at level start.
- LayerDepth: over all rays that contain at least one cube of this
  color, the minimum number of cubes of OTHER colors before the first
  cube of this color. 0 means exposed at start.
- MaxLayerDepth: the maximum over cubes of this color of the minimum
  (over the four rays through that cube) number of other-color cubes
  in front of it. The deepest cube of the color, by its easiest side.
- FrontAmmo: ammo of the first shooter of this color a player can
  launch (lowest row, then lowest column); 0 if none.
- TrappedRemainder: max(0, FrontAmmo - ExposedAtStart). The ammo that
  shooter would still hold after clearing everything of its color that
  is visible right now (MECHANICS 13).
- TrappedDepth: the LayerDepth of the nearest cube that is NOT exposed
  at start (0 if all exposed).

Board-level: Width, Height, TotalCubes, ColorCount, QueueColumns,
HiddenCount, LinkCount, TrayCount, SlotCount.

Rays are the same ones the sim fires along (ExposureMap / BoardView
semantics); reuse BoardView.FirstCube or add an internal ray walker to
Solver that returns the full ordered cell list of a ray - do not
duplicate the direction rules.

## PressureReport

```
public sealed class PressureReport
{
    public LevelData Level { get; }
    public StaticMetrics Static { get; }
    public IReadOnlyList<PlayResult> Runs { get; }
    public string ToText();
}
```

ToText is plain text, no tables, no box drawing: a header line with
level id, size, colors, queue columns, trays, slots; one line per color
with its metrics; one line per run with policy name, outcome, ticks,
finale tick, parks, max slots used, min free trays, stall checks, loss
reason. Deterministic ordering, invariant culture, LF line endings.
This text is what the editor panel shows and what tests assert on.

## LevelSolver (facade)

```
public static class LevelSolver
{
    public static IReadOnlyList<ValidationError> Validate(LevelData level);
    public static PlayResult Playable(LevelData level, SimConfigData config, IPolicy policy, int maxTicks = DefaultMaxTicks);
    public static PressureReport Pressure(LevelData level, SimConfigData config, IReadOnlyList<IPolicy> policies = null, int maxTicks = DefaultMaxTicks);
    public static IReadOnlyList<IPolicy> DefaultPolicies();   // FrontFirst, GreedyExposed, Patient(2,1), Random(1), Random(2), Random(3)
    public const int DefaultMaxTicks = 60 * 600;
}
```

Pressure refuses (throws ArgumentException listing codes) when Validate
fails, so metrics are never computed for a broken level.

## Tests

- PolicyTests: each policy returns empty on Won/Lost; FrontFirst
  reproduces the Module 02 GreedyFront decisions on TwoColorLevel
  (same inputs log); GreedyExposed prefers an exposed-color parked
  shooter over a blind front group; GreedyExposed does not launch blind
  with FreeSlots < 2; Patient waits for the park delay instead of
  launching blind; Random with the same seed produces the same inputs
  twice, different seeds differ on at least one tick.
- PlayRunnerTests: Level 1 under FrontFirst gives Won at tick 573,
  FinaleTick 331, Parks 2 (locks the Module 02 numbers); Timeout when
  maxTicks is tiny; RingLevel with trays 1 slots 1 under any policy
  ends Lost(Stall); counters (MaxSlotsUsed, MinFreeTrays,
  TicksAtZeroTrays) on a hand-checked small run.
- StaticMetricsTests: on RingLevel: A LayerDepth 0, B LayerDepth 1,
  B ExposedAtStart 0, B TrappedRemainder == FrontAmmo of B; on Level 1:
  both colors LayerDepth 0, ExposedAtStart 30-ish each (compute by hand
  from the grid and assert the exact number), TrappedRemainder for pink
  = 40 - exposedPink (assert exact); a fixture with a single deep cube
  gives MaxLayerDepth equal to its minimum side distance.
- PressureReportTests: ToText is deterministic across two calls; the
  text contains one line per color and per run; a golden-text test for
  Level 1 with FrontFirst only (store the expected text in the test as
  a string literal, LF endings).
- LevelSolverTests: Pressure throws on an invalid level; DefaultPolicies
  has 6 entries with distinct names; Level 1 is Won under every default
  policy (Random may need maxTicks = DefaultMaxTicks; if a Random seed
  loses, that is a finding - report it, do not change the seed to hide
  it).

## Exit check (owner runs in the Editor)

1. Zero errors and warnings; SolverAssemblyInfo.cs and
   SolverSmokeTests.cs removed together with their .meta files.
2. Test Runner, Edit Mode: all green; expect roughly 30-45 new tests.
3. Build Profiles: WebGL and Android compile; LoopBlast.Solver must not
   appear in a player build (it is Editor-only; nothing to do unless a
   Runtime file references it, which would be a compile error there).
4. Copy the Level 1 PressureReport text from the test output into the
   chat.

## Report format

Plain text: files created, modified, deleted; public surface of
IPolicy, PlayResult, StaticMetrics, ColorMetrics, PressureReport,
LevelSolver as C# signatures; test count per class; the Level 1
PressureReport text; any SimState additions you needed; deviations
with reasons; and the Random seeds' outcomes on Level 1.
