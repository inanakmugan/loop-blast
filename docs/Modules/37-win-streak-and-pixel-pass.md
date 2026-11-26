# Module 37 - Win Streak and Pixel Pass

Phase 8, last menu module (docs/ROADMAP.md, D24, D65, D70, D71). Puts
the two events of the Meta core on screen: their data file, seasons,
map medallions, event screens, win screen cards and loss warning
lines. Gameplay rules do not change.

Read first: docs/DECISIONS.md D24, D27, D51, D57, D65, D67, D70, D71;
docs/STRINGS.md (tone only); docs/LESSONS.md; the Resolved sections of
Modules 31, 32, 33, 35 and 36; the Meta core for events (EventDef,
EventDefs, EventProgress, LossWarning, RewardQueue, Reward,
UnlockSchedule, LevelTierTable, MetaConfig); MetaSession (ActiveEvents,
RecordWin, RecordLoss, LossWarning, TryUnlockPaidTrack); MetaStateDto
and its mapper; AppRoot, MapView, MenuLayout, ScreenStack, ResultDialogs
(win screen and loss warning), RewardCardLayout, MenuDialogs (Dev),
SystemClock, UiConfig and the Play Mode tests.

## Responsibility

- Event data and the current event definitions from the clock.
- Stars per win by level tier and the Win Streak reset.
- Map medallions and the two event screens.
- Event cards on the win screen and event lines in the loss warning.

## Out of scope

Pixel Race (optional, D24); image art (placeholders); level tuning
(Module 38).

## 1. Event data

- Resources/Events/events.json, read in Serialization, validated at
  startup with a clear error: Win Streak checkpoints and chest rewards;
  the Pixel Pass tier table (free and paid rewards per star threshold);
  stars per win per tier (Normal 1, Hard 2, Very Hard 3); season start
  date (UTC), season length (14 days) and season id prefix.
- The EventDefs code defaults stay for tests; the game reads only the
  data file.

## 2. Event rules (Meta, tested in CI)

- Seasons: a pure function gives the current Pixel Pass definition for
  a UTC time: season number from the start date and length, id from
  the prefix and the number, window [start, end). Before the start
  date there is no season. MetaSession asks for the current
  definitions instead of holding a fixed list.
- Stars per win: the win's points come from the level's tier through
  LevelTierTable; the Meta core's win path takes them. Win Streak stays
  1 per win. Pixel Pass keeps its stars on a loss.
- Win Streak: always on (no end within any reachable date). A loss, and
  leaving a level the same way (give up, restart, a declined continue,
  a pending attempt left over), resets the streak to 0 and clears its
  paid chests, so the next run pays them again. When the top
  checkpoint is paid, the streak starts again at 0 the same way. No
  round count is kept or shown.
- Unlocks come from UnlockSchedule (Win Streak 9, Pixel Pass 15) and
  are checked against the highest level reached, never the level being
  played: a replay of level 10 after reaching 15 counts for both
  events. Every campaign win and loss counts, replays included.
- Progress of past seasons is dropped from the save when a new season
  starts. Save format stays 2.

## 3. Map medallions

- From each event's unlock level, a medallion under the top bar on the
  left, Map tab only (the Daily button stays on the right): Win Streak
  shows the current streak; Pixel Pass shows a star, the stars and time
  left (days and hours, or hours and minutes under a day). Tapping
  opens the event's screen through ScreenStack.

## 4. Event screens

- Pixel Pass: header with the season time left and the star count; a
  vertical scrolling track of tiers, each with its star threshold, a
  free reward and a paid reward; reached tiers checked, the next one
  highlighted, paid rewards locked until unlocked. An Unlock button
  with a Demo label unlocks the paid track through
  TryUnlockPaidTrack, only while the season is active, and the
  reached paid rewards go through the reward queue. Built once, like
  the leaderboard rows.
- Win Streak: the current streak, a bar with the checkpoints and their
  chests (paid ones checked), and one line of rules (a loss or leaving
  a level resets the streak).
- Both close with Back or a close button and return to the Map tab.

## 5. Win screen cards

- After the coin cards: the Win Streak card (streak before and after on
  a bar with the next checkpoint), then the Pixel Pass card (stars
  before and after, plus N, the bar to the next tier). Only for
  unlocked and active events.
- Tier rewards earned by the win are taken from the reward queue by
  source and shown in sequence after the event cards, never on the
  map.
- The win screen's height follows the cards it shows: no empty space
  under a single event card.

## 6. Loss warning lines

- The Module 33 loss warning lists event lines from MetaSession's
  LossWarning under the heart line, for example "Win Streak 7 -> 0".
  The warning shows when it has any line (heart or event); the levels
  1 to 3 skip rule is unchanged.

## 7. Dev

- Dev panel (development builds and the Editor): Add streak win, Add
  star, Next season (through a Dev clock offset that never exists in a
  release build) and Reset events.

## Configuration

Medallion, event screen and card layout and motion in UiConfig; event
rules in events.json; all with defaults, validated and covered by
Apply Defaults. No magic numbers.

## Tests

- Meta and Serialization (CI): season number and id at, before and
  across boundaries; stars per tier; a streak reaching the top,
  starting again and paying again; a loss and each kind of leaving
  resetting the streak, then chests paying again; paid track unlock
  paying reached tiers once; old season progress dropped; events.json
  loading and rejecting bad data; events counted on a replay of a
  level below the unlock level.
- Presenters (CI): medallion text and visibility by level; win screen
  card order and values; loss warning lines.
- Play Mode: with Win Streak and Pixel Pass unlocked, win a level and
  see both cards, open both screens from the map, unlock the paid
  track.
- New engine-free test files join the CI list.

## Exit check (owner)

1. Zero compile errors and warnings; Edit Mode and Play Mode tests
   green, counts reported; CI green on the PR.
2. Dev Set current level 15: both medallions on the Map tab; each
   opens its screen.
3. Replay level 10 (Hard): the win screen shows coins, the Win Streak
   card, then the Pixel Pass card with plus 2 stars, with no empty
   space below the cards.
4. Restart a level with a streak of 4: the warning lists the heart and
   "Win Streak 4 -> 0"; confirm and the streak shows 0. Leaving to the
   map does the same.
5. Dev Add streak win up to 10: the chests pay once each, then the
   streak starts again at 0.
6. Pixel Pass Unlock pays the reached paid rewards; Dev Next season
   starts a new season at 0 stars.

## Report format

Plain text: files created and modified, the data file and its fields,
the season rule, stars per tier, the streak reset, the medallions, the
two screens, the win screen cards, the loss warning lines, the Dev
commands, new config fields with defaults, test counts, owner steps in
order with exact menu paths, deviations with reasons.
