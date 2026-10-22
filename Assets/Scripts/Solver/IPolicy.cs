using System.Collections.Generic;
using LoopBlast.Simulation;

namespace LoopBlast.Solver
{
    /// <summary>
    /// A scripted player the solver replays through the simulation (D5). A
    /// policy reads only the public SimState surface and must be deterministic
    /// given its constructor arguments and the states it has seen since
    /// <see cref="Reset"/>.
    /// </summary>
    public interface IPolicy
    {
        /// <summary>Stable name shown in reports, e.g. "Patient(2,1)".</summary>
        string Name { get; }

        /// <summary>Returns the policy to its constructed state; PlayRunner calls it before every run.</summary>
        void Reset();

        /// <summary>The taps for the tick about to be processed, passed to Step in order. May be empty; never null.</summary>
        IReadOnlyList<SimInput> Decide(SimState state);
    }
}
