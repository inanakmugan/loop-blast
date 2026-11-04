namespace LoopBlast.Solver
{
    /// <summary>
    /// One decision point of a <see cref="LookaheadPolicy"/> run: how many
    /// options there were (every legal tap plus waiting), how many of them
    /// came through the horizon without a loss, and what was chosen. This is
    /// the raw material of the difficulty measure.
    /// </summary>
    public readonly struct LookaheadDecision
    {
        /// <summary>Tick the decision was made at.</summary>
        public int Tick { get; }

        /// <summary>Options evaluated: the legal taps plus waiting.</summary>
        public int OptionCount { get; }

        /// <summary>Options whose rollout did not end in a loss within the horizon.</summary>
        public int SurvivingCount { get; }

        /// <summary>Index of the chosen option; the last index is waiting.</summary>
        public int ChosenIndex { get; }

        /// <summary>Index of the best-scoring option.</summary>
        public int BestIndex { get; }

        /// <summary>True when a slip overrode the best option.</summary>
        public bool IsSlip => ChosenIndex != BestIndex;

        /// <summary>Score of the best option.</summary>
        public long BestScore { get; }

        /// <summary>Score of the second-best option, or the best score when there was only one option.</summary>
        public long SecondScore { get; }

        /// <summary>
        /// True when at least two options existed and at most half of them
        /// survived the horizon: a careless choice here loses the level.
        /// </summary>
        public bool IsCritical => OptionCount >= 2 && SurvivingCount * 2 <= OptionCount;

        /// <summary>Creates a record; only the policy makes these.</summary>
        internal LookaheadDecision(int tick, int optionCount, int survivingCount, int chosenIndex, int bestIndex, long bestScore, long secondScore)
        {
            Tick = tick;
            OptionCount = optionCount;
            SurvivingCount = survivingCount;
            ChosenIndex = chosenIndex;
            BestIndex = bestIndex;
            BestScore = bestScore;
            SecondScore = secondScore;
        }
    }
}
