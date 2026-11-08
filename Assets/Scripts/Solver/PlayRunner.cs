using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using LoopBlast.Core;
using LoopBlast.Simulation;

namespace LoopBlast.Solver
{
    /// <summary>
    /// Replays one policy through a fresh simulation and records what happened.
    /// The policy is Reset first, so the same level, config and policy always
    /// give the same <see cref="PlayResult"/>.
    /// </summary>
    public static class PlayRunner
    {
        /// <summary>
        /// Steps until Won, Lost or <paramref name="maxTicks"/> Step calls. Throws
        /// ArgumentException for an invalid level (as Sim does) and
        /// InvalidOperationException if the policy returns null.
        /// </summary>
        public static PlayResult Run(LevelData level, SimConfigData config, IPolicy policy, int maxTicks)
        {
            if (policy == null)
            {
                throw new ArgumentNullException(nameof(policy));
            }

            if (maxTicks < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxTicks), maxTicks, "Must not be negative.");
            }

            var sim = new Sim(level, config);
            var state = sim.State;
            policy.Reset();

            var events = new List<SimEvent>(sim.InitialEvents);
            var inputs = new List<(int Tick, SimInput Input)>();
            var rejected = new SortedDictionary<InputRejectReason, int>();
            int? finaleTick = null;
            int? wonTick = null;
            var parks = 0;
            var launches = 0;
            var relaunches = 0;
            var maxSlotsUsed = 0;
            var minFreeTrays = state.FreeTrays;
            var ticksAtZeroTrays = 0;
            var ticksSlotsFull = 0;
            var hits = 0;
            var ticks = 0;

            while (ticks < maxTicks && state.Phase != SimPhase.Won && state.Phase != SimPhase.Lost)
            {
                var decided = policy.Decide(state);
                if (decided == null)
                {
                    throw new InvalidOperationException($"Policy '{policy.Name}' returned null at tick {state.Tick}.");
                }

                for (var i = 0; i < decided.Count; i++)
                {
                    inputs.Add((state.Tick, decided[i]));
                }

                var stepEvents = sim.Step(decided);
                ticks++;
                for (var i = 0; i < stepEvents.Count; i++)
                {
                    var e = stepEvents[i];
                    events.Add(e);
                    switch (e)
                    {
                        case CubeDestroyed _:
                        case ElementHit _:
                            hits++;
                            break;
                        case ShooterParked _:
                            parks++;
                            break;
                        case ShooterLaunched launched:
                            if (launched.FromSlot.HasValue)
                            {
                                relaunches++;
                            }
                            else
                            {
                                launches++;
                            }

                            break;
                        case InputRejected inputRejected:
                            rejected.TryGetValue(inputRejected.Reason, out var count);
                            rejected[inputRejected.Reason] = count + 1;
                            break;
                        case FinaleEntered finale:
                            finaleTick = finale.Tick;
                            break;
                        case Won won:
                            wonTick = won.Tick;
                            break;
                    }
                }

                maxSlotsUsed = Math.Max(maxSlotsUsed, state.SlotCount - state.FreeSlots);
                minFreeTrays = Math.Min(minFreeTrays, state.FreeTrays);
                if (state.FreeTrays == 0)
                {
                    ticksAtZeroTrays++;
                }

                if (state.FreeSlots == 0)
                {
                    ticksSlotsFull++;
                }
            }

            PlayOutcome outcome;
            switch (state.Phase)
            {
                case SimPhase.Won:
                    outcome = PlayOutcome.Won;
                    break;
                case SimPhase.Lost:
                    outcome = PlayOutcome.Lost;
                    break;
                default:
                    outcome = PlayOutcome.Timeout;
                    break;
            }

            return new PlayResult(
                policy.Name,
                outcome,
                state.LossReason,
                ticks,
                finaleTick,
                wonTick,
                parks,
                launches,
                relaunches,
                new ReadOnlyDictionary<InputRejectReason, int>(new Dictionary<InputRejectReason, int>(rejected)),
                maxSlotsUsed,
                minFreeTrays,
                ticksAtZeroTrays,
                ticksSlotsFull,
                state.StallChecks,
                hits,
                outcome != PlayOutcome.Won || hits == HitDemand.Total(level),
                inputs.AsReadOnly(),
                events.AsReadOnly(),
                policy is IBaselinePolicy);
        }
    }
}
