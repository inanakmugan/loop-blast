# Module 36 - Map tabs, daily rewards and leaderboard

Phase 8, menu module (docs/ROADMAP.md, D65, D66, D70). Adds the map's
bottom tabs, the daily reward calendar and a representative
leaderboard. Win Streak and Pixel Pass are Module 37. Gameplay rules do
not change.

Read first: docs/DECISIONS.md D24, D25, D27, D51, D57, D65, D66, D69,
D70; docs/STRINGS.md (tone only); docs/LESSONS.md; the Resolved
sections of Modules 31, 32, 33 and 35; Claude
outputs/meta-core/UI-FLOW-DRAFT.md (draft only); the current Meta core
for daily rewards (DailyRewards, its calendar and rules, MetaConfig),
MetaSession (daily calls, Rewards), UnlockSchedule, IClock and
SystemClock, AppRoot, MapView, TopBarView, ScreenStack, MenuDialogs,
EconomyDialogs (shop), LevelIntroPresenter and IntroCardViews,
tutorials.json, UiConfig and the Play Mode tests.

## Responsibility

- Bottom tabs on the map: Shop, Map, Leaderboard.
- The daily reward calendar and its claim.
- A representative leaderboard.
- Intro cards for Daily rewards, Win Streak and Pixel Pass.

## Out of scope

Win Streak and Pixel Pass screens, their win screen cards and loss
warning lines (Module 37); image art (placeholders).

## 1. Map tabs

- A bottom bar with three tabs in the D51 look; the current tab is
  raised. Shop shows the Module 32 shop as a full screen; Map is the
  current map; Leaderboard is section 3. The Play button and the top
  bar stay on the Map tab; the top bar stays on all tabs.
- The layout follows MenuLayout and D61 (the map viewport shrinks by
  the bar height). Tab switches are instant or a short slide from
  UiConfig.

## 2. Daily rewards

- From the DailyRewards unlock level (4), the calendar opens by itself
  on the first map open of each local day, after the Daily rewards
  intro card the first time; it is also reachable from a map button.
- It shows the calendar days with their rewards openly (D65), the
  claimed ones checked, today's highlighted with Claim; claiming credits
  through MetaSession and plays the coin burst.
- Day boundaries and the missed-day rule come from the Meta core and
  the Runtime IClock (local offset). Check whether the WebGL build
  reports a real local offset (Module 31 logged it in development
  builds); if it reads 0 in a browser that is not in UTC, add a small
  .jslib that returns the browser's offset.

## 3. Leaderboard

- Representative (D70): a fixed list of generated players from a seed
  in config, with generic invented names and levels completed spread
  around the campaign; the player is inserted by HighestCompleted.
- Shows the top rows, the player's row highlighted and scrolled into
  view, and a small "demo" label. No network.

## 4. Intro cards

- Daily rewards (4), Win Streak (9) and Pixel Pass (15) get cards from
  tutorials.json, shown on the map (not in a level) the first time the
  player reaches that level, with the seen flags of Module 35.

## Configuration

Tab bar, calendar and leaderboard layout and motion in UiConfig;
leaderboard seed, size and names in a data file or config; all with
defaults, validated and covered by Apply Defaults. No magic numbers.

## Tests

- Presenters (CI): tab state; calendar model for a sequence of days
  (claim, already claimed, missed day, before unlock) with a fake
  clock; first-open-of-day auto show once; leaderboard rows and the
  player's place for several progressions; map intro cards once.
- Play Mode: open the map, switch the three tabs, claim today's reward.
- New engine-free test files join the CI list.

## Exit check (owner)

1. Zero compile errors and warnings; Edit Mode and Play Mode tests
   green, counts reported; CI green on the PR.
2. The three tabs switch; Shop works from its tab and from the coin
   "+".
3. Dev Set current level 4: the Daily rewards card, then the calendar;
   claim; reopen the map the same day: no auto calendar.
4. Leaderboard shows the player's row in the right place and the demo
   label.
5. Dev Set current level 9 and 15: their intro cards on the map once.

## Report format

Plain text: files created and modified, the tab layout, the calendar
flow and the day rule, the time zone check result, the leaderboard
data, the intro cards, new config fields with defaults, test counts,
owner steps in order with exact menu paths, deviations with reasons.

## Resolved during implementation

- Tabs: a bottom bar with Shop, Map and Leaderboard on the bottom safe
  edge; the current tab is raised, scaled and green. Text labels only
  until the image pass. The Play band sits on the bar and the map
  viewport shrinks by its height. A switch slides for tabSlideSeconds
  (0 is instant) and holds input. Every map open shows the Map tab.
- Shop: the Module 32 shop became the Shop page and its dialog mode was
  removed; the coin "+" switches to the Shop tab and Back on a page
  returns to Map. The top bar works on every tab; the Dev and Daily
  buttons show only on Map.
- Arrivals: each map open queues the due map cards in level order, then
  the calendar, one at a time, only when the Map tab is on top and the
  marker walk has finished.
- Calendar: unlocked at level 4; opens by itself when today is
  unclaimed and not yet shown today. Opening it saves lastShownDay in
  the daily record (older saves read as never shown; format stays 2).
  Seven boxes in rows of 4 and 3 with open rewards, today pulsing,
  Claim or "Come back tomorrow", and the line "Days collected: N. Next
  bonus on day M". Claiming credits through MetaSession and takes the
  daily grants out of the reward queue. Boosters not yet unlocked are
  granted as the Meta core does. A missed day keeps the position. The
  map Daily button shows a red dot while today is unclaimed.
- Clock: LoopBlastClock.jslib returns the browser offset, used by
  SystemClock in WebGL players; .NET's time zone elsewhere.
  Development builds log both offsets and the one used. The browser
  reading is deferred to the device pass.
- Leaderboard: leaderboard.json (seed 3636, 49 players, levels spread
  evenly from 0 to 50, adjective plus noun names); a SplitMix64
  generator keeps the roster identical in CI and the player. The
  player is placed by HighestCompleted above ties; ranks are unique.
  The player's row is highlighted and centred on open; a "Demo" label
  in the header. All rows are built when the menu is created.
- Map cards: tutorials.json mapCards for Daily Rewards (4), Win Streak
  (9) and Pixel Pass (15) under the heading "Now unlocked", with the
  Module 35 seen flags; never shown in a level.
- Dev: Reset daily. Play Mode tests dismiss map arrivals after Dev
  level jumps past level 4.
- Edit Mode 3550 and Play Mode 10 tests green; CI green.
