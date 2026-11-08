using System;
using System.Collections.Generic;
using System.Globalization;
using LoopBlast.Simulation;

namespace LoopBlast.Solver
{
    /// <summary>
    /// A rough stand-in for an unskilled player, for success-rate estimates.
    /// Each accepting tick it draws once from a seeded System.Random; with the
    /// given probability it then picks a uniformly random candidate from the
    /// fixed parked-then-Queue order. Same seed and same history give the same
    /// taps; <see cref="Reset"/> re-seeds so an instance can be reused.
    /// </summary>
    public sealed class RandomPolicy : IPolicy
    {
        private const int PercentScale = 100;

        private readonly PolicyCandidates candidates = new PolicyCandidates();
        private Random random;

        /// <summary>The seed every run starts from.</summary>
        public int Seed { get; }

        /// <summary>Chance, 0..100, that the policy taps on a given accepting tick.</summary>
        public int ActProbabilityPercent { get; }

        /// <inheritdoc />
        public string Name { get; }

        /// <summary>Creates the policy; the probability must be 0..100.</summary>
        public RandomPolicy(int seed, int actProbabilityPercent = 50)
        {
            if (actProbabilityPercent < 0 || actProbabilityPercent > PercentScale)
            {
                throw new ArgumentOutOfRangeException(nameof(actProbabilityPercent), actProbabilityPercent, "Must be 0..100.");
            }

            Seed = seed;
            ActProbabilityPercent = actProbabilityPercent;
            Name = string.Format(CultureInfo.InvariantCulture, "Random({0},{1}%)", seed, actProbabilityPercent);
            Reset();
        }

        /// <inheritdoc />
        public void Reset() => random = new Random(Seed);

        /// <inheritdoc />
        public IReadOnlyList<SimInput> Decide(SimState state)
        {
            if (!PolicyCandidates.IsAccepting(state))
            {
                return PolicyCandidates.NoInputs;
            }

            if (random.Next(PercentScale) >= ActProbabilityPercent)
            {
                return PolicyCandidates.NoInputs;
            }

            candidates.Collect(state, false);
            if (candidates.List.Count == 0)
            {
                return PolicyCandidates.NoInputs;
            }

            return PolicyCandidates.Tap(candidates.List[random.Next(candidates.List.Count)].Input);
        }
    }
}
