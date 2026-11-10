using LoopBlast.Simulation;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Where <see cref="SimDriver"/> sends every simulation event, in order
    /// (Module 32): the level view in play, a recording list in tests.
    /// </summary>
    public interface ISimEventSink
    {
        /// <summary>One event of the tick that just ran; called before the next Step, which reuses its list.</summary>
        void Handle(SimEvent simEvent);
    }
}
