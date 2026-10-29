# Module 18 - Shooter Tube

Phase 6 of docs/ROADMAP.md. A Queue cell that holds several Shooters
and shows only the front one, with the number still inside below it
(D41, D45).

Read first: docs/MECHANICS.md section 5.4; docs/DECISIONS.md D17, D19,
D20, D29, D35, D40, D41, D43, D45; the Resolved sections of Modules 09,
12, 16 and 17; the current ShooterDef, QueueLayout, QueueEntry,
QueueState, QueueRules, LevelValidator, HitDemand (I1 sums), LevelDto,
LevelMapper, LevelJson, Sim (launch, Hand, Shuffle, Super Shooter,
Finale, settle), SimEvent, StallDetector, PolicyCandidates, the Level
Editor core and window (queue grid, cell popup, right-click menu,
QueueTools, QueueGenerator, DraftShooter, DraftSnapshot), QueueView.

## Responsibility

- Tube data in Core, JSON, validator.
- Queue behaviour: the shown Shooter launches like any front entry; the
  next one comes out in the same cell; the last one becomes an ordinary
  entry and the Tube is gone.
- Boosters, Finale, stall check and solver aware of Tubes.
- Editor and view.

## Out of scope

Ice Block (Module 19), Pipe colour chains (Module 20); final art.

## Core

- A Queue cell holds either one ShooterDef or a Tube: an ordered list of
  2 or more ShooterDefs, the first one shown. Report the shape (for
  example a `TubeContents` list on the cell, empty for ordinary cells).
- Validator, new codes: TubeTooShort (fewer than 2 Shooters),
  TubeLinked, TubeLocked, TubeHidden (the Tube cell or any Shooter in it
  linked, Locked or hidden).
- I1 and HitDemand sums include every Shooter in every Tube; I1a
  (multiples of 10) applies to each.

## Serialization

- Queue cell DTO gains an optional `tube` list of { color, ammo } in
  order (the first one shown); written only when the level has a Tube,
  so existing files stay byte-identical (mirror classes or splice;
  report which).

## Simulation

- QueueEntry for a Tube holds the remaining list; the shown Shooter is
  its first element. Launch, Hand and the link rule see only the shown
  Shooter.
- When the shown Shooter leaves (launch or Hand), the next one comes
  out in the same cell; the column does not advance. Event
  TubeAdvanced(Tick, EntryId, ShownColor, ShownAmmo, RemainingInside).
  When the last one comes out the entry becomes an ordinary entry
  (TubeEmptied or a field on TubeAdvanced; report which).
- Hand picks only the shown Shooter; a hidden Tube Shooter is never a
  target (no reject reason needed, the view does not offer it).
- Shuffle leaves a Tube cell in place and does not reorder its contents.
- Finale (D19): every Tube Shooter counts as remaining.
- Super Shooter (D45, ASSUMED): the Queue deduction reaches a Tube in
  front-to-back order, then takes from the shown Shooter first and the
  hidden ones in order (ShooterAmmoChanged per changed Shooter; report
  how hidden ones are identified). A shown Shooter at 0 follows the
  unlinked settle rule (in the front row it vanishes and the next comes
  out); hidden ones at 0 are skipped when their turn comes, without
  being shown.
- StallDetector: a Tube is a column segment whose Shooters come out one
  by one in the same row; model it so launches from it are exact.
- PolicyCandidates: only the shown Shooter is a candidate.

## Level Editor

- Right-click menu on a Queue cell: "Make Tube" turns an ordinary cell
  into a Tube with that Shooter as its only member (temporarily valid
  only in the draft; the validator line shows TubeTooShort until a
  second member is added). Making a Tube clears hidden, Locked and link
  on that cell with a message, like Locked does.
- A selected Tube shows a small list panel under the queue grid:
  members in order with colour and Ammo fields, Add (copies the last
  member), Remove, Up, Down. Each change is one undo step. A Tube left
  with one member turns back into an ordinary cell.
- Queue grid: a Tube cell shows the shown Shooter and the number inside
  below it (placeholder "T" mark is fine).
- QueueGenerator does not keep Tubes (like Locks; the validator/I1 lines
  show the effect).
- DraftShooter / DraftSnapshot carry the list.

## View

- QueueView: a Tube cell as a darker rounded box with the shown Shooter
  on top and the count below. On TubeAdvanced the next Shooter pops up
  (short scale-in, named constant, about 0.2 s) and the count updates.
  When the Tube empties, the box disappears and the last Shooter stays
  as an ordinary entry.
- Hand mode: only the shown Shooter pulses.

## Test level

Assets/Resources/Levels/dev_tube.json: inspired by Level 171. Two
columns that each hold a Tube of 4-6 Shooters, and one column with an
ordinary Shooter in front of a Tube and another behind it. I1 holds;
all default policies win. dev_ levels are test fixtures; do not save
edits to them.

## Tests

- Validator: each new code; I1 with Tube members.
- Serialization: round trip; old files byte-identical.
- Simulation: launch from a Tube shows the next in the same cell; the
  column advances only after the last; entries behind wait; Hand on the
  shown one; Shuffle leaves the Tube; Finale count; Super Shooter
  deduction into a Tube and the skip of hidden 0 members; determinism
  replay.
- StallDetector: a column with a Tube.
- Solver: dev_tube with HitDemandMatches.
- Editor core: Make Tube, add, remove, reorder, back to an ordinary
  cell, undo, snapshot round trip.

## Exit check (owner)

1. Zero compile errors and warnings; tests green, count reported.
2. Validate All Levels: all OK, including dev_tube. Solver Report: no
   HIT DEMAND MISMATCH.
3. Level Editor: make a Tube, add and reorder members, remove down to
   one (it turns back), undo.
4. Play dev_tube: the shown Shooter launches and the next pops up in the
   same cell with the count dropping; the column moves only after the
   last; Hand pulses only the shown one; Shuffle leaves the Tube.
5. WebGL build: needed.

## Report format

Plain text: files created and modified, the Tube data shape and JSON,
the new events and validator codes, how the stall detector models a
Tube, the Super Shooter deduction into a Tube, named constants, test
count, owner steps in order, deviations with reasons.

## Resolved during implementation

- Plan answers: Tube files write the full JSON shape ("locked" and
  "tube" on every cell, all element keys, "elements": [] when empty)
  with one new level mirror class, files without a Tube unchanged;
  Hidden, Locked and Link are disabled on a Tube cell and "Link
  selected" refuses when a Tube is selected; Tube members count in the
  StaticMetrics Ammo total and Shooter count while only the shown
  Shooter can be front-most; members inside at 0 are skipped silently
  and a Tube with only 0 members left leaves with QueueChanged.
- QueueCell.TubeContents (empty for ordinary cells, Shooter = member
  0); the tube list is the JSON source of truth. QueueEntry keeps one
  Id for the Tube's life; TubeAdvanced with RemainingInside 0 means the
  entry is ordinary (no TubeEmptied event). ShooterAmmoChanged gained a
  trailing TubeIndex (0 = shown or ordinary). StallDetector expands a
  Tube into consecutive ordinary rows (exact for launches, the link
  rule and Key pairing).
- View after playtest: a "sleeve" design (full-size Shooter, light
  pocket with a rim, a stripe in the next member's colour, an "xN"
  counter, the next Shooter sliding up out of the pocket, a fade when
  the Tube empties). Placeholder; may change in Phase 7.
- Committed as four commits (feat(sim), feat(editor), feat(runtime),
  test). 1312 tests green; WebGL checked.
