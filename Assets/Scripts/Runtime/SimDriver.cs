using System;
using System.Collections.Generic;
using LoopBlast.Simulation;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Runs the simulation at its fixed tick rate from variable frame time. Frame
    /// time only decides how many ticks run this frame, never what happens in
    /// them, so the outcome depends on taps and their ticks alone (I4).
    /// </summary>
    public sealed class SimDriver
    {
        /// <summary>Most ticks run in one frame; time beyond that is dropped so a slow frame cannot snowball.</summary>
        public const int MaxStepsPerFrame = 4;

        private readonly GameView view;
        private readonly List<SimInput> pending = new List<SimInput>();
        private double tickSeconds;
        private double accumulator;

        /// <summary>The simulation being driven.</summary>
        public Sim Sim { get; private set; }

        /// <summary>False after Won or Lost until <see cref="Reset"/>.</summary>
        public bool IsRunning { get; private set; }

        /// <summary>Fraction of the next tick already elapsed, 0..1; Bots interpolate by it.</summary>
        public float Alpha => IsRunning ? (float)(accumulator / tickSeconds) : 0f;

        /// <summary>Creates a driver that routes every event to <paramref name="view"/>.</summary>
        public SimDriver(GameView view)
        {
            this.view = view ?? throw new ArgumentNullException(nameof(view));
        }

        /// <summary>Starts driving <paramref name="sim"/> from its current tick, dropping pending input and time.</summary>
        public void Reset(Sim sim)
        {
            Sim = sim ?? throw new ArgumentNullException(nameof(sim));
            tickSeconds = 1.0 / sim.State.Config.TicksPerSecond;
            accumulator = 0;
            pending.Clear();
            IsRunning = true;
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
        /// Adds <paramref name="deltaSeconds"/> of frame time and runs every whole
        /// tick it covers, up to <see cref="MaxStepsPerFrame"/>. Pending input goes
        /// to the first tick; each tick's events are routed before the next Step,
        /// because Sim.Step reuses its event list.
        /// </summary>
        public void Advance(double deltaSeconds)
        {
            if (!IsRunning)
            {
                return;
            }

            accumulator += deltaSeconds;
            var steps = 0;
            while (accumulator >= tickSeconds && steps < MaxStepsPerFrame)
            {
                accumulator -= tickSeconds;
                steps++;

                var events = Sim.Step(pending.Count > 0 ? pending : null);
                pending.Clear();
                for (var i = 0; i < events.Count; i++)
                {
                    view.Handle(events[i]);
                }

                var phase = Sim.State.Phase;
                if (phase == SimPhase.Won || phase == SimPhase.Lost)
                {
                    IsRunning = false;
                    accumulator = 0;
                    return;
                }
            }

            if (accumulator >= tickSeconds)
            {
                accumulator %= tickSeconds;
            }
        }
    }
}
