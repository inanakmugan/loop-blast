# Module 35 - Tutorials and intro cards

Phase 8, menu module (docs/ROADMAP.md, D65, D66, D69). Teaches the game
on its first levels and introduces every new Board Element, mechanic and
booster once. Gameplay rules do not change.

Read first: docs/DECISIONS.md D24, D27, D34, D51, D57, D60, D65, D67,
D69; docs/MECHANICS.md (the elements and boosters); docs/STRINGS.md
(tone only); docs/LESSONS.md; the Resolved sections of Modules 31, 32
and 33; the current UnlockSchedule, MetaState, MetaStateDto,
MetaStateMapper, TextSaveStore, MetaSession (Rewards, TryStartLevel,
intro grants), LevelDialogs, ResultDialogs, MenuDialogs, UiWidgets,
UiConfig, GameBootstrap, GameView, SimDriver, TapInput, BoosterBarView,
QueueView, BoardRenderer, SpriteLibrary, DevMenuView, AppRoot and the
Play Mode tests.

## Responsibility

- Forced tutorial steps on the tutorial levels.
- A New Feature card at the first level of each Element or mechanic.
- A booster intro card at each booster's unlock level.
- Saving what was seen and done.

## Out of scope

Daily rewards, events, leaderboard (Module 36); final art (image pass);
voice-over or animation beyond simple motion.

## 1. Forced tutorial steps

- The steps come from a data file (a JSON or ScriptableObject the plan
  chooses) keyed by level, each step naming its target (a Queue entry,
  a Slot, a booster button, or a Board area) and its text.
- A step dims everything but the target, shows a pointing hand on it
  and a short text panel; only a tap on the target is accepted (D65);
  the simulation is held while the step waits, using the existing pause
  hold, and runs again once the tap is sent.
- Steps that teach waiting (for example "watch it clear the Board") end
  after a set number of ticks or an event, from the data.
- A forced step not finished repeats after a restart (D65); a finished
  tutorial never repeats.

## 2. New Feature cards

- The Elements and mechanics with a first level come from UnlockSchedule.
  At the start of that level, before play, a card shows the name, a
  small picture built from the game's sprites (for example a Door with
  its count), and one line in our own words (STRINGS tone).
- One tap closes it; the level starts. The simulation does not run while
  it is open.

## 3. Booster intro cards

- At a booster's unlock level a card "New booster" with the booster's
  icon, name, one line and "1 free" opens before play and consumes that
  booster's BoosterIntro entry from MetaSession.Rewards (the grant is
  already in the inventory).
- After it closes, a pointing hand rests on the booster button until the
  player taps it or a set time passes; using it is optional.

## 4. Save

- MetaState gains the seen and done flags: tutorial steps done per
  level, feature cards seen, booster cards seen.
- The save format becomes version 2 with a migration from version 1
  (flags set as seen for levels the player has already passed, so an
  existing player is not shown old cards); tested both ways.
- Dev panel: "Reset tutorials" clears the flags.

## Configuration

Texts and step data in the data file; durations, dim colour, hand
motion and card layout in UiConfig with defaults, validated and covered
by Apply UI Config Defaults. No magic numbers in views or presenters.

## Tests

- Presenters (CI): which steps and cards a level shows for a progression
  and saved flags; step order; repeat after restart; booster card
  consumes exactly its entry; migration from version 1.
- Input gating: only the target accepts a tap during a step.
- Play Mode: level 1 from a fresh save plays its steps to a win; a
  restart in the middle repeats the unfinished step.
- New engine-free test files join the CI list.

## Exit check (owner)

1. Zero compile errors and warnings; Edit Mode and Play Mode tests
   green, counts reported; CI green on the PR.
2. Fresh save: levels 1 to 3 teach by forced steps; taps elsewhere do
   nothing.
3. Dev > Set current level to the first Key, Door, Pipe and Ice levels:
   each opens its New Feature card once.
4. A booster's unlock level opens its card and the hand on the button;
   the booster count is 1.
5. Replays show nothing; Dev > Reset tutorials shows them again.

## Report format

Plain text: files created and modified, the step data format and the
steps per level, the cards per level, the save migration, new config
fields with defaults, test counts, owner steps in order with exact menu
paths, deviations with reasons.
