# Loop Blast - Decisions

Numbered, append-only. A decision is changed by a new entry that
supersedes it, never by editing the old one. Format mirrors Gate Rush.

## D1: Reference game and version

**Decision.** The reference is the genre's reference title, build 0.36.3
(600), Turkish locale, as installed on the owner's phone. It is not
named anywhere in this repository. English gameplay videos (a Levels
1-10 walkthrough of an older build, and a Level 15 clip matching the
current unlock order) are secondary evidence; where they differ from the
installed build, the installed build wins.

**Rationale.** The installed build can be opened and re-checked at any
time; the videos cannot. Known difference: booster unlock levels in the
older walkthrough (6/8/14/18) vs 0.36.3 (7/12/15/18).

## D2: Project name and mascot

**Decision.** The project is named Loop Blast. The launchable unit is
called a "Shooter"; the mascot character is to be chosen separately and
will not reuse the reference's character.

**Rationale.** Reusing the character would copy the reference's
identity. The name does not reference the mascot so the character can
change without renaming. "Loop" also names the tap-flow-repeat cycle.

## D3: Target platforms

**Decision.** WebGL (itch.io) and Android, both from the start. WebGL is
the public portfolio link; Android is a development build for feel,
haptics and performance. Store release is out of scope unless a studio
asks for it.

**Rationale.** Unlike Gate Rush, this game depends on tap feel and
timing. Testing only in a browser would leave the core experience
unverified.

## D4: Architecture inherited from Gate Rush, with changes

**Decision.** Keep the Core / Meta / Platform split, assembly
definitions enforcing engine separation, and the documentation set.
Replace the Solver layer with a deterministic Simulation layer that both
the game and the level tools run. Give the Runtime layer a performance
budget from day one (pooling, single-material board).

**Rationale.** Gate Rush is a static puzzle; Loop Blast is a real-time
simulation. The shared discipline is worth keeping and signals a
consistent way of working; the simulation-centred core is the honest
answer to a different problem. See ARCHITECTURE sections 3-4.

## D5: What the solver answers

**Decision.** The solver is three separate questions with three APIs:
Validate (structural, I1), Playable (deterministic policy replays),
Pressure (difficulty metrics). No exhaustive search over tap sequences.

**Rationale.** Gate Rush's solver cost time because "solvable" and
"playable" were conflated and the question was fixed late. Here the
invariant ammo == cubes makes solvability trivial; the real question is
slot pressure under reasonable play, which policy replays answer.

## D6: Level editor must be first-class

**Decision.** The level editor is a core deliverable, not a convenience.
It is a Unity EditorWindow with pixel painting, PNG import against a
designer-defined palette, queue auto-generation with manual override,
and a live panel running Validate / Playable / Pressure on every edit.

**Rationale.** All content is hand-authored pixel art; without strong
tooling, level production is the bottleneck.

**Rejected.** An in-game editor screen (2026-10-25): levels are authored
by the owner on a machine with Unity open, players never author levels,
and the portfolio story (tooling plus solver integration) is told by the
EditorWindow; the in-game version would cost its own UI, touch painting
and file handling for no use case.

## D7: Invariant - ammo equals cubes per color

**Decision.** Every level satisfies, per color, total shooter ammo ==
cube count. The validator rejects levels that violate it. Every shot
destroys exactly one cube; shots at other colors do not happen.

**Rationale.** Verified on Level 1 (90/90, 90/90) and consistent with
~20 levels of play: a level never ends with cubes left and no ammo.
"All ammo spent" and "board cleared" are the same event, which also
removes a whole class of lose conditions.

## D8: Lose condition

**Decision.** The loss implemented first is: a shooter (or linked
group) finishes a lap with ammo left and finds no free slot(s). Running
out of trays is a wait, not a loss. Slots being full is a warning
state, not a loss. Whether later levels introduce other loss conditions
is unknown (the owner has played ~20 levels); the simulation keeps the
loss check as a pluggable rule so more can be added without touching
the loop.

**Rationale.** Observed directly: Level 4 warning text, Level 8 and 19
loss screens, and the owner's confirmation. Keeping trays and slots as
two independent resources is what gives the game its tension. Owner
will keep playing and report any other loss (MECHANICS OQ8).

## D9: Finale mode

**Decision.** When the remaining shooters (queue + slots + conveyor)
number at most the tray count, conveyor speed doubles, the exit
is closed (shooters with ammo keep lapping instead of parking), parked
shooters still require a tap to relaunch, and the mode always ends in a
win. Speed change is applied instantly in the simulation with a short
presentation tween (tunable, default 0.25 s).

**Rationale.** Measured on three levels (lap 5.5 s -> 2.7 s, slots stay
empty). Removes dead time once the player has no decisions left.

## D10: Colors are exact

**Decision.** A palette entry is one color; near shades are different
colors with different shooters. Image import matches to the designer's
palette with a tolerance and flags outliers; it never merges shades.

**Rationale.** Level 11 uses red, orange and yellow as three separate
shooter types. Auto-quantization would silently break I1.

## D11: Queue rules

**Decision.** Only the front row is selectable, any column. Hidden ("?")
shooters reveal on reaching the front row. Linked groups launch only
when fully horizontal in the front row, take one tray per member, ride
on consecutive trays, park as a group needing one slot per member, and
a 0-ammo member stays with its group until all members are spent.

**Rationale.** All points verified by the owner in play or by
screenshots (Level 16 link shapes, Level 19 loss with a 0/10 pair).

## D12: Documentation language and workflow

**Decision.** Docs, code, commits, PRs and Claude Code prompts in
English; design conversation in Turkish. Decisions are recorded here as
they are made; open questions live in MECHANICS section 13 until
answered, then become entries here.

**Rationale.** Same as Gate Rush; the docs are consumed by Claude Code
and by studios reading the repo.

## D13: Meta scope - DEFERRED

**Decision.** Not yet taken. Options on the table: (a) core only with a
minimal level select; (b) core + hearts/coins/boosters/continue with no
IAP or ads; (c) full clone including shop and leaderboard mock.

**Rationale.** Depends on how much portfolio value the meta adds versus
the time it costs. To be decided after the core and editor exist.

## D15: Stall is detected exactly and counts as a loss

**Decision.** The simulation detects a stall exactly, not
heuristically: a state is a stall when no sequence of player actions
can bring a Shooter whose Color is currently exposed onto the Conveyor.
Detection is a timeless reachability search over resources (free Trays,
free Slots, Queue advancement per column, link geometry) using the
Shooters' true data (hidden "?" included). It runs when a full lap
passes with zero hits or on every park/launch event, whichever the
implementation finds cheaper. A detected stall ends the level as a loss
through the same flow as the slot overflow: a reason line ("No shooter
can reach its color"), the same Continue offer (free once, then coins,
clearing Conveyor and Slots), otherwise -1 heart. The solver's Playable
policies use the same function; a policy that stalls has failed, and
Pressure reports it.

**Rationale.** The reference leaves the player tapping forever with no
feedback. Because the state is provably dead, ending it is fair, and
routing it through the existing loss flow keeps one system instead of
two. Exact detection is cheap in a deterministic simulation: the ray
results exist every tick and the search space is a few hundred states.
Alternatives rejected: a "Stuck" prompt without a loss (lets the player
avoid the consequence of a real mistake), and doing nothing.

## D16: Super Shooter removes the chosen Color everywhere

**Decision.** When the Super Shooter clears a Color, every Shooter of
that Color is removed from the Queue (hidden "?" ones included), from
the Slots and from the Conveyor, returning their Trays. The simulation
emits one ShooterRemoved event per unit so the view can play the
sparkle in each place.

**Rationale.** The reference verifiably removes Queue Shooters of that
Color; the other locations were not observed. A Shooter with nothing
left to hit has no purpose and would only occupy a Slot or Tray, and
leaving it would break the ammo == cubes invariant (D7). Owner's call.

## D17: Shuffle moves hidden Shooters too

**Decision.** Shuffle permutes every unlinked Shooter in the Queue,
hidden "?" ones included. A hidden Shooter stays hidden in its new
cell and reveals when it reaches the front row, as usual. Linked
groups never move (verified reference behaviour).

**Rationale.** Owner's call; the reference was not observed with "?"
in the Queue at shuffle time. Excluding hidden Shooters would make
Shuffle leak information (anything that did not move is a "?") and
would weaken the booster on the levels where it matters most.

## D18: The Shooter character is a Bot

**Decision.** Shooters are small boxy robots ("Bots"): a single-color
body, a screen face that shows the ammo number, two antennae. Variants:
hidden Shooter = a Bot with a static/noise screen and a grey body;
linked group = Bots joined by a cable; Super Shooter = a gold Bot with
a jetpack. During the Runtime MVP a Bot is a colored square with the
number on it; the real sprites come in Phase 7.

**Rationale.** Fits the conveyor, factory and pixel theme and the name
Loop Blast; the variants map onto natural robot features; the
silhouette is distinct from the reference's character; simple geometry
keeps art production cheap and squash/stretch easy.

## D19: Finale trigger counts Slots, not Trays

**Decision.** Supersedes the trigger in D9. The Finale starts when the
remaining Shooters (Queue + Slots + Conveyor) number at most the Slot
count. The validator rejects a level whose Slot count is greater than
its Tray count. Everything else in D9 stands.

**Rationale.** With the default 5 Trays and 5 Slots nothing changes.
Add Tray raises only the Tray count, and under the reference rule it
pulls the Finale earlier, which makes the booster partly a skip button.
Tying the trigger to Slots removes that. Requiring Slots <= Trays keeps
the guarantee that everything left can ride at once when the exit
closes, so the Finale still cannot lock.

**Rejected.** min(Trays, Slots): equivalent once Slots <= Trays is
enforced, but harder to read.

## D20: Linked group launch rule and link geometry

**Decision.** Supersedes the launch rule and geometry in D11. A linked
group can be launched when every member is either in the front row or
directly behind another member of the same group in its column. This
covers the verified cases: horizontal groups in the front row, vertical
pairs, and diagonal or far links that block their column. Members need
not be neighbours; the validator drops the adjacent-chain check. Group
size has no upper limit beyond the Queue itself (2..5 seen). The Queue
column limit is raised from 4 to at least 5 (maximum OPEN). One function
answers "is this group launchable" for the simulation, the stall
detector and the solver policies. Tray, Slot and 0-Ammo rules of D11
stand.

**Rationale.** The owner verified that vertical pairs launch and
diagonal links block (MECHANICS 5.2). Under the old rule a vertical pair
could never launch and the stall detector would end such levels as
lost. The single rule matches every verified case without inventing
behaviour for unseen shapes; those stay OPEN in MECHANICS.

## D21: Hit Demand is defined per Board Element

**Decision.** I1 is generalised: per Color, total Shooter Ammo equals
total Hit Demand. Every Board Element type states its Hit Demand per
Color (Cube 1; Hard Pixel N; Door and Snake their length; Pixel Pipe its
capacity; Key, Surprise Pixel as a Cube, Wall 0). One pure function in
Core computes it; the validator, the level editor's queue generator and
the solver call that function and nothing else. A new element type is
added by first writing the test of its Hit Demand. The solver
cross-checks every Playable run: Ammo spent equals the computed demand,
and a won run ends with no Ammo and no element left.

**Rationale.** Levels in the reference always have exactly enough Ammo,
and later elements make the count non-obvious. A single definition plus
a simulation cross-check catches a wrong formula the first time a level
is played by the solver, instead of by a player.

## D22: Pixel Pipes are single-color in the first version

**Decision.** A Pixel Pipe has one Color and one capacity, and
disappears when the capacity reaches 0. Color chains are left for later.

**Rationale.** The chain behaviour is not understood (MECHANICS OQ13),
including a refill of previously destroyed Cells after a recolour, which
looks like the reference's own fix for a dead state. The Hit Demand
formula does not depend on the choice, so chains can be added later
without touching I1.

## D23: The stall check ignores boosters

**Decision.** D15 is clarified: "no sequence of player actions" means
normal actions only (launch, relaunch, wait). Boosters are not
considered. A dead state ends the level through the loss flow with the
"Locked" reason and the usual continue offer, as in the reference
(Level 112). No hint to use a booster is shown.

**Rationale.** Owner's call: a booster is the player's own choice, and
the game should not advertise it as the way out. The reference behaves
the same way.

**Rejected.** Keeping the level alive with a "use a booster" hint while
a helpful booster is in the inventory.

## D24: Meta scope

**Decision.** Supersedes D13. Loop Blast has:
- Core meta: coins, hearts with regen and refill, booster inventory,
  continue (D25), level map with normal / Hard / Very Hard tiers and
  their color themes, tutorials (forced steps and info cards), New
  Feature and booster intro cards, all data-driven.
- Representative shop (coin packs credit coins on tap, no payment) and
  representative leaderboard (+1 score per win, simulated rows), as in
  Gate Rush. Rewarded-ad buttons are representative (short fake wait).
- Daily rewards.
- An event framework: start and end time, progress, reward table, read
  from data. Events on it: Pixel Pass (free and paid tracks, paid track
  representative) and Win Streak (checkpoints; a loss falls back to the
  last checkpoint). Pixel Race (simulated racers) is optional, added
  last if time allows.
- One streak-loss warning: give up, restart and declining a continue
  show a single dialog listing everything the player will lose (heart,
  streak, race), instead of one dialog per event.
- One reward queue: rewards are shown where they are earned, several in
  sequence, instead of "tap to collect" on the main screen.

**Rationale.** Each system shows a different skill to a studio:
economy rules, time-based systems behind IClock, data-driven events and
UI flows. The two event types chosen are the most common live-ops
patterns. The warning and reward changes fix two things the owner found
tiring in the reference.

**Rejected.** Pixel Arena, Fire Mission and Medal Rush (variants of the
race); Fairy Forest (a separate mini-game, high cost); Temple Mission
(only meaningful on top of the other events); no-ads purchase, Defeat
Offer and level-start offers (nothing to show without real payments).

## D25: Continue flow

**Decision.** The continue follows the reference: after "Out of space" a
temporary Slot row takes the excess parked Shooters, leaving one normal
Slot free; Shooters in that row can be launched but never park there
again; a linked group may be split across the rows and launches as a
whole. Price per attempt: first continue free once in the game, then
900, then 1900 (further steps in config). After "Locked" the continue
opens the front-row Locks (ASSUMED, reference not observed). With too
few coins the button opens a small coin-pack card; buying returns to the
continue dialog; closing the card leaves the continue dialog open. The
same card is used when buying a booster.

**Rationale.** The temporary row is a well-designed second chance: it
helps without erasing the situation, and it rewards the player for
emptying the normal Slots first. One purchase card keeps the coin flow
in one place.

## D26: Art pipeline

**Decision.** Bot sprites, variants, avatars and menu art are produced
as in Gate Rush: prompts are written in chat, images generated in
ChatGPT by the owner, then reviewed in chat for fit before import.
Avatars are Bot variants. Gameplay art prompts come in the feel phase,
menu and shop art in the meta phase.

**Rationale.** Worked well for Gate Rush's UI; keeps the style
consistent and the cost low.

## D27: Unlock schedule is our own and data-driven

**Decision.** Loop Blast targets 30-40 levels (50 at most). The unlock
levels recorded in MECHANICS are reference only. Every feature unlock
(boosters, Queue features, Board Elements, difficulty tiers, meta
screens and events) is read from one data file, never hardcoded. Each
new feature gets an intro level followed by one or two levels that use
it before the next one arrives. Draft, to be tuned as levels are made:
- 1-3 tutorial (pick a Shooter, five Trays, Slots full)
- 4 Add Tray, 5 Surprise Shooter, 6 Hand, 7 Linked Shooter, 8 Shuffle
- 10 Hard Pixel and the first Hard level, 11 Super Shooter
- 13 Key and Lock, 16 Door, 19 Pixel Pipe, 22 Surprise Pixel, 25 Snake
- 28 Wall and the first Very Hard level
- 29+ mixed levels, difficulty curve set by Pressure
- Meta: daily rewards after 3, Win Streak at 9, Pixel Pass at 15

**Rationale.** The reference spreads 13 features over 120 levels; at our
level count that schedule would hide most of them. Keeping the schedule
in data lets it move freely while levels are play-tested.

## D28: No park delay

**Decision.** A Shooter that parks in a Slot can be relaunched on the
next tick. SimConfig park delay defaults to 0 and stays configurable;
validation accepts 0.

**Rationale.** Owner verified in the reference that a parked Shooter
relaunches at once. Under Slot pressure the right move is to send a
landing Shooter straight back; a 1.2 s lock made levels feel
unresponsive and pushed the player into avoidable losses. The 1.2 s
measured from video was the landing animation.

## D29: Hand booster rules

**Decision.** While Hand is active the Queue view grows (scrolling if
the Queue does not fit) and every pickable Shooter pulses. Any Shooter
in the Queue can be picked, at any depth. Picking a member of a linked
group launches the whole group whatever its shape; if there are not
enough free Trays for the whole group the pick is refused and the
booster is not spent. Hidden "?" Shooters reveal on pick. Locked
Shooters cannot be picked: they do not pulse, and a tap on a Lock gives
a short refusal cue (shake and sound) without spending the booster.
Closing Hand with its close button spends nothing.

**Rationale.** Verified in the reference (Levels 149 and 153) except
the Tray check and the depth limit. The reference shows about five rows
but the partly visible rows below are pickable, so a fixed row limit
would be arbitrary.

**Rejected.** Limiting Hand to the first five rows.

## D30: Key to Lock pairing

**Decision.** A Key is released on the tick the last element between it
and some Board edge is removed; no Ammo is spent. Each released Key
goes to the free front-row Lock horizontally nearest to it; ties go to
the left Lock; Keys released on the same tick choose from left to
right. With no free front-row Lock the Key waits in place and flies
when a Lock reaches the front row.

**Rationale.** Release timing verified on Levels 40 and 98. The
pairing matches every case seen (two Keys released together took the
Lock on their own side), is deterministic, and lets the player predict
which column a Key will open.

## D31: Door hit count and Snake length

**Decision.** A Door has its own hit count, set in the level editor;
its Hit Demand is that count. Its drawn length shrinks in proportion to
the hits left and the Cells behind it are exposed as it retracts; the
remaining count is shown on the housing. A Snake's Hit Demand is its
body length: each hit removes one Cell from the head end.

**Rationale.** Both observed in the reference (Level 82 and 55 for
Doors, Level 101 for Snakes). Showing the Door count fixes the one
thing the reference hides: how much Ammo a Door needs.

**Rejected.** One hit per Door Cell (simpler, but does not match the
reference and removes a design lever).

## D32: Super Shooter on board elements

**Decision.** Super Shooter removes every element of the chosen Color:
Cubes, Hard Pixels, Doors, Snakes, single-color Pipes and Surprise
Pixels of that Color (hidden or not). Walls and Keys are untouched; a
Key exposed by the removal is released by the normal rule.

**Rationale.** The Color's Shooters are removed everywhere (D16), so
anything of that Color left behind could never be cleared. Not yet
observed in the reference for non-Cube elements; revisit when seen.

## D33: Egg Box is not included

**Decision.** The Egg Box element (Level 140) is not in Loop Blast. It
is recorded in MECHANICS for reference.

**Rationale.** Its rays pass through the front egg and hit the back
egg of the same Colour first, which breaks the first-element-blocks
rule the whole game is read by. It adds little over Hard Pixels, and
the element list is already larger than Gate Rush's.

## D34: Booster counts before the meta phase

**Decision.** Until the meta phase, booster counts come from a
development setting (default 3 of each), reset when the level starts.
Unlock levels are ignored in development builds.

**Rationale.** Boosters must be testable now; inventory, unlocks and
purchases arrive with the meta systems (D24, D27).

## D35: Key and Lock details

**Decision.** A Key is a 1x1 Board element without a Colour: it blocks
every ray, accepts none, Hit Demand 0. It is released when one of the
four straight lines from its Cell to a Board edge (its row or column)
holds no Cube or element; a Key already free at the start is released
on the first tick. "Horizontally nearest" (D30) is measured as a
fraction: (x + 0.5) / board width for the Key, (c + 0.5) / column count
for a Queue column. The Lock opens a fixed flight time after release
(SimConfig, default 0.5 s); while the Key flies the Lock is taken and
its Shooter cannot be launched or picked. Waiting Keys go out in
release order, same tick left to right. A Locked Shooter is neither
Hidden nor Linked; the validator rejects those combinations and any
level where Keys and Locks differ in number.

**Rationale.** The simulation knows no screen positions, so the
fraction gives D30 a deterministic meaning. A flight time inside the
simulation keeps animation and state in step. A free Key at the start
is a valid puzzle: the player must still bring its Lock to the front.
Hidden or Linked Locks were not observed.

**Rejected.** Rejecting a Key that is free at the start (a waiting Key
is a real puzzle). Opening the Lock on the release tick (the Shooter
would become tappable while the Key is still in the air).

## D36: Locks with boosters and the stall check

**Decision.** Hand rejects a Locked Shooter (EntryLocked, nothing
spent); Shuffle leaves Locks in place. Super Shooter also removes
Locked Shooters of the chosen Colour together with their Lock; a Key
released when no Lock is left anywhere in the Queue simply disappears.
The stall check treats Locked Shooters as not launchable and models a
waiting Key opening a Lock that reaches the front row; no possible move
ends the level as "Locked".

**Rationale.** Super Shooter must keep I1 (Ammo equals Hit Demand), so
a Locked Shooter of that Colour cannot stay. A surplus Key has nothing
to open. The stall rule follows the reference's "Locked" loss (Level
112) and D23.

## D37: Door details

**Decision.** A Door is a straight 1-Cell-thick line, horizontal or
vertical, anywhere on the Board, occupying its own Cells (nothing lies
under it). Its housing sits at one end, chosen in the editor; the
housing is drawn only and occupies no Cell. A ray of the Door's Colour
that reaches a Door Cell first hits it, one hit per Cell crossing, from
any edge. Visible length = ceiling(length x hits left / hit count),
at least 1 while hits are left; Cells are freed from the end opposite
the housing and become empty. Hit count is at least 1 (editor default
2 x length). Super Shooter removes Doors of its Colour (D32).

**Rationale.** In the reference nothing appears under a retracting
Door; the Cells it leaves are empty and rays pass to what lies beyond.
Treating a Door like any other element keeps one hit rule for the
whole Board.

## D38: Pixel Pipe details

**Decision.** A Pipe is always a 3x3 block of one Colour with a
capacity (stored as its hit count). It blocks every ray, accepts none,
and its Hit Demand is its capacity, added to its Colour. When a Cube of
its Colour is destroyed anywhere on the Board, the Cube is put back in
the same Cell in the same moment, before any other check of that tick,
and the capacity drops by 1. Only Cubes are refilled, never elements.
At capacity 0 the Pipe is removed and its Cells become empty. Super
Shooter removes the Pipe before sweeping, so swept Cubes are not
refilled. The validator rejects two Pipes of the same Colour and a Pipe
whose Colour has no Cube on the Board. Colour chains (D22) are deferred
to Module 20.

**Rationale.** Levels 70, 99 and 119 show only 3x3 Pipes, and never two
Pipes of one Colour at the same time; rejecting both keeps the rule
small until chains are understood. Refilling before other checks means
a refilled Cell never looks empty to Key release, exposure or the win
check.

## D39: Surprise Pixel and Wall details

**Decision.** A Surprise Pixel is a Cube with a Surprise flag, not an
element: its true Colour is in the level data, the simulation, the
stall check and the solver use it, and only the view hides it. It is
revealed, for good, on the tick one of the four straight lines from its
Cell to a Board edge holds no Cube or element; one already free at the
start is revealed on the first tick. A Cube refilled by a Pipe in a
revealed Cell stays revealed. Super Shooter colour pick rejects a
hidden Surprise Pixel (shake, nothing spent). A Wall is a colourless
rectangle of any size: blocks every ray, accepts none, Hit Demand 0,
never removed, untouched by Super Shooter and Pipes, ignored by the win
check. The validator rejects any Cube or element whose four straight
lines to the edges all meet a Wall (UnreachableBehindWalls).

**Rationale.** Level 85 shows "?" Cubes turning to their Colour one by
one as soon as a straight line to an edge clears, the same test as Key
release. The player cannot know a hidden Colour, so picking it with
Super Shooter would be a guess. Wall shapes on Level 120 were not
checked; a rectangle covers lines and blocks, and only the editor and
validator would change if the reference differs.

## D40: Super Shooter removes Cubes and takes Ammo, not Shooters

**Decision.** Replaces the Shooter removal of D16 and all of D32. Super
Shooter removes only the Cubes of the chosen Colour (hidden Surprise
Cubes revealed first); elements of that Colour (Hard Pixels, Doors,
Pipes, later Snakes) stay, and swept Cubes are not refilled by a Pipe.
The number of Cubes removed is taken from the Ammo of that Colour's
Shooters in this order: Conveyor, Slots, then the Queue from the front
row backwards; each Shooter loses as much as is still owed, so the one
at the boundary can be left with a partial amount (for example 5).
Shooters on the Conveyor or in a Slot that reach 0 vanish at once. In
the Queue, a front-row Shooter that reaches 0 vanishes at once; the
others keep their cells with Ammo 0 (linked or Locked ones too), shown
as "0", and vanish without a Tray when they reach the front row. What
remains equals the Colour's remaining Hit Demand, so I1 holds. A Colour
with no Cube on the Board is rejected (ColorNotOnBoard).

**Rationale.** Observed by the owner on a Door level: the Doors stayed,
front Queue Shooters dropped to 0, one dropped to 5, those further back
kept 20-30, Conveyor and Slot Shooters vanished, and 0-Ammo Queue
Shooters, linked ones included, kept their places so the Queue layout
was not broken. ASSUMED: the Conveyor and Slot order and partial amounts
there; Hard Pixels, Pipes and Snakes staying like Doors; hidden "?"
Shooters keep showing "?" when their Ammo drops.

**Rejected.** D16/D32 (remove the Colour's Shooters and elements):
contradicted by the reference.

## D41: Shooter Tube

**Decision.** A Shooter Tube is a Queue cell that holds an ordered list
of Shooters. Only its front Shooter is shown (Colour and Ammo), with
the number of Shooters still inside below it (the shown one not
counted). When the shown Shooter leaves, the next one comes out in the
same cell and the column does not advance; when the last one comes out
the Tube disappears and that Shooter is an ordinary entry. Tubes sit in
a column with ordinary entries before and after them and advance with
the column. Shooters inside a Tube are never linked, Locked or hidden.
Hand can pick only the shown Shooter; Shuffle leaves a Tube and its
contents in place. The simulation, stall check and solver know the full
list; every Shooter in a Tube counts for I1.

**Rationale.** Level 171 ("Shooter Tube unlocked! Rescue every shooter
inside!"): a shown 20 with "8" below became a shown 10 with "7"; the
owner saw Tubes with other Shooters behind them and the last Shooter
left as an ordinary one. Hand and Shuffle were not observed (ASSUMED).

## D42: Ice Block

**Decision.** An Ice Block is a rectangle over Cubes with a count. The
Cubes under it are hidden, cannot be hit and add nothing to exposure;
the Ice itself blocks every ray, is never hit, and has Hit Demand 0.
Every Cube destroyed anywhere on the Board (by a Shooter or by Super
Shooter) lowers the count of every Ice Block by 1; at 0 the Ice breaks
and its Cubes become ordinary Cubes. Hits on elements do not count.
Super Shooter does not remove Cubes under unbroken Ice (D40 leaves the
Ammo for them). The validator rejects a level where the Cubes outside
all Ice are fewer than the largest Ice count.

**Rationale.** Levels 200 and 201 ("Ice Blocks unlocked! Break the ice
by destroying pixels!"): 100 dropped to 30 after one red Shooter on a
mixed-colour ring, and two Blocks of 60 dropped together to 20; the
Cubes under the Ice are not visible. Element hits and Super Shooter
were not observed (ASSUMED). Same idea as the frozen block in the
owner's earlier project.

## D43: Super Shooter, Pipes and linked groups (amends D40)

**Decision.** A live Pipe of the chosen Colour is removed by Super
Shooter and its remaining capacity is taken from the Ammo together with
the swept Cubes; swept Cubes are never refilled. Linked Shooters at 0
keep their cells and links in the Queue; a group with some Ammo launches
whole with one Tray per member, rides and parks as a whole, and vanishes
only when every member is at 0; a group whose members are all at 0
vanishes whole, without a Tray, when it becomes launchable (D20). Hand
on an all-0 group is rejected (EntryHasNoAmmo). The Finale count
includes Queue entries that will still ride.

**Rationale.** With D40 as first written a Pipe could never drain after
its Colour was swept, so the level always ended "Locked". The owner
confirmed in the reference that linked Shooters at 0 stay in the Queue
and that a linked group on the Conveyor holds all its Trays until every
member is spent.

**Rejected.** Rejecting Super Shooter on a Pipe Colour (the booster
would be unusable there); letting the Pipe refill swept Cells (not
observed); dropping 0 members from a linked group at launch.

## D44: Snake details

**Decision.** A Snake is a path of Board Cells, each orthogonally next
to the one before, never crossing itself, of one Colour. Its first Cell
is the head and its last Cell is the nest. It blocks every ray and
accepts its own Colour, exactly like a Door, but its line can bend. A
ray of its Colour whose first occupied Cell is any Snake Cell takes one
hit per Cell crossing, and every hit removes the Cell at the head end;
the nest is the last Cell removed and counts as a hit. Hit Demand =
path length, nest included. Freed Cells become empty. Super Shooter
leaves Snakes in place (D40).

**Rationale.** Levels 100 and 101: the head retracts toward the nest
one Cell per hit wherever the ray meets the body; the owner confirmed
that the nest takes a hit and that the Snake blocks like a Door, the
only difference being that it bends.

## D45: Shooter Tube details

**Decision.** A Queue cell is either one Shooter or a Tube holding an
ordered list of at least 2 Shooters (TubeTooShort otherwise). Neither
the Tube cell nor its Shooters can be linked, Locked or hidden. All
Tube Shooters count for I1 and for the Finale count. Super Shooter's
Queue deduction reaches a Tube in its normal front-to-back order and
then takes from the shown Shooter first and the hidden ones in their
order; a shown Shooter at 0 in the front row vanishes and the next one
comes out, and hidden Shooters at 0 are skipped when their turn comes
(ASSUMED). Queue Generate does not keep Tubes. In the editor a Queue
cell becomes a Tube from its right-click menu, and a Tube left with one
Shooter turns back into an ordinary cell.

**Rationale.** Completes D41 for the cases the reference did not show,
keeping the D40 deduction rule (front first) and the D43 rule that 0
Ammo entries vanish only when they reach the front.

## D46: Ice Block details (amends D42)

**Decision.** An Ice Block covers Cubes and empty Cells only; no
element may lie under or across it. Surprise Cubes may lie under Ice
and follow their own reveal rule once the Ice breaks. Every Cube
destruction counts, including a Cube refilled by a Pipe and destroyed
again, and Cubes freed by a broken Ice count for the others. While
unbroken, Ice blocks rays, Key release and Surprise reveal; when it
breaks its Cells are opened in the same tick, before Key release and
Surprise reveal. The validator check of D42 is replaced by
IceUnbreakable: sort the Ice Blocks by count; start from the Cubes
outside all Ice plus all Pipe capacities; for each Block in order the
running total must reach its count, then its Cubes are added.

**Rationale.** The D42 check ignored that breaking a small Ice releases
Cubes toward a larger one, and that Pipes add destructions. Keeping
elements off Ice avoids hidden elements nobody can see.

## D47: Pixel Pipe colour chains (amends D22 and D38)

**Decision.** A Pipe holds an ordered list of stages, each a Colour and
a capacity; a single-colour Pipe is a one-stage chain. The number shown
is the capacity left over all stages, the Colour shown is the current
stage. A destroyed Cube of the current stage's Colour is refilled and
lowers that stage by 1; when the stage reaches 0 the Pipe moves to the
next stage at once, and after the last stage it is removed. Each stage's
capacity is Hit Demand of its own Colour. Several Pipes may show the
same Colour; a destroyed Cube is refilled by the nearest such Pipe
(distance from the Cube to the Pipe's centre Cell, ties to the lower
id; ASSUMED). The refill of earlier destroyed Cells after a recolour is
not taken. Super Shooter drains only the current stage if it has the
chosen Colour (its capacity is taken from the Ammo) and the Pipe moves
on; the Pipe is removed only when no stage is left. PipeColorTwice is
dropped; PipeWithoutCubes applies to every stage.

**Rationale.** Level 99, followed every 4 s: the number only ever
drops (left 70, 60, 50, 40, 38, 31, 30, 25, 23, 10, 6; right 70, 67,
60, 58, 50, 43, 40, 38, 30, 27, 20, 15, 10), and the Colour changes
exactly when the drop since the last change reaches a stage size
(left green 10, orange 20, dark green 10, yellow 20, green 10). Both
corner Pipes start green and later share dark green and green, so D38's
one-Pipe-per-Colour rule was wrong. Level 119's late refill of old Cells
looks like the reference's fix for a dead state and is left out.

## D48: Super Shooter drains every stage of its Colour (amends D47)

**Decision.** Super Shooter drains every stage of the chosen Colour in
every Pipe, the current stage and any later ones; their capacity left
is taken from the Ammo. A Pipe whose current stage was drained moves to
its next undrained stage, and a Pipe with nothing left is removed.
Stages of other Colours stay in order.

**Rationale.** With only the current stage drained, a later stage of
the swept Colour could never refill (no Cube of that Colour is left)
and the level would end "Locked" because of a booster. A booster must
never create a dead state. Normal play can still clear a Colour before
a later stage of it comes up; that is a level design issue the stall
check reports.

**Rejected.** Draining only the current stage (D47 as first written);
rejecting Super Shooter when a later stage holds the Colour.

## D49: Gameplay art

**Decision.** Gameplay sprites come from ChatGPT images in a soft,
glossy, top-down toy style (D26), stored untouched in Assets/Art/Source
and processed by an editor command into game sprites. Anything that
takes a Shooter or element Colour is drawn white and grey and tinted in
the engine; Walls, Ice, Keys, Locks, Trays, the Tube sleeve, the
Conveyor, the hidden and Super Bots and the booster icons keep their own
colours. Code draws the Bot screen and Ammo text, every number and
"?", the link cable, the board panel and background, and the Tube
stripe and counter. Cubes fill 0.96 of a Cell. Slots reuse the Tray
image tinted darker. The Door bar stays plain, without the reference's
stripes. A Snake is one textured strip along its path whose corners bend
the straight body texture inside one Cell, with a separate head and a
nest tinted darker.

**Rationale.** One tinted image per element keeps the palette free and
the board batching; code-drawn numbers stay sharp at any size. A corner
image could not turn within one Cell, and a strip keeps the scales
continuous as the Snake retracts. The plain Door bar is enough to
recognise it by its housing.

**Rejected.** Using the Door bar as the Snake body (the two read as the
same element); striped Door bars; separate Slot art.

## D50: Linked Tray gap is 150 lap units

**Decision.** SimConfig's default TrayGapUnits goes from 100 to 150 (15
ticks). The rule is unchanged: linked members ride one Tray length
apart; the value now matches the Tray as drawn since Module 21, plus a
small visible gap.

**Rationale.** With the larger Trays of Module 21 a gap of 100 left
linked Trays overlapping, while the reference shows them at a fixed
distance. At 150 every shipped linked level shows at least 0.25 world
units between Trays and square boards about 0.5. Validate All Levels is
unchanged; the Solver Report changes only on dev_keys and dev_links (2
to 6 ticks longer per run, every run still Won).

**Rejected.** 140 (dev_keys nearly touching); spacing the Trays in the
view only (Bots would fire away from their column).

## D51: Gameplay visual direction

**Decision.** The game keeps a bright, toy-like look on a light purple
scene: a vertical background gradient, a darker board panel, a
code-drawn rounded track with moving chevrons, large Bots, a light
booster strip with round buttons. Plain geometric Board pieces (Cube,
Hard Pixel, Pipe) and the Slot pad are generated from code with the lit
height-field model of Gate Rush (D80 there); detailed pieces keep their
ChatGPT images. Industrial or gritty styling is not used.

**Rationale.** The first version read flat and grey and its metal belt
clashed with the toy Bots. The lit model gives the simple shapes volume
from a few physical values; on the ChatGPT images it washed out shading
they already have. The target studios make bright casual games, and the
pixel pictures on the Board need a friendly scene.

**Rejected.** Relighting every sprite; a metal and rust theme with
machine guns; hazard-striped, weathered Slots; the Tray image as the
Slot.

## D52: Effects with DOTween and pooled sprites

**Decision.** Module 22's effects use DOTween (free) from Runtime only,
on pooled sprites created at level build with a cap per kind; nothing
is instantiated during play and an exhausted pool skips the effect.
Glow is a soft round sprite, not bloom. No Particle System, no
post-processing, no render textures. Every timing and size lives in an
EffectsConfig asset. Effects follow events and never change outcome; a
Cube stays drawn until its projectile lands, a view-only delay no
longer than the flight.

**Rationale.** DOTween is the standard tween library at the target
studios and the owner used it in Gate Rush. Gate Rush showed that a
few pooled sprites moved by tweens give enough feel on WebGL while
particles and post-processing cost frame time on phones. Tunables in
one asset let the owner tune feel in play.

**Rejected.** A hand-written tween helper (less familiar to reviewers);
Unity's Particle System; URP bloom for the glow.

## D53: Audio

**Decision.** Module 23 adds 19 sound cues and one looping music track.
Short clips are prepared outside Unity as WAV with 1024 samples of
leading silence, at least 100 ms, levels balanced by RMS, imported as
PCM; music is Vorbis on Android. A Runtime SoundPlayer plays cues
through a fixed pool of voices with per-cue volume, random pitch
spread, a minimum interval and a voice cap; dropped plays are not
queued. Sounds follow events or the Module 22 view moments (a pop
sounds when its projectile lands), never the reverse. The Finale has
no sound. Music runs across restarts and ducks under the win and loss
jingles. One mute button for everything, not saved until the Phase 8
save system. All clips are CC0 (Kenney, one OpenGameArt track) or made
for the project; sources in CREDITS.md.

**Rationale.** Gate Rush showed that Web builds turn clips to AAC and
lose the first 1024 samples, so short cues need padding; the 23 ms it
adds is below what a player notices. A Bot can fire up to about 20
shots a second (MECHANICS 11), so without rate limits and pitch
spread the shot and pop cues turn into noise.
Simple mobile UI sounds fit the toy look of D51 better than laser or
weapon sounds.

**Rejected.** Laser and gun shots; a Finale whoosh (owner: no sound);
an AudioMixer with groups (one master toggle is enough until the Phase
8 settings); trimming the padding in the Editor at play time.

## D54: WebGL only for now; Android deferred (amends D3)

**Decision.** WebGL on itch.io is the only build target. The Android
development build, haptics and on-device profiling are deferred until a
studio asks for a phone build; then they get their own module. Module
24 becomes a WebGL performance check: a dense 20x20 dev level, the
Profiler on a desktop WebGL development build, and an FPS readout in the
phone browser (Galaxy A72, Chrome). Code already written for Android
(audio pause with the app, D53) stays.

**Rationale.** The project is a portfolio piece and reviewers open the
itch.io link, on a desktop or in a phone browser. Gate Rush made the
same call and lost nothing. Checking the game in the phone browser
still covers tap feel and performance on a mid-range phone, the reason
D3 named for Android.

**Rejected.** Building and profiling an Android APK now (setup and
device work for an audience that will not install it); dropping the
performance check altogether (the dense boards and per-shot effects
are the riskiest part of the WebGL frame).

## D55: WebGL performance baseline (Module 24)

**Decision.** The Phase 7 performance targets are met and recorded as
the baseline; no structural change is made. Measured on dev_perf (20x20,
387 Cubes, 6 Colours, a Pipe and two Hard Pixels) with the development
autoplay keeping every Tray busy:
- Frame Debugger (Editor): 37 draw events idle, 62 during heavy firing
  (development readout and Auto button included).
- Desktop Chrome, development build: steady 60 fps, worst frame 17.0 ms
  at 10, 30 and 60 s, through the autoplay restarts; PlayerLoop about
  2.9 ms.
- Galaxy A72, Chrome, development build from a draft itch.io page:
  about 60 fps, worst frame 18-19 ms in play; one 220 ms frame when the
  first level is built and about 50 ms when a level is rebuilt on
  restart.
- GC: view code allocates nothing per frame after the round 1 fix (Pipe,
  Hard Pixel and Door counts through TMP format arguments). The
  simulation allocates its SimEvent records, about 84 B per frame during
  firing; accepted.
- Release build (Brotli, Runtime Speed, Decompression Fallback): build
  folder 15.1 MB on disk, not zipped.

**Rationale.** The game runs at the display rate on a mid-range phone
browser with headroom (about 3 ms of a 16.7 ms frame on desktop). The
event records are part of the simulation's design; making them structs
or pooled would touch every view and the determinism tests for a few KB
a second with no visible effect. The rebuild hitch falls on a level
transition, not in play.

**Rejected.** Pooling or struct events (cost far above the gain);
reusing Board and effect pools across restarts now (a 50 ms frame at a
transition; revisit if a level start ever feels slow).

## D56: Plank and Hammer

**Decision.** A new element pair, added after Phase 7 (Module 25).
- A Plank is a Board rectangle over Cubes and empty Cells with a count.
  Like Ice it shares its Cells with the Cubes under it: while unbroken
  it blocks every ray, Key release and Surprise reveal, accepts none,
  has Hit Demand 0, and the Cubes under it cannot be hit, add nothing to
  exposure and are not swept by Super Shooter. No element may lie under
  or across it, and it may not overlap Ice.
- A Hammer is a Queue entry with no Colour or Ammo. On the tick a
  Hammer is at the front of its column it leaves the Queue (the column
  moves up) and flies to the Plank; it lands a fixed flight time later
  (SimConfig, same default as the Key flight) and the count drops by 1.
  A Hammer behind it reaches the front and leaves on the next tick. When
  the count reaches 0 the Plank breaks in that tick and its Cells open
  before Key release and Surprise reveal.
- At most one Plank per level, and the Hammers in the Queue equal its
  count; the validator rejects anything else. A Hammer is never
  Hidden, Linked, Locked or inside a Tube.
- Hand can pick a Hammer anywhere in the Queue; it leaves at once and
  flies. Shuffle leaves Hammers in their cells. Hammers are not
  Shooters: they need no Tray and do not count for the Finale trigger.
- The stall check treats a Hammer at the front as leaving by itself;
  the Plank's count follows from the Hammers that have left.

**Rationale.** Owner's description of Level 230 of the reference. It
turns the Queue order into the key to part of the picture: the player
plans which columns to advance, and reading the rows behind the front
becomes part of the game. It reuses the Ice overlay, the Key flight and
the Lock and Tube Queue cells, so it is one element module.

**Rejected.** Several Planks with a pairing rule (never seen); Hammers
hitting a Plank when they are tapped (the reference sends them by
themselves); Hammers moved by Shuffle (they are the plan the player
reads).

## D57: Unlock schedule for 40 levels and cloud level drafts (amends D27)

**Decision.** The campaign has 40 levels. level_001 stays as it is;
levels 2-40 are first drafted in four parallel cloud sessions (Module
26) on their own branches and then played and tuned by the owner.
Unlock schedule (the level where a feature first appears):
- 1-3 tutorial: pick a Shooter, five Trays, Slots full.
- Boosters: 4 Add Tray, 6 Hand, 8 Shuffle, 11 Super Shooter.
- Queue features: 5 Surprise Shooter, 7 Linked Shooter, 13 Locks (with
  Keys), 31 Shooter Tube.
- Board elements: 10 Hard Pixel, 13 Key, 16 Door, 19 Pixel Pipe, 22
  Surprise Pixel, 25 Snake, 28 Wall, 33 Ice Block, 35 Plank and Hammer,
  37 Pipe colour chains.
- Tiers: first Hard at 10, first Very Hard at 28.
- 38-40 mixed levels.
Each feature gets an easy intro level and one or two levels that use
it before the next arrives. A booster's level contains a situation
where the booster helps, but every level is won without boosters (the
solver uses none, D23). Meta unlocks of D27 are unchanged.

**Rationale.** D27 predates the Tube, Ice, Pipe chains and Plank; 40
levels fit all fourteen features with at least two levels each and
leave the last three for mixing. Drafting in the cloud uses expiring
credit for the slowest part of content work (picture, queue and solver
iteration) while menus are built locally.

**Rejected.** More than 40 levels (each needs a play-test); one cloud
session for all levels (slower, and themes and difficulty drift less
when ranges are fixed up front).

## D58: Tighter difficulty bands for the level drafts (amends D57)

**Decision.** The first drafts play too easy: the owner cleared nearly
every level on the first try, and only level 40 felt hard. The bands of
Module 26 are tightened, measured with the Random policy over seeds 1
to 50, while GreedyExposed and Patient must still win:
- Normal: 40% to 80%.
- Hard: 10% to 30%.
- Very Hard: 2% to 10%.
Feature intro levels and levels 2-9 may stay above 80%. Hard and Very
Hard levels are built on the level design patterns of MECHANICS
section 13 on purpose (remainder trap, link blocking, lock gating,
refill pressure, a misleading front row), so that the order of play
matters, not only the amount of play. A revision pass in two cloud
sessions (levels 10-25 and 26-40) reworks the drafts on main.

**Rationale.** The Random policy plays far worse than a person, so a
level it wins half the time is easy for a player. Tighter bands move the
measure closer to what the owner felt; the patterns make difficulty
come from decisions, as in the reference. A stronger lookahead policy
in the solver would measure better but is its own module and does not
fit before the cloud credit expires.

**Rejected.** Keeping the bands and tuning by hand only (40 levels, too
slow); making levels harder through length or Shooter count alone
(tedious, not hard).

## D59: A recoloured Pipe refills earlier destroyed Cells (amends D47)

**Decision.** When a Pipe's chain moves to a stage of Colour C, it first
refills, one per tick in the order they were destroyed, the Cells whose
Cube of Colour C was destroyed earlier and that are still empty, until
the stage's capacity is used or no such Cell is left; after that it
refills as before, each time a Cube of C is destroyed. The validator
rejects a chain stage whose Colour has no Cube on the Board at the
start. Hit Demand is unchanged (each stage's capacity is counted for its
Colour).

**Rationale.** The independent code review reproduced a dead end: if
every Cube of a later stage's Colour is destroyed before the Pipe
reaches that stage, the stage can never empty and a valid level ends in
"Locked" with no player mistake. The reference does exactly this
refill (MECHANICS 3.1, OQ13: a recoloured Pipe refilled Cells whose
Cubes of the new Colour had been destroyed earlier), so the rule closes
the hole and matches the reference.

**Rejected.** Skipping a stage that cannot empty (breaks I1 and I3: its
Ammo would stay unspent); rejecting such levels in the validator only
(the dead end depends on play order, not on the level).

## D60: Lookahead difficulty measure, Slot counts and 50 levels (amends D57, D58)

**Decision.**
- Playable means LookaheadPolicy wins with Hit Demand matching; the CI
  level guard enforces it on every level_*.json. GreedyExposed and
  Patient are recorded and may lose on Hard and Very Hard levels.
- Difficulty is the mistake-loss rate: Lookahead with 30% of decisions
  sent to a random other option, seeds 1 to 50. Bands: Normal 5% to
  20%, Hard 20% to 40%, Very Hard 40% to 65%; levels 1-9 and feature
  intro levels at most 20%. It replaces the Random bands of D58.
- A level may have 3, 4 or 5 Slots. The reference always has 5; fewer
  Slots is a deliberate difference and the strongest difficulty lever.
- The campaign has 50 levels: 1-40 on the D57 schedule (10-40 revised
  against this measure), 41-50 mixed late levels (Hard 42, 45, 47, 49;
  Very Hard 44, 48, 50).
- Tuning principle from the owner's play of the reference: its
  difficulty comes mainly from Slot congestion. Part of a Colour's
  Cubes sit deep inside, so that Colour's Shooter returns with Ammo and
  holds a Slot; links lock columns and force unwanted picks; Locks fix
  the order. Later tuning builds Hard levels on this, not on length.

**Rationale.** Random plays far worse than a person, so its bands
called easy levels hard; the mistake-loss rate matched the owner's
play-test (level 40 hard, most others easy) and the revised levels
measure in band. The owner still cleared every level on the first try,
which is acceptable for the portfolio; deeper tuning follows the
congestion principle.

**Rejected.** Requiring GreedyExposed to win (it forbids exactly the
levels that need careful play); fixed 5 Slots everywhere (difficulty
then needs much longer Queues).

## D61: Tall screens grow by fixed shares

**Decision.** On screens taller than the 9:16 reference the board keeps
its size and every value that grows is a fixed share of the screen: the
booster strip is a fixed fraction of the safe height, and the top gap,
the Conveyor-to-Slot gap and the Slot-to-Queue gap are fixed shares of
the extra height (0.1, 0.08 and 0.15 to start). The Queue takes the
rest in whole rows, and its last visible row absorbs the rounding (from
0.4 of a row to a whole Bot). Shorter and wider screens keep the 9:16
layout with side bands. Menus and later screens follow the same rule.

**Rationale.** Each rule that handed the rounding leftover to one
element made that element jump between aspects and needed a hand fix
after every play-test (Module 27, three rounds). Fixed shares look the
same in proportion on every phone, and a partly shown last row reads as
the Queue continuing, as in the reference.

**Rejected.** All extra height to the Queue (the board pinned to the
top over an empty Queue area); the leftover in the strip, the top gap or
the Slot gap (each jumped between aspects); a row-spacing stretch.

## D62: Pipes of any square size (amends D38)

**Decision.** A Pixel Pipe is a square of N x N Cells with N from 3 to
8. Every other Pipe rule (D38, D47, D59) is unchanged: it blocks every
ray, accepts none, refills Cubes of its Colour and its Hit Demand is
its capacity. The count on it scales with its size (Module 28).

**Rationale.** Big Boards need bigger Pipes to read as a feature of the
picture, and a larger Pipe gives the level designer a stronger refill
landmark. Nothing in the refill rule depends on the size.

**Rejected.** Rectangular Pipes (the body is designed as a square);
sides of 2 (too small to carry a readable count) or above 8.

## D63: Code review rules (Module 29)

**Decision.**
- A linked group with more members than the level's Tray count, or more
  than its Slot count, is a validator error.
- A linked layout with no launch order that empties the Queue is a
  validator error.
- When the stall search reaches its state bound without a verdict, the
  level is treated as not stalled and play goes on.
- SimConfigData.TrayCount and SlotCount are removed; Tray and Slot counts
  come only from the level.
- FrontFirst stays among the default solver policies, labelled a
  baseline; its timeouts say nothing about a level.

**Rationale.** A level must be winnable without boosters, and a group
that needs more Trays or Slots than the level has can never launch or
park. Ending a level wrongly is worse than letting a rare dead state run
on. Config values that nothing reads mislead. FrontFirst is a useful
lower bound but cycles on Hard levels.

**Rejected.** A warning for oversized groups because Add Tray can rescue
them (boosters are not part of a level's design, D23).

## D64: Slow down rather than catch up (Module 30)

**Decision.** The runtime runs at most MaxStepsPerFrame simulation ticks
per rendered frame (SimConfig, default 4). When a frame takes longer,
the missing time is dropped: the game slows down for that moment instead
of catching up.

**Rationale.** Outcome depends on ticks only, so determinism is safe. On
a weak phone browser or after a GC pause, a burst of catch-up ticks
makes Bots jump and shots land unseen; a short slowdown reads better
and cannot spiral.

**Rejected.** Unlimited catch-up (frame spikes grow with the backlog);
a fixed per-frame tick count (game speed would follow the frame rate).

## D65: Menus and meta screens

**Decision.**
- Four modules: 31 UI foundation, map and level loop; 32 in-level meta;
  33 tutorials and intro cards; 34 daily rewards, events and
  leaderboard. Level tuning comes after them, before the device pass.
- Map: a vertical path of rounded square nodes in the Slot pad look;
  won, current and locked states; Hard and Very Hard levels show
  "Hard" or "Very Hard" under the node. No best time.
- Tiers: no tier card. Hard and Very Hard levels tint the level UI
  (level label, buttons, booster strip, the level's dialogs) with a
  red family colour; colours are UI config tokens.
- Hearts: a loss on a replayed won level costs a heart like any other.
  Restart on levels 1 to 3 is free. Ad hearts have no daily cap.
- Shop: demo packs, unlimited, labelled demo; opening it in a level
  pauses the simulation. The coin-pack card needs a second tap on the
  original purchase after buying coins (D25).
- Boosters: purchase offered only at 0. The D34 development counts stay
  behind a Dev toggle in development builds.
- Win: x2 appears from level 10, as an unlock schedule entry; after a
  win the player returns to the map (no Next level button).
- Continue: unlimited per attempt, 2900 repeating (Meta core).
- Settings: a separate save record, not MetaState; music and effects
  sliders; no vibration setting on WebGL.
- Daily rewards: calendar rewards shown openly.
- Events: Win Streak always on; Pixel Pass in 14-day seasons with ids
  from a data file.
- Tutorials and New Feature cards: seen and done flags saved in
  MetaState; a forced step not finished repeats after a restart; during
  the first step only the target Shooter accepts input.
- Art: UI built in Unity from code-drawn shapes (D51); image prompts
  (D26) only for illustrations and icons.

**Rationale.** A tint and a label mark difficulty without an extra tap.
Open calendar rewards give a reason to return. Settings outlive a save
reset. The demo shop and unlimited ad hearts show the economy without
pretending to sell.

**Rejected.** A start card for Hard levels; hexagon nodes; a Next level
button; best time per level; hidden calendar boxes.

## D66: Module order after Module 31 (amends D65)

**Decision.**
- The in-level meta of D65 is split in two: Module 32, shell and
  economy (page template, sound at the app root, pause and settings,
  booster inventory and purchase, coin-pack card, demo shop); Module 33,
  result flow (win with x2 and the reward queue, loss and continue, the
  single loss warning, the Defeated card).
- Module 34 is a new image-to-level pipeline in the Level Editor.
  Tutorials and intro cards move to Module 35, daily rewards and events
  to Module 36, level tuning to Module 37, then the device pass.
- Module 32 choices: the level HUD shows no coin balance (dialogs that
  spend coins show it); the shop opens from a "+" next to the map's
  coins, the map tabs come with the leaderboard in Module 36; demo
  packs 1,000, 5,000, 10,000, 25,000, 50,000 and 100,000 with "Popular"
  and "Best" ribbons and a "Free demo" label; the coin-pack card shows
  the smallest pack that covers the missing amount and the next one;
  restart on levels 1 to 3 has no warning; any open dialog pauses the
  simulation; the settings button is a gear right of the map's coins;
  the page template fills a phone window and keeps a centred portrait
  frame (at most 9:16, width over height) on wider windows, renders at
  the device pixel ratio capped at 2 and shows a plain loading bar with
  no logo or footer (the portrait frame was added during Module 32);
  the first booster of a booster's intro level is added
  silently until the intro card of Module 35.

**Rationale.** A smaller module fits one implementation session. Turning
images into tuned levels is the part of this game that shows tool and
content-pipeline skill; the remaining meta screens are standard and can
follow it.

**Rejected.** One large in-level meta module; the image pipeline after
the event screens.

## D67: Result flow (Module 33)

**Decision.**
- Reward queue: the win screen shows the coins of this win and consumes
  its LevelWin entry. Booster intro entries stay for the intro card
  (Module 35). Event rewards (Module 36) will show on the same screen,
  one card each, in queue order.
- x2: an UnlockSchedule entry at level 10. The button waits for the
  representative ad, then credits the level's win coins once more (the
  first credit happens at the Won event). Before level 10 the win
  screen shows only Continue.
- Continue: unlimited per attempt with the Meta core price steps. The
  "Locked" continue opens the front-row Locks (D25); if the simulation
  does not do this yet, Module 33 adds it with tests. A second "Out of
  space" while the temporary row is open offers the continue again at
  the next price, unless the simulation cannot support it (then decided
  in the plan).
- "Show the game": holding the button hides the continue dialog,
  releasing shows it again.
- Single loss warning: opened by declining the continue, by Restart and
  by Return to map in the pause panel. It lists the heart (and event
  progress from Module 36). When the list is empty (unlimited hearts,
  levels 1 to 3) it is skipped and the action runs at once.
- Defeated card: "Level N", "Defeated", the heart going (infinity while
  unlimited), Retry through the heart check (Heart refill when empty)
  and Map.
- Loss dialogs use a placeholder icon and our own wording, one title
  and one line per loss reason, short and friendly.

**Rationale.** One place shows what a win gave, so later rewards slot in
without a new screen. Continue before the loss warning and the warning
before the Defeated card keep every lost heart a deliberate choice.

**Rejected.** A separate reward screen after the win; a tap toggle for
"Show the game"; a warning when nothing would be lost.

## D68: Image to level (Module 34)

**Decision.**
- A new "Image to Level" panel in the Level Editor turns a PNG or JPG
  chosen from disk into a draft level made of Cubes only. The draft
  opens in the Level Editor; saving stays the owner's choice.
- Pipeline: resample to a chosen Board size (10 to 40 per side, image
  aspect kept); automatic palette of 3 to 8 colours by k-means in OKLab
  with a fixed seed; the colours mapped to distinct entries of the
  master palette (on by default, can be turned off); background removal
  (transparent pixels, else a flood fill from the edges over the
  dominant edge colour; can be turned off); cleanup that merges islands
  below a size threshold into their neighbouring majority colour.
- Playability loop: the existing queue generator builds the Queue, the
  Lookahead difficulty measure (D60) checks it, and colour count and
  queue profile are varied until the level falls inside the chosen
  tier's band, within a set number of tries. The search runs behind a
  cancelable progress bar.
- Board Elements are never placed automatically. They are added by hand
  in the Level Editor after the conversion, with the editor's existing
  queue, validation and solver tools.
- An unsuitable image is refused with a named reason: too few cells
  after background removal, colours too close together, too much noise,
  or no separation between subject and background. Thresholds are
  configuration values.
- The pipeline is pure C# in a new editor and test only assembly,
  LoopBlast.ImageToLevel (no engine references; image decoding stays in
  the Editor). The same image and settings always give the same level.
- A batch command turns a folder of images into levels and writes a
  showcase report (before and after pictures, colour count, difficulty,
  refusal reasons). Showcase images are made for the project (generated
  simple illustrations plus one or two complex images to show refusals),
  so nothing third-party ships.

**Rationale.** Turning ordinary images into tuned, playable levels shows
tool and content-pipeline work beyond the game itself. Keeping Elements
manual keeps the generator simple and leaves level design decisions to
a person.

**Rejected.** Automatic Element placement; a generator that accepts any
image silently; image processing inside the runtime build.

## D69: Tutorials and intro cards (Module 35)

**Decision.**
- Forced tutorial steps follow the tutorial entries of UnlockSchedule
  (levels 1 to 3). A step dims the screen, highlights its target with a
  pointing hand and accepts input only on that target (D65); the
  simulation waits until the step is done. Step order and text come
  from a data file, not code.
- A New Feature card opens at the start of the level where a Board
  Element or mechanic first appears: its name, a small picture built
  from the game's own sprites, one line in our own words.
- A booster intro card opens at the booster's unlock level ("new
  booster, one free"), consumes that booster's BoosterIntro reward
  entry, then a pointing hand shows the booster button; using it is
  optional.
- Seen and done flags are saved in MetaState; the save format becomes
  version 2 with a migration from version 1. A forced step not finished
  repeats after a restart. Cards and steps show once; a Dev panel item
  resets them.
- Pictures are placeholders from code and existing sprites until the
  image pass.

**Rationale.** Teaching by doing on the first levels and one short card
per new idea keeps the start light and every new element explained.

**Rejected.** A tutorial screen before play; showing cards on replays;
a forced booster use.

## D70: Daily rewards, map tabs and leaderboard; module split (amends D66)

**Decision.**
- The last menu work is split: Module 36, map tabs, daily rewards and
  the leaderboard; Module 37, Win Streak and Pixel Pass with their win
  screen cards and loss warning lines. Level tuning becomes Module 38,
  then the device pass.
- Map tabs (D66): Shop, Map, Leaderboard at the bottom of the map; the
  Shop tab shows the Module 32 shop; the coin "+" still opens it.
- Daily rewards (D65): from level 4 the calendar opens by itself on the
  first map open of a local day; rewards are shown openly; the missed
  day rule is the Meta core's. The day follows the device's local time.
- Leaderboard: representative, no server. Generated players from a
  fixed seed with generic invented names; the player's place follows
  levels completed; a small "demo" label on the screen.
- Intro cards for Daily rewards (4), Win Streak (9) and Pixel Pass (15)
  reuse the Module 35 cards.

**Rationale.** Smaller modules fit one session; a labelled demo
leaderboard shows the screen honestly without a backend.

**Rejected.** One module for all four screens; a leaderboard that
pretends to be live.

## D71: Win Streak and Pixel Pass (Module 37, amends D24)

**Decision.**
- Event data in one file (Resources/Events/events.json): Win Streak
  checkpoints and chests, the Pixel Pass tier table, stars per win and
  the season settings. The code defaults in EventDefs stay for tests
  only.
- Pixel Pass progress is counted in stars, not keys, so it never reads
  as the Key Board Element.
- Pixel Pass seasons run back to back, 14 days each, counted from a
  fixed start date in the data file; the season id is the data prefix
  plus the season number. The tier table is the same every season. No
  end card; rewards are paid when reached, so nothing is left to claim.
- Stars per win follow the level tier: Normal 1, Hard 2, Very Hard 3,
  from the data file. Pixel Pass keeps its stars on a loss.
- Win Streak is always on. A loss or leaving a level (give up, restart,
  a declined continue, a pending attempt left over) resets the streak
  to 0 (amends D24, which fell back to the last checkpoint). Each run
  pays its chests again. When the top checkpoint is paid, the streak
  starts again at 0. No round count is shown.
- An event counts once the player has reached its unlock level,
  whatever level is played; every campaign win and loss counts,
  replays included.
- The paid track is representative: an Unlock button labelled Demo,
  one tap, paying every paid reward already reached.
- Map: two medallions under the top bar on the left, Win Streak (the
  streak) and Pixel Pass (stars and time left), each opening its
  screen.
- Win screen: coins first, then the Win Streak card, then the Pixel
  Pass card; tier rewards follow from the reward queue. The screen's
  height follows the cards shown.
- Loss warning: event lines under the heart line ("Win Streak 7 -> 0").
  Pixel Pass keeps its stars, so it does not appear there.
- Save format stays 2.

**Rationale.** Rolling seasons keep the demo alive without anyone
editing dates. Tier-based stars make harder levels worth playing. A
streak that resets on any loss gives each run real risk; chests that
pay again on every run keep it worth chasing.

**Rejected.** Fixed season dates that run out; one star per win; a
season end card; falling back to the last checkpoint (a loss cost
little); keys as the pass currency (confused with the Key element).

## D72: Level tuning (Module 38, amends D69)

**Decision.**
- Claude Code may edit the level files in Assets/Resources/Levels/ in
  this module only, each edit followed by validation and the Solver
  Report. The owner plays every changed level and approves its feel.
- The solver counts Doors and Snakes by their hit count in the trapped
  remainder, as Hard Pixels already are. This lands first, then every
  level is measured again.
- Tier drift: a level that plays well and measures inside another
  tier's band moves tier in the tier table. Only a level outside every
  band, or one that plays badly, is retuned.
- level_003 stays as shipped: no queue change made its Slots fill in
  a person's play. The Slots-full tutorial step leaves level 3 and
  shows once, the first time the Slots fill in any campaign level,
  with a seen flag in the save (amends D69).
- Readability warnings are fixed only by edits that leave the picture
  intact; where every fix marks the picture or moves the tier, the
  warning is accepted.
- Hard and Very Hard levels stay accessible: the owner clears them
  without many retries, which is the intended feel for the portfolio.
- The GreedyExposed and Patient results after Module 29 are recorded,
  not tuned for; Lookahead still decides playability (D60).
- Win Streak replays stay as they are (D71): limiting them would end
  the streak at the end of the campaign.

**Rationale.** Measuring after the metric fix avoids tuning twice.
Moving a tier is one data line and keeps a level that already plays
well. The owner's play stays the final check on feel.

**Rejected.** Retuning every drifted level; fewer Slots on level_003
(it would change the tutorial); splitting level_003's Shooters (the
Slots still never filled in play); counting only first wins for the
streak.

## D73: Visual pass and UI icons (Module 39)

**Decision.**
- Nine UI icons made as images (D26) in one style: coin, heart, chest,
  star, streak flame, gift, and the Shop, Map and Leaderboard tab
  icons. The coin carries a diamond, not a star, so it never reads as
  a Pixel Pass star.
- Sources stay outside the repository. An Editor menu command imports
  them into Assets/Art/UI/Icons at 256 px, clears near-transparent edge
  pixels and sets the sprite import settings; it compares before it
  saves.
- The icons replace the code-drawn placeholders: coin, heart, chest,
  star and flame wherever those values show; the gift on the map Daily
  button; the tab icons on the tab bar. Code-drawn panels, buttons and
  layout stay (D51).
- Tab bar: icon with a small label under it; the current tab's icon is
  larger and raised.
- Win screen: a larger reward amount and "Completed" line; event card
  check marks clear of the counts. The coin and the tier rewards sit
  without a card, each on a soft code-drawn glow, so the gold reads as
  a reward.
- Reward amounts under icons (calendar, event screens, reward dialogs)
  grow with the icons; the Win Streak number shows a flame wherever
  the streak is named.
- Map nodes: won nodes green with a check, the current node larger
  with a yellow ring and a pulse, locked nodes grey.

**Rationale.** A few shared icons carry most of the polish at little
cost, and one style across them keeps the screens consistent.

**Rejected.** Image panels and buttons; full-size source images in the
build; icon-only tabs (labels help first-time players); reward icons
on light cards (they dulled the gold).

## D74: Image UI kit; map screen first (Module 40, amends D51 and D73)

**Decision.**
- Panels, buttons, bars, badges and map nodes become images (D26),
  sliced where they stretch; code draws as little as possible: text,
  simple effects and layout. This replaces D51's code-drawn panels and
  buttons and D73's rejection of image panels and buttons.
- Menu look: a turquoise and sea blue pixel-mosaic background; level
  nodes as glossy rounded toy blocks (yellow current, royal blue won
  with a check, grey locked; Hard levels red and Very Hard levels
  magenta in every state, with the check once won) joined by a cream path; no Play button: the
  current node starts the level and carries a PLAY pill; navy pill boxes and round navy buttons on the top bar; round
  framed side buttons with a red alert badge; a dark navy tab bar with
  a raised royal blue selected tab.
- Display font: Lilita One (SIL Open Font License) with a dark outline
  for titles, numbers and buttons; Fredoka stays for small body text.
- The map screen is rebuilt first as the pilot; the other screens move
  to the kit in later modules once the pilot is approved.
- Sources stay outside the repository (Pictures/Loop Blast UI Kit and
  Pictures/Loop Blast UI Icons) and are imported by an Editor command.
- No separate device pass: the phone check happens on the published
  itch.io build.

**Rationale.** Code-drawn shapes read as a prototype next to finished
casual games. A shared image kit gives depth, bevels and a consistent
look at little code cost. A pilot screen settles the style before it
spreads.

**Rejected.** Keeping code-drawn panels and buttons with icons only; a
plain gradient background with scattered motifs; a cube-island scene
background; hexagon nodes; redoing every screen at once.

## D75: Dialog kit (Module 41)

**Decision.**
- Every dialog and overlay moves to the image kit: a royal blue framed
  panel with a light lavender face (dialog_panel), a golden orange
  title ribbon (dialog_title) with the title in the display font, a
  red round close button with a white X, image buttons (green for the
  main action, blue for the second, red for leaving or giving up, grey
  for disabled, orange for paid or special), white inner cards for
  rows, a navy progress track with a tintable white fill, and a white
  slider knob.
- White icons on buttons: resume, restart, home, close, sound on and
  off, music, vibration.
- Covered: Pause, Settings and Credits, the win, lose and continue
  screens with the Defeated card, the heart refill dialog, the loss
  warning, intro and map cards, the Daily calendar, the Pixel Pass and
  Win Streak screens and the reward dialog.
- The dim behind dialogs, the layout rules and every behaviour stay.
  Text in Lilita One for titles, buttons and numbers; Fredoka for body
  text.

**Rationale.** One frame, one ribbon and one button family across all
dialogs make the menus read as one finished game, matching the map
(D74).

**Rejected.** A different frame per dialog; keeping code-drawn panels
for the smaller dialogs.

## D76: Level screen top, Shop and Leaderboard on the kit (Module 42)

**Decision.**
- The level screen's pause button (round kit button with a white pause
  icon), level title (display font; Hard and Very Hard in their tier
  colours) and booster bar (the tab bar image, round kit buttons, the
  count on a blue badge, a green plus badge when empty) move to the
  kit. The Board frame, conveyor, Slots and queue keep their look.
- The fps readout shows only when turned on from the Dev panel.
- Shop: six coin packs, each with its own art from a small stack of
  coins to a full treasure chest, in a kit panel. The packs show
  made-up store prices, with a note that prices are for demo only and
  purchases are free; nothing is charged.
- Leaderboard: kit rows, and gold, silver and bronze medals for ranks
  1 to 3, seen by scrolling up; the list still opens at the player.
- Settings and Pause get their own Effects icon (a sparkle).

**Rationale.** These were the last screens still drawn in code next to
the kit. Store-like prices make the shop read as a real one in the
portfolio build, and the note keeps it honest.

**Rejected.** Restyling the Board frame and Slots now; a "Free" label
on every pack; pinning the top three above the player's rows.

## D77: Art direction reset; flat toy style (Modules 43 to 46, amends D74, D75 and D76)

**Decision.**
- Every UI part moves to one flat "toy" style described in
  docs/ART-STYLE.md: navy outline, two-tone face, a darker lip, one
  gloss dot and a soft shadow; bright saturated colours; chunky sizes;
  one yellow main action per screen.
- Menus: a turquoise to blue gradient with a faint pattern of our own
  motifs; the map gets a large Play button above the tab bar; tab
  icons without discs and a raised purple plate for the selected tab.
- Level: a deep indigo night; a yellow rounded-square pause button with
  thin bars; a purple title plate; recessed dark slots; the booster
  bar is replaced by coloured toy tiles on dark sockets with red count
  badges.
- UI parts are generated by a script, so they share one outline and
  lip; illustrations are regenerated with one shared style text.
- The image pipeline (kit import, UiKitSet, layouts, capture tool) from
  D74 to D76 stays; images, colours and sizes change. The profile
  module moves after the restyle.

**Rationale.** The glossy generated kit, code-drawn shapes and soft 3D
gameplay art read as three styles at once, and muted colours and small
sizes made the menus look dated. One drawn recipe gives a consistent,
finished look and can be produced exactly by script.

**Rejected.** Keeping the glossy kit and only enlarging it; a light
theme for levels; a solid booster bar; round booster buttons; copying
another game's layouts or art.

## D78: Toy kit script and the map Play button (Module 43, amends D74 and D77)

**Decision.**
- Tools/ToyKit/toy_kit.py is the only source of the toy UI parts. It
  draws them with the ART-STYLE section 3 recipe into the owner's
  Pictures/Loop Blast UI Kit and writes a manifest of sizes and slice
  borders; the output is deterministic. The planning chat owns and runs
  it; Import UI Kit imports the parts as drawn (no haze clearing, crop
  or resample) so the baked shadow and the borders hold.
- New parts carry a toy_ prefix and live beside the old kit images.
  Each module moves its own screens to them; old images stay while any
  screen uses them and are removed in Module 46.
- Map nodes are drawn by the script too (current yellow, won blue,
  locked grey, Hard red, Very Hard magenta), replacing the glossy node
  images.
- The map's large yellow Play button returns above the tab bar and
  starts the current level; the PLAY pill on the current node is
  removed. Tapping the current node still starts the level. This
  reverses the Module 40 removal of the Play button.

**Rationale.** One script gives every part the same outline, lip, gloss
and shadow, and can be rerun when the recipe changes. New names keep
the screens not yet restyled exactly as they are, so each module checks
only its own screen. One main action per screen (ART-STYLE principle
4): the Play button is that action on the map.

**Rejected.** Overwriting the old kit files in place (would restyle
unchecked screens and break their tuned sizes); keeping the glossy node
images; keeping both the Play button and the PLAY pill; generating
parts that no screen uses yet.

## D79: Level screen on the toy kit (Module 44, amends D76 and D77)

**Decision.**
- The level title is a toy plate in the tier colour: purple for normal
  levels, red for Hard, magenta for Very Hard (the map node colours),
  with white text on every tier.
- The booster bar is replaced by a quiet row: each booster's coloured
  icon on a flat indigo disc, the discs over a dark band that starts at
  their centre line with a thin light top edge, so the Queue's Bots
  show between the discs' upper halves. Counts sit on navy badges, an
  empty booster on a green badge with a plus; a locked booster shows
  its own icon greyed with a small lock and "Lv N" under the disc.
- Slots are recessed dark wells drawn by the kit script, replacing the
  lit Slot pad; the Slot size, pitch and row rules stay.
- The level colours move to the indigo night of ART-STYLE: background,
  Board well, Conveyor, Trays and the Tube pocket take the draft's
  mapping. Cubes, Bots and elements keep their look.

**Rationale.** A tier-coloured plate reads at a glance and matches the
map. Large coloured booster tiles competed with the board and read as
main actions; a minimal row of icons on discs keeps the boosters clear
and tappable while the board, cubes and Bots stay the brightest things
on screen. Dark wells and a dark night serve the same aim.

**Rejected.** A purple plate with tier-coloured text (red text on
purple reads poorly); coloured square booster tiles on sockets (built
first, too loud); one-colour tiles, muted tiles, recessed booster
wells, a single tray, floating icons and white one-colour icons;
keeping the light Slot pads; a solid booster bar.

## D80: Dialogs on the toy kit (Module 45, amends D67 and D75)

**Decision.**
- Every dialog and overlay uses a blue toy panel drawn by the kit
  script; on Hard and Very Hard levels the panel is red and magenta.
  The panel stretches both ways: one face tone with the lower tone only
  as a band at its bottom.
- The title is the toy title plate on the panel's top edge (purple, or
  red and magenta on the tiers), replacing the ribbon.
- Buttons: the main action is yellow, and paid or special actions are
  yellow too, keeping their price or coin; the second action is blue,
  leaving or giving up red, disabled grey.
- Rows, reward boxes and event cards sit on warm cream cards with navy
  text and navy icons; headlines on the panel are white with the navy
  outline. Text on cream is Fredoka Bold in navy without a stroke or
  drop, numbers included: Lilita One with its navy stroke filled the
  letters in and read poorly ("1,000", "Music"). Lilita One stays for
  white outlined text on colour.
- The close button, bars, sliders and the sound switch use toy parts.
- The Daily calendar, the Pixel Pass and Win Streak screens and the
  pages follow in Module 46.

**Rationale.** The same toy recipe on the map, the level and the
dialogs makes the game read as one set of toys. Blue keeps the panel
apart from the purple title plate and from the indigo level behind it,
and ties the dialogs to the menu world. One yellow main action per
screen (ART-STYLE principle 4); a paid action is usually that main
action, and orange would sit too close to yellow.

**Rejected.** A purple panel (the title plate blends into it); a cream
panel with a coloured header band (cream cards and white icons are lost
in it); keeping the ribbon; a green main button; orange for paid
actions.

## D81: Pages on the toy kit and the old kit removed (Module 46, amends D76 and D80)

**Decision.**
- The Daily calendar, the Pixel Pass and Win Streak screens, the Shop
  and the Leaderboard follow the dialog rules of D80: blue toy panel,
  title plate, cream cards, toy buttons, white outlined text on the
  panel and navy Fredoka Bold on cream. No page keeps its own text
  colour.
- The Leaderboard is a panel like the Shop: cream rows at least 150 px
  high, the player's row yellow, the top three with medals. Each row
  has an avatar slot between the rank and the name; until the avatars
  exist it shows the name's initial on a disc tinted by a stable hash
  of the name.
- Today's Daily day is a yellow card; collected days are faded with a
  check.
- The old image kit of D74 to D76 is removed: its images through a menu
  command that lists them, asks once and moves them to the trash, and
  its fields from the config assets.
- The roadmap splits the remaining art work: Module 46 pages and
  cleanup, Module 47 illustrations and icons in the shared style,
  Module 48 the profile, Module 49 the Super bot effect.

**Rationale.** One recipe on every screen; the pages were the last
place with the old ribbon, lilac rows and white text on cream. The
avatar slot is laid out now so the profile module only fills it.
Removing the old kit keeps the project small and stops the old look
from coming back through an unused field.

**Rejected.** A full-screen Leaderboard list without a panel; an empty
avatar slot; deleting the old images by hand; regenerating the
illustrations in the same module.

## D82: Profile, avatars and the illustration style (Module 47, amends D77 and D81)

**Decision.**
- The player has a profile: a name and one of 12 robot avatars, kept
  in the save. The avatar sits at the far left of the map top bar and
  opens the profile page, which shows the avatar, the name with an
  Edit button, an avatar picker and two stats (levels completed, best
  win streak).
- The name is asked for through the browser's prompt on WebGL, behind
  a Platform interface; 1 to 12 letters, digits and spaces, default
  "Player".
- The avatars are one AI-generated sheet of 12 matching robots, cut and
  cleaned into separate pictures. Avatars are shown on a white disc.
  Other Leaderboard names get an avatar by a stable hash of the name.
- Illustrations and icons (coins, chests, gifts, coin packs, medals,
  booster pictures, avatars) keep the glossy cartoon render look of
  the existing set; the flat toy recipe is for UI parts only. The
  planned regeneration of the illustrations is dropped, and the
  roadmap merges it with the profile into Module 47; the Super bot
  effect becomes Module 48.

**Rationale.** The glossy illustrations already match the gameplay art
(Bots, cubes), so redrawing them flat would make the game less
consistent, not more. A profile with a face and a name makes the
Leaderboard and the menus feel owned. Generating the 12 avatars on one
sheet keeps their design, angle and light identical. A white disc keeps
every avatar readable; a disc in the avatar's own colour hid it.

**Rejected.** Redrawing the icons in the flat toy style; avatars made by
tinting the gameplay Bot; avatars generated one by one; tinted discs
behind avatars; the profile reached from Settings only.

## D83: Home screen proportions (Module 48)

**Decision.**
- The map screen uses larger parts, sized by width on the 1080 x 1920
  reference:
  - top bar text about 60 px and icons about 115 px, with the pill
    height kept and a smaller settings button (about 100 px);
  - side buttons with a 200 px disc and one label;
  - 225 px level nodes about 415 px apart;
  - a 470 x 195 px Play button;
  - a 230 px tab bar with 140 px icons.
- The top bar has no background band.
- The settings button keeps its navy round shape without the gloss dot.

**Rationale.** The first map used phone-sized proportions from a
smaller layout; the parts read small next to the large toy nodes, and
the tab bar's selected plate clipped at the bottom. Larger text and
icons with fewer nodes on screen read clearly at arm's length and match
the finished look of the dialogs. The gloss dot on the dark settings
disc read as part of the gear.

**Rejected.** A dark top bar band; taller pills; a blue or orange
settings button; keeping two labels under the side buttons.

## D84: Super bot flight (Module 49)

**Decision.**
- Using the Super Shooter plays a 2-second flight:
  - the Super bot launches from the bottom centre;
  - it sweeps the rows that hold the picked Color row by row in a
    zigzag, from the bottom up, shooting each Cube of the Color as it
    passes; the Cube pops when the shot arrives;
  - it leaves through the top as the Color's Shooters vanish (D40).
- The flight is view only and cannot be skipped.
- The sweep time is fixed, so a large board does not lengthen it.
- Sounds reuse the existing clips, with shot and pop rates capped.

**Rationale.** The booster removed Cubes in one frame, which undersold
the strongest booster in the game. A short fixed-length flight makes it
feel powerful without slowing play. Following the simulation's events
keeps the outcome deterministic. A zigzag sweep matches the "sweeps the
board" description of the booster.

**Rejected.**
- A bot spinning in the centre and shooting in every direction.
- A flight whose length grows with the number of Cubes.
- A skippable flight.
- New sound files.

## D85: Release plan (Phase 9)

**Decision.**
- The public build is a release WebGL build on itch.io, made by a menu
  command from a release build profile; development controls and dev
  levels are absent from it.
- Phase 9 runs in three modules:
  - Module 50, release check: an audit, the release build and an owner
    play-through, with fixes;
  - Module 51, portfolio media: gameplay video and screenshots recorded
    in the Editor with Unity Recorder and a scripted demo run;
  - Module 52, README and the itch.io page.
- Media are recorded with Unity Recorder, an Editor-only package that
  never ships in the build.

**Rationale.** A release build differs from the development builds used
so far; checking it end to end before it is public avoids a first
impression with dev buttons or a broken first run. A scripted recording
gives clean, repeatable 1080 x 1920 video that is easy to remake after
a change, which screen capture of a browser is not.

**Rejected.**
- Publishing the development build.
- Screen-capturing the browser for the portfolio video.

## D86: Level Select and free play (Module 50)

**Decision.**
- Every build, the public one included, has Settings > Level Select:
  campaign levels 1 to 50 that start in free play.
- Free play never changes campaign or economy state:
  - no heart is spent and the heart gate does not apply;
  - no coins, rewards, continue, event points or progress;
  - no pending attempt.
- Free play gives 3 free uses of each booster unlocked at the level
  played; nothing is written to the save.
- Tutorial steps and New Feature cards seen in free play save their
  flags; booster intro cards do not, so the campaign still shows them
  with their free booster.
- The mode is carried by the level request and decided in one rules
  table; it is never stored in the save.

**Rationale.** Loop Blast is a portfolio project: a reviewer should
reach a Hard level, an element or the Super bot without playing the
campaign, and without changing a player's own progress. Keeping free
play as a request mode with one rules table makes the separation easy
to check and to test.

**Rejected.**
- A hidden unlock for the level list.
- Free play counting as normal play.
- A free play flag stored in the save.

## D87: A tutorial step closes with a tap

**Decision.**
- Every tutorial step can be closed with a single tap, the once-only
  Slots-full step included. This replaces "during the first step only
  the target Shooter accepts input" in D65.
- A tap on a Tap step's target works as before: the step ends and the
  tap reaches the game.
- A tap anywhere else during a Tap step closes the step without acting.
  The rest of its chain is skipped, because the later steps assume the
  action that was not taken.
- A tap anywhere during a Ticks or Event step closes its text at once
  and does not reach the game. The next step of the chain still begins
  only when the closed step's own end would have come.
- A step closed by a tap counts as done and is saved like a finished
  step; it does not show again.
- The pause button stays usable during a step and does not close it.
- A restart with an unfinished chain starts it over, as before; one tap
  away from the target then ends it for good (decided in the
  implementation plan).

**Rationale.** A step that stays until a timer runs out, or that only
its target can end, holds the player when they already understand or do
not want the hint. One tap must always be enough; the arrow and the text
still teach anyone who follows them.

**Rejected.**
- A separate Skip button: one more control, and a tap anywhere is the
  rule players expect.
- Closing a wait step early starting the next step at once: the next
  step could point at something that is not there yet, such as an empty
  slot.

## D88: The web save lives in localStorage (Module 53)

**Decision.**
- In a WebGL build the progress and the settings are kept in the
  browser's localStorage. PlayerPrefs stays behind it for a browser that
  has no localStorage, blocks it or is full.
- The Editor, its tools and the tests keep using PlayerPrefs.
- The keys keep their "LoopBlast." prefix, the storage's own marker keys
  included, because pages on the same host share one localStorage.
- The save format does not change. Saves of the first published build
  are not carried over.

**Rationale.** Unity keeps PlayerPrefs in a folder named after the
page's address, and itch.io gives every upload a new address, so every
update reset the player's progress. localStorage belongs to the host,
not to the upload. The first upload with this change still starts from
an empty save; the ones after it do not.

**Rejected.**
- Carrying the old saves over: the new build would have to find the old
  folder and read Unity's undocumented PlayerPrefs file, for a game
  that had been public for two days.
- A fixed folder in Unity's browser file system: it needs file writes in
  the web build.

## D89: The page's loading screen (Module 53, amends D66)

**Decision.**
- The loading screen shows the game's title above the bar. This replaces
  "a plain loading bar with no logo" in D66. The title is drawn
  by a script with the font, outline and shadow of the cover's title;
  each letter has its own colour, like the cubes of the game. The title
  on the cover stays white.
- Unity's splash screen is off.
- A build that cannot be loaded says so on the page, in one plain
  sentence, instead of leaving an empty bar.

**Rationale.** Without the splash screen the loading page is the first
thing a player sees, so it should name the game. A failed download has
to be told apart from a slow one.

**Rejected.** The cover picture on the loading page: a larger download
before the download.

## D90: Leaving levels 1 to 3 is always free (Module 53, amends D65)

**Decision.** An attempt left over on levels 1 to 3 (a reloaded or
closed page) is dropped when the next session starts: no heart, no
recorded loss. From level 4 on it still counts as a loss.

**Rationale.** Restarting, losing and returning to the map are free on
these levels, so a reload must not be the one way that costs a heart.

**Rejected.** Dropping every leftover attempt: a reload would then avoid
any loss.

## D91: HDR is off (Module 53)

**Decision.** The render pipeline draws without HDR.

**Rationale.** The game has no post-processing and every glow is a
sprite, so HDR brings nothing to the picture and may cost phones an
extra screen-sized buffer. An effect that needs values above white would
first need HDR back.

## D92: The name is typed in the game (amends D82)

**Decision.** The player's name is typed in the game's own dialog, with
the browser's on-screen keyboard on a phone. This replaces "asked for
through the browser's prompt on WebGL, behind a Platform interface" in
D82 and records what Module 47 shipped.

**Rationale.** The dialog keeps the game's look and applies the name
rules while the player types.

## D93: What the game does not use does not ship (Module 54)

**Decision.**
- Packages, engine modules, default fonts and post-processing textures
  the game does not use leave the project, and managed code stripping
  for the web build is Medium.
- A change that makes the build smaller or the drawing cheaper stays
  only when it costs neither speed nor looks: the frame time, the level
  start and the captures are compared before and after.
- The SRP Batcher is off. On level 50, the busiest, that takes the draw
  calls from 1082 to 112 with the Board standing still and from 990 to
  129 with the Trays busy, and the frame time in the Editor does not get
  worse.
- The text of the Hand and "Pick a color" banners is drawn in Fredoka,
  like the rest of the game, so Liberation Sans can leave. The infinity
  sign on the heart is the display font's 8 lying on its side.
- Parts that overlap get an order of their own, and meshes made in code
  draw with a shader that reads no per-sprite value: with the batcher
  off, neither a tie nor such a value is sure.
- Code reached only by name is listed in link.xml with its reason, and
  every web build is played through before it is uploaded.

**Rationale.** The web build is downloaded before the first screen, and
part of its 16 MB is never used. Stripping faults show only in the web
build, so the tests check what they can and the play-through does the
rest. Adding a package back is one line in the manifest.

**Rejected.**
- High stripping: little more saved for faults that are hard to find.
- Changing the atlases: the web build already compresses all four, and
  uncompressed ones would need more memory for a difference nobody asked
  for.

## D94: The release build is gzip (amends D85)

**Decision.** The WebGL release build is compressed with gzip instead of
Brotli. The decompression fallback stays off.

**Rationale.** itch.io does not send Brotli files on as they are.
Measured on the page on 24 December 2026, the 5.20 MB data file arrives
uncompressed at 11.77 MB and the code recompressed as gzip, so a player
downloads about 22 MB of a 12.22 MB build. The data file of a gzip build
arrives compressed.

**Rejected.** Keeping Brotli: its files are the smallest on disk, not on
the way to the player.
