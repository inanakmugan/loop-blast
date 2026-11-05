# Module 27 (draft) - Lookahead policy and difficulty measure

Draft written after the implementation, for the owner to accept, change
or reject; it describes what was built on branch
claude/admiring-cori-rjfjee and is not yet a decision. If accepted it
needs a DECISIONS entry (proposed text at the end) and a number in
docs/Modules.

Read first: docs/ARCHITECTURE.md section 4; docs/MECHANICS.md sections 7
and 13; docs/DECISIONS.md D5, D15, D21, D23, D57, D58;
docs/Modules/03-solver.md.

## Responsibility

LoopBlast.Solver gains a policy that plays like a careful person and a
difficulty measure built on it. D58 measures difficulty with the Random
policy, which plays far worse than a person; the owner cleared nearly
every revised level on the first try. The new measure asks a different
question: how likely is a careful player who sometimes makes a wrong
choice to lose.

D5 still holds: this is not an exhaustive search over tap sequences. It
is a one-step lookahead over the legal taps with deterministic rollouts
of an existing policy, bounded in depth and in total work.

## Out of scope

Simulation changes (none were needed). Boosters (D23: the policy never
uses them). The editor live panel and the Solver Report All Levels menu
(a later module may add the measure to both). New tiers or bands in
level files.

## Files

Assets/Scripts/Solver/
- LookaheadSettings.cs: every tunable of the policy, immutable.
- LookaheadDecision.cs: one decision point (options, survivors, choice).
- LookaheadPolicy.cs: the policy.
- DifficultySettings.cs, DifficultyMeasure.cs, DifficultyReport.cs: the
  measure.

Assets/Tests/
- LookaheadPolicyTests.cs
- DifficultyMeasureTests.cs

## LookaheadPolicy

```
public sealed class LookaheadPolicy : IPolicy
{
    public const long WinScore = 1000000000L;
    public const long LossScore = -1000000000L;
    public LookaheadPolicy(LevelData level, SimConfigData config, LookaheadSettings settings = null);
    public LookaheadSettings Settings { get; }
    public string Name { get; }                                // "Lookahead(h4)", "Lookahead(h4 slip30@7)"
    public IReadOnlyList<LookaheadDecision> Decisions { get; }
    public long SimulatedTicks { get; }
    public bool IsBudgetExhausted { get; }
    public void Reset();
    public IReadOnlyList<SimInput> Decide(SimState state);
    public static bool IsLoss(long score);
}
```

Options. At a decision point the options are the candidates of
PolicyCandidates (relaunchable parked groups at their lowest Slot, then
launchable front groups that fit the free Trays, the same list every
policy uses) followed by waiting. No option is a booster.

Decision points. Nothing is decided while the phase does not accept
input, while no Tray is free, or while there is no candidate. Otherwise
the policy decides when the situation changed since its last decision:
phase, free Trays, free Slots, Queue count, the Shooter id in each Slot,
and for every candidate its input and whether its Colour is exposed. It
also decides again after RecheckTicks (80) without a change. Slot
occupant ids are part of the situation because a park can restore the
same counts with a different Shooter.

Evaluation. SimState has no copy, so the copy of the game is a fresh
Sim replayed from tick 0 with every input this policy returned since
Reset; the simulation is deterministic (I4), so the replay is exact. The
policy therefore takes the level and config in its constructor and
throws InvalidOperationException when a state does not match its own
replay (tick, phase, free Trays, free Slots). For each option:
- apply it (waiting holds every tap for RecheckTicks ticks; otherwise
  waiting would score as Greedy one tick later and win every tie),
- play on with GreedyExposed for HorizonLaps laps (4 by default, in
  ticks of the level's normal-speed lap),
- score the end state:
  - Won: WinScore minus the ticks it took,
  - Lost: LossScore plus the ticks it survived,
  - otherwise, with the weights of LookaheadSettings:
    10 per hit made, minus 30 per occupied Slot, minus 60 more when
    every Slot is occupied outside the Finale, minus 1 per Ammo held by
    parked Shooters, plus 2 per distinct exposed hittable Cell.

Choice. The highest score wins; ties keep the earlier option, so acting
beats waiting and parked beats Queue on equal scores.

Slips. With SlipPercent above 0 the policy draws twice per decision from
System.Random(SlipSeed): the first draw decides whether to slip, the
second picks one of the other options uniformly. Two draws every time,
so a slip changes only the choice it is made at. Slips model a careful
player's mistakes; they are used only by the measure.

Budget. Every replayed or rolled-out tick counts towards
MaxSimulatedTicks (3,000,000 by default). Once it is spent the policy
plays the rest of the run as GreedyExposed. The cap is in ticks, not
wall-clock time, so a run stays deterministic on any machine. The
shipped levels use 6,000 to 420,000 ticks; one clean run of all 55
levels takes about 10 seconds in a .NET 8 console.

Record. Every decision is stored as a LookaheadDecision: tick, option
count, options whose rollout did not end in a loss (survivors), chosen
and best index, best and second score; IsSlip and IsCritical (at least
two options and at most half survive) are derived.

## Difficulty measure

```
public static class DifficultyMeasure
{
    public static DifficultyReport Measure(LevelData level, SimConfigData config, DifficultySettings settings = null);
}

public sealed class DifficultySettings
{
    public const int DefaultSlipPercent = 30;
    public const int DefaultSlipRuns = 20;
    public DifficultySettings(LookaheadSettings lookahead = null, int slipPercent = 30, int slipRuns = 20, int maxTicks = LevelSolver.DefaultMaxTicks);
}

public sealed class DifficultyReport
{
    public PlayResult Clean { get; }
    public PlayResult Greedy { get; }
    public IReadOnlyList<LookaheadDecision> Decisions { get; }
    public int SlipWins { get; }
    public int MistakeLossPercent { get; }
    public int CriticalDecisions { get; }
    public int LosingOptionPercent { get; }
    public int WinningFirstMoves { get; }
    public int FirstMoveOptions { get; }
    public string ToText();
}
```

Measure refuses an invalid level like Pressure does. It runs:
- the clean Lookahead run (no slips) and its decisions,
- one GreedyExposed run, for the gap,
- one run per option at the clean run's first decision: that option
  forced, clean Lookahead after it; WinningFirstMoves counts the wins,
- SlipRuns Lookahead runs with SlipPercent slips, seeds 1..SlipRuns.

The headline number is MistakeLossPercent: the share of slip runs that
do not win. The others explain it:
- CriticalDecisions and LosingOptionPercent (mean share of options that
  lose within the horizon): where the danger sits on the best line.
- WinningFirstMoves out of FirstMoveOptions: whether the opening is a
  real choice.
- Greedy versus clean Lookahead (ticks, parks, peak Slots): how much
  careful play is worth on the level.

Why this measure:
- It measures decisions, not length: a long level with no wrong option
  scores 0, which D58 asks for ("the order of play matters, not only
  the amount of play").
- It is a person model of the right strength: a careful player who
  still errs. Random errs at every tick and loses on long levels for
  reasons no person would.
- It is cheap, deterministic and seed-stable: 50 slip runs of every
  level take a few minutes on four cores.
- The other candidates were weaker on the shipped levels: on 52 of 55
  levels no decision of the clean line has at most half its options
  surviving four laps, so a criticality share alone reads 0 almost
  everywhere; the number of winning first moves equals the number of
  options on every level; the Greedy gap measures how much skill
  pays, not whether a mistake is punished. They are reported, not used
  for the verdict.

## Proposed bands (MistakeLossPercent at 30% slips, 50 seeds)

- Levels 1-9 and feature intro levels: no lower bound, at most 20%.
- Normal: 5% to 20%.
- Hard: 20% to 40%.
- Very Hard: 40% to 65%.
Below the band is "too easy for its tier", above it "too hard".
Anchor: level_040 is the only level the owner found hard and it
measures in the Very Hard band; every other level was cleared on the
first try and most measure 0% to 10%.

GreedyExposed and Patient must still win every level (D58, unchanged),
and Lookahead must win (new): a level the careful player cannot win
without slips is too hard whatever its tier.

## Tests

- LookaheadPolicyTests: wins level_001 to level_040 without boosters and
  without spending its budget (one case per level); Level 1 is won;
  determinism (two runs and a fresh instance give the same inputs); same
  slip seed gives the same inputs and a different seed differs; a tiny
  budget gives one decision, then a Greedy finish that still wins; the
  default budget is not reached on level_040; a one-Slot trap that
  GreedyExposed cannot win is won; without slips every choice is the
  best, with 100% slips every choice with an alternative is a slip; empty
  on Won; a state from another run throws; names; settings ranges.
- DifficultyMeasureTests: a trivial level measures 0% with every first
  move winning; the trap measures harder than the trivial level; the
  report text is deterministic, invariant and LF; no slip runs give 0%;
  an invalid level throws with the validator codes; settings ranges.

## Later (not in this module)

- Show DifficultyReport in the level editor live panel and in
  Loop Blast > Dev > Solver Report All Levels.
- A tier field in level data, so the verdict can be computed by the
  validator panel instead of by hand.
- If a faster measure is needed: a copy constructor on SimState (a
  Simulation change) would remove the replay cost, about 2/3 of the
  simulated ticks.

## Proposed DECISIONS entry

D59: Difficulty is measured with a careful player (amends D58).
Decision. Level difficulty bands are measured with the Lookahead policy
(Module 27): the share of 50 runs with 30% random slips that are not
won. Bands: Normal 5-20%, Hard 20-40%, Very Hard 40-65%; levels 1-9 and
feature intro levels at most 20%. GreedyExposed, Patient and clean
Lookahead must win. The Random rate stays in reports for comparison.
Rationale. Random plays far worse than a person, so the D58 bands still
let levels feel easy; a careful player with occasional mistakes is
closer to how the owner plays, and the measure rewards decisions over
length.
Rejected. A criticality share alone (zero on almost every shipped
level); exhaustive search (D5).
