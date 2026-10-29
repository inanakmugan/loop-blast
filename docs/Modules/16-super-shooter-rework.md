# Module 16 - Super Shooter rework

Phase 6 of docs/ROADMAP.md. Changes the Super Shooter from "remove the
Colour's Shooters and elements" (D16, D32) to the behaviour seen in the
reference (D40): only Cubes are removed, and the removed amount is
taken from the Colour's Shooters' Ammo, front first.

Read first: docs/MECHANICS.md section 9 (Super Shooter correction);
docs/DECISIONS.md D16, D23, D32, D36, D38, D39, D40; the Resolved
sections of Modules 09, 10, 12, 13, 14 and 15; the current Sim
(TryUseSuperShooter, launch path, lap end, vanish rules), SimState,
QueueState, QueueEntry, SimEvent, BoardView, StallDetector,
SuperShooterSweep, the solver's use of Super Shooter if any, GameView,
QueueView, BotView, SlotView, BoardRenderer.

## Responsibility

- Super Shooter removes only Cubes of the chosen Colour and takes the
  same amount of Ammo from that Colour's Shooters.
- 0-Ammo Queue entries keep their cells and vanish when they reach the
  front row.
- Undo the element removals that D32 added in Modules 10, 13 and 14,
  and the Shooter removal of Module 09.

## Out of scope

Snake (Module 17), Shooter Tube (Module 18), Ice Block (Module 19; it
will exclude Cubes under unbroken Ice from the sweep). Final VFX.

## Simulation

- Removal: every Cube of the Colour on the Board is destroyed
  (CubeDestroyed with ShooterId -1, x order as today). Hidden Surprise
  Cubes get SurpriseRevealed first (Module 15). Hard Pixels, Doors,
  Pipes and any other element of the Colour stay. A Pipe does not
  refill swept Cubes and is not removed.
- N = number of Cubes removed. Ammo is taken from Shooters of the
  Colour in this order, each losing min(its Ammo, still owed) until N
  is covered:
  1. Shooters on the Conveyor, in lap order from the one closest to the
     end of its lap (report the exact order used);
  2. Shooters in Slots, left to right;
  3. Queue entries, front row first, then row by row backwards; within
     a row left to right (hidden "?" and Locked entries included).
  Event ShooterAmmoChanged(Tick, ShooterId or EntryId, Location, Ammo)
  for every Shooter whose Ammo changes.
- Conveyor or Slot Shooters that reach 0 vanish at once (existing
  vanish rules for groups: a launched linked group loses its 0 members;
  a group left with only 0-Ammo members vanishes; Trays and Slots
  freed).
- Queue entries that reach 0 stay in their cells with Ammo 0, linked
  and Locked ones too. A front-row entry with Ammo 0 vanishes without a
  Tray in the same step (ShooterVanished or the existing removal event;
  report which). From then on, whenever an entry with Ammo 0 reaches
  the front row it vanishes at once; links: a linked group whose
  members are all 0 vanishes when its front member reaches the front;
  a group with some 0 members drops them when they reach the front, and
  a group left with one member dissolves. A Locked entry with Ammo 0
  waits for its Key like any Locked entry and vanishes when opened at
  the front.
- I1 after the sweep: the Colour's remaining Ammo equals its remaining
  Hit Demand. Assert it in tests.
- Rejection: ColorNotOnBoard when the Colour has no Cube on the Board
  (elements of the Colour alone no longer qualify).
- Keys: a Key exposed by the sweep is released by the normal rule.
  The surplus-Key rule (D36) stays for safety even though Locks are no
  longer removed.
- Win, Finale and stall checks run after the sweep in the same tick as
  today.
- StallDetector: 0-Ammo entries at the front vanish without a move;
  model this in the search (they never block a column). Confirm or
  describe.
- Remove: the element removal loop of D32 (Hard Pixels, Doors, Pipes),
  the "Pipe first" order of Module 14, and the Shooter removal of D16.
  Keep the events that are still used; delete dead code and its tests,
  replacing them with tests for the new rules.

## View

- Queue: an entry with Ammo 0 shows "0" (a hidden "?" entry keeps its
  "?"); it vanishes with the existing removal flash when it does.
- Conveyor and Slots: Shooters that reach 0 vanish with the existing
  removal flash.
- A Shooter whose Ammo drops but stays above 0 shows the new number.
- Sweep timing as today; Doors, Hard Pixels and Pipes stay on screen.

## Tests

- Only Cubes removed; Hard Pixel, Door and Pipe of the Colour stay;
  Pipe does not refill swept Cubes.
- Deduction order: Conveyor, Slots, Queue front to back; a partial
  amount on the boundary Shooter (e.g. 20 becomes 5); Shooters behind
  untouched.
- Conveyor and Slot Shooters at 0 vanish, Trays and Slots freed;
  linked launched group rules.
- Queue entries at 0 keep their cells; a front-row 0 vanishes at once;
  a 0 entry vanishes when it later reaches the front; linked all-0
  group; linked mixed group; Locked 0 entry.
- I1 holds after the sweep in each case; dev levels with elements
  (dev_hard, dev_doors, dev_pipes) keep winning under the solver when a
  test applies Super Shooter at a fixed tick (choose one fixture).
- Rejection when only elements of the Colour remain.
- StallDetector: 0 entries do not block a column.
- Determinism replay with Super Shooter.

## Exit check (owner)

1. Zero compile errors and warnings; tests green, count reported.
2. Validate All Levels and Solver Report: unchanged.
3. Play dev_doors (Development Build list or Play Level...): use Super
   Shooter on a Door Colour. Cubes go, Doors stay; front Shooters of
   that Colour show 0, one may show a partial amount, those behind keep
   theirs; 0 Shooters vanish when they reach the front; the Doors can
   still be cleared and the level won.
4. Play dev_links: Super Shooter on a linked Colour; 0 members keep
   their cells and the group behaves as described.
5. WebGL build: needed.

## Report format

Plain text: files created and modified, the deduction order used, the
events, how 0-Ammo entries vanish (event and timing), what was removed
from Modules 09, 10, 13 and 14, StallDetector changes, test count,
owner steps in order, deviations with reasons.

## Resolved during implementation

- Plan answers: Hand on an all-0 group is rejected with a new reason
  EntryHasNoAmmo (appended to the enum); unlinked 0 entries take part
  in Shuffle and vanish if they land in the front row; a hidden "?"
  entry at 0 vanishes without ShooterRevealed; ShooterAmmoChanged is
  (Tick, ShooterId, EntryId, Ammo), like ShooterRemoved.
- Spec hole found by Claude Code: with the Pipe left in place a swept
  Pipe Colour could never be won. Owner chose to drain the Pipe (D43):
  ElementRemoved after the CubeDestroyed events, capacity added to the
  amount owed; the view hides the Pipe when the sweep ends.
- Owner corrections after testing (D43): linked entries at 0 keep their
  cells and links; a mixed group launches whole with a Tray per member
  and vanishes only when all members are at 0 (normal play already did
  this; only the new Super Shooter code had broken it); an all-0 group
  vanishes when launchable. The Finale count (QueueState.RemainingToRide)
  includes linked 0 entries whose group still has Ammo.
- Deduction order as implemented: Conveyor by lap position (highest
  first, ties by lower id), Pending Shooters by id, Slots left to right,
  Queue row by row from the front, left to right. Owed Ammo left over
  throws (I1 broken upstream).
- QueueEntry.Ammo holds live Ammo (ShooterDef cannot hold 0). Removed:
  D16 Shooter removal, D32 element removal, SuperShooterSweep element
  support, ReturnKeysOfRemovedLocks, InsertWaiting, BoardView.HasColor,
  ShooterGroup.RemoveMember. The D36 surplus-Key code stays untested
  (unreachable from a valid level).
- WallTests and SurprisePixelTests fixtures rebuilt (they used Super
  Shooter to remove Hard Pixels). QueueView keeps an entry's last shown
  state so the vanish flash plays; an all-0 linked group vanishes
  without the flash, like a spent group.
- 1179 tests green; WebGL checked with and without Development Build.
