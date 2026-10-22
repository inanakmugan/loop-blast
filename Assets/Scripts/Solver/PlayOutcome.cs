namespace LoopBlast.Solver
{
    /// <summary>How a policy replay ended.</summary>
    public enum PlayOutcome
    {
        /// <summary>The Board was cleared.</summary>
        Won,

        /// <summary>The simulation reported a loss; see <see cref="PlayResult.LossReason"/>.</summary>
        Lost,

        /// <summary>Neither Won nor Lost within the tick budget; the policy got stuck or was too slow.</summary>
        Timeout
    }
}
