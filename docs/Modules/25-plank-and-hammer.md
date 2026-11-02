# Module 25 - Plank and Hammer

Added after Phase 7, before Phase 8 (docs/ROADMAP.md). A wooden Plank
covers part of the picture; Hammers wait in the Queue and each one that
reaches the front row flies to the Plank and lowers its count; at 0 the
Plank breaks (D56). Built in the Phase 6 element pattern. The level
drafts made in cloud sessions need the core, simulation, solver and
editor parts on main; final art comes later.

Read first: docs/MECHANICS.md section 3.1 (Plank and Hammer, Ice Block,
Key and Lock); docs/DECISIONS.md D20, D21, D23, D29, D35, D36, D40,
D41, D42, D45, D46, D56; the Resolved sections of Modules 12, 18 and
19; the current ElementType, BoardElement, ElementRules, HitDemand,
LevelValidator, QueueCell, ShooterDef, QueueLayout, QueueRules,
LevelDto, LevelMapper, LevelJson, Sim (Key flight, Ice overlay, Hand,
Shuffle, Super Shooter, Tube), SimEvent, SimConfigData, QueueState,
QueueEntry, BoardView, ExposureMap, StallDetector, StaticMetrics, the
solver policies, the Level Editor core and window (Element tool, Queue
cell editing, selection, mirror, resize), BoardRenderer, ElementView,
QueueView, KeyView, SoundCues.

## Responsibility

- Plank data, rules, JSON, validator, simulation, editor and view, on
  the Ice overlay model.
- Hammer as a new kind of Queue cell, its departure, flight and
  landing, with Hand, Shuffle, Super Shooter and the stall check.

## Out of scope

Final Plank and Hammer art and sounds (placeholders here, art through
the D26 pipeline later); several Planks per level; the unlock schedule
and level content (cloud drafts).

## Core

- ElementType.Plank appended. A rectangle of any size, no Colour, its
  count in the hit count field. Shares its Cells with Cubes like Ice
  (ElementRules.SharesCellsWithCubes): blocks every ray, accepts none,
  Hit Demand 0; the Cubes under it keep their own Hit Demand.
- Hammer: a Queue cell kind with no Colour and no Ammo (report the model
  chosen, for example a QueueCell flag next to Lock and Tube). It is not
  a Shooter.
- Validator, new codes:
  - PlankOverElement: an element Cell under or across the Plank, or a
    Plank overlapping Ice (Surprise Cubes under it are fine).
  - PlankWithoutCubes: no Cube under the Plank.
  - TooManyPlanks: more than one Plank.
  - HammerCountMismatch: Hammers in the Queue differ from the Plank's
    count, including Hammers with no Plank.
  - HammerFlagsInvalid: a Hammer that is Hidden, Linked, Locked or
    inside a Tube.
  - A count below 1 uses ElementHitCountInvalid.
- I1 is unchanged: Hammers carry no Ammo, the Cubes under the Plank
  count for their Colours.

## Serialization

- Element type "plank" with x, y, width, height and hitCount as the
  count; colour written as for Ice.
- A Hammer cell in the Queue JSON (report the shape; follow the Tube and
  Lock pattern). Files without Planks or Hammers stay byte-identical.

## Simulation

- Plank, while unbroken: every covered Cell is blocked for rays (no hit,
  no Ammo spent), Key release and Surprise reveal; exposure adds
  nothing; Super Shooter does not sweep the Cubes under it, and a Colour
  with no uncovered Cube is rejected as for Ice.
- Hammer departure: on the tick a Hammer is at the front of its column
  (at the start too) it leaves the Queue and the column moves up
  (QueueChanged). A Hammer that comes to the front behind it leaves on
  the next tick. It needs no Tray.
- Flight: the Hammer lands HammerFlightSeconds later (SimConfigData,
  default the Key flight value, at least 1 tick); landing lowers the
  count by 1 (PlankCountChanged). At 0 the Plank breaks in that tick
  (PlankBroken) and its Cells open before Key release and Surprise
  reveal, as for Ice.
- Events (report final names): HammerLaunched(Tick, EntryId, Column,
  ArrivalTick), PlankCountChanged(Tick, ElementId, CountLeft),
  PlankBroken(Tick, ElementId). Report where they fall in the tick
  order next to Key flight and Ice.
- Hand (D29): a Hammer anywhere in the Queue can be picked; it leaves at
  once and flies as above; the column closes the gap as for a picked
  Shooter.
- Shuffle: Hammers keep their cells (as Locks and linked groups).
- Finale trigger: Hammers are not Shooters and are not counted.
- Win needs every Cube gone, so the Plank must break first; confirm no
  change is needed.
- StallDetector: a Hammer at the front leaves by itself (no move
  needed); the Plank is broken in a search state once every Hammer has
  left (count from the Queue indices), and its Cubes join the exposed
  set from then on. Describe how flight time is treated (a Hammer that
  has left counts as landed for reachability is acceptable; report).
- StaticMetrics: the Plank blocks like Ice for layer depth.

## Solver

- Policies need no Hammer logic (Hammers move by themselves); confirm.
- dev_planks won by the default policies with HitDemandMatches.

## Level Editor

- Element tool type dropdown gains Plank: drag a rectangle (click =
  1x1). Cubes under it stay; a rectangle that touches an element or Ice
  is refused with a message. Count field, default 4 (named constant).
- Queue cell editing gains Hammer (exact control to follow the Lock and
  Tube pattern; report). Hidden, Locked, Link and Tube are disabled on a
  Hammer cell.
- Live panel line: Hammers in Queue against the Plank count, like the
  Keys / Locks line. Queue Generate does not place Hammers; the line
  shows the mismatch after regenerating.
- Canvas: translucent brown over the Cubes with the count centred, so
  the picture stays visible.
- Selection, mirror and resize carry the Plank as they carry Ice.

## View (placeholder)

- Plank: an opaque wooden-brown block over its Cells with the count,
  code-drawn in SpriteLibrary (two plank stripes are enough); the
  Cubes under it are not visible.
- Hammer in the Queue: a code-drawn hammer icon in the cell, readable at
  Queue size, dimmed behind the front row like Shooters.
- Departure: the Hammer flies from its Queue cell to the Plank centre
  in an arc over HammerFlightSeconds (Key flight pattern) and lands
  with the count update and a short punch of the Plank.
- PlankBroken: reuse the Ice shatter (pieces cut from the Plank sprite)
  and show the Cubes.
- Sounds: reuse key_fly on departure, element_hit on landing, ice_break
  on the break, through SoundCues; new clips later.
- EffectsConfig gains the Plank and Hammer timings with defaults; Apply
  Effects Config Defaults covers them.

## Test level

Assets/Resources/Levels/dev_planks.json: one Plank of 4 over the middle
of a picture, four Hammers spread over three columns at different
depths (one in the front row at the start, one directly behind
another), a Colour that exists only under the Plank, and one Surprise
Cube under the Plank. I1 holds; all default policies win. dev_ levels
are test fixtures; do not save edits to them.

## Tests

- Rules and validator: each new code; a count below 1; Hammers with no
  Plank; Ice and Plank overlap.
- Serialization: round trip, files without Planks byte-identical.
- Simulation: rays stop at the Plank; a front Hammer leaves at the start
  and on reaching the front; two Hammers in a row leave on consecutive
  ticks; the count drops on landing, not on departure; break at 0 opens
  the Cells and a Surprise Cube under it reveals after the break; Hand
  picks a Hammer from the back; Shuffle leaves Hammers in place; Super
  Shooter skips covered Cubes; the Finale trigger ignores Hammers; win
  only after the break; determinism replay with Hammers.
- StallDetector: a state that is alive only because a Hammer will reach
  the front; a stalled state with the Plank unbroken.
- Solver: dev_planks with HitDemandMatches.
- Editor core: create a Plank over Cubes, refuse over an element or Ice,
  count edit, Hammer cell set and cleared, flags disabled, undo.

## Exit check (owner)

1. Zero compile errors and warnings; tests green, count reported.
2. Validate All Levels: all OK, including dev_planks. Solver Report: no
   HIT DEMAND MISMATCH.
3. Level Editor: draw a Plank over a picture, set Hammers in the Queue,
   watch the Hammers line, set a mismatch, undo.
4. Play dev_planks: a front Hammer flies at the start, others fly when
   their column reaches them, the count drops on each landing, at 0 the
   Plank breaks and its Cubes can be hit; Hand picks a back Hammer.
5. WebGL build: needed.

## Report format

Plain text: files created and modified, how the Hammer is modelled in
the Queue and the JSON, the new events and validator codes and their
place in the tick order, how the stall check treats Hammers, named
constants, test count, owner steps in order, deviations with reasons.

## Resolved during implementation

- Plan answers: the Hammer is a ShooterDef flag (IsHammer, made only by
  ShooterDef.Hammer, Colour 0 placeholder, Ammo 0); departure runs
  after inputs, so only a Hammer behind a Hammer waits one tick; a
  launch tap on a Hammer front is rejected with FrontIsHammer; Hand on a
  Hammer spends the booster, needs no Tray and works in the front row;
  Keys that the break alone releases (PlankKeyX) join the stall
  search's waiting Keys; Cubes under a Plank count as outside Ice for
  IceUnbreakable; the Element tool refuses a second Plank (paste can
  still make one; TooManyPlanks reports it); levels with a Plank or
  Hammer write the full JSON shape, a Hammer cell writes color -1 and
  ammo 0.
- Every consumer of ShooterDef, QueueCell and QueueEntry was audited;
  Hammers are left out of I1 and I1a sums, the Lock count, UnusedColor,
  Remaining and RemainingToRide, Shuffle, Super Shooter's deduction,
  StaticMetrics and the editor's demand rows.
- BoardView's Ice grid became a general overlay grid (LowerCount), with
  HasClearLine shared by Sim and StallDetector. Tick order: Locks,
  inputs, DepartHammers, movement and firing, SettleIce, LandHammers,
  then Key release and the rest. HammerFlightSeconds 0.5.
- Placeholder view: code-drawn Plank slab and hammer icon, arc flight
  with a spin, a punch on landing, the Ice shard grid on the break;
  key_fly, element_hit and ice_break stand in as sounds. In Hand mode a
  Hammer pulses by scale.
- 1800 tests green; dev_planks checked in the Editor and WebGL.
- Later: final Plank (9-slice) and Hammer art through the D26
  pipeline; the Plank count is drawn too small and needs the size of
  the other element numbers.
- Follow-up, final art: plank.png and hammer.png (ChatGPT, D26) go
  through Build Gameplay Sprites into the atlas. The Plank is a sliced
  sprite, border 0.28 of the shorter side (71 px), 2 Cells at natural
  size; a 1x1 Plank is scaled down by ElementView so the corners fit.
  Its count scales with the Plank up to 2x (PlankCountMaxScale). The
  hammer art is already tilted (tilt 0, size 0.75 of a Bot). The
  code-drawn placeholders are removed. 1800 tests green.
