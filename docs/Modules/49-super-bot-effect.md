# Module 49 - Super bot effect

Phase 8 (docs/ROADMAP.md, D40, D84; docs/MECHANICS.md section on the
Super Shooter). Plays the Super Shooter booster as a short flight: the
Super bot launches from the bottom, sweeps the board row by row in a
zigzag, shoots every Cube of the picked Color, and leaves through the
top. View only: the simulation already resolves the booster at once;
the effect follows its events and never changes the outcome.

Read first: docs/MECHANICS.md (Level 18, Super Shooter, and D40);
docs/DECISIONS.md D40, D84; docs/ARCHITECTURE.md (simulation events and
the view); docs/LESSONS.md; the Super Shooter booster flow in the
simulation and its events; the booster presenter and the colour pick
input; the board, cube and shot views, the cube pop effect, the Queue,
Slot and Conveyor Shooter views; the audio service and its clips; the
gameplay sprite set (bot_super); the gameplay config; the Play Mode
tests.

## Responsibility

- A Super bot view that plays one flight per Super Shooter use, driven
  by the booster's simulation events.
- The Cubes of the picked Color stay visible until the bot's shot
  reaches them, then pop with the existing pop effect.
- The Color's Shooters leave as the rules say (D40), at the end of the
  flight.
- Sounds from the existing clips.

## Out of scope

- No change to the Super Shooter rule, its events or the colour pick.
- No new art: the bot is the existing bot_super picture.
- No new sound files.
- No skip: the flight always plays in full.

## 1. Flight

The total length is 2.0 s at the defaults. All times and distances are
gameplay config values with defaults; none is hardcoded.

1. Launch (about 0.35 s): after the player taps a Cube to pick the
   Color, the Super bot appears at the launcher position, the bottom
   centre of the Conveyor (MECHANICS Level 18). It rises along a short
   eased arc to the start of the sweep with a small squash and stretch.
2. Sweep (about 1.3 s): the bot visits only the board rows that hold a
   Cube of the picked Color, from the row nearest the bottom to the
   top. It moves along each row left to right, then the next row right
   to left, a zigzag, with a short eased turn between rows. As it passes
   over a Cube of the Color, it fires a shot. The shot flies to the Cube
   in a fixed short time, and the Cube pops on arrival.
   - The sweep time is fixed. The bot's speed follows from the length
     of the path, so a large board does not make the flight longer.
   - The bot flies a little above the row's Cubes, in front of the
     board, and tilts slightly in the direction it moves.
   - If one row holds the Cubes, the sweep is that one row. If no Cube
     of the Color is left (only Shooters), the bot does one pass over
     the middle row and the Shooters leave.
3. Exit (about 0.35 s): the bot leaves through the top of the screen on
   an eased path. As it leaves, the Color's Shooters vanish as D40
   says:
   - Conveyor and Slot Shooters vanish.
   - Queue Shooters lose their ammo, front first.
   - 0-Ammo Queue Shooters, linked ones too, keep their cells showing
     "0" and vanish when they reach the front.
   The vanish uses the existing sparkle or vanish effect.

Input is blocked from the colour pick until the flight ends. The board,
the Conveyor and the timers act as they do today while a booster
resolves; the plan says what they do.

## 2. Determinism and the view

- The simulation resolves the booster as today. The view reads its
  events (the removed Cubes, the Shooter changes) and schedules the
  flight from them. It never asks the simulation again or changes it.
- The order of the shots follows the sweep path. It is computed from
  the removed Cubes' cells, so the same level and inputs always give
  the same flight.
- No UnityEngine.Random. Any variation (shot pitch, a tiny wobble)
  comes from a fixed sequence indexed by the shot number.
- If the level ends while the flight plays (a win by the removal), the
  win flow waits for the flight to finish, as it waits for other
  removal effects today. The plan confirms how.

## 3. Sounds

From Assets/Audio/Sfx, at the Effects volume:
- launch.wav when the bot leaves the launcher;
- super_shooter.wav from the start of the sweep;
- shot.wav per shot and cube_pop.wav per pop, each limited to a
  configurable maximum rate (about 10 to 12 per second) with a small
  pitch step from the fixed sequence, so many Cubes do not blur into
  one sound;
- vanish.wav once as the Shooters leave.

## 4. Pooling

The bot, its shots and their trails are created once when the level
scene is built, and reused. Nothing is created during play. The shot
pool size is a config value, sized for the largest board's Cubes of one
Color within the sweep; if more shots are needed at once, the oldest
finished one is reused.

## Configuration

Launch, sweep, turn, exit and shot flight times; the bot's height above
the row, its tilt, its size and its squash; the launcher position
offset; the shot and pop sound rate limits and the pitch step sequence;
the shot pool size. All in the gameplay config with defaults and Apply
Defaults. Validate checks that launch, sweep and exit add up to the
configured total (2.0 s) and that every time is positive.

## Tests

- Edit Mode, engine-free where possible: the sweep path from a set of
  cells (rows bottom to top, zigzag direction, empty rows skipped, one
  row, no Cube left); the shot schedule (each Cube once, in path
  order, all within the sweep time); the fixed pitch sequence; the
  sound rate limiter; config defaults and Validate.
- Play Mode: use the Super Shooter on a test level. The input is
  blocked during the flight. Every Cube of the Color is gone at the
  end, and no other Cube. The Shooters follow D40. The flight lasts the
  configured total within one frame. The level result matches a run
  without the view (the same event list).

## Exit check (owner)

1. Zero compile errors and warnings; Run Tests And Save Results green;
   CI green on the PR.
2. Apply the gameplay config defaults; the scene setup commands run
   clean.
3. Play level 18 (the Super Shooter tutorial) and a large level: the
   flight reads well, ends in about 2 s, and the board and Queue end in
   the same state as before this module.
4. A WebGL development build plays the flight smoothly in a desktop
   browser.

## Report format

Plain text, also written to Claude outputs/report.md: files created and
modified, the flight and its timing, how the view reads the events, the
win-flow wait, sounds, pooling, config fields with defaults, test
counts, owner steps in order with exact menu paths, deviations with
reasons.

## Resolved during implementation

- The view already played a Module 22 flyover (an arc with pops, no
  shots). Module 49 replaced it; SuperFlyover, SuperShooterSweep and
  their tests were removed.
- Flight at the defaults: launch 0.35 s, sweep 1.3 s, exit 0.35 s. Up to
  superBotMaxPasses (5) rows get one pass each; more rows are split into
  5 bands of near-equal size, flown at their middle row, firing at every
  Cube of the band. Turns are capped at 40 percent of the sweep, so the
  sweep lasts 1.3 s on every board.
- The simulation is held for the flight (ISimHold on SimDriver), as an
  open dialog holds it. The Conveyor stands still, the use tick's other
  events are buffered and play at the exit, and each tick's event list
  matches a run without the view (Play Mode test). The flight clock is
  capped per frame (superBotMaxFrameSeconds), so after a hidden tab the
  flight resumes and no simulation time is banked.
- Level taps, pause and Escape are refused from the colour pick to the
  end of the flight; the win reveal waits for the flight.
- Sounds: launch at take-off, super_shooter at the sweep start (played
  alone, so a quick second use restarts it), shot and cube_pop at most
  11 per second with fixed pitch steps, vanish once at the exit.
- Shots are pooled (superShotPoolSize 120, from a measured peak of 114
  on dev_big40); the campaign peak is 48. Pops keep the existing pool.
- Every value lives in EffectsConfig; the sweep path, shot schedule,
  pose, pitch steps and sound rate gate are engine-free in LoopBlast.UI.
- Edit Mode 4592 and Play Mode 22 tests green; the owner played level 18
  and dev_big40.
