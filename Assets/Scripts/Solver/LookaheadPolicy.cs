using System;
using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Simulation;

namespace LoopBlast.Solver
{
    /// <summary>
    /// A careful player: at each decision point it tries every option (each
    /// legal tap, and waiting) on a private copy of the game, plays that copy
    /// on with <see cref="GreedyExposedPolicy"/> for a bounded horizon, and
    /// takes the option with the best outcome. Win beats everything, a loss
    /// is worst, and between the two the score weighs hits made, Slots kept
    /// free, Ammo brought back unspent and Cells exposed
    /// (<see cref="LookaheadSettings"/>). No boosters (D23).
    /// </summary>
    /// <remarks>
    /// SimState cannot be copied, so the copy is made by replaying the
    /// level from tick 0 with every input this policy has returned since
    /// <see cref="Reset"/>; that is exact because the simulation is
    /// deterministic (I4). The policy therefore must be fed the states of one
    /// run of the level and config it was built with, in order, as PlayRunner
    /// does; anything else throws. Work is capped by
    /// <see cref="LookaheadSettings.MaxSimulatedTicks"/>; past the cap it plays
    /// as GreedyExposed, so the time per level is bounded and deterministic.
    /// </remarks>
    public sealed class LookaheadPolicy : IPolicy
    {
        /// <summary>Score of a rollout that ends Won, before subtracting its ticks.</summary>
        public const long WinScore = 1000000000L;

        /// <summary>Score of a rollout that ends Lost, before adding its ticks survived.</summary>
        public const long LossScore = -1000000000L;

        private readonly LevelData level;
        private readonly SimConfigData config;
        private readonly PolicyCandidates candidates = new PolicyCandidates();
        private readonly PolicyCandidates scoring = new PolicyCandidates();
        private readonly GreedyExposedPolicy rollout = new GreedyExposedPolicy();
        private readonly GreedyExposedPolicy fallback = new GreedyExposedPolicy();
        private readonly List<(int Tick, IReadOnlyList<SimInput> Inputs)> log = new List<(int Tick, IReadOnlyList<SimInput> Inputs)>();
        private readonly List<LookaheadDecision> decisions = new List<LookaheadDecision>();
        private readonly List<int> signature = new List<int>();
        private readonly List<int> lastSignature = new List<int>();
        private readonly List<SimInput> options = new List<SimInput>();
        private readonly List<long> scores = new List<long>();
        private Random slipRandom;
        private int lastDecisionTick;
        private long simulatedTicks;

        /// <summary>The settings this policy plays with.</summary>
        public LookaheadSettings Settings { get; }

        /// <inheritdoc />
        public string Name { get; }

        /// <summary>Every decision point of the current run, in order.</summary>
        public IReadOnlyList<LookaheadDecision> Decisions => decisions;

        /// <summary>Ticks simulated for replays and rollouts in the current run.</summary>
        public long SimulatedTicks => simulatedTicks;

        /// <summary>True once the run spent its tick budget and fell back to GreedyExposed.</summary>
        public bool IsBudgetExhausted => simulatedTicks >= Settings.MaxSimulatedTicks;

        /// <summary>Creates the policy for one level and config; settings default to <see cref="LookaheadSettings.Default"/>.</summary>
        public LookaheadPolicy(LevelData level, SimConfigData config, LookaheadSettings settings = null)
        {
            this.level = level ?? throw new ArgumentNullException(nameof(level));
            this.config = config ?? throw new ArgumentNullException(nameof(config));
            Settings = settings ?? LookaheadSettings.Default;
            Name = "Lookahead(" + Settings.Label + ")";
            Reset();
        }

        /// <inheritdoc />
        public void Reset()
        {
            log.Clear();
            decisions.Clear();
            lastSignature.Clear();
            lastDecisionTick = int.MinValue / 2;
            simulatedTicks = 0;
            slipRandom = new Random(Settings.SlipSeed);
        }

        /// <inheritdoc />
        public IReadOnlyList<SimInput> Decide(SimState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (!PolicyCandidates.IsAccepting(state) || state.FreeTrays == 0)
            {
                return PolicyCandidates.NoInputs;
            }

            if (IsBudgetExhausted)
            {
                return Record(state.Tick, fallback.Decide(state));
            }

            candidates.Collect(state, true);
            if (candidates.List.Count == 0)
            {
                return PolicyCandidates.NoInputs;
            }

            BuildSignature(state);
            if (IsSameSituation(state.Tick))
            {
                return PolicyCandidates.NoInputs;
            }

            lastSignature.Clear();
            lastSignature.AddRange(signature);
            lastDecisionTick = state.Tick;

            options.Clear();
            for (var i = 0; i < candidates.List.Count; i++)
            {
                options.Add(candidates.List[i].Input);
            }

            // Waiting is the last option; ties keep the earlier option, so acting beats waiting on equal scores.
            var waitIndex = options.Count;
            scores.Clear();
            var surviving = 0;
            for (var i = 0; i <= waitIndex; i++)
            {
                var score = Evaluate(state, i < waitIndex ? (SimInput?)options[i] : null);
                scores.Add(score);
                if (!IsLoss(score))
                {
                    surviving++;
                }
            }

            var best = 0;
            for (var i = 1; i < scores.Count; i++)
            {
                if (scores[i] > scores[best])
                {
                    best = i;
                }
            }

            var second = best;
            for (var i = 0; i < scores.Count; i++)
            {
                if (i != best && (second == best || scores[i] > scores[second]))
                {
                    second = i;
                }
            }

            var chosen = best;
            if (Settings.SlipPercent > 0)
            {
                // Two draws per decision whatever happens, so a slip changes only this decision's choice.
                var roll = slipRandom.Next(100);
                var pick = slipRandom.Next(scores.Count - 1);
                if (roll < Settings.SlipPercent && scores.Count > 1)
                {
                    chosen = pick < best ? pick : pick + 1;
                }
            }

            decisions.Add(new LookaheadDecision(state.Tick, scores.Count, surviving, chosen, best, scores[best], scores[second]));
            return chosen == waitIndex
                ? PolicyCandidates.NoInputs
                : Record(state.Tick, PolicyCandidates.Tap(options[chosen]));
        }

        /// <summary>
        /// Makes this tick's decision <paramref name="input"/> (null = wait)
        /// instead of evaluating; the difficulty measure uses it to try each
        /// first move. Recorded like a normal decision so later replays match.
        /// </summary>
        internal IReadOnlyList<SimInput> Force(SimState state, SimInput? input)
        {
            candidates.Collect(state, true);
            BuildSignature(state);
            lastSignature.Clear();
            lastSignature.AddRange(signature);
            lastDecisionTick = state.Tick;
            return input.HasValue ? Record(state.Tick, PolicyCandidates.Tap(input.Value)) : PolicyCandidates.NoInputs;
        }

        /// <summary>True for a rollout score that came from a loss.</summary>
        public static bool IsLoss(long score) => score < LossScore / 2;

        // Unchanged candidates, Trays, Slots and blind/exposed flags since the last look, and the recheck time not reached.
        private bool IsSameSituation(int tick)
        {
            if (tick - lastDecisionTick >= Settings.RecheckTicks || signature.Count != lastSignature.Count)
            {
                return false;
            }

            for (var i = 0; i < signature.Count; i++)
            {
                if (signature[i] != lastSignature[i])
                {
                    return false;
                }
            }

            return true;
        }

        private void BuildSignature(SimState state)
        {
            signature.Clear();
            signature.Add((int)state.Phase);
            signature.Add(state.FreeTrays);
            signature.Add(state.FreeSlots);
            signature.Add(state.Queue.Remaining);

            // Occupant ids, not counts: a park can restore the same counts with a different Shooter.
            for (var slot = 0; slot < state.SlotCount; slot++)
            {
                signature.Add(state.ParkedAt(slot)?.Id ?? -1);
            }

            for (var i = 0; i < candidates.List.Count; i++)
            {
                var candidate = candidates.List[i];
                signature.Add((int)candidate.Input.Kind);
                signature.Add(candidate.Input.Arg);
                signature.Add(candidate.Score > 0 ? 1 : 0);
            }
        }

        private IReadOnlyList<SimInput> Record(int tick, IReadOnlyList<SimInput> inputs)
        {
            if (inputs.Count > 0)
            {
                log.Add((tick, inputs));
            }

            return inputs;
        }

        // Replays to the current tick, applies the option (null = wait), then rolls out with GreedyExposed.
        private long Evaluate(SimState current, SimInput? option)
        {
            var sim = Replay(current);
            var state = sim.State;
            var horizon = Settings.HorizonLaps * state.Lap.LapTicks;
            var hits = 0;
            // Waiting holds every tap until the next recheck; otherwise "wait" would score as Greedy one tick later and win every tie forever.
            var idleTicks = option.HasValue ? 1 : Settings.RecheckTicks;
            var first = option.HasValue ? PolicyCandidates.Tap(option.Value) : PolicyCandidates.NoInputs;
            for (var t = 0; t < horizon && !IsOver(state); t++)
            {
                var inputs = t == 0 ? first : t < idleTicks ? PolicyCandidates.NoInputs : rollout.Decide(state);
                var events = sim.Step(inputs);
                simulatedTicks++;
                for (var i = 0; i < events.Count; i++)
                {
                    if (events[i] is CubeDestroyed || events[i] is ElementHit)
                    {
                        hits++;
                    }
                }
            }

            var elapsed = state.Tick - current.Tick;
            if (state.Phase == SimPhase.Won)
            {
                return WinScore - elapsed;
            }

            if (state.Phase == SimPhase.Lost)
            {
                return LossScore + elapsed;
            }

            var occupied = state.SlotCount - state.FreeSlots;
            var parkedAmmo = 0;
            for (var slot = 0; slot < state.SlotCount; slot++)
            {
                var parked = state.ParkedAt(slot);
                if (parked != null)
                {
                    parkedAmmo += parked.Ammo;
                }
            }

            scoring.Collect(state, true);
            var exposed = 0;
            var palette = level.Palette.Entries;
            for (var i = 0; i < palette.Count; i++)
            {
                exposed += scoring.ExposedCubes(palette[i].Id);
            }

            return (long)Settings.HitWeight * hits
                - (long)Settings.OccupiedSlotWeight * occupied
                - (state.FreeSlots == 0 && state.Phase == SimPhase.Normal ? Settings.FullSlotsWeight : 0)
                - (long)Settings.ParkedAmmoWeight * parkedAmmo
                + (long)Settings.ExposureWeight * exposed;
        }

        private Sim Replay(SimState current)
        {
            var sim = new Sim(level, config);
            var next = 0;
            while (sim.State.Tick < current.Tick)
            {
                IReadOnlyList<SimInput> inputs = PolicyCandidates.NoInputs;
                if (next < log.Count && log[next].Tick == sim.State.Tick)
                {
                    inputs = log[next].Inputs;
                    next++;
                }

                sim.Step(inputs);
                simulatedTicks++;
            }

            var state = sim.State;
            if (state.Tick != current.Tick
                || state.Phase != current.Phase
                || state.FreeTrays != current.FreeTrays
                || state.FreeSlots != current.FreeSlots
                || next != log.Count)
            {
                throw new InvalidOperationException(
                    $"Policy '{Name}' was given a state its replay of '{level.Id}' does not reach at tick {current.Tick}; " +
                    "feed it one run of its own level and config, in order, after Reset.");
            }

            return sim;
        }

        private static bool IsOver(SimState state) => state.Phase == SimPhase.Won || state.Phase == SimPhase.Lost;
    }
}
