# Module 33 - Result flow

Phase 8, third menu module (docs/ROADMAP.md, D65, D66, D67). Everything
between the end of a level and the map: the win screen with x2 and the
reward queue, the continue offer with the temporary Slot row, the
single loss warning and the Defeated card. Gameplay rules do not
change, except the Locked continue of D25 if the simulation lacks it.

Read first: docs/DECISIONS.md D23, D25, D34, D51, D53, D65, D66, D67;
docs/MECHANICS.md (continue flow, loss reasons, Locks); docs/STRINGS.md
(tone only); docs/LESSONS.md; the Resolved sections of Modules 12, 31
and 32; Claude outputs/continue-flow/SPEC-DRAFT.md and REPORT.md
(drafts: D67 wins); Claude outputs/meta-core/UI-FLOW-DRAFT.md (draft
only); the current continue code in the Simulation (Sim, SimState, the
continue inputs and events, the temporary Slot row), MetaSession
(RecordWin, RecordLoss, continue pricing, Rewards queue), UnlockSchedule,
LevelLoopPresenter, PausePresenter, HeartRefillPresenter,
CoinPackCardPresenter, LevelDialogs, OverlayView, ResultReveal,
GameBootstrap, GameView, SlotsView, AppRoot and the Play Mode tests.

## Responsibility

- The win screen: what the win gave, x2 from level 10, back to the map.
- The continue offer for each loss reason, paid with coins (or the
  free continue where the Meta core gives one), with the temporary
  Slot row drawn when it opens.
- One loss warning in front of every action that costs a heart.
- The Defeated card after a loss is accepted.

## Out of scope

Booster intro cards and tutorials (Module 35); event rewards, event
progress lines and the leaderboard (Module 36); image art
(placeholders, D65).

## 1. Win screen and reward queue

- Title "Level N", "Completed", the win coins with a count-up; tinted by
  tier. The win is already recorded at the Won event (Module 31).
- x2 (D67): a new UnlockSchedule entry at level 10. From level 10 the
  screen shows "x2" next to Continue; the representative ad wait
  (UiConfig adWaitSeconds), then the level's win coins are credited
  once more and the count-up doubles. One x2 per win. Before level 10
  only Continue.
- Reward queue (D67): the screen consumes the LevelWin entry of this
  win from MetaSession.Rewards. BoosterIntro entries are left in the
  queue. The view is written as an ordered list of reward cards so
  Module 36 can add event cards without a new screen; in this module
  the list holds only the coins.
- Continue returns to the map with the marker move of Module 31.

## 2. Continue offer

- Shown when the simulation reports a loss that can be continued:
  "Out of space" (Slots full) and "Locked" (stall). One title and one
  line per reason in our own words (STRINGS.md tone), a placeholder
  icon, the price from the Meta core price steps (or "Free" for the
  free continue), the coin balance, Continue, and close (which declines).
- Coins short: the coin-pack card of Module 32 opens over it; after
  buying, the player taps Continue again.
- "Show the game" (D67): while the button is held the dialog and the
  backdrop hide so the Board is visible; releasing shows them again.
- Accepting sends the simulation's continue input; the level resumes
  from the same state. Unlimited per attempt (D65).
- Out of space: the temporary Slot row opens. SlotsView draws it (it
  draws nothing for it today), with its own look from UiConfig, and
  removes it when the simulation closes it.
- Locked (D25): the front-row Locks open. If the simulation does not
  implement this yet, add it in the Simulation with tests, keeping
  determinism; say so in the plan.
- A second "Out of space" while the temporary row is open: offer the
  continue again at the next price if the simulation supports it;
  otherwise stop and report in the plan (D67).

## 3. Single loss warning

- Opened by: closing the continue offer, Restart in the pause panel,
  Return to map in the pause panel.
- Lists what the action costs: the heart line (one heart, with the
  current count). Written as a list so Module 36 can add event
  progress lines.
- Skipped when the list is empty: unlimited hearts, or levels 1 to 3
  (D65, Module 32), and the action runs at once.
- Buttons: the action ("Give up", "Restart", "Leave") and "Keep
  playing", which returns to the dialog it came from (the continue
  offer or the pause panel).

## 4. Defeated card

- After the loss is accepted: "Level N", "Defeated", the heart leaving
  the counter (infinity while unlimited), Retry and Map. RecordLoss
  happens once, as in Module 31.
- Retry goes through the heart check; with no heart it opens Heart
  refill from Play (Module 31).
- Map returns to the map with the countdown visible.

## Configuration

Every new value is a UiConfig or MetaConfig field or an UnlockSchedule
entry with a default, validated and covered by an Apply Defaults
command. No magic numbers in views or presenters.

## Tests

- Presenters (CI): win screen model per level (x2 before and from level
  10, one x2 per win, coins credited once more), the LevelWin entry
  consumed and BoosterIntro entries left; continue offer per reason,
  price steps across several continues, free continue, coins short to
  the card and back; loss warning list and skip rules from all three
  openers; Defeated card with and without unlimited hearts; Retry with
  and without a heart.
- Simulation (CI), if changed: the Locked continue opens the front-row
  Locks; a second Out of space with the temporary row open; full event
  lists deterministic.
- Play Mode: a level lost to Out of space, continued once (temporary
  row drawn), then won; a level declined to the Defeated card and back
  to the map with one heart less.
- New engine-free test files join the CI list.

## Exit check (owner)

1. Zero compile errors and warnings; Edit Mode and Play Mode tests
   green, counts reported; CI green on the PR.
2. Win a level before and after level 10: x2 only from 10, coins
   doubled once.
3. Fill the Slots: the continue offer appears, Show the game hides it
   while held, Continue opens the temporary row, the level goes on.
4. Get a Locked loss: Continue opens the front-row Locks.
5. Decline a continue: the warning, then Defeated, then the map with a
   heart gone; on level 2 no warning.
6. Pause Restart and Return to map on level 4 go through the warning.

## Report format

Plain text: files created and modified, the reward queue handling, the
continue flow per reason and what changed in the Simulation (if
anything), the temporary row view, the warning and Defeated flows, new
config fields and schedule entries, test counts, owner steps in order
with exact menu paths, deviations with reasons.
