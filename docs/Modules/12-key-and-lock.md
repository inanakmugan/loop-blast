# Module 12 - Key and Lock

Phase 6 of docs/ROADMAP.md. The second element type on the Module 10
layer (Key, on the Board) and the Lock flag on Queue Shooters, with the
release and flight rules of D30 and D35 and the booster and stall rules
of D36.

Read first: docs/MECHANICS.md sections 3.1 (Key and Lock), 5.3, 6
("Locked" loss), 7.1, 9; docs/DECISIONS.md D23, D29, D30, D35, D36;
the Resolved sections of Modules 09, 10 and 11; the current
ElementType, BoardElement, ElementRules, ShooterDef, QueueLayout,
QueueEntry, QueueState, LevelValidator, LevelDto, LevelMapper, Sim,
SimConfig, SimEvent, StallDetector, the solver policies, the Level
Editor core and window (element tool, queue cell editing), BoardRenderer,
QueueView.

## Responsibility

- Key: a Board element; its release when a straight line to an edge is
  clear; its flight to a front-row Lock; Locks opening.
- Lock: a Shooter flag in the Queue; a Locked Shooter is not launchable
  and hides its Colour and Ammo until opened.
- Validator, serialization, simulation, stall check, boosters, editor
  and view support for both.

## Out of scope

Doors, Pipes, Surprise Pixels, Walls, Snakes (Modules 13-16); Locked
Shooters that are also Hidden or Linked (D35); final art; the continue
flow after a "Locked" loss (Phase 8).

## Core

- `ElementType.Key` appended (explicit value, nothing renumbered).
- BoardElement: a Key is 1x1 and has no Colour. Use the nullable Colour
  Module 10 anticipated; report the shape and every place that assumed
  a Colour.
- ElementRules: Key blocks every ray, accepts no Colour, Hit Demand 0.
- `ShooterDef` gains `IsLocked`.
- `LevelValidator`, new codes:
  - KeyLockCountMismatch (Keys on the Board != Locked Shooters),
  - LockedHidden and LockedLinked (D35),
  - KeySize (a Key not 1x1).
  A Key free at the start is valid (D35).
- ExposureMap and the exposed set: a Key stops rays but is never a hit
  target, so it adds no Colour to the exposed set.

## Serialization

- Element type string "key" (x, y; width and height 1; no colour and no
  hitCount written for it; report how optional fields are written).
- Queue cell DTO gains an optional `locked` flag, written only when
  true, so existing files stay byte-identical.
- Round trip tests for both.

## Simulation

- Release: after the removals of a tick (Cubes, elements, Super Shooter
  sweep), every Key on the Board whose row or column is clear to at
  least one edge (no Cube or element between it and that edge) is
  released and leaves the Board. A Key free at tick 0 is released on
  the first tick. Event KeyReleased(Tick, KeyElementId, Cell).
- Pairing (D30, D35): released and waiting Keys are served in release
  order (same tick: left to right by x). Each takes the free front-row
  Lock whose column fraction (c + 0.5) / columns is nearest to the
  Key's fraction (x + 0.5) / width; ties go to the left Lock. A Lock is
  free when it is in the front row and no Key is flying to it. No free
  Lock: the Key waits (KeyWaiting event once) and is served again
  whenever a Lock reaches the front row (after launches, Hand, Shuffle,
  Super Shooter).
- Flight: KeyFlying(Tick, KeyElementId, Column, ArrivalTick). The Lock
  opens at ArrivalTick = release or pairing tick + KeyFlightTicks
  (SimConfig, default 0.5 s at 60 ticks/s = 30). While the Key flies
  the entry stays locked. LockOpened(Tick, EntryId) reveals Colour and
  Ammo (ShooterRevealed or a field on LockOpened; report which).
- Launch: a Locked front-row entry is not launchable; a launch input
  for it is rejected with EntryLocked. Columns behind it wait.
- Surplus Key (D36): a Key served when no Locked entry is left anywhere
  in the Queue disappears (KeyDiscarded).
- Win needs no Keys gone (Hit Demand 0); a level can be won with Keys
  still on the Board or waiting.
- Boosters (D36): Hand rejects a Locked entry with EntryLocked (enable
  the ignored Module 09 test); Shuffle keeps Locked entries in place;
  Super Shooter removes Locked entries of the chosen Colour with their
  Lock (a Key flying to a removed Lock becomes waiting again and is
  served at once).
- StallDetector (D36): Locked entries are not launchable; the BFS must
  model a Lock opening when it reaches the front row and a Key is
  already waiting, and must treat a Key in flight as opening its Lock.
  Keys released by future hits come only from launches, so no extra
  move is needed for them; confirm or describe what changed. A stall
  ends the level with the existing "Locked" loss reason.
- Determinism: replay tests with Keys released, waiting and flying.

## Solver

- Policies never launch Locked entries. Hit Demand cross-check
  unchanged (Keys have 0).
- dev_keys must be won by the default policies.

## Level Editor

- Element tool type dropdown gains Key: a click places a 1x1 Key on an
  empty or Cube Cell (the Cube is cleared, one undo step); a drag makes
  one Key at the press Cell. Colour and hit count fields hide for Keys.
- Queue cell edit popup and right-click menu gain "Locked". Setting it
  clears Hidden and removes the entry from its link (one undo step) and
  says so in the message line.
- Live panel: "Keys N / Locks M" line; validator lines for the new
  codes.
- Canvas: a Key drawn as a gold square with a small key glyph or "K".
  Queue grid: a Locked cell shows a padlock mark (or "L") over its
  colour.
- QueueGenerator leaves Locked flags as they are and never creates
  them.

## View

- BoardRenderer: pooled Key sprite (gold placeholder) in its Cell.
- On KeyFlying the Key sprite flies along an arc to the Lock's Queue
  cell, arriving at ArrivalTick (the view uses the tick, not its own
  timer). KeyWaiting: a small idle bob in its Cell after leaving the
  pocket (placeholder). KeyDiscarded: the sprite fades out.
- QueueView: a Locked entry shows a padlock placeholder and no Colour or
  Ammo; on LockOpened a short open flash, then Colour and Ammo show.
- Hand mode: Locked entries do not pulse; a tap gives the existing
  shake and spends nothing.

## Test level

Assets/Resources/Levels/dev_keys.json: inspired by Level 40. Three Keys:
two in pockets of Cubes on opposite halves of the Board and one free at
the start; three Locks, one in the front row and two behind other Shooters
(one in a column whose front is blocked by a link), so one Key has to
wait. I1 holds; all default policies win. dev_ levels are test
fixtures; do not save edits to them.

## Tests

- ElementRules and HitDemand: Key 0, blocks rays, accepts nothing.
- Validator: each new code; a free Key at the start is valid.
- Serialization: Key and locked round trips; old files byte-identical.
- Simulation: release on the tick the last blocker goes (each of the
  four directions); free at start released on tick 1; pairing by
  fraction with ties left; two Keys on one tick choose left to right;
  waiting Key served when its Lock reaches the front; flight time
  respected and launch rejected until ArrivalTick; surplus Key
  discarded; Super Shooter with a Locked entry of its Colour; Hand
  rejects a Locked entry (the Module 09 placeholder enabled); Shuffle
  keeps Locks; win with Keys left.
- StallDetector: only Locked front-row entries and nothing else is a
  stall; a waiting Key that will open a Lock after a launch is not.
- Solver: dev_keys won with HitDemandMatches.
- Editor core: place a Key, Locked flag toggling Hidden and links, undo.

## Exit check (owner)

1. Zero compile errors and warnings; tests green, count reported (the
   EntryLocked test is no longer ignored).
2. Validate All Levels: all OK, including dev_keys. Solver Report: no
   HIT DEMAND MISMATCH.
3. Level Editor: place a Key, mark a Shooter Locked (Hidden and link
   cleared with a message), undo; the Keys / Locks line follows.
4. Play dev_keys: the free Key waits until its Lock reaches the front
   and then flies; a pocket Key flies when its last blocker is shot;
   Locked Shooters cannot be tapped and show their Colour after opening;
   Hand on a Locked Shooter shakes and spends nothing.
5. WebGL build: needed.

## Report format

Plain text: files created and modified, the Key and Lock data shape and
JSON, the new events, KeyFlightTicks, how the stall detector models
Keys, test count, owner steps in order, deviations with reasons.

## Resolved during implementation

- Plan answers: JSON through mirror classes (a Key writes color -1 and
  hitCount 0, ignored on read; "locked" on every cell only in files
  with a Lock; files without Keys or Locks byte-identical). A Key free
  at the start is released in the first Step (Tick 0). Same tick and
  same x: top first, then element id; a Key behind a Key goes in the
  same tick. A Key is discarded when no Locked entry without a Key
  already flying to it is left. KeyFlying carries EntryId; LockOpened
  carries KeyElementId, EntryId, Color and Ammo (no separate
  ShooterRevealed). Only KeyReleased on release, no ElementRemoved.
  The editor is symmetric: Locked clears Hidden and the link, Hidden or
  a link clears Locked, each with a message.
- BoardElement.Color is ColorId?; ElementRules.HasColorAndHitCount
  tells the validator, mapper and editor to skip Keys. ShooterDef gains
  IsLocked (4-argument constructor, WithLocked); QueueEntry.IsLocked is
  the live state. KeyInstance with KeyPhase (OnBoard, Waiting, Flying,
  Used, Discarded); KeyPairing.NearestColumn compares fractions in
  integers and is shared by Sim and StallDetector.
- Tick order: Locks due open first, then inputs, movement, Key release
  (repeated until none), serving, then warning, win, Finale and stall.
  SimConfigData.KeyFlightSeconds 0.5 (30 ticks, at least 1).
- IsFrontGroupLaunchable returns false for a Locked front, so policies
  and the view need no change. StallDetector keeps one bit per Locked
  Shooter opened by a waiting Key (limit 64 Locks) and runs the serve
  step at the root and after every launch.
- dev_keys: no Lock in the front row at the start (owner's choice), so
  the free Key waits until its Lock reaches the front; the default
  policies launch on tick 0, so in solver runs it usually flies at once.
- "Win with Keys left" cannot happen literally (a cleared line releases
  the Key the same tick, and a waiting Key implies an unopened Lock);
  tested as a Board with only a Key counting as clear, and a win after
  Super Shooter removed the only Lock.
- Queue Generate does not keep Locks; the Keys / Locks line shows the
  mismatch after regenerating.
- Release builds start only the level set in Bootstrap; testing
  dev_keys in WebGL needed a temporary Bootstrap change (discarded
  before the commit).
- 940 tests green, none ignored. WebGL build checked.
