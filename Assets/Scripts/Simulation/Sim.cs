using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using LoopBlast.Core;

namespace LoopBlast.Simulation
{
    /// <summary>
    /// The deterministic game loop shared by the game and the solver. It owns
    /// one <see cref="SimState"/> and advances it one tick per
    /// <see cref="Step"/>; the same level, config and inputs always produce the
    /// same events (I4). All arithmetic inside a tick is integer.
    /// </summary>
    public sealed class Sim
    {
        private readonly SimState state;
        private readonly List<SimEvent> events = new List<SimEvent>();
        private readonly ReadOnlyCollection<SimEvent> readOnlyEvents;
        private readonly int finaleSpeed;
        private readonly long stallCheckUnits;
        private bool hitThisTick;

        /// <summary>The level in progress. Read-only outside the simulation.</summary>
        public SimState State => state;

        /// <summary>Events produced at construction (reveals of hidden front-row Shooters), all at tick 0.</summary>
        public IReadOnlyList<SimEvent> InitialEvents { get; }

        /// <summary>
        /// Starts <paramref name="level"/>. Throws ArgumentException listing the
        /// validator codes when the level breaks an invariant; the simulation
        /// never runs an invalid level.
        /// </summary>
        public Sim(LevelData level, SimConfigData config)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }

            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            var errors = LevelValidator.Validate(level);
            if (errors.Count > 0)
            {
                var codes = new string[errors.Count];
                for (var i = 0; i < errors.Count; i++)
                {
                    codes[i] = errors[i].Code;
                }

                throw new ArgumentException(
                    $"Level '{level.Id}' is invalid and cannot be simulated: {string.Join(", ", codes)}.", nameof(level));
            }

            var lap = new LapGeometry(level.Board.Width, level.Board.Height, config);
            var parkDelayTicks = (int)Math.Round(config.ParkDelaySeconds * config.TicksPerSecond, MidpointRounding.AwayFromZero);
            state = new SimState(
                new BoardView(level.Board),
                new QueueState(level.Queue),
                lap,
                config,
                level.TrayCount,
                level.SlotCount,
                parkDelayTicks);

            finaleSpeed = (int)Math.Round(LapGeometry.UnitsPerTick * config.FinaleSpeedMultiplier, MidpointRounding.AwayFromZero);
            stallCheckUnits = Math.Max(1L, (long)Math.Round(config.StallCheckLaps * lap.LapUnits, MidpointRounding.AwayFromZero));
            readOnlyEvents = events.AsReadOnly();

            var initial = new List<SimEvent>();
            for (var column = 0; column < state.Queue.ColumnCount; column++)
            {
                var front = state.Queue.Front(column);
                if (front.HasValue && front.Value.Shooter.Hidden)
                {
                    initial.Add(new ShooterRevealed(0, column, front.Value.Row, front.Value.Shooter.Color, front.Value.Shooter.Ammo));
                }
            }

            InitialEvents = initial.AsReadOnly();
        }

        /// <summary>
        /// Processes tick <see cref="SimState.Tick"/> with <paramref name="inputs"/>
        /// (null means none) and returns its events in the order they happened.
        /// The returned list is reused: it is cleared by the next Step, so copy
        /// it to keep it. After Won or Lost every input is rejected, nothing
        /// moves and the tick still advances; Step never throws for player input.
        /// </summary>
        public IReadOnlyList<SimEvent> Step(IReadOnlyList<SimInput> inputs)
        {
            events.Clear();
            var tick = state.Tick;

            if (IsOver)
            {
                if (inputs != null)
                {
                    for (var i = 0; i < inputs.Count; i++)
                    {
                        events.Add(new InputRejected(tick, inputs[i], InputRejectReason.PhaseNotAccepting));
                    }
                }

                state.Tick++;
                return readOnlyEvents;
            }

            hitThisTick = false;
            ApplyInputs(inputs, tick);
            PromotePending(tick);
            MoveShooters(tick);

            if (state.Phase != SimPhase.Lost)
            {
                UpdateSlotsFullWarning(tick);
                CheckWin(tick);
                CheckFinale(tick);
                CheckStall(tick);
            }

            state.Tick++;
            return readOnlyEvents;
        }

        private bool IsOver => state.Phase == SimPhase.Won || state.Phase == SimPhase.Lost;

        private void ApplyInputs(IReadOnlyList<SimInput> inputs, int tick)
        {
            if (inputs == null)
            {
                return;
            }

            for (var i = 0; i < inputs.Count; i++)
            {
                var input = inputs[i];
                InputRejectReason? reason;
                if (IsOver)
                {
                    reason = InputRejectReason.PhaseNotAccepting;
                }
                else if (input.Kind == InputKind.LaunchFromQueue)
                {
                    reason = TryLaunchFromQueue(input.Arg, tick);
                }
                else
                {
                    reason = TryLaunchFromSlot(input.Arg, tick);
                }

                if (reason.HasValue)
                {
                    events.Add(new InputRejected(tick, input, reason.Value));
                }
            }
        }

        private InputRejectReason? TryLaunchFromQueue(int column, int tick)
        {
            var queue = state.Queue;
            if (column < 0 || column >= queue.ColumnCount || !queue.Front(column).HasValue)
            {
                return InputRejectReason.NoFrontShooter;
            }

            if (!queue.IsFrontGroupLaunchable(column))
            {
                return InputRejectReason.GroupNotLaunchable;
            }

            var members = queue.FrontGroup(column);
            if (members.Count > state.FreeTrays)
            {
                return InputRejectReason.NotEnoughTrays;
            }

            var groupId = state.Groups.Count;
            var memberIds = new int[members.Count];
            for (var k = 0; k < members.Count; k++)
            {
                var def = members[k].Shooter;
                var shooter = new ShooterInstance(state.Shooters.Count, def.Color, def.Ammo, groupId)
                {
                    Location = ShooterLocation.Pending,
                    EntryTick = tick + k * state.Config.TraySpacingTicks
                };
                memberIds[k] = shooter.Id;
                state.AddShooter(shooter);
                events.Add(new ShooterLaunched(tick, shooter.Id, groupId, shooter.Color, shooter.Ammo, null));
            }

            state.AddGroup(new ShooterGroup(groupId, memberIds, members[0].LinkId));
            state.TraysInUse += members.Count;
            state.AliveCount += members.Count;

            for (var k = 0; k < members.Count; k++)
            {
                var memberColumn = members[k].Column;
                var newFront = queue.Advance(memberColumn);
                events.Add(new QueueAdvanced(tick, memberColumn, queue.FrontIndex(memberColumn)));
                if (newFront.HasValue && newFront.Value.Shooter.Hidden)
                {
                    var revealed = newFront.Value;
                    events.Add(new ShooterRevealed(tick, memberColumn, revealed.Row, revealed.Shooter.Color, revealed.Shooter.Ammo));
                }
            }

            return null;
        }

        private InputRejectReason? TryLaunchFromSlot(int slot, int tick)
        {
            if (slot < 0 || slot >= state.SlotCount || state.SlotOccupant(slot) < 0)
            {
                return InputRejectReason.SlotEmpty;
            }

            var tapped = state.Shooters[state.SlotOccupant(slot)];
            if (tick - tapped.ParkedAtTick < state.ParkDelayTicks)
            {
                return InputRejectReason.SlotNotReady;
            }

            var group = state.Groups[tapped.GroupId];
            if (group.MemberCount > state.FreeTrays)
            {
                return InputRejectReason.NotEnoughTrays;
            }

            for (var k = 0; k < group.MemberCount; k++)
            {
                var member = state.Shooters[group.MemberIds[k]];
                var fromSlot = member.SlotIndex;
                state.SetSlot(fromSlot, -1);
                member.SlotIndex = -1;
                member.Location = ShooterLocation.Pending;
                member.EntryTick = tick + k * state.Config.TraySpacingTicks;
                events.Add(new ShooterLaunched(tick, member.Id, group.GroupId, member.Color, member.Ammo, fromSlot));
            }

            state.ParkedCount -= group.MemberCount;
            state.TraysInUse += group.MemberCount;
            CompactSlots(tick);
            return null;
        }

        // Shifts parked Shooters left over emptied Slots, keeping their order (MECHANICS 7).
        private void CompactSlots(int tick)
        {
            var next = 0;
            for (var slot = 0; slot < state.SlotCount; slot++)
            {
                var id = state.SlotOccupant(slot);
                if (id < 0)
                {
                    continue;
                }

                if (slot != next)
                {
                    state.SetSlot(slot, -1);
                    state.SetSlot(next, id);
                    state.Shooters[id].SlotIndex = next;
                    events.Add(new SlotsShifted(tick, slot, next, id));
                }

                next++;
            }
        }

        private void PromotePending(int tick)
        {
            var shooters = state.Shooters;
            for (var i = 0; i < shooters.Count; i++)
            {
                var shooter = shooters[i];
                if (shooter.Location != ShooterLocation.Pending || shooter.EntryTick > tick)
                {
                    continue;
                }

                shooter.Location = ShooterLocation.OnConveyor;
                shooter.Position = 0;
                shooter.LastSegment = -1;
                shooter.IsAtLapEnd = false;
                events.Add(new ShooterEntered(tick, shooter.Id));
            }
        }

        private void MoveShooters(int tick)
        {
            var shooters = state.Shooters;
            var isFinale = state.Phase == SimPhase.Finale;
            for (var i = 0; i < shooters.Count; i++)
            {
                var shooter = shooters[i];
                if (shooter.Location != ShooterLocation.OnConveyor)
                {
                    continue;
                }

                if (isFinale)
                {
                    MoveInFinale(shooter, tick);
                }
                else if (!shooter.IsAtLapEnd)
                {
                    MoveInNormal(shooter, tick);
                    if (state.Phase == SimPhase.Lost)
                    {
                        return;
                    }
                }
            }
        }

        // Normal: a Shooter reaching the gate waits there until its whole group
        // has arrived; then the group vanishes or parks (MECHANICS 5.2, 7).
        private void MoveInNormal(ShooterInstance shooter, int tick)
        {
            var lap = state.Lap;
            var newPosition = shooter.Position + state.Speed;
            if (newPosition < lap.LapUnits)
            {
                FireThrough(shooter, lap.SegmentAt(newPosition), tick);
                shooter.Position = newPosition;
                return;
            }

            FireThrough(shooter, lap.Segments.Count - 1, tick);
            shooter.Position = lap.LapUnits - 1;
            shooter.IsAtLapEnd = true;
            ResolveLapEnd(state.Groups[shooter.GroupId], tick);
        }

        private void ResolveLapEnd(ShooterGroup group, int tick)
        {
            for (var k = 0; k < group.MemberCount; k++)
            {
                var member = state.Shooters[group.MemberIds[k]];
                if (member.Location != ShooterLocation.OnConveyor || !member.IsAtLapEnd)
                {
                    return;
                }
            }

            if (IsSpent(group))
            {
                Vanish(group, tick);
                return;
            }

            if (state.FreeSlots < group.MemberCount)
            {
                state.Phase = SimPhase.Lost;
                state.LossReason = LossReason.SlotOverflow;
                events.Add(new Lost(tick, LossReason.SlotOverflow));
                return;
            }

            for (var k = 0; k < group.MemberCount; k++)
            {
                var member = state.Shooters[group.MemberIds[k]];
                var slot = state.ParkedCount;
                state.SetSlot(slot, member.Id);
                state.ParkedCount++;
                state.TraysInUse--;
                member.Location = ShooterLocation.Parked;
                member.SlotIndex = slot;
                member.ParkedAtTick = tick;
                member.IsAtLapEnd = false;
                events.Add(new ShooterParked(tick, member.Id, slot, member.Ammo));
            }
        }

        // Finale: the exit is closed. Each member wraps on its own and keeps its
        // spacing; whenever a member passes the gate, a fully spent group
        // vanishes wherever its members are (MECHANICS section 8).
        private void MoveInFinale(ShooterInstance shooter, int tick)
        {
            var lap = state.Lap;
            if (shooter.IsAtLapEnd)
            {
                // Was waiting at the gate when Finale began: it re-enters at 0
                // like a Shooter entering this tick.
                shooter.IsAtLapEnd = false;
                shooter.Position = 0;
                shooter.LastSegment = -1;
                if (VanishIfSpent(shooter, tick))
                {
                    return;
                }
            }

            var newPosition = shooter.Position + state.Speed;
            while (newPosition >= lap.LapUnits)
            {
                FireThrough(shooter, lap.Segments.Count - 1, tick);
                newPosition -= lap.LapUnits;
                shooter.LastSegment = -1;
                if (VanishIfSpent(shooter, tick))
                {
                    return;
                }
            }

            FireThrough(shooter, lap.SegmentAt(newPosition), tick);
            shooter.Position = newPosition;
        }

        private bool VanishIfSpent(ShooterInstance shooter, int tick)
        {
            var group = state.Groups[shooter.GroupId];
            if (!IsSpent(group))
            {
                return false;
            }

            Vanish(group, tick);
            return true;
        }

        private bool IsSpent(ShooterGroup group)
        {
            for (var k = 0; k < group.MemberCount; k++)
            {
                if (state.Shooters[group.MemberIds[k]].Ammo > 0)
                {
                    return false;
                }
            }

            return true;
        }

        private void Vanish(ShooterGroup group, int tick)
        {
            for (var k = 0; k < group.MemberCount; k++)
            {
                var member = state.Shooters[group.MemberIds[k]];
                if (member.Location == ShooterLocation.Pending || member.Location == ShooterLocation.OnConveyor)
                {
                    state.TraysInUse--;
                }

                member.Location = ShooterLocation.Gone;
                member.IsAtLapEnd = false;
                state.AliveCount--;
                events.Add(new ShooterVanished(tick, member.Id));
            }
        }

        // Gives one shot opportunity per segment entered since the last one, in
        // lap order, including zero-length segments skipped over (MECHANICS 4).
        private void FireThrough(ShooterInstance shooter, int targetSegment, int tick)
        {
            for (var segment = shooter.LastSegment + 1; segment <= targetSegment; segment++)
            {
                Fire(shooter, state.Lap.Segments[segment], tick);
            }

            if (targetSegment > shooter.LastSegment)
            {
                shooter.LastSegment = targetSegment;
            }
        }

        private void Fire(ShooterInstance shooter, LapSegment segment, int tick)
        {
            if (!segment.IsFiring || shooter.Ammo == 0)
            {
                return;
            }

            var board = state.BoardView;
            var cell = board.FirstCube(segment.Edge.Value, segment.Index);
            if (!cell.HasValue || board[cell.Value.X, cell.Value.Y] != shooter.Color)
            {
                return;
            }

            board.Destroy(cell.Value);
            shooter.Ammo--;
            hitThisTick = true;
            events.Add(new CubeDestroyed(tick, shooter.Id, cell.Value, shooter.Color, shooter.Ammo));
        }

        private void UpdateSlotsFullWarning(int tick)
        {
            var isFull = state.FreeSlots == 0;
            if (isFull != state.SlotsFullWarningActive)
            {
                state.SlotsFullWarningActive = isFull;
                events.Add(new SlotsFullWarning(tick, isFull));
            }
        }

        private void CheckWin(int tick)
        {
            if (state.BoardView.TotalCubeCount == 0)
            {
                state.Phase = SimPhase.Won;
                events.Add(new Won(tick));
            }
        }

        private void CheckFinale(int tick)
        {
            if (state.Phase != SimPhase.Normal)
            {
                return;
            }

            bool isTriggered;
            if (state.Config.FinaleTrigger == FinaleTriggerRule.QueueEmpty)
            {
                isTriggered = state.Queue.Remaining == 0;
            }
            else
            {
                isTriggered = state.Queue.Remaining + state.AliveCount <= state.TrayCount;
            }

            if (isTriggered)
            {
                state.Phase = SimPhase.Finale;
                state.Speed = finaleSpeed;
                events.Add(new FinaleEntered(tick));
            }
        }

        // D15: after a lap's worth of movement without a hit, ask whether any
        // exposed Color can still reach the Conveyor.
        private void CheckStall(int tick)
        {
            if (state.Phase != SimPhase.Normal && state.Phase != SimPhase.Finale)
            {
                return;
            }

            state.TicksSinceLastHit = hitThisTick ? 0 : state.TicksSinceLastHit + 1;
            if ((long)state.TicksSinceLastHit * state.Speed < stallCheckUnits)
            {
                return;
            }

            state.TicksSinceLastHit = 0;
            state.StallChecks++;
            if (StallDetector.IsStalled(state))
            {
                state.Phase = SimPhase.Lost;
                state.LossReason = LossReason.Stall;
                events.Add(new Lost(tick, LossReason.Stall));
            }
        }
    }
}
