# Module 06 - Rules update

Phase 5 of docs/ROADMAP.md, second module. Brings the simulation,
validator and solver in line with the Level 20-129 observations before
the Level Editor is built on them. No new board elements and no file
format change: elements and Locks arrive as optional JSON fields in
Phase 6, which JsonUtility reads as empty when absent, so nothing has to
be reserved now.

Read first: docs/DECISIONS.md D19, D20, D21, D23; docs/MECHANICS.md
sections 2, 5, 5.2, 7, 8; the current QueueLayout, QueueState
(IsFrontGroupLaunchable, FrontGroup), Sim (TryLaunchFromQueue, finale
check), StallDetector (its own launchability check), LevelValidator,
PlayRunner, PlayResult, PressureReport, Layout and OverlayView.

## Responsibility

1. Finale trigger on Slots (D19).
2. One linked group launch rule shared by every caller (D20).
3. Non-adjacent links and more than 4 Queue columns (D20).
4. One Hit Demand function used by the validator and the solver, with a
   solver cross-check on every won run (D21).
5. Loss presentation names "Out of space" and "Locked" (D23).

## Out of scope

Board elements, Keys and Locks, boosters, continue flow, the editor
window, any JSON format change, any change to firing or lap geometry.

## 1. Finale trigger (D19)

- FinaleTriggerRule gets explicit numeric values so the existing asset
  keeps its meaning: RemainingAtMostTrays = 0, QueueEmpty = 1, and a new
  RemainingAtMostSlots = 2 (remaining Shooters, Queue + Slots +
  Conveyor, at most the level's Slot count).
- SimConfigData.DefaultFinaleTrigger and the SimConfig field default
  become RemainingAtMostSlots.
- Assets/Resources/SimConfig.asset: change the line `finaleTrigger: 0`
  to `finaleTrigger: 2` with the file tools. It is a text asset; the GUID
  and the .meta are not touched. Report the line before and after.
- Validator: new code `SlotsExceedTrays` when SlotCount > TrayCount,
  message naming both numbers.

## 2. Link launch rule (D20)

- New pure function, in Core so the validator and the editor can use it
  later: `QueueRules.IsGroupLaunchable(IReadOnlyList<QueueCell> members,
  IReadOnlyList<int> frontRowByColumn)`. True when, for every column that
  holds members, those members occupy exactly the consecutive rows
  starting at that column's front row (no non-member in between, no
  gap). A single unlinked cell is launchable when it is at its column's
  front. This covers: horizontal groups in the front row, vertical pairs
  (front member plus the one directly behind), and blocks every diagonal
  or far link until the columns line up.
- Callers: QueueState.IsFrontGroupLaunchable delegates to it;
  StallDetector replaces its own loop with it (front rows = snapshot
  front index + search advances); PolicyCandidates keeps calling
  QueueState. No other launchability check may remain; grep for one and
  say in the report that none is left.
- Launching a vertical group advances the same column once per member.
  Members board in (column, row) order, so the front member enters the
  Conveyor first; order is OPEN in MECHANICS and this is the stated
  default. ShooterRevealed is emitted only for a cell that becomes the
  new front of a column after all members have left, never for a member
  that is itself being launched.
- InputRejectReason.GroupNotLaunchable doc comment: update to the new
  rule.

## 3. Links and columns (D20)

- LevelValidator: remove the LinkNotChain check, the IsChain /
  ExtendPath helpers and the constant. Links may join any cells.
- QueueLayout.MaxColumnCount: 4 -> 6 (5 seen in the reference; the
  maximum is OPEN, 6 leaves room). Update its doc comment.
- Layout: QueueColumnPitch = SlotPitch, so a 5-column Queue lines up
  under the 5 Slots as in the reference; check that 6 columns of
  QueueBotSize still fit inside the 18-unit reference width and say so.
  QueueView needs no other change; confirm link bars still draw between
  non-adjacent members (a straight bar from centre to centre is fine).

## 4. Hit Demand (D21)

- New pure class in Core: `HitDemand` with
  `int[] PerColor(LevelData level)` (index = ColorId value) and
  `int Total(LevelData level)`. Today it counts Cubes only (each Cube
  1 of its Color). Its XML doc states that every Board Element type adds
  its demand here and nowhere else.
- LevelValidator: AmmoMismatch compares queue ammo with
  HitDemand.PerColor; the message says "hit demand" instead of "cubes".
  CubeCountNotMultipleOf10 is renamed HitDemandNotMultipleOf10 and uses
  the demand. AmmoNotMultipleOf10 stays.
- Solver cross-check: PlayResult gains `int Hits` (number of
  CubeDestroyed events in the run) and `bool HitDemandMatches` (true
  unless the run is Won and Hits != HitDemand.Total). PlayRunner fills
  both. PressureReport.ToText prints one line per run whose
  HitDemandMatches is false, starting with "HIT DEMAND MISMATCH".
  LevelSolver tests assert it is true for level_001 under every default
  policy.

## 5. Loss presentation (D23)

- OverlayView: SlotOverflow shows "Out of space!", Stall shows
  "Locked!", each with the existing Retry button. The LossReason enum
  names and their meaning stay; only the doc comment of Stall gains
  "presented as Locked (D23)".

## Test level

Add Assets/Resources/Levels/dev_links.json for manual checks, valid
under the new rules, 3 or 4 columns, containing:
- a vertical pair in one column, launchable at start;
- a diagonal pair whose front member blocks its column until another
  column is advanced once;
- at least one unlinked Shooter per column so the player can advance.
Keep the board small and two or three colors; I1 must hold. Describe the
queue in the report.

## Tests

Update the tests that encoded the old rules (LinkNotChain cases, the
4-column limit, the cube-count code name, the finale default) rather
than deleting their intent. Add, naming the rule in the test name or a
comment:
- QueueRules: horizontal group in front row launchable; vertical pair
  launchable; vertical pair with a non-member between not launchable;
  diagonal pair not launchable, then launchable after the other column
  advances; 5-member horizontal group launchable; group with one member
  two rows back in another column not launchable.
- Sim: vertical pair launch takes 2 Trays, advances the column by 2,
  front member boards first, no reveal event for a launched hidden
  member; Finale under RemainingAtMostSlots with 6 Trays and 5 Slots
  starts at 5 remaining, not 6.
- StallDetector: a state whose only progress is a vertical pair is not
  a stall; a state blocked only by a diagonal link with nothing else to
  advance is a stall.
- Validator: SlotsExceedTrays; non-adjacent link is valid; 5-column
  queue is valid; 7 columns throws in QueueLayout.
- HitDemand: per color and total for level_001 (90/90, 180).
- Solver: HitDemandMatches true for level_001 and dev_links under the
  default policies; a run built to mismatch (test helper) prints the
  report line.

## Exit check (owner)

1. Zero compile errors and warnings; Edit Mode tests green, count
   reported.
2. `Loop Blast > Dev > Validate All Levels`: 3 levels, 0 invalid.
3. `Loop Blast > Dev > Solver Report All Levels`: no "HIT DEMAND
   MISMATCH" line.
4. `Loop Blast > Dev > Play Level...` > dev_links: the vertical pair
   launches together; the diagonal front member does nothing when
   tapped until the other column is advanced; the Queue lines up under
   the Slots.
5. Inspector check of Assets/Resources/SimConfig.asset: Finale Trigger
   shows RemainingAtMostSlots.
6. WebGL build: not needed (no Editor-only code in runtime, no asmdef
   change).

## Report format

Plain text: files created and modified, the SimConfig.asset line before
and after, the dev_links queue, confirmation that no other
launchability check remains, test count, owner steps in order,
deviations with reasons.

## Resolved during implementation

- Test fixtures default Slots to the Tray count; tests that need more
  Slots than Trays became hand-built StallDetector snapshots, and
  assertions that counted spare Slots were adjusted with their intent
  kept.
- Solver PlayResult carries InternalsVisibleTo("LoopBlast.Tests") so a
  test can build a mismatching run. The mismatch line is
  `HIT DEMAND MISMATCH run <policy> hits <n> demand <m>`, printed after
  the run lines (PressureReport.HitDemandMismatchPrefix).
- QueueRules returns false for an empty list and throws for a member
  column outside the front-rows list. Reveal checks run after the last
  member of a column has left; horizontal groups keep the old event
  order.
- StallDetector's state encoding grew with MaxColumnCount; Trays plus
  Slots up to 34, the validator caps them at 20.
- UnusedColor and EmptyBoard still count Cubes.
- dev_links: 3 columns; column 0 a vertical A10/B10 pair over G10;
  column 1 B10 (diagonal link to column 2 row 1) over G10; column 2 A10,
  B10, G10. All six default policies win. dev_lose still loses under
  FrontFirst and Random(2).
- Found in play, fixed in the same branch: linked members ride as a
  rigid unit. TraySpacingTicks became TrayGapUnits (lap units, default
  100); a follower enters exactly one gap behind the member ahead; a
  member that reaches lap end keeps advancing past LapUnits without
  firing, and continues lapping from (position - LapUnits) if the Finale
  starts. The segment it is in at that moment counts as newly entered.
  A group longer than one lap is rejected by the Sim constructor. The
  view moves arrived members down a 1.7-unit exit stub; with a 2.1-unit
  gap the leader briefly waits at the stub end (visual only, Phase 7).
- Found in play, fixed in the same branch: a Shooter vanishes on the hit
  that spends its group's last Ammo, mid-lap; its Tray returns that
  tick. Level 1 FrontFirst: won 573 -> 415, Finale 331 -> 207, parks
  2 -> 0. Level 1's tutorial beat (a single launched Shooter parks with
  Ammo left) still holds for a human launching one Shooter.
