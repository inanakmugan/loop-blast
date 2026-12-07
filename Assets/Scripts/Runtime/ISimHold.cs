namespace LoopBlast.Runtime
{
    /// <summary>
    /// Something in the view that holds the simulation (Module 49: the Super bot flight). While held, SimDriver runs
    /// no tick and banks no time, as while paused, and it stops after the tick whose events started the hold. The
    /// simulation's clock is its tick count, so a hold changes when ticks run, never what they produce.
    /// </summary>
    public interface ISimHold
    {
        /// <summary>True while no tick may run.</summary>
        bool IsHoldingSim { get; }
    }
}
