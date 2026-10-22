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
It supports pixel painting in-game and in the Unity Editor, PNG import
against a designer-defined palette, queue auto-generation with manual
override, and a live panel running Validate / Playable / Pressure on
every edit.

**Rationale.** All content is hand-authored pixel art; without strong
tooling, level production is the bottleneck. The owner explicitly wants
in-game drawing, not only import.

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
