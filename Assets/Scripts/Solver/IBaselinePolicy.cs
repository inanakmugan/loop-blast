namespace LoopBlast.Solver
{
    /// <summary>
    /// Marks a policy that is a lower bound, not a judge of a level (D63): it
    /// may cycle on Hard levels, so its Timeouts say nothing about the level and
    /// reports show them as "baseline timeout". FrontFirst is the one baseline.
    /// </summary>
    public interface IBaselinePolicy : IPolicy
    {
    }
}
