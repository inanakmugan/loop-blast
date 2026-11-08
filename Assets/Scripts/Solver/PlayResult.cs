using System.Collections.Generic;
using System.Runtime.CompilerServices;
using LoopBlast.Simulation;

[assembly: InternalsVisibleTo("LoopBlast.Tests")]

namespace LoopBlast.Solver
{
    /// <summary>
    /// What one policy replay did: the outcome, the pressure counters the
    /// difficulty readout needs, and the full inputs and events so a failing
    /// run can be replayed and shown as a timeline. Immutable.
    /// </summary>
    public sealed class PlayResult
    {
        /// <summary>The policy's <see cref="IPolicy.Name"/>.</summary>
        public string PolicyName { get; }

        /// <summary>How the run ended.</summary>
        public PlayOutcome Outcome { get; }

        /// <summary>Why it was lost, or null unless <see cref="Outcome"/> is Lost.</summary>
        public LossReason? LossReason { get; }

        /// <summary>Number of Step calls made; a win at tick 573 gives 574.</summary>
        public int Ticks { get; }

        /// <summary>Tick of FinaleEntered, or null if Finale never started.</summary>
        public int? FinaleTick { get; }

        /// <summary>Tick of Won, or null when not won.</summary>
        public int? WonTick { get; }

        /// <summary>ShooterParked events, one per Shooter.</summary>
        public int Parks { get; }

        /// <summary>ShooterLaunched events from the Queue, one per Shooter.</summary>
        public int Launches { get; }

        /// <summary>ShooterLaunched events from a Slot, one per Shooter.</summary>
        public int Relaunches { get; }

        /// <summary>Rejected inputs by reason; reasons that never occurred are absent.</summary>
        public IReadOnlyDictionary<InputRejectReason, int> InputsRejected { get; }

        /// <summary>Peak number of occupied Slots after any tick.</summary>
        public int MaxSlotsUsed { get; }

        /// <summary>Lowest number of free Trays after any tick (the Tray total if nothing ran).</summary>
        public int MinFreeTrays { get; }

        /// <summary>Ticks that ended with no free Tray.</summary>
        public int TicksAtZeroTrays { get; }

        /// <summary>Ticks that ended with every Slot occupied.</summary>
        public int TicksSlotsFull { get; }

        /// <summary>How many times the stall detector ran (<see cref="SimState.StallChecks"/>).</summary>
        public int StallChecks { get; }

        /// <summary>CubeDestroyed plus ElementHit events in the run: the Ammo actually spent (I2).</summary>
        public int Hits { get; }

        /// <summary>
        /// The D21 cross-check: false only when the run was Won and
        /// <see cref="Hits"/> differs from the level's computed Hit Demand, which
        /// means the Hit Demand formula and the simulation disagree.
        /// </summary>
        public bool HitDemandMatches { get; }

        /// <summary>Every input the policy returned, with the tick it was applied at, in order.</summary>
        public IReadOnlyList<(int Tick, SimInput Input)> Inputs { get; }

        /// <summary>All events in order, starting with <see cref="Sim.InitialEvents"/>.</summary>
        public IReadOnlyList<SimEvent> Events { get; }

        /// <summary>True when the policy is a baseline (<see cref="IBaselinePolicy"/>, D63): its Timeouts are not level problems.</summary>
        public bool IsBaseline { get; }

        /// <summary>What reports show for a baseline run that hit the tick budget (D63).</summary>
        public const string BaselineTimeoutText = "baseline timeout";

        /// <summary>
        /// <see cref="Outcome"/> as reports show it: its name, or
        /// <see cref="BaselineTimeoutText"/> for a baseline Timeout, so the
        /// editor panel and the text report say the same.
        /// </summary>
        public string OutcomeText => IsBaseline && Outcome == PlayOutcome.Timeout ? BaselineTimeoutText : Outcome.ToString();

        internal PlayResult(
            string policyName,
            PlayOutcome outcome,
            LossReason? lossReason,
            int ticks,
            int? finaleTick,
            int? wonTick,
            int parks,
            int launches,
            int relaunches,
            IReadOnlyDictionary<InputRejectReason, int> inputsRejected,
            int maxSlotsUsed,
            int minFreeTrays,
            int ticksAtZeroTrays,
            int ticksSlotsFull,
            int stallChecks,
            int hits,
            bool hitDemandMatches,
            IReadOnlyList<(int Tick, SimInput Input)> inputs,
            IReadOnlyList<SimEvent> events,
            bool isBaseline = false)
        {
            IsBaseline = isBaseline;
            PolicyName = policyName;
            Outcome = outcome;
            LossReason = lossReason;
            Ticks = ticks;
            FinaleTick = finaleTick;
            WonTick = wonTick;
            Parks = parks;
            Launches = launches;
            Relaunches = relaunches;
            InputsRejected = inputsRejected;
            MaxSlotsUsed = maxSlotsUsed;
            MinFreeTrays = minFreeTrays;
            TicksAtZeroTrays = ticksAtZeroTrays;
            TicksSlotsFull = ticksSlotsFull;
            StallChecks = stallChecks;
            Hits = hits;
            HitDemandMatches = hitDemandMatches;
            Inputs = inputs;
            Events = events;
        }
    }
}
