using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Fixtures and runners for the continue flow tests (D25). Built on
    /// <see cref="SimTestHelpers"/> without changing it.
    /// </summary>
    public static class ContinueTestHelpers
    {
        /// <summary>Rows of the wall-column board: one column of A between two Walls.</summary>
        public const int ColumnHeight = 60;

        /// <summary>Upper bound for one lap plus the linked gap, in ticks, with room to spare.</summary>
        public const int LapBound = 420;

        private static readonly IReadOnlyList<SimInput> ContinueOnly = new[] { SimInput.Continue() };

        /// <summary>
        /// 3 x 60 board: a column of 60 A Cubes at x = 1 between two full-height
        /// Walls, so A is reachable only from the top and bottom edges and an
        /// A Shooter hits exactly twice per lap (it parks with Ammo - 2). The
        /// queue columns must hold 60 Ammo of A in total.
        /// </summary>
        public static LevelData WallColumn(string[] queueColumns, int trays = 5, params (int Column, int Row)[][] links)
        {
            var rows = new string[ColumnHeight];
            for (var i = 0; i < rows.Length; i++)
            {
                rows[i] = ".A.";
            }

            var level = Level(rows, queueColumns, trays, null, links);
            return WithElements(level, Wall(0, 0, 0, 1, ColumnHeight), Wall(1, 2, 0, 1, ColumnHeight));
        }

        /// <summary>Six unlinked A10 in one column, 5 Trays and 5 Slots.</summary>
        public static LevelData SixInOneColumn() => WallColumn(new[] { "A10 A10 A10 A10 A10 A10" });

        /// <summary>
        /// Plays <see cref="SixInOneColumn"/> into a slot overflow: five A10 launch
        /// on tick 0 and park with 8 in Slots 0..4 (ids 0..4), then id 5 launches
        /// and finds no free Slot at its lap end. Returns on the tick after the loss.
        /// </summary>
        public static Sim LoseByOverflow()
        {
            var sim = new Sim(SixInOneColumn(), Config);
            var five = new SimInput[5];
            for (var i = 0; i < five.Length; i++)
            {
                five[i] = SimInput.LaunchFromQueue(0);
            }

            StepWith(sim, five);
            StepUntil(sim, s => s.FreeSlots == 0, LapBound);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepUntil(sim, s => s.Phase == SimPhase.Lost, LapBound);
            Assert.AreEqual(LossReason.SlotOverflow, sim.State.LossReason);
            return sim;
        }

        /// <summary>
        /// A linked A10 pair (ids 0 and 1, Queue columns 1 and 2) and four
        /// unlinked A10 in column 0. Ids 2 and 3 launch with the pair on tick 0
        /// and park first; the pair parks in Slots 2 and 3; id 4 launches after
        /// the pair and parks in Slot 4; id 5 then overflows. A continue moves the
        /// two rightmost parked Shooters (ids 1 and 4), splitting the pair.
        /// </summary>
        public static Sim LoseWithPairInSlotsTwoAndThree()
        {
            var level = WallColumn(new[] { "A10 A10 A10 A10", "A10", "A10" }, 5, new[] { (1, 0), (2, 0) });
            var sim = new Sim(level, Config);
            StepWith(sim, SimInput.LaunchFromQueue(1), SimInput.LaunchFromQueue(0), SimInput.LaunchFromQueue(0));
            StepIdle(sim, GapTicks);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepUntil(sim, s => s.FreeSlots == 0, LapBound);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepUntil(sim, s => s.Phase == SimPhase.Lost, LapBound);
            Assert.AreEqual(LossReason.SlotOverflow, sim.State.LossReason);
            return sim;
        }

        /// <summary>
        /// Continues every loss, relaunches the leftmost relaunchable Shooter of
        /// the temporary Slot row first, and otherwise plays like GreedyFront.
        /// </summary>
        public static Policy ContinueAndPlay(int maxContinues) => state =>
        {
            if (state.Phase == SimPhase.Lost)
            {
                return state.ContinuesUsed < maxContinues ? ContinueOnly : new SimInput[0];
            }

            for (var i = 0; i < state.TemporaryRowLength; i++)
            {
                if (state.CanRelaunchFromTemporaryRow(i))
                {
                    return new[] { SimInput.LaunchFromTemporarySlot(i) };
                }
            }

            return GreedyFront(state);
        };

        /// <summary>
        /// Steps until Won, until a Lost tick whose policy offers no Continue, or
        /// maxTicks. Unlike <see cref="SimTestHelpers.Run"/> it keeps going
        /// through a loss the policy continues. Inputs are recorded per tick.
        /// </summary>
        public static RunResult RunThroughLosses(Sim sim, Policy policy, int maxTicks)
        {
            var result = new RunResult();
            result.Events.AddRange(sim.InitialEvents);
            for (var i = 0; i < maxTicks && sim.State.Phase != SimPhase.Won; i++)
            {
                var inputs = new List<SimInput>(policy(sim.State));
                if (sim.State.Phase == SimPhase.Lost && !inputs.Exists(input => input.Kind == InputKind.Continue))
                {
                    break;
                }

                result.Inputs.Add(inputs);
                result.Events.AddRange(sim.Step(inputs));
            }

            return result;
        }

        /// <summary>The events of the first tick, in the list, that holds an event of type T.</summary>
        public static List<SimEvent> TickOf<T>(List<SimEvent> events) where T : SimEvent
        {
            var found = OfType<T>(events);
            Assert.IsNotEmpty(found, $"No {typeof(T).Name} event.");
            return events.FindAll(e => e.Tick == found[0].Tick);
        }
    }
}
