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

## Resolved during implementation

- Data: Assets/Resources/Tutorial/tutorials.json, enum values by name.
  Tutorials are keyed by their UnlockSchedule feature, so the level
  comes from the schedule. The model (Meta) is validated against the
  schedule; the reader is in Serialization; presenters are in
  LoopBlast.UI and tested in CI.
- Targets: QueueFront, Slot, Booster, Board, plus highlight-only SlotRow
  and TrayCounter. Ends: Tap, Ticks, Event (ShooterLaunched,
  ShooterParked, ShooterVanished, SlotsFull, FinaleEntered) with a tick
  bound so a step cannot hang. SlotsFull counts only when the warning
  comes on.
- Steps: level 1 (tap a Shooter, watch it, tap it in Slot 0), level 2
  (three launches, the tray counter), level 3 (the Slot row, and a
  Slots-full step if it happens). A restart resumes at the start of the
  unfinished chain; a win marks the level's tutorial done. The pause
  button stays usable; only gameplay taps are gated. The tutorial hold
  uses SimDriver.SetPaused with the view still animating.
- Cards: one per Queue feature and Board Element at its first level
  (Key and Lock share one), no tier card; booster cards at levels 4, 6,
  8 and 11 take exactly their own BoosterIntro entry ("1 free" only when
  one was taken), then a hint rests on the button for 6 s or until
  tapped. Pictures use the game's own pieces: LinkConnectorView for
  links, the Queue's Tube sleeve (QueueView.PlaceTubeSleeve), a real
  SnakeView.
- Save format 2: TutorialFlags (steps done per level, feature and
  booster cards seen, seenThroughLevel). A format 1 save reads with
  seenThroughLevel = HighestCompleted. Dev Set current level N sets it
  to N - 1; Dev Reset tutorials clears every flag. Campaign runs only.
- Edit Mode 3423 and Play Mode 9 tests green; CI green.
