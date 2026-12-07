using System;
using System.Collections.Generic;
using LoopBlast.Simulation;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Runs the simulation at its fixed tick rate from variable frame time. Frame
    /// time only decides how many ticks run this frame, never what happens in
    /// them, so the outcome depends on taps and their ticks alone (I4). At most
    /// SimConfig.MaxStepsPerFrame ticks run per frame; the rest of a long frame
    /// is dropped (D64, <see cref="FrameClock"/>).
    /// Module 32: while paused (any open dialog of the level) no tick runs and
    /// the frame clock is not even told about the frame, so no time is banked
    /// and the outcome after resuming is the one of a run without the pause.
    /// Module 49: a hold (<see cref="SetHold"/>, the Super bot flight) works the same way, and the frame that
    /// started it runs no further tick.
    /// </summary>
    public sealed class SimDriver
    {
        private readonly ISimEventSink view;
        private readonly FrameClock clock;
        private readonly List<SimInput> pending = new List<SimInput>();

        // Test hook (Module 30 Play Mode smoke test): inputs stamped with the tick they are applied at.
        private IReadOnlyList<(int Tick, SimInput Input)> script;
        private int scriptNext;

        // Test hook (Module 49 Play Mode test): every routed event with its tick, in order.
        private List<SimEvent> recorder;

        // Module 49: the Super bot flight holds the ticks; null when nothing can hold them.
        private ISimHold hold;

        /// <summary>The simulation being driven.</summary>
        public Sim Sim { get; private set; }

        /// <summary>False after Won or Lost until <see cref="Reset"/>.</summary>
        public bool IsRunning { get; private set; }

        /// <summary>
        /// Fraction of the next tick already elapsed, 0..1; Bots interpolate by it. Once the level is won or lost
        /// it keeps the value of the last frame before, so no Bot steps back on the end frame (M4).
        /// </summary>
        public float Alpha => clock.Alpha;

        /// <summary>True while the level is paused: <see cref="Advance"/> runs nothing and banks no time.</summary>
        public bool IsPaused { get; private set; }

        /// <summary>Pauses or resumes; a restart (<see cref="Reset"/>) keeps the state, the dialogs own it.</summary>
        public void SetPaused(bool isPaused) => IsPaused = isPaused;

        /// <summary>
        /// Module 49: while <paramref name="source"/> holds, <see cref="Advance"/> runs no tick and banks no time,
        /// exactly as while paused, and a frame stops after the tick whose events started the hold.
        /// </summary>
        public void SetHold(ISimHold source) => hold = source;

        /// <summary>True while the view holds the ticks (the Super bot flight).</summary>
        public bool IsHeld => hold != null && hold.IsHoldingSim;

        /// <summary>
        /// Creates a driver that routes every event to <paramref name="view"/> and runs at most
        /// <paramref name="maxStepsPerFrame"/> ticks per frame.
        /// </summary>
        public SimDriver(ISimEventSink view, int maxStepsPerFrame)
        {
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            clock = new FrameClock(maxStepsPerFrame);
        }

        /// <summary>Starts driving <paramref name="sim"/> from its current tick, dropping pending input, time and any script.</summary>
        public void Reset(Sim sim)
        {
            Sim = sim ?? throw new ArgumentNullException(nameof(sim));
            clock.Reset(sim.State.Config.TicksPerSecond);
            pending.Clear();
            script = null;
            scriptNext = 0;
            IsRunning = true;
        }

        /// <summary>
        /// The continue offer was accepted (Module 33, D25): the level lost to Out of space or Locked runs again and
        /// the simulation's continue input goes to the next tick, the one after the loss, exactly as in a headless
        /// run. False, changing nothing, unless the level is lost.
        /// </summary>
        public bool Continue()
        {
            if (Sim == null || IsRunning || Sim.State.Phase != SimPhase.Lost)
            {
                return false;
            }

            IsRunning = true;
            clock.Thaw();
            pending.Clear();
            pending.Add(SimInput.Continue());
            return true;
        }

        /// <summary>Queues a tap; it is applied at the next tick that runs.</summary>
        public void Enqueue(SimInput input)
        {
            if (IsRunning)
            {
                pending.Add(input);
            }
        }

        /// <summary>
        /// Test hook (Module 30 Play Mode smoke test, not used in play): from now on, before each tick, the inputs
        /// of <paramref name="timedInputs"/> stamped with that tick are applied with it, in list order, exactly as
        /// a tap queued for that tick. The list must be sorted by tick; <see cref="Reset"/> drops it.
        /// </summary>
        internal void SetScript(IReadOnlyList<(int Tick, SimInput Input)> timedInputs)
        {
            script = timedInputs ?? throw new ArgumentNullException(nameof(timedInputs));
            scriptNext = 0;
        }

        /// <summary>
        /// Test hook (Module 49 Play Mode test, not used in play): from now on every event routed to the view is also
        /// added to <paramref name="events"/>, in order (each carries its tick). Null stops recording.
        /// </summary>
        internal void SetRecorder(List<SimEvent> events) => recorder = events;

        /// <summary>
        /// Adds <paramref name="deltaSeconds"/> of frame time and runs every whole
        /// tick it covers, up to the clock's limit. Pending input goes
        /// to the first tick; each tick's events are routed before the next Step,
        /// because Sim.Step reuses its event list.
        /// </summary>
        public void Advance(double deltaSeconds)
        {
            if (!IsRunning || IsPaused || IsHeld)
            {
                return;
            }

            var steps = clock.BeginFrame(deltaSeconds);
            for (var step = 0; step < steps; step++)
            {
                AddScriptedInputs();
                var events = Sim.Step(pending.Count > 0 ? pending : null);
                pending.Clear();
                for (var i = 0; i < events.Count; i++)
                {
                    recorder?.Add(events[i]);
                    view.Handle(events[i]);
                }

                var phase = Sim.State.Phase;
                if (phase == SimPhase.Won || phase == SimPhase.Lost)
                {
                    IsRunning = false;
                    clock.Freeze();
                    return;
                }

                if (IsHeld)
                {
                    // Module 49: this tick started a hold; the rest of the frame's ticks are dropped, not banked.
                    return;
                }
            }
        }

        private void AddScriptedInputs()
        {
            if (script == null)
            {
                return;
            }

            var tick = Sim.State.Tick;
            while (scriptNext < script.Count && script[scriptNext].Tick <= tick)
            {
                if (script[scriptNext].Tick == tick)
                {
                    pending.Add(script[scriptNext].Input);
                }

                scriptNext++;
            }
        }
    }
}
