# Module 28 (draft) - Phase 8 screens and flows

Draft for owner review; text only, nothing implemented. Phase 8
(docs/ROADMAP.md). The screens and flows of D24 on top of the Meta
core (Claude outputs/meta-core/SPEC-DRAFT.md): every number and unlock
comes from MetaConfig, UnlockSchedule, LevelTierTable and the EventDefs,
every state change goes through MetaSession. Numbering is a
placeholder; the owner picks it when the spec moves to docs/Modules.

Read first: docs/MECHANICS.md sections 7, 9 and 10; docs/DECISIONS.md
D24, D25, D27, D29, D34, D51, D53, D57; docs/STRINGS.md (wording tone
only, never copied verbatim); Module 24 "Later (Phase 8)" (tall-screen
layout); the Meta core draft spec; the current HudView, OverlayView,
ResultReveal, BoosterBarView, MuteButtonView, LevelPickerView,
GameBootstrap.

## Responsibility

- One menu scene and the gameplay scene (ARCHITECTURE 7: additive
  loading), with a small screen stack for dialogs and cards.
- Screen logic as UI-free presenter classes in Runtime/UI that read
  MetaSession and return what to show; MonoBehaviour views stay thin
  (the Level Editor pattern of ARCHITECTURE 8). Presenters are Edit
  Mode testable with the FakeClock and InMemorySaveStore.
- The Runtime IClock (UtcNow and the device's LocalUtcOffset) and the
  WebGL ISaveStore with the MetaState JSON DTO (Serialization).

## Out of scope

Real payments and ads (all representative, D24); leaderboard beyond a
simulated list; Pixel Race (optional, last); profile and avatars (art
through D26 later); final art and sounds (placeholders on the D51
look); localisation.

## Global rules

- Look (D51): bright, toy-like, light purple gradient scene; round
  chunky buttons with a soft drop shadow and a press squash; rounded
  panels with a darker inner panel; large numerals for coins, hearts
  and prices; no gritty or industrial styling. Dialog in: scale 0.85 to
  1 with a small overshoot; out: fade and scale to 0.9 (durations in a
  UI config asset, no magic numbers).
- Tier theme: the level UI (pause button, level label, booster strip,
  every dialog of that level, the loss dialogs) is tinted by the
  level's tier from LevelTierTable: Normal blue, Hard purple, Very Hard
  red, loss dialogs of Hard and Very Hard with a light skull pattern.
  Copied from the reference; colours as tokens in the UI config.
- Layout: the tall-screen anchoring of Module 24 (top row to the top
  safe edge, bottom strip to the bottom one) applies to every screen.
- Top bar on menu screens: hearts (count, "MAX" or a countdown, a "+"
  below max), coins (count and "+", opens the shop), settings.
- Rewards: shown where earned through the RewardQueue (D24), one card
  per grant group in earn order; coins fly into the top bar counter.
  Changed from the reference, which collects many rewards on the main
  screen behind "Tap to collect".
- One coin-pack card (D25) for every "not enough coins" case.
- Every flow that can lose progress goes through the single loss
  warning (D24).
- Input: every tap handler only calls a presenter; no Meta rule is
  evaluated in a view.

## Main screen and level map

Purpose. Home of the game: where the player is, what is coming, the way
into the next level.

Shows. Top bar. A vertical path of level nodes 1 to 40 (hexagon or
round toy tiles), scrolled so the current level is centred: won levels
with a check, the current one large and pulsing, later ones dimmed with
their number. Node colour by tier (blue, purple with "Hard", red with
"Very Hard"). Unlock previews: a side medallion for the next feature
of category MetaScreen or Booster not yet unlocked ("Lv N" and its
icon), and the medallions of unlocked screens (Daily Rewards while
unclaimed, Win Streak and Pixel Pass with their timers). A big "Play"
button with the current level number. Bottom tabs: Shop, Play,
Leaderboard (representative).

Meta calls. MetaSession.CurrentLevel, State.Progression (records,
highest), Tiers.TierOf, Schedule.LevelOf / IsUnlocked / IntroducedAt
(next preview), HeartCount, IsUnlimitedHearts,
State.Hearts.NextHeartAtUtc, State.Wallet.Coins, CanClaimDaily,
ActiveEvents and EventDef.Remaining, TryDequeueReward (pending reward
cards are shown on arrival).

Transitions. Play or the current node: Level start. A won node: Level
start for a replay. Heart "+" or Play with no heart: Heart refill.
Coin "+": Shop. Medallions: Daily rewards, Win Streak, Pixel Pass.
Settings: Settings. Shop and Leaderboard tabs.

Reference. Path, Play button, tabs and medallions copied. Changed:
locked future nodes show only their number (no picture preview);
side medallions only for features this game has.

Open questions. Node shape (hexagon as the reference, or a rounded
square matching the Slot pad)? Should replays of won levels cost a
heart on loss like the current level (the core does)? Show the best
time per level?

## Level start (heart check)

Purpose. Gate every attempt on a heart and show what the level
introduces.

Shows. No separate start dialog by default: Play goes straight into
the level when a heart is available (the reference has no start
dialog). With no heart and no unlimited period the Heart refill dialog
opens instead. If the level introduces something (Schedule
.IntroducedAt), the matching New Feature or booster intro card opens
over the level before the first input.

Meta calls. MetaSession.TryStartLevel(level) (heart and playability,
resets the continue steps, grants booster intro boosters); on false,
HeartCount and IsUnlimitedHearts decide which dialog shows.

Transitions. Success: gameplay scene, then intro cards, then forced
tutorial steps if any. Failure: Heart refill dialog; closing it
returns to the map.

Reference. Copied: no start dialog, heart taken only on a loss.
Dropped: level-start booster offers (D24).

Open questions. A small start card with the tier badge for Hard and
Very Hard levels ("Hard level!") as the reference's tier recolour is
easy to miss?

## Heart refill dialog

Purpose. Get hearts back when out, or before max.

Shows. Heart count, "MAX" or the countdown to the next heart, a "+1"
button with an ad icon (representative ad: short fake wait), "Refill"
with the price from MetaConfig.HeartRefillPrice, close.

Meta calls. HeartCount, State.Hearts.NextHeartAtUtc, AddHeartFromAd,
TryRefillHearts (false and short of coins: coin-pack card).

Transitions. Back to where it was opened; after a successful refill
from the Play path, straight into Level start.

Reference. Copied (ad +1, full refill 900).

Open questions. Cap ad hearts per day?

## Gameplay HUD additions

Purpose. Tie the existing level HUD to Meta.

Shows. Level label tinted by tier, pause button, coins with "+"
(opens the shop as an overlay that pauses the simulation), the booster
strip: counts from the inventory, "Lv N" on locked boosters, a green
"+" at 0 that opens Booster purchase. Replaces the development counts
of D34 outside development builds.

Meta calls. State.Boosters.Count, BoosterInventory.IsUnlocked,
TryUseBooster after the simulation accepts the use (the existing
BoosterKinds.AcceptedBy event), never before.

Transitions. Pause: Pause and settings. "+": Booster purchase. Coins
"+": Shop.

Reference. Copied. Changed: the shop opened in a level pauses the
simulation. Whether the reference keeps the board running behind
dialogs is not verified; pausing is safer for a deterministic sim.

Open questions. Should the development counts of D34 stay behind a
Dev toggle in development builds?

## Booster purchase

Purpose. Buy more of a booster when its count is 0.

Shows. Booster icon and name, one line of what it does, "x3" and the
price (MetaConfig.BoosterPackSize, BoosterPackPrice), close.

Meta calls. TryBuyBooster(id); false: coin-pack card if
!Wallet.CanAfford, otherwise nothing (locked, not offered).

Transitions. Back to the level with the booster available; the coin
pack card returns here after a purchase (D25).

Reference. Copied (green "+" at 0). Price is Loop Blast's own (3 for
1900).

Open questions. Offer the purchase also when the count is above 0
(long press)?

## Win

Purpose. Celebrate and pay.

Shows. "Level N Completed!", the win coins, "Continue" and a second
button "x2" with an ad icon (representative ad wait); then, in order,
every other grant of RecordWin (event tiers, streak chests) as reward
cards from the queue; then, if a new event or screen unlocks at the
next level, its intro card on the map.

Meta calls. RecordWin(level, ticks, isAdDoubled) once, when the player
picks Continue or x2; TryDequeueReward until empty.

Transitions. Map, with the current node advancing in a short walk
animation. The x2 button is shown from level 1 in this draft (the
reference shows it from about level 10; see open questions).

Reference. Copied: 40 coins, ad doubling. Changed: event rewards are
shown here, in sequence, instead of collected later on the main
screen (D24).

Open questions. From which level does x2 appear (reference: about 10;
a schedule entry would keep it data-driven)? "Next level" button to
skip the map?

## Loss and continue

Purpose. The second chance of D25.

Shows. Title and body by loss reason ("Out of space" or "Locked", own
wording in the tone of STRINGS out_of_space_* and locked_*), a fixed
illustration (not the board), "Tap to see the game" that hides the
dialog to look at the board, the continue button with the price
(MetaSession.ContinuePrice: "Free" for the first continue in the game,
then 900, 1900, 2900, 2900...), and a close button that declines.

Effect of a continue. Out of space: the temporary Slot row above the
normal Slots takes the excess parked Shooters so that one normal Slot
is free; Shooters there can be launched but nothing parks there again;
a linked group may be split and launches whole (D25, copied). Locked:
the front-row Locks open (D25, ASSUMED).

Meta calls. ContinuePrice, TryBuyContinue; false: coin-pack card.
Declining opens the single loss warning; confirming it calls
RecordLoss(level).

Transitions. Continue: back to the level, simulation resumes.
Decline: loss warning, then Defeated card ("Level N - Defeated", -1
heart or the infinity heart while unlimited, "Retry"), then Retry
(Level start, which may open the heart refill) or the map.

Reference. Copied: one dialog for both reasons, price steps, free
first continue, temporary row. Changed: the third step (2900) is set;
the paid offer strip below the dialog is dropped (D24); the streak
warnings are folded into the single loss warning.

Open questions. Is the continue offered more than once per attempt
without limit (the core allows it, 2900 repeating)? Does the
simulation support a second "Out of space" continue with the
temporary row already open?

## Single loss warning

Purpose. One place that lists everything a loss costs (D24).

Shows. A list built from MetaSession.PendingLossWarning: the heart
line (hearts now and after, absent while unlimited), then one line per
event that would lose points (Win Streak: "5 wins, falls back to 3").
Buttons: "Keep playing" (back) and "Give up" (confirm). When the list
is empty (unlimited hearts, no streak at risk) the warning is skipped
and the action goes ahead.

Meta calls. PendingLossWarning; on confirm RecordLoss(level).

Transitions. Opened from three places: declining a continue, Restart
in the pause menu, Return to main menu in the pause menu. Back: where
it came from. Confirm: Defeated card (decline), a fresh Level start
(restart) or the map (leave).

Reference. Changed: the reference shows one warning per event on the
give-up dialog and extra strips on the continue dialog; Loop Blast
shows one list.

Open questions. Restart on Level 1-3 (tutorial levels): free of heart
cost?

## Pause and settings

Purpose. Pause the level and hold the few settings.

Shows. In a level: Resume, Restart, Return to main menu, sound slider
(music and effects, D53; one slider or two?), vibration toggle as a
placeholder (no-op on WebGL, D54; shown disabled with a short note or
hidden), version. From the map: the same panel without Restart and
Return, plus Credits/Privacy as plain text pages.

Meta calls. None for the toggles (settings go to ISaveStore as a
separate small settings record, not MetaState; see open questions).
Restart and Return go through the loss warning.

Transitions. Resume: level. Restart and Return: loss warning.

Reference. Copied: layout and restart/return. Dropped: contact,
privacy settings dialog, user id.

Open questions. Settings inside MetaState (one save) or a separate
settings record? Two sliders (music, effects) or one?

## Shop

Purpose. Representative coin shop (D24): shows the economy without
payments.

Shows. Coin packs 1,000 / 5,000 / 10,000 / 25,000 / 50,000 / 100,000
with a toy coin pile per pack, a "Popular" ribbon on one and a "Best"
ribbon on the largest, a price label marked as a demo ("Free demo").
Tapping credits the coins at once with a coin burst.

Meta calls. CreditCoins(amount). Pack sizes in a shop config asset.

Transitions. Opened from the top bar "+", the Shop tab or in level;
close returns.

Reference. Pack sizes copied; no-ads banner and bundles dropped (D24).

Open questions. Should the demo shop be limited (for example once per
pack per day) so the economy still means something when shown to a
studio?

## Coin-pack card

Purpose. The single "not enough coins" card (D25).

Shows. "Not enough coins", the missing amount, two or three of the
shop packs, close.

Meta calls. CreditCoins(amount) through the same shop config.

Transitions. Buying returns to the dialog that opened it (continue,
booster purchase, heart refill) with the purchase still to be
confirmed by the player; closing leaves that dialog open (D25).

Reference. Changed: the reference opens the full shop.

Open questions. Auto-complete the original purchase after buying
coins, or require a second tap (D25 reads as a second tap)?

## Daily rewards

Purpose. Bring the player back each day.

Shows. Intro card the first time (unlocked at level 4, after level 3).
A 7-day calendar of toy boxes; claimed days opened with their reward,
today's box glowing, later boxes closed with a "?" (the reference
hides them; see open questions). A cumulative track below with the
claimed day count and the milestones 8, 15, 23 with their rewards.
"Tap to claim".

Meta calls. CanClaimDaily, TryClaimDaily (grants into the reward
queue, shown here), State.Daily (ClaimedDays, CalendarIndex),
Config.DailyCalendar, Config.DailyMilestones, State.Daily
.NextMilestone.

Transitions. Opened from the map medallion, and once automatically on
the first map visit of a day while claimable; close returns to the
map.

Reference. Copied: calendar, cumulative track, medallion while
unclaimed. Day boundary: local midnight (owner decision).

Open questions. Show the calendar rewards openly (Loop Blast could
show them to drive return visits) or keep the "?" boxes?

## Win Streak

Purpose. Event screen for the streak (D24).

Shows. Intro card on first unlock (level 9) with the rules in four
short lines (tone of STRINGS win_streak_tips). A track of wins with
the checkpoints 3, 6, 10 as chests and their rewards, the current
count, the last checkpoint marked, the time left.

Meta calls. ActiveEvents (kind WinStreak), State.EventOf(id),
EventDef.Tiers, Rule.Checkpoints, Remaining.

Transitions. Map medallion; the win flow shows the chest when a
checkpoint is reached; the loss warning shows the fall-back.

Reference. Modelled on the reference's checkpoint streak (named
differently there). Changed: the warning sits in the single loss
warning.

Open questions. Event schedule: a fixed weekly window, or always on
with a new id after the last checkpoint?

## Pixel Pass

Purpose. Season pass event screen (D24).

Shows. Intro card on first unlock (level 15). Ten tiers in a
horizontal or vertical track, each with a free reward (top) and a paid
reward (bottom, with a lock until the paid track is unlocked), the
key count and the keys to the next tier, the time left. An "Activate"
button for the paid track, representative (no payment).

Meta calls. ActiveEvents (kind PixelPass), State.EventOf(id),
EventDef.Tiers, TryUnlockPaidTrack (grants the paid backlog into the
reward queue).

Transitions. Map medallion; tier rewards appear in the win flow.

Reference. Copied: free and paid tracks, keys per win. Changed: paid
track is a demo unlock; avatar and frame rewards dropped (no profile).

Open questions. Season length and how new seasons get their id (data
file of EventDefs)?

## New Feature card

Purpose. Introduce a Queue feature or Board Element at its level.

Shows. "New Feature", a big render of the element on a toy pedestal,
its name, "unlocked!", one line, "Continue". One card per feature in
Schedule.IntroducedAt(level) order (level 13 shows Lock then Key).

Meta calls. Schedule.IntroducedAt(level), filtered to categories
QueueFeature and BoardElement; a "seen" flag per feature (see open
questions).

Transitions. Over the level before the first input; Continue: next
card or the level.

Reference. Copied. Tier unlocks (first Hard, first Very Hard) get a
short card too ("Hard levels ahead") - changed, the reference only
recolours.

Open questions. Store "seen" flags in MetaState (one more set) or
show the card on every first attempt of the intro level until it is
won?

## Booster intro card

Purpose. Introduce a booster and give one free.

Shows. Big booster icon, name, one line, "Claim!". The grant was
already applied by TryStartLevel (source BoosterIntro); the card is the
reward queue entry. Followed by the forced step "Tap the booster!".

Meta calls. TryDequeueReward (BoosterIntro grants).

Transitions. Claim: forced tutorial step on the booster button, then
the level.

Reference. Copied.

Open questions. None beyond the forced step rules below.

## Forced tutorial steps

Purpose. Teach the first rules and each booster.

Shows. Dim overlay with a cut-out around the target, a pointing hand,
the mascot Bot with a speech bubble; only the target is tappable. Info
cards (dim overlay, tap anywhere) for rules without a target.

Steps (data, keyed by the tutorial features of the schedule):
- Level 1 (TutorialPickShooter): pick the front Shooter; wait while it
  travels (info); "Ammo left, use it from the Slot" when it parks, tap
  the parked Shooter.
- Level 2 (TutorialFiveTrays): Tray counter highlighted, "Five Bots can
  ride at once" (info).
- Level 3 (TutorialSlotsFull): when the Slots first fill, "Slots are
  full! Send one back or lose!" with the cut-out on the Slots.
- Boosters (4 Add Tray, 6 Hand, 8 Shuffle, 11 Super Shooter): after
  the intro card, "Tap the booster!" on its button; Hand and Super
  Shooter continue with a second step on the pick target.

Meta calls. Schedule.IntroducedAt and a "tutorial done" flag per step
(see open questions). The simulation is paused while a forced step
waits, and the step's target is the only input forwarded.

Reference. Copied: forced steps and info cards, Level 1-4 content.
Changed: the Slots-full bubble is on level 3 (schedule), not 4.

Open questions. OQ17: during step 1, are other front-row Shooters
blocked? Do forced steps repeat if the player restarts before
finishing them?

## Flow summary

Map -> Play -> (heart refill if needed) -> level (intro cards,
tutorial steps) -> win (coins, x2, event rewards) -> map, or loss ->
continue (price steps, coin-pack card) -> declined -> single loss
warning -> Defeated -> retry or map. Pause -> restart or leave -> loss
warning. Map medallions -> daily rewards, Win Streak, Pixel Pass.

## Tests

Edit Mode presenter tests with the FakeClock and InMemorySaveStore:
map node states and tiers, preview of the next unlock, Play gating on
hearts, continue button labels across the price steps, loss warning
lines and the skip when empty, reward queue order on win, daily
auto-open once per local day, booster strip counts and locks, coin
pack card return paths. A play-mode smoke test for the full loop
(ROADMAP exit: main menu through several levels).

## Exit check (owner)

- Full session loop from the main menu through several levels, a loss
  with a continue, a declined continue, a daily claim and an event
  tier, on WebGL in a phone browser.

## Later

- Leaderboard (simulated rows, +1 per win), Pixel Race (optional),
  profile and avatars (D26 art), menu music (Module 23 Later),
  `Loop Blast > Dev > Clear Saved Data`.
