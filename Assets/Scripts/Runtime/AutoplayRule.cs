using System;
using LoopBlast.Simulation;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// The development autoplay's choice (Module 24): which ordinary tap to make
    /// now, so heavy firing can be reproduced while the FPS readout is watched.
    /// It is not a solver and need not win. At most one input per simulation
    /// tick, and only when a Tray is free: the leftmost relaunchable Slot first,
    /// otherwise the next launchable front-row column in round robin, starting
    /// after the column it launched last. A column is launchable when the
    /// simulation's own <see cref="QueueState.IsFrontGroupLaunchable"/> says so
    /// (not Locked, link rule D20) and its whole group fits on the free Trays.
    /// Reads the state only and allocates nothing.
    /// Never a booster. The caller sends the input through the same path as a
    /// tap, so the simulation still checks it.
    /// </summary>
    public sealed class AutoplayRule
    {
        private int nextColumn;
        private int lastInputTick = -1;

        /// <summary>Forgets the round-robin position and the last input's tick: the next choice starts at column 0.</summary>
        public void Reset()
        {
            nextColumn = 0;
            lastInputTick = -1;
        }

        /// <summary>
        /// The tap to make for <paramref name="state"/>, or false when there is
        /// none: the phase is Won or Lost, no Tray is free, an input was already
        /// chosen at this tick (a frame rate above the tick rate would otherwise
        /// send the same tap twice before the simulation steps), or nothing fits.
        /// </summary>
        public bool TryChoose(SimState state, out SimInput input)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            input = default;
            if (state.Phase == SimPhase.Won || state.Phase == SimPhase.Lost || state.FreeTrays <= 0 || state.Tick == lastInputTick)
            {
                return false;
            }

            for (var slot = 0; slot < state.SlotCount; slot++)
            {
                if (state.CanRelaunch(slot))
                {
                    input = SimInput.LaunchFromSlot(slot);
                    lastInputTick = state.Tick;
                    return true;
                }
            }

            var queue = state.Queue;
            var columnCount = queue.ColumnCount;
            for (var k = 0; k < columnCount; k++)
            {
                var column = (nextColumn + k) % columnCount;
                // FrontGroup is cached by the Queue, so a frame that finds nothing to launch allocates nothing.
                if (queue.IsFrontGroupLaunchable(column) && queue.FrontGroup(column).Count <= state.FreeTrays)
                {
                    input = SimInput.LaunchFromQueue(column);
                    nextColumn = (column + 1) % columnCount;
                    lastInputTick = state.Tick;
                    return true;
                }
            }

            return false;
        }
    }
}
