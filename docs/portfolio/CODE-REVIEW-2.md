# Loop Blast - Independent Code Review

> Kept for reference. Since this review CI with coverage was added and the
> Meta core merged, so its "no CI" and "Meta placeholder" notes are out of
> date. Findings not already planned are listed in docs/ROADMAP.md, Phase 8
> (Second code review).

Date: 2026-11-04. Scope: Assets/Scripts (all assemblies), Assets/Editor,
Assets/Tests, docs/. Read only: no code, test, level or docs file was
changed.

How findings were checked:
- The engine-free assemblies (Core, Simulation, Solver, Meta, Platform)
  plus Serialization were compiled outside Unity in a scratch .NET 8
  project. A small UnityEngine shim stood in for JsonUtility and
  Resources: Newtonsoft with JsonUtility's rules (public fields only,
  missing fields keep their default, no null arrays).
- The 54 test files that need no Editor or Runtime types were compiled
  against them: 889 tests ran.
  - 884 passed.
  - 5 failed, all because of the harness, none because of the product:
    - two compare JsonUtility's exact output and exception type;
    - two check assembly names (everything compiles into one assembly in
      the harness);
    - one depends on the working directory, and passes once the path
      resolves.
- Throwaway probe tests (outside the repo) reproduced the bugs marked
  VERIFIED below. They also ran the solver over all 55 level files.
- Findings marked READ were checked by reading the code but could not be
  executed (Unity-only code, or no repro written).

Severity: High = a valid-looking level or normal play can produce a wrong
outcome. Medium = wrong outcome needs unusual data or settings, or a real
risk on device. Low = robustness, clarity, cost.


## 1. Bugs and risky code

### H1. A Pipe colour chain can make a validated level unwinnable (VERIFIED)

Where:
- Sim.cs:1432-1457 (RefillFromPipe)
- BoardView.cs:474 (AdvancePipeStage)
- LevelValidator PipeWithoutCubes, which is only checked at level start

A Pipe stage drains only when a Cube of that stage's Colour is
destroyed. If every Cube of a later stage's Colour is gone before the Pipe
reaches that stage, the stage can never drain. The Pipe stays, the Board
is never clear, and that Colour's last Shooter laps with Ammo it can never
spend. The stall check then ends the level as Lost(Stall). This breaks I3
(all Ammo spent == Board cleared == won) on a level the validator accepts.

Repro (probe test, uses SimTestHelpers):
- Board, 10 wide:
  - three empty rows holding a PipeChain at (0,0) with stages A10 then B10;
  - a row of 10 A;
  - a row of 10 B at the bottom.
- Queue: one column "B10 A10 A10 B10", trays 1.
- Validator: 0 errors.
- With one Tray and one column there is only one possible play order:
  1. B10 clears the 10 B.
  2. A10 destroys 10 A. The Pipe refills them and moves to its B stage,
     but there are no B Cubes left.
  3. A10 clears the A row.
  4. B10 has nothing to hit.
- Result: Lost(Stall) at tick 407 with 30 of 40 hits made. No sequence of
  taps can win.

The reference's unexplained "refill earlier destroyed Cells after a
recolour" (OQ13) may be what prevents this there. The fix is the owner's
call (spec gap):
- a validator or solver rule that rejects chains whose later Colours can
  be cleared early;
- or a sim rule that skips a stage whose Colour has no Cubes left on the
  Board;
- or the OQ13 behaviour.

The campaign levels are not affected today: every level is won by
GreedyExposed and Patient. But this only holds because no policy happened
to clear a later stage's Colour early. Hard drafts that use chains can hit
it in human play.

### H2. A missing "linkId" in JSON silently links every Shooter (VERIFIED)

Where: LevelMapper.cs:123 treats only -1 (NoLinkId) as "not linked", and
QueueCellDto.linkId (LevelDto.cs:202) has no initializer. JsonUtility
leaves a missing int at 0, so every cell written without "linkId" joins
link 0.

Repro:
- Write LevelBuilder's default level (6 Shooters, no links).
- Strip every "linkId" key, read the file back, map it.
- Result:
  - 1 link containing all 6 Shooters;
  - validator: 0 errors;
  - GreedyExposed: Lost(Stall) at tick 330.
- With exactly one cell missing the key, QueueLayout instead throws
  "Link 0 has only one member", which points at the wrong cause.

All 55 files in Resources carry the key, so nothing is broken today. The
risk is in the pipeline: hand-written or chat-drafted JSON (D57). A
missing ElementDto.color likewise becomes Colour 0 silently.

Fix ideas:
- initialise linkId = -1 in the DTO, which JsonUtility respects;
- or reserve 0 as "none".

Add a regression test for whichever is chosen.

### H3. The validator accepts linked groups that can never launch (VERIFIED)

Where: LevelValidator (no group-size or link-deadlock rule) and
Sim.cs:77-86 (only the span check).

Both cases below pass validation (0 errors) and are lost by Stall
without the player doing anything wrong:
- (a) A group with more members than the Tray count. Probe: trays 2,
  slots 2, a horizontal link of 3. Lost(Stall) at tick 330. A group larger
  than the Slot count can also never park, so it always overflows if it
  comes back with Ammo.
- (b) Interlocked links. Link 0 = (0,0)+(1,1), link 1 = (1,0)+(0,1). Each
  group waits for the other column to advance. Lost(Stall) at tick 356.

D20 removed the adjacency rule but kept "one Tray per member". The
validator never turned that into a check. Whether (a) should be an error
or a warning (Add Tray can rescue it) is a spec decision.

### M1. Stall detector misses a Finale soft-lock under FinaleTrigger.QueueEmpty (READ)

Where: StallDetector.cs:476-481 allows the "park" move in every phase,
but in the Finale the exit is closed.

With the default trigger (remaining <= Slots <= Trays) parking can never
unlock anything, so the default game is safe. Under QueueEmpty, which is
a selectable SimConfig option, a scenario like this can lap forever:
- Trays 1, Slots 2.
- A blind Shooter holds the only Tray.
- A useful Shooter sits in a Slot.

The search "parks" the blind one, relaunches the useful one and reports
"not stalled". This is the MECHANICS 7.1 soft-lock that D15 promises to
end.

Fix: skip the park move when the snapshot phase is Finale.

### M2. Validator never-throws contract has holes; construction throws unhelpful exceptions (VERIFIED, partly READ)

- BoardElement.cs:354 allocates `new Coord[width * height]` with
  unchecked int math. The results depend on the size:
  - A 65536x65536 Ice wraps to 0. Probe: LevelBuilder.WithIce(0,0,65536,
    65536,10).Build() throws IndexOutOfRangeException during
    construction, not an ArgumentException naming the element
    (CONVENTIONS: "invalid level data throws with a message naming the
    offending element").
  - 50000x50000 goes negative and throws OverflowException.
  - Large valid products allocate gigabytes.
  - Only a hand-edited file can get there. Fix: check bounds from
    X/Y/Width/Height before allocating.
- StallDetector.cs:352 throws ArgumentException beyond 64 Locked Shooters
  (one ulong of lock bits). The validator does not cap Locks, so a 65-Lock
  level validates and then throws at the first stall check mid-play (READ).
- The same file's MaxAdvance (StallDetector.cs:39, 31 rows) silently caps
  how far a column can be advanced in the search. A column with more than
  31 zero-Ammo or Hammer entries in front of a useful Shooter could be
  reported stalled when it is not (READ, unlikely with the current
  content).

### M3. Stall search cost is unbounded and runs on the main thread (READ, measured on real content)

Where: StallDetector.cs:426 (BFS, no state cap); Sim.cs:1543 calls it
after every park, launch and idle lap.

The search explores the product of per-column advances, up to 20 group
bits (Add Tray raises Trays to 10) and the lock bits. It also allocates
per state: MembersOf at :783 builds `new[]{cell}`, and BuildGroupList
recomputes every state.

On the shipped content this is cheap. The probe ran 23 complete policy
games per level over all 55 levels, each with many stall checks, and the
slowest level (level_024) took 850 ms in total on desktop .NET. A
crafted 5-column, many-row level with full Slots could still freeze a
WebGL frame, and no test bounds it.

Suggested test: a worst-case Snapshot (InternalsVisibleTo is in place)
with an assertion on the number of visited states.

### M4. Runtime: Bots jump back on the frame the level ends (READ, confident)

Where:
- SimDriver.cs:29 returns Alpha = 0 once IsRunning is false.
- GameView.RefreshContinuous (GameView.cs:532) then drops the
  `alpha * Speed` offset.

Every Bot on the Conveyor steps backward by up to one tick of travel on
the Won/Lost frame.

Fix: freeze the last alpha.

### M5. Runtime: sim time is dropped below 15 fps (READ, design)

Where: SimDriver.cs:15, MaxStepsPerFrame = 4.

Any frame longer than about 66 ms loses simulated time. The game slows
down instead of catching up. There is no spiral, and determinism is
safe, because outcome depends on ticks only. On a weak phone browser,
during a GC pause or on the 220 ms first-build frame (D55), the game runs
slower than real time.

This is a defensible choice. It should be a named config value with a
recorded decision (see R3).

### L1. Hidden back member of a vertical pair launches without ShooterRevealed (READ, suspected)

Where:
- Sim.cs:296-323;
- QueueState.RevealFronts (QueueState.cs:627), which reveals only
  column fronts.

ShooterLaunched carries the true Colour, but no reveal event is sent for
that entry. Check that the view does not draw a "?" riding the Conveyor.

### L2. A Tube entry gets ShooterRemoved and then TubeAdvanced (READ, suspected)

Where: QueueState.cs:378-379 and 407.

When a Tube's shown Shooter vanishes at 0 Ammo, the same entry id
receives ShooterRemoved and then TubeAdvanced. A view keyed by entry id
could drop the Tube's Bot. Worth one test.

### L3. Solver scores a parked group by spent members (READ)

Where:
- PolicyCandidates.cs:83-86 takes the max exposed count over all
  members, including 0-Ammo members.
- The Queue branch at :110 skips 0-Ammo members.

A parked pair whose spent member's Colour is still exposed is relaunched
as if it were useful. This skews GreedyExposed and the Pressure numbers.

Fix: require Ammo > 0, as the Queue branch does.

### L4. Round trip loses Tube member flags (READ)

Where: LevelMapper.cs:148 and :269 read and write only color and ammo for
Tube members k >= 1.

Hidden and Locked flags on later members are lost. A Hammer as a later
member cannot be read back, because color -1 throws in ColorId. Both are
invalid levels, but the validator never gets to say so when they come
from a file.

### L5. Editor: number font deleted before its replacement exists (READ, suspected)

Where: BuildGameplaySprites.cs:463-479.

If CreateFontAsset or TryAddCharacters fails, the
InvalidOperationException at :478 is outside the try at :101-108. The
project is left with no number font. The rebuild also gives the font a
new GUID, so anything that references it directly would break.

Fix: build first, then swap.

### L6. Editor smaller items (READ)

- DraftRecovery.Read (DraftRecovery.cs:113) catches only IO, Argument
  and Format exceptions. Anything else thrown while rebuilding the draft
  aborts the window's OnEnable before its update and reload subscriptions
  are made, on every reload. Catch all exceptions there and delete the
  bad file.
- PixelImport.cs:82-99: the nearest palette entry wins ties silently. A
  pixel within tolerance of two entries is not flagged. That falls short
  of the "flagged, never silently merged" rule when two palette shades
  are closer together than the tolerance (24).
- Undo history is lost on every domain reload. Only the draft is
  recovered.

### L7. Latent determinism risk: Coord.GetHashCode (READ)

Where: Coord.cs:43 uses HashCode.Combine, which is randomly seeded per
process.

Nothing iterates a Coord-keyed HashSet or Dictionary in a way that
reaches outcomes today: the BFS only does lookups, and ExposureMap sorts.
A future `foreach` over one would make event order differ between runs
and between the editor and a build.

Fix: a fixed hash such as `X * 397 ^ Y`.

### Observation: FrontFirst never finishes 8 levels

The solver probe over all levels gave:
- GreedyExposed and Patient(2,1): won all 55.
- FrontFirst:
  - hit the 10-minute tick budget (Timeout) on level_010, 018, 020, 034,
    038 and 040 and on dev_perf;
  - lost by Stall on level_027.

A Timeout means the level was not dead, so the stall detector was right
to stay quiet, but the policy cycles. That makes sense for a naive
policy. Still, the editor's Pressure readout shows "Timeout" for a
quarter of the Hard levels, which says more about the policy than about
the level. Either drop FrontFirst from the default set or label it
"baseline".


## 2. Rule violations (CLAUDE.md, CONVENTIONS.md)

Clean areas, checked:
- No UnityEngine, Mathf, Debug, UnityEngine.Random or wall-clock reads
  in the pure assemblies. All five asmdefs have noEngineReferences.
- Solver is Editor-only (includePlatforms Editor) and nothing in
  Runtime references it.
- No float crosses a tick boundary: integer ticks, and lap position in
  integer units (UnitsPerTick 10).
- No LINQ in Sim.Step or the solver.
- Every editor `+=` (EditorApplication.update, playModeStateChanged,
  beforeAssemblyReload) has its `-=`. Runtime has no C# event
  subscriptions at all; callbacks are constructor-injected delegates.
- No PlayerPrefs, GameObject.Find, SendMessage, threads or file writes in
  Runtime.
- No .meta files written by tooling.
- Menu commands compare before saving and re-read the file from disk.

Violations, worst first:

R1. Mutable statics in Runtime.
- SpriteLibrary.cs:64-151: about 30 `private static` textures, sprites
  and materials, plus `Art { get; private set; }`. They are set in
  Initialize and nulled in Release.
- This is a global service every view reaches, which breaks "No mutable
  statics anywhere", and it is the first thing a reviewer will see.
- Fix: an instance created by GameBootstrap and passed down.

R2. Static readonly arrays.
- ExposureMap.cs:14, PolicyCandidates.cs:38 and StaticMetrics.cs:15 are
  `static readonly Edge[]`.
- They are never written, but the arrays themselves are mutable.
- Fix: a ReadOnlyCollection or a switch.

R3. Magic numbers and tunables in code instead of config.
- Animation durations in Layout.cs that belong in EffectsConfig:
  - BeltSpeedTweenSeconds at :177, the Finale tween that MECHANICS 8
    calls a tunable;
  - PipeRefillFlightSeconds at :102;
  - ShuffleLerpSeconds at :477;
  - RejectShakeSeconds at :481;
  - HandPulsePeriodSeconds at :490;
  - TubeFadeSeconds at :565;
  - KeyFadeSeconds at :584;
  - AutoRestartDelaySeconds at :716.
- SimDriver.MaxStepsPerFrame = 4 (see M5).
- LevelSolver.cs:16 `DefaultMaxTicks = 60 * 600` hardcodes the tick
  rate. Fix: derive it from config.TicksPerSecond.
- Curve-shape literals: EffectCurves.cs:111, LinkConnectorView.cs:54
  (0.75f) and SnakeStrip.cs:87.

R4. The view diffs state.
- QueueView.StartShifts (QueueView.cs:220-236) compares each entry's
  last drawn row with the current QueueState to decide which Bots slide.
- BoardRenderer reads BoardView to decide whether a Cube pops in as a
  refill (around :655).
- CONVENTIONS says the view never diffs state. Both cases should come
  from event payloads.

R5. A config value that does nothing.
- SimConfigData.TrayCount and SlotCount, and the Runtime SimConfig
  fields, are never read by Sim, because the level's values are used
  (Sim.cs:93-94).
- Only a smoke test reads them.
- Fix: remove them, or document them as defaults for the editor.

R6. Allocations in Sim.Step paths. A steady tick allocates only the event
records, which D55 measured at about 84 B/frame and accepted. Each launch
allocates more:
- Sim.cs:299 member array, plus its clone in ShooterGroup;
- QueueState.cs:208 GroupOf does ToArray plus AsReadOnly. It is also
  called on every Queue event by QueueView.Refresh and in Sim.cs:266 and
  407;
- four scratch Lists at Sim.cs:317-320;
- two bool[] and a List in QueueState (:311, :403, :348).

Two more allocation sources:
- Method-group delegates allocated on every call: Sim.cs:687
  `Sort(CompareByLapProgress)` and :857 `Sort(CompareByReleasePosition)`.
- Each stall check builds a Snapshot, a QueueLayout, two ExposureMaps
  and the BFS sets.

None of this matters at 60 ticks/s in play. It does matter for solver
throughput (55 levels x 23 runs today) and for GC spikes on WebGL.
Reusing member scratch lists, as releasedThisTick already does, removes
most of it.

R7. Hot-loop parsing in Runtime.
- `SpriteLibrary.ParseHex(palette[i].Hex)` runs twice per frame per
  Conveyor Bot: BotView.Apply and GameView.RefreshGlow (GameView.cs:727).
- It also runs on every shot (:749) and in about 8 BoardRenderer paths.
- It probably does not allocate, but it parses strings in a per-frame
  loop. Fix: cache a Color[] palette in Build.

R8. Lazy creation of GameObjects mid-play.
- BoardRenderer.AnimateRefills creates refill flight sprites lazily
  (MakeTinted).
- QueueView.cs:199-202 grows barPool with `new LinkConnectorView` on
  Queue events.
- Everything else is pre-pooled. D52 says nothing is instantiated during
  play.


## 3. Design and maintainability

Largest units:
- LevelEditorWindow: about 3,900 lines over 7 partial files.
- Sim.cs: 1,551 lines.
- LevelValidator: 1,173.
- BoardRenderer: 1,126.
- Layout: 1,085.
- StallDetector: 930.
- GameView: 886.
- LevelJson: 833.

Sim.cs mixes about ten concerns. Natural seams:
- booster resolution (Hand, Shuffle, Super Shooter, DeductAmmo,
  RemoveZeroed; about 400 lines);
- key flow;
- element hits (Fire, RefillFromPipe, RetractDoor);
- overlays (Ice, Hammers, Plank).

Largest methods:
- StallDetector Search.Run, about 130 lines;
- Sim.DeductAmmo, about 97;
- Snapshot.From, about 85;
- Sim.Fire, about 78.

GameView is the Runtime god object: event router, booster input mode,
Super Shooter flyover, zoom and result reveal. BoardRenderer owns every
element family and wants one renderer per family.

Duplication that can drift:
- D35 Key release order is implemented twice: Sim.cs:903
  CompareByReleasePosition and a lambda in StallDetector.cs:237. If one
  changes and the other does not, the sim and the stall detector
  disagree silently. This is the most dangerous duplication; share one
  comparer.
- Per-Colour Ammo summing in LevelValidator.cs:217-226, :892 and
  StaticMetrics.cs:130-162, with different Hammer and Tube handling.
- CountWithAmmo, IsSpent and IsAllZero near-copies in Sim, QueueState
  and StallDetector.
- LevelJson.cs:545-700: about 11 "LevelWithoutX" mirror DTOs, used to
  leave optional keys out under JsonUtility. Every new optional field
  multiplies them, and the branch order decides which keys survive. This
  is the most fragile file in the repo.
- The editor's DraftSnapshot DTOs are a second serialization of the
  level model.
- Editor LevelCatalog and Runtime RuntimeLevelCatalog each keep their
  own level list.
- Reject-shake formula: BoardRenderer.cs:762 and QueueView.cs:493. Link
  bodyHalf: GameView.cs:860 and QueueView.cs:767.

Dead or misleading code:
- KeyInstance.ReleaseOrder and SimState.NextReleaseOrder: written, never
  read.
- StallDetector EncodeAfterLaunch: unused parameter oldList (:829).
- QueueState.cs:432-449: the link-dissolve block is unreachable, because
  groups always leave whole.
- Sim.cs:480 board.CubeCount check is redundant.
- PatientPolicy.IsWaitingForParkDelay is dead since D28.
- BotView.ShowSuper(Vector2, float) has no callers.
- Sim.cs:230 sends any unknown InputKind to TryUseSuperShooter through
  `default:`. Make that case explicit and throw in default.

Other:
- StaticMetrics counts a Hard Pixel of N hits as one "cube", so the
  trapped remainder is underestimated on Hard Pixel levels.
- RandomPolicy.Name omits the act probability.
- QueueView keeps about a dozen parallel per-entry arrays (:39-70); a
  per-entry struct would read better.


## 4. Test gaps

Size:
- About 1,720 Edit Mode tests (1,692 [Test]/[TestCase] attributes plus
  about 19 [TestCaseSource] methods). This is an estimate; Unity was not
  run. The last owner-reported count is 1,800 green.
- 884 of them were run outside Unity and passed (see top).
- No [Ignore], [Explicit], Assert.Pass or commented-out tests.

What is strong:
- Determinism: DeterminismTests replays recorded logs, including one
  with every booster and seeded Shuffles, and compares full event lists.
- LevelValidatorTests: 113 tests, including Validate_EveryLevelInResources
  (:307).
- StallDetectorTests: 45 tests, covering rings, Tubes, links, locks,
  Hammers and Planks.
- Editor core: ElementTools 50, QueueTools 44, BoardTools 33.

Gaps, in priority order:
1. No regression tests for H1-H3 above (Pipe chain early clear, missing
   linkId, group larger than Trays, interlocked links).
2. No worst-case stall test that bounds cost or visited-state count
   (M3), and no test at the MaxAdvance and MaxLocks limits.
3. No CI. There is no .github folder, workflow or GameCI config;
   tests run only by hand in the Test Runner. The pure assemblies
   already build and test under plain .NET 8, so a GitHub Actions job
   needs no Unity licence. A GameCI job could follow for the Unity-side
   tests.
4. Sim has no SimTests class. It is covered by feature-named classes
   (FiringTests, ParkAndLossTests, FinaleTests and others), which is a
   reasonable deviation from "one test class per production class" but
   should be written down.
5. PatientPolicy and RandomPolicy have no dedicated tests:
   - that Patient waits when free Slots < N;
   - that the same seed gives the same outcome;
   - that different seeds differ.
   PolicyCandidates and ColorMetrics have no direct tests.
6. Editor menu commands have no tests: SceneSetup, BuildGameplaySprites,
   AudioImportSettings, the Defaults commands. Their compare-and-plan
   parts could be extracted as pure functions. LevelEditorWindowTests
   has one test.
7. Meta and Platform have nothing to test yet; they are placeholder
   assemblies (MetaAssemblyInfo, IClock).
8. Runtime has many pure-helper tests (layout, curves, paths) but no
   Play Mode smoke test. ARCHITECTURE 9 asks for one.


## 5. Five questions a senior reviewer at a mobile studio would ask

1. "Is the simulation really deterministic, and what does that buy you?"
   - Yes, on the evidence:
     - integer ticks;
     - lap position in integer sub-units;
     - no floats across ticks;
     - seeded System.Random only in the Shuffle seed and the solver;
     - no LINQ or unordered iteration that reaches outcomes;
     - four replay tests that compare full event lists.
   - What it buys today: the solver and the game run the same code, and
     a bug report can be a level id plus an input log.
   - Caveats: Coord's hash is per-process random (L7), harmless today,
     and the Runtime driver drops time on slow frames (M5). Neither
     changes the outcome for a given tap log.
   - Server-side validation of scores would be the next step and is not
     built.

2. "What does it cost on a mid-range Android phone, and where are the
   spikes?"
   - Measured (D55): Galaxy A72 in Chrome about 60 fps, worst frame
     18-19 ms in play; 37-62 draw events; zero per-frame view GC after
     the SetText fix; about 84 B/frame of sim events while firing; 15.1 MB
     Brotli build.
   - Known spikes:
     - the 220 ms first level build;
     - about 50 ms per restart;
     - stall checks, which run synchronously on park, launch and idle
       laps with no state cap (M3);
     - a couple of lazy instantiations (R8).
   - No native Android build or device profiler run exists yet (D54).

3. "How do you know a level is fair, and how hard it is?"
   - Fair means: validator, then GreedyExposed and Patient both win with
     Ammo spent equal to Hit Demand, and the stall detector ends dead
     states.
   - Difficulty is the win rate of seeded Random policies against tier
     bands (D58: Normal 40-80%, Hard 10-30%, Very Hard 2-10%), plus
     Pressure metrics (max Slots used, ticks with Slots full, layer depth,
     trapped remainder).
   - Honest gaps:
     - This review found valid levels that no play can win (H1) or that
       lock at once (H3).
     - The Random policy plays far worse than a person (the D58 lesson),
       so the bands are a proxy, not a measurement of players.
     - FrontFirst times out on 8 levels.
   - Real play-testing is still the final gate.

4. "How would this grow into a live game: hundreds of levels, remote
   tuning, events, A/B tests?"
   - The level format is versioned JSON (formatVersion 1), diffable, and
     validated in batch (Validate All, Solver Report All). Tunables live
     in SimConfig and EffectsConfig assets.
   - That is a good base, but:
     - levels ship inside Resources, with no remote loading;
     - Meta (coins, hearts, boosters, progression, events) and Platform
       (save, ads, analytics) are only interfaces and placeholders so far
       (Phase 8 not started);
     - boosters run from a dev setting (D34).
   - The engine-free Meta design (rules plus an injected clock, ARCHITECTURE
     5) is the right shape for live-ops, but it is not code yet.

5. "How is this tested, and would it survive a team?"
   - About 1,720 Edit Mode tests cover every rule module, a determinism
     replay and every level file.
   - The pure assemblies compile and pass outside Unity, which makes fast
     CI cheap. No CI exists today.
   - For a team the friction points are:
     - Sim.cs (1,551 lines) and GameView/BoardRenderer as change
       hotspots;
     - the mirror-DTO ladder in LevelJson;
     - two copies of the Key release order;
     - SpriteLibrary's static state.
   - The docs/ design record (57 decision entries, D1-D58, a module
     spec per feature,
     "Resolved during implementation" sections) is the strongest
     team-readiness signal in the repo.
