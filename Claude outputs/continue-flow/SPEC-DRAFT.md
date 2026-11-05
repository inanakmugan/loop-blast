# Module 27 (draft) - Continue flow in the Simulation

Draft written with the implementation in a cloud session, for the owner
to adopt, renumber or rewrite. The simulation side of the continue offer
(D25): what a continue does to the level after each loss reason. Pricing,
the dialog, the coin-pack card and the view are not part of it.

Read first: docs/MECHANICS.md sections 6, 7 (continue offer, OQ4) and 8;
docs/DECISIONS.md D15, D19, D20, D23, D25, D28, D36, D41, D56;
docs/ARCHITECTURE.md section 3; the Resolved sections of Modules 06, 09,
12, 18 and 25; Sim, SimState, SimInput, SimEvent, QueueState,
StallDetector.

## Responsibility

- A Continue input that brings a Lost level back into play.
- After "Out of space" (LossReason.SlotOverflow): the temporary Slot row.
- After "Locked" (LossReason.Stall): the front-row Locks open (D25,
  ASSUMED), then the stall check runs again.
- Events for the view, in the existing event style.
- The temporary row in the Finale trigger, the stall check and Super
  Shooter.

## Out of scope

- Prices and the continue count per attempt: Meta (D25). The simulation
  applies every Continue it accepts and counts them (ContinuesUsed) for
  the record only.
- The dialog, "Tap to see the game", the coin-pack card: Runtime/UI.
- Effect of a continue after "Locked" in the reference: still OPEN (OQ4).

## Simulation

Input:
- InputKind.Continue, SimInput.Continue(). Accepted only while the phase
  is Lost. In Normal or Finale it is rejected with NotLost; after Won with
  PhaseNotAccepting, like every input.
- While Lost, the inputs of a Step before the first Continue are
  rejected (PhaseNotAccepting); the Continue is applied first, then the
  tick runs as usual and the inputs after it are applied in the input
  step. A second Continue in the same tick is rejected with NotLost.
- InputKind.LaunchFromTemporarySlot(index), SimInput.LaunchFromTemporarySlot.
  Out of range or an empty cell: TemporarySlotEmpty.

The continue (ApplyContinue):
- The phase returns to the one the level was lost in (Normal, or Finale
  for a stall in the Finale); LossReason is cleared; ContinuesUsed + 1;
  TicksSinceLastHit is reset.
- ContinueApplied(Tick, Reason, ContinueNumber) is the first event of
  the continue.

After SlotOverflow:
- Free normal Slots wanted: min(SlotCount, losing group size + 1). The
  rightmost parked Shooters move into the temporary Slot row, one by one,
  until that many are free. With 5 Slots and a single losing Shooter this
  moves two and, once the loser has parked, leaves 4 of 5 filled and 1
  free, the reference picture. Members move one by one, so a linked group
  can be split between the rows.
- Moved Shooters keep their left-to-right order and are appended to the
  right end of the row. No Slot shifts are needed (the freed Slots are the
  rightmost).
- The losing group then parks in the leftmost free Slots in member order
  (ShooterParked, ParkedAtTick = continue tick). A group larger than the
  Slot count parks what fits; the rest goes straight into the temporary
  row (FromSlot -1).
- Cubes destroyed earlier in the losing tick are settled in the continue
  tick (Ice lowered by them; a hit in that tick counts as a hit).

The temporary Slot row:
- ShooterLocation.InTemporaryRow; ShooterInstance.TemporaryIndex. It
  holds no Tray and no normal Slot.
- SimState: IsTemporaryRowOpen, TemporaryRowLength,
  InTemporaryRowAt(index), CanRelaunchFromTemporaryRow(index).
- A tap on a cell, or on a normal Slot holding a member of the same
  group, relaunches the whole group from both rows (D20, MECHANICS 5.2).
  Park delay applies as for a Slot (D28, 0 by default).
- Nothing ever parks in the row again: a relaunched Shooter parks in the
  normal Slots. An emptied cell stays empty (no compaction); when the last
  Shooter leaves, the row closes and its cells are gone. A later continue
  opens a new row from cell 0.
- Super Shooter (D40) takes owed Ammo from the row after the normal Slots,
  left to right; an unlinked Shooter left at 0 leaves its cell; a spent
  group vanishes from both rows.

After Stall ("Locked"):
- Every Queue column whose front is Locked and has no Key flying to it is
  unlocked, left to right: LockOpened with KeyElementId -1. A Lock a Key
  already flies to opens on the Key's arrival as before. Opened entries at
  0 Ammo vanish (D40). Keys left without a Lock are discarded by the
  existing serve rule (D36).
- The stall check runs at the end of the continue tick whatever the time
  since the last hit. If the level is still dead (also when no Lock could
  be opened), Lost(Stall) follows in the same tick.

Events (new):
- ContinueApplied(Tick, LossReason Reason, int ContinueNumber).
- TemporaryRowOpened(Tick): before the first move into a closed row.
- ShooterMovedToTemporaryRow(Tick, ShooterId, FromSlot, ToIndex).
- TemporaryRowClosed(Tick): the last Shooter left the row.
- ShooterLaunched gains a trailing FromTemporarySlot (int?, default null);
  FromSlot is null for a member launched from the row.
- LockOpened with KeyElementId -1 for a Lock opened by a continue.
- Reject reasons: TemporarySlotEmpty, NotLost.

Tick order on a continue tick: rejections of inputs before the Continue,
the continue, Locks due open, the remaining inputs, Hammers, entry and
movement, Ice, Hammers landing, Key release, Surprise reveal, Key
serving, Slots-full warning, win, Finale, stall check (forced after a
stall continue).

Finale trigger (D19): Shooters in the temporary row are remaining
Shooters, so they count (Queue + Slots + temporary row + Conveyor).

Stall check (D15, D36): a waiting group with members in the temporary
row needs normal Slots only for its other members; once relaunched it
needs normal Slots for every member. SnapshotGroup gains
TemporaryMemberCount; the search keeps one bit per snapshot group still
waiting with members in the row.

## Tests

- Continue accepted only while Lost; inputs before it rejected, after it
  applied; a second Continue in one tick rejected.
- Overflow continue: the exact events, 4 of 5 normal Slots filled, the
  row's cells.
- Temporary row: relaunch parks in a normal Slot, emptied cell stays
  empty, row closes when the last leaves, bad indices rejected.
- A linked pair split across the rows; tapping either part launches the
  whole group; it re-parks in normal Slots.
- A second loss after a continue, and a second continue.
- Finale counts the row; Finale and win after a continue.
- Super Shooter with Shooters in the row.
- Stall continue opens the front Lock and runs the check; with no Lock
  to open the level is lost again in the same tick; win after it.
- Stall check: snapshot from a state with the row; a split group's
  normal-Slot use; relaunch from the row needs a normal Slot.
- Determinism: a run with a continue replayed twice gives identical
  events.

## Later

- Meta: continue price steps per attempt (D25); Runtime: the dialog, the
  temporary row view, the coin-pack card.
- Owner check of the "Locked" continue effect in the reference (OQ4).
