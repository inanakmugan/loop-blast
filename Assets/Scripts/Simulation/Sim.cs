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
        private readonly int keyFlightTicks;
        private readonly int hammerFlightTicks;
        private readonly List<KeyInstance> releasedThisTick = new List<KeyInstance>();
        private readonly List<bool> freeLockColumns = new List<bool>();

        // R6: scratch lists for launches and Queue changes, cleared before each use
        // like releasedThisTick, and the cached Sort comparison.
        private readonly List<QueueEntry> launchMembers = new List<QueueEntry>();
        private readonly List<QueueEntry> hammerScratch = new List<QueueEntry>(1);
        private readonly List<int> changedColumns = new List<int>();
        private readonly List<QueueEntry> revealedEntries = new List<QueueEntry>();
        private readonly List<QueueEntry> vanishedEntries = new List<QueueEntry>();
        private readonly List<QueueEntry> advancedEntries = new List<QueueEntry>();
        private readonly Comparison<ShooterInstance> byLapProgress = CompareByLapProgress;
        private bool hitThisTick;

        // Cubes destroyed so far this tick; SettleIce lowers every unbroken Ice by it (D42, D46).
        private int destroyedThisTick;

        // BoardView.ChangeCount at the last Surprise reveal pass; -1 so the first tick runs it.
        private int revealCheckedAt = -1;

        // D25: Cubes destroyed and whether anything was hit in a tick that ended
        // in a slot overflow, settled by the continue's tick.
        private int carriedDestroyed;
        private bool carriedHit;

        // D25: set by a continue after a "Locked" loss so the stall check runs at
        // the end of that tick whatever the time since the last hit.
        private bool isStallCheckForced;

        /// <summary>The level in progress. Read-only outside the simulation.</summary>
        public SimState State => state;

        /// <summary>Events produced at construction (reveals of hidden front-row Shooters), all at tick 0.</summary>
        public IReadOnlyList<SimEvent> InitialEvents { get; }

        /// <summary>Ticks from a Key's release or pairing until its Lock opens: KeyFlightSeconds rounded, at least 1 (D35).</summary>
        public int KeyFlightTicks => keyFlightTicks;

        /// <summary>Ticks from a Hammer leaving the Queue until it lands on the Plank: HammerFlightSeconds rounded, at least 1 (D56).</summary>
        public int HammerFlightTicks => hammerFlightTicks;

        /// <summary>
        /// Starts <paramref name="level"/>. Throws ArgumentException listing the
        /// validator codes when the level breaks an invariant, or naming the link
        /// when a linked group does not fit on one lap at the configured
        /// TrayGapUnits; the simulation never runs an invalid level.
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
            foreach (var link in level.Queue.Links)
            {
                var span = (long)config.TrayGapUnits * (link.Value.Count - 1);
                if (span >= lap.LapUnits)
                {
                    throw new ArgumentException(
                        $"Level '{level.Id}': link {link.Key} has {link.Value.Count} members, which at TrayGapUnits {config.TrayGapUnits} span {span} lap units; the lap has {lap.LapUnits}.",
                        nameof(config));
                }
            }
            var parkDelayTicks = (int)Math.Round(config.ParkDelaySeconds * config.TicksPerSecond, MidpointRounding.AwayFromZero);
            state = new SimState(
                new BoardView(level.Board, level.Elements),
                new QueueState(level.Queue),
                lap,
                config,
                level.TrayCount,
                level.SlotCount,
                parkDelayTicks);

            finaleSpeed = (int)Math.Round(LapGeometry.UnitsPerTick * config.FinaleSpeedMultiplier, MidpointRounding.AwayFromZero);
            stallCheckUnits = Math.Max(1L, (long)Math.Round(config.StallCheckLaps * lap.LapUnits, MidpointRounding.AwayFromZero));
            keyFlightTicks = Math.Max(1, (int)Math.Round(config.KeyFlightSeconds * config.TicksPerSecond, MidpointRounding.AwayFromZero));
            hammerFlightTicks = Math.Max(1, (int)Math.Round(config.HammerFlightSeconds * config.TicksPerSecond, MidpointRounding.AwayFromZero));
            readOnlyEvents = events.AsReadOnly();

            foreach (var element in level.Elements)
            {
                if (element.Type == ElementType.Key)
                {
                    state.AddKey(new KeyInstance(element.Id, element.Cells[0]));
                }
                else if (element.Type == ElementType.Plank)
                {
                    // At most one Plank (TooManyPlanks, D56).
                    state.PlankId = element.Id;
                }
            }

            var initial = new List<SimEvent>();
            for (var column = 0; column < state.Queue.ColumnCount; column++)
            {
                var front = state.Queue.Front(column);
                if (front != null && front.Shooter.Hidden)
                {
                    initial.Add(new ShooterRevealed(0, column, front.Row, front.Shooter.Color, front.Shooter.Ammo));
                }
            }

            InitialEvents = initial.AsReadOnly();
        }

        /// <summary>
        /// Processes tick <see cref="SimState.Tick"/> with <paramref name="inputs"/>
        /// (null means none) and returns its events in the order they happened.
        /// The returned list is reused: it is cleared by the next Step, so copy
        /// it to keep it. After Won or Lost every input is rejected, nothing
        /// moves and the tick still advances, except that a Continue while Lost
        /// is applied first and the tick then runs as usual (D25); Step never
        /// throws for player input.
        /// </summary>
        public IReadOnlyList<SimEvent> Step(IReadOnlyList<SimInput> inputs)
        {
            events.Clear();
            var tick = state.Tick;
            var firstInput = 0;
            hitThisTick = false;
            destroyedThisTick = 0;

            if (IsOver)
            {
                // D25: only a Continue leaves Lost. Inputs before it are rejected;
                // it is applied first, then the tick runs as usual and the inputs
                // after it are applied in the input step.
                var continueAt = state.Phase == SimPhase.Lost ? IndexOfContinue(inputs) : -1;
                var rejectCount = continueAt < 0 ? (inputs == null ? 0 : inputs.Count) : continueAt;
                for (var i = 0; i < rejectCount; i++)
                {
                    events.Add(new InputRejected(tick, inputs[i], InputRejectReason.PhaseNotAccepting));
                }

                if (continueAt < 0)
                {
                    state.Tick++;
                    return readOnlyEvents;
                }

                ApplyContinue(tick);
                firstInput = continueAt + 1;
            }

            // Locks open before inputs, so a launch on the arrival tick is accepted.
            OpenArrivedLocks(tick);
            ApplyInputs(inputs, firstInput, tick);

            // Nothing moves once the input step has ended the level. Since D40
            // Super Shooter no longer removes group members, so it cannot
            // complete a group at lap end here; the guard stays as a safety net.
            if (!IsOver)
            {
                // D59: after inputs, so a stage drained by Super Shooter this tick
                // does not catch up before the next one.
                RefillPending(tick);

                // After inputs, so a Hammer that a launch brought to the front
                // leaves this tick; one per column per tick (D56).
                DepartHammers(tick);
                PromotePending(tick);
                MoveShooters(tick);
            }

            // D25: a slot overflow ends the tick inside the movement step, so
            // the Cubes destroyed before it have not lowered the Ice yet. They are
            // kept for a continue, whose tick settles them.
            if (state.Phase == SimPhase.Lost)
            {
                carriedDestroyed = destroyedThisTick;
                carriedHit = hitThisTick;
            }

            if (state.Phase != SimPhase.Lost)
            {
                // After every removal of the tick (input step and firing); broken Ice
                // and a broken Plank open their Cells before Key release and Surprise
                // reveal (D46, D56).
                SettleIce(tick);
                LandHammers(tick);
                ReleaseKeys(tick);
                RevealSurprises(tick);
                ServeKeys(tick);
                UpdateSlotsFullWarning(tick);
                CheckWin(tick);
                CheckFinale(tick);
                CheckStall(tick);
            }

            state.Tick++;
            return readOnlyEvents;
        }

        private bool IsOver => state.Phase == SimPhase.Won || state.Phase == SimPhase.Lost;

        private static int IndexOfContinue(IReadOnlyList<SimInput> inputs)
        {
            if (inputs == null)
            {
                return -1;
            }

            for (var i = 0; i < inputs.Count; i++)
            {
                if (inputs[i].Kind == InputKind.Continue)
                {
                    return i;
                }
            }

            return -1;
        }

        private void ApplyInputs(IReadOnlyList<SimInput> inputs, int firstInput, int tick)
        {
            if (inputs == null)
            {
                return;
            }

            for (var i = firstInput; i < inputs.Count; i++)
            {
                var input = inputs[i];
                InputRejectReason? reason;
                if (IsOver)
                {
                    reason = InputRejectReason.PhaseNotAccepting;
                }
                else
                {
                    switch (input.Kind)
                    {
                        case InputKind.LaunchFromQueue:
                            reason = TryLaunchFromQueue(input.Arg, tick);
                            break;
                        case InputKind.LaunchFromSlot:
                            reason = TryLaunchFromSlot(input.Arg, tick);
                            break;
                        case InputKind.UseAddTray:
                            reason = TryUseAddTray(tick);
                            break;
                        case InputKind.UseHand:
                            reason = TryUseHand(input.Arg, input.Arg2, tick);
                            break;
                        case InputKind.UseShuffle:
                            reason = TryUseShuffle(tick);
                            break;
                        case InputKind.LaunchFromTemporarySlot:
                            reason = TryLaunchFromTemporarySlot(input.Arg, tick);
                            break;
                        case InputKind.UseSuperShooter:
                            reason = TryUseSuperShooter(input.Arg, tick);
                            break;
                        case InputKind.Continue:
                            // A continue is applied before the input step, and only while Lost.
                            reason = InputRejectReason.NotLost;
                            break;
                        default:
                            // SimInput's factories make only the kinds above.
                            throw new ArgumentOutOfRangeException(nameof(inputs), input.Kind, "Unknown input kind.");
                    }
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
            if (column < 0 || column >= queue.ColumnCount || queue.Front(column) == null)
            {
                return InputRejectReason.NoFrontShooter;
            }

            if (queue.Front(column).IsLocked)
            {
                return InputRejectReason.EntryLocked;
            }

            if (queue.Front(column).IsHammer)
            {
                return InputRejectReason.FrontIsHammer;
            }

            if (!queue.IsFrontGroupLaunchable(column))
            {
                return InputRejectReason.GroupNotLaunchable;
            }

            queue.FillGroup(queue.Front(column), launchMembers);
            if (launchMembers.Count > state.FreeTrays)
            {
                return InputRejectReason.NotEnoughTrays;
            }

            LaunchEntries(launchMembers, tick);
            return null;
        }

        private static int CountWithAmmo(IReadOnlyList<QueueEntry> members)
        {
            var count = 0;
            for (var k = 0; k < members.Count; k++)
            {
                if (members[k].Ammo > 0)
                {
                    count++;
                }
            }

            return count;
        }

        // Launches members (a whole link group, sorted by column then row) from
        // wherever they are in the Queue: one Shooter and one Tray per member,
        // the first boarding first. A member at 0 Ammo (D40) rides with its
        // group like a member that has spent its Ammo; the caller has checked at
        // least one has Ammo. A member still hidden (the back of a vertical pair)
        // reveals first (L1). The columns close up once and every column whose
        // new front is a hidden entry reveals it (D20, MECHANICS 5.1).
        private void LaunchEntries(IReadOnlyList<QueueEntry> members, int tick)
        {
            for (var k = 0; k < members.Count; k++)
            {
                var member = members[k];
                if (!member.IsHammer && !member.IsRevealed)
                {
                    state.Queue.Reveal(member);
                    events.Add(new ShooterRevealed(tick, member.Column, member.Row, member.Shooter.Color, member.Ammo));
                }
            }

            var groupId = state.Groups.Count;

            // A new array for every group: ShooterGroup keeps it (R6), so it is never a scratch array.
            var memberIds = new int[members.Count];
            for (var k = 0; k < members.Count; k++)
            {
                var entry = members[k];
                var shooter = new ShooterInstance(state.Shooters.Count, entry.Shooter.Color, entry.Ammo, groupId)
                {
                    Location = ShooterLocation.Pending,
                    AheadId = k == 0 ? -1 : memberIds[k - 1]
                };
                memberIds[k] = shooter.Id;
                state.AddShooter(shooter);
                events.Add(new ShooterLaunched(tick, shooter.Id, groupId, shooter.Color, shooter.Ammo, null));
            }

            state.AddGroup(new ShooterGroup(groupId, memberIds, members[0].LinkId));
            state.TraysInUse += memberIds.Length;
            state.AliveCount += memberIds.Length;

            ClearQueueScratch();
            state.Queue.Remove(members, changedColumns, revealedEntries, vanishedEntries, advancedEntries);
            ReportQueueChange(changedColumns, revealedEntries, vanishedEntries, advancedEntries, tick);
        }

        // D40: front entries at 0 Ammo vanish (after a sweep or an opened Lock).
        private void SettleQueue(int tick)
        {
            ClearQueueScratch();
            state.Queue.Settle(changedColumns, revealedEntries, vanishedEntries, advancedEntries);
            ReportQueueChange(changedColumns, revealedEntries, vanishedEntries, advancedEntries, tick);
        }

        // The Queue-change scratch lists are shared by every Queue change; none nests in another.
        private void ClearQueueScratch()
        {
            changedColumns.Clear();
            revealedEntries.Clear();
            vanishedEntries.Clear();
            advancedEntries.Clear();
        }

        // Reports a Queue change: each entry that vanished at 0 Ammo
        // (ShooterRemoved, before the column re-lays out so the view can flash
        // it), each Tube that showed its next Shooter (D41), each changed
        // column, and each hidden entry now at the front.
        private void ReportQueueChange(List<int> changedColumns, List<QueueEntry> revealed, List<QueueEntry> vanished, List<QueueEntry> advanced, int tick)
        {
            for (var i = 0; i < vanished.Count; i++)
            {
                events.Add(new ShooterRemoved(tick, -1, vanished[i].Id));
            }

            for (var i = 0; i < advanced.Count; i++)
            {
                var entry = advanced[i];
                events.Add(new TubeAdvanced(tick, entry.Id, entry.Shooter.Color, entry.Ammo, entry.InsideCount, entry.VanishedColor));
            }

            for (var i = 0; i < changedColumns.Count; i++)
            {
                var column = changedColumns[i];
                events.Add(new QueueChanged(tick, column, state.Queue.FirstMovedRow(column)));
            }

            AddRevealed(revealed, tick);
        }

        private void AddRevealed(List<QueueEntry> revealed, int tick)
        {
            for (var i = 0; i < revealed.Count; i++)
            {
                var entry = revealed[i];
                events.Add(new ShooterRevealed(tick, entry.Column, entry.Row, entry.Shooter.Color, entry.Ammo));
            }
        }

        // MECHANICS 9: Tray total +1 for this level; the Slots, and so the Finale
        // trigger, do not change (D19).
        private InputRejectReason? TryUseAddTray(int tick)
        {
            if (state.TrayCount >= BoosterRules.MaxTrayCount)
            {
                return InputRejectReason.TrayCapReached;
            }

            state.TrayCount++;
            events.Add(new TraysAdded(tick, state.TrayCount));
            return null;
        }

        // D29: any entry at any depth launches as if it were at the front; a
        // linked entry takes its whole group whatever the shape. Hidden members
        // reveal first. A Locked entry, also one a Key flies to, is refused and
        // nothing is spent (D36); so is an entry whose group has no Ammo left
        // (D40). Members of the group at 0 launch with it, also when the
        // picked member is one of them.
        private InputRejectReason? TryUseHand(int column, int row, int tick)
        {
            var queue = state.Queue;
            var entry = queue.EntryAt(column, row);
            if (entry == null)
            {
                return InputRejectReason.NoQueueEntry;
            }

            // D56: a Hammer anywhere, front row included, leaves at once and needs no Tray.
            if (entry.IsHammer)
            {
                events.Add(new HandUsed(tick, column, row));
                LaunchHammer(entry, tick);
                return null;
            }

            var members = launchMembers;
            queue.FillGroup(entry, members);
            for (var k = 0; k < members.Count; k++)
            {
                if (members[k].IsLocked)
                {
                    return InputRejectReason.EntryLocked;
                }
            }

            if (CountWithAmmo(members) == 0)
            {
                return InputRejectReason.EntryHasNoAmmo;
            }

            if (members.Count > state.FreeTrays)
            {
                return InputRejectReason.NotEnoughTrays;
            }

            events.Add(new HandUsed(tick, column, row));
            for (var k = 0; k < members.Count; k++)
            {
                var member = members[k];
                if (!member.IsRevealed)
                {
                    queue.Reveal(member);
                    events.Add(new ShooterRevealed(tick, member.Column, member.Row, member.Shooter.Color, member.Ammo));
                }
            }

            LaunchEntries(members, tick);
            return null;
        }

        // D17, MECHANICS 9: every unlinked entry, hidden ones included, is
        // permuted across the whole Queue. The seed depends only on the tick and
        // the Shuffles used so far, so a replay shuffles identically.
        private InputRejectReason? TryUseShuffle(int tick)
        {
            var queue = state.Queue;
            if (queue.MovableCount < BoosterRules.MinShuffleMovable)
            {
                return InputRejectReason.NotEnoughMovable;
            }

            var rng = new Random(BoosterRules.ShuffleSeed(tick, state.ShufflesUsed));
            var moves = new List<ShuffleMove>();
            ClearQueueScratch();
            queue.Shuffle(rng, moves, changedColumns, revealedEntries, vanishedEntries, advancedEntries);
            state.ShufflesUsed++;
            events.Add(new Shuffled(tick, moves.AsReadOnly()));
            ReportQueueChange(changedColumns, revealedEntries, vanishedEntries, advancedEntries, tick);
            return null;
        }

        // D40: every Cube of the Color is removed, and every stage of the Color
        // in every live Pipe, current or later, is drained (D43, D47, owner
        // decision in Module 20, so the booster never leaves a stage with no
        // Cube to refill); swept Cubes are not refilled. A Pipe whose current
        // stage was drained moves on to its next stage of another Colour, or is
        // removed when none is left. Hard Pixels and Doors of the Color stay. The
        // Cubes removed plus the capacity drained are then taken from the Color's Shooters'
        // Ammo (DeductAmmo), so the remaining Ammo still equals the remaining
        // Hit Demand (I1). Cubes under unbroken Ice are neither revealed nor
        // swept and keep their Ammo (D42); the swept Cubes count for the Ice in
        // SettleIce. Rejected when no Cube of the Color is left outside Ice
        // (Module 19); a live Pipe of the Color then stays.
        private InputRejectReason? TryUseSuperShooter(int colorValue, int tick)
        {
            var board = state.BoardView;
            if (colorValue < 0 || !HasUncoveredCube(board, new ColorId(colorValue)))
            {
                return InputRejectReason.ColorNotOnBoard;
            }

            var color = new ColorId(colorValue);
            events.Add(new SuperShooterUsed(tick, color));

            // D39: hidden Cubes of the Color show it before the sweep removes them.
            for (var x = 0; x < board.Width; x++)
            {
                for (var y = 0; y < board.Height; y++)
                {
                    if (board[x, y] == color && board.IsHidden(x, y) && !board.IsCovered(x, y))
                    {
                        var cell = new Coord(x, y);
                        board.Reveal(cell);
                        events.Add(new SurpriseRevealed(tick, cell, color));
                    }
                }
            }

            // Left to right, then bottom to top: the order the view sweeps in.
            var removed = 0;
            for (var x = 0; x < board.Width; x++)
            {
                for (var y = 0; y < board.Height; y++)
                {
                    if (board[x, y] == color && !board.IsCovered(x, y))
                    {
                        var cell = new Coord(x, y);
                        board.Destroy(cell);
                        removed++;
                        destroyedThisTick++;
                        events.Add(new CubeDestroyed(tick, -1, cell, color, 0));
                    }
                }
            }

            // In id order, each Pipe once. A removed Pipe's Cells are empty for Key
            // release and Surprise reveal later in the tick.
            var elements = board.Elements;
            for (var i = 0; i < elements.Count; i++)
            {
                if (elements[i].Type != ElementType.Pipe || board.IsElementRemoved(i))
                {
                    continue;
                }

                var drained = board.DrainPipeColor(i, color);
                if (drained == 0)
                {
                    continue;
                }

                removed += drained;
                if (board.PipeStageLeft(i) == 0 && !board.AdvancePipeStage(i, tick))
                {
                    board.RemoveElement(i);
                    events.Add(new ElementRemoved(tick, i));
                }
                else
                {
                    events.Add(new PipeStageChanged(tick, i, board.PipeCurrentColor(i), board.ElementHitsLeft(i)));
                }
            }

            hitThisTick = true;
            DeductAmmo(color, removed, tick);
            return null;
        }

        private static bool HasUncoveredCube(BoardView board, ColorId color)
        {
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    if (board[x, y] == color && !board.IsCovered(x, y))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // D42, D46: every Cube destroyed this tick lowers every unbroken Ice by 1,
        // once per tick (IceCountChanged with the final count), in element id
        // order. Ice at 0 breaks at once (IceBroken) and opens its Cells, so the
        // Key release and Surprise reveal that follow see them open, and its
        // Cubes count for the other Ice from the next destruction on.
        private void SettleIce(int tick)
        {
            if (destroyedThisTick == 0)
            {
                return;
            }

            var board = state.BoardView;
            var elements = board.Elements;
            for (var i = 0; i < elements.Count; i++)
            {
                if (elements[i].Type != ElementType.Ice || board.IsElementRemoved(i))
                {
                    continue;
                }

                var countLeft = board.LowerCount(i, destroyedThisTick);
                events.Add(new IceCountChanged(tick, i, countLeft));
                if (countLeft == 0)
                {
                    board.RemoveElement(i);
                    events.Add(new IceBroken(tick, i));
                }
            }
        }

        // D56: every column whose front is a Hammer sends it off, in column order.
        // Each column is looked at once, so a Hammer that comes to the front
        // behind it (or after a 0-Ammo entry vanished) leaves on the next tick.
        private void DepartHammers(int tick)
        {
            var queue = state.Queue;
            for (var column = 0; column < queue.ColumnCount; column++)
            {
                var front = queue.Front(column);
                if (front != null && front.IsHammer)
                {
                    LaunchHammer(front, tick);
                }
            }
        }

        // D56: the Hammer leaves the Queue (HammerLaunched, before the column
        // closes up) and lands HammerFlightTicks later; no Tray is taken.
        private void LaunchHammer(QueueEntry hammer, int tick)
        {
            var arrival = tick + hammerFlightTicks;
            state.HammerFlightList.Add(new HammerFlight(hammer.Id, arrival));
            events.Add(new HammerLaunched(tick, hammer.Id, hammer.Column, arrival));

            hammerScratch.Clear();
            hammerScratch.Add(hammer);
            ClearQueueScratch();
            state.Queue.Remove(hammerScratch, changedColumns, revealedEntries, vanishedEntries, advancedEntries);
            ReportQueueChange(changedColumns, revealedEntries, vanishedEntries, advancedEntries, tick);
        }

        // D56: Hammers due this tick land in departure order, each lowering the
        // Plank's count by 1 (PlankCountChanged). At 0 the Plank breaks
        // (PlankBroken) and opens its Cells, so the Key release and Surprise
        // reveal that follow see them open; its Cubes can first be hit next tick.
        private void LandHammers(int tick)
        {
            var flights = state.HammerFlightList;
            var board = state.BoardView;
            var plankId = state.PlankId;
            var index = 0;
            while (index < flights.Count)
            {
                if (flights[index].ArrivalTick > tick)
                {
                    index++;
                    continue;
                }

                flights.RemoveAt(index);
                if (plankId < 0 || board.IsElementRemoved(plankId))
                {
                    throw new InvalidOperationException("A Hammer landed with no unbroken Plank left: HammerCountMismatch was violated upstream.");
                }

                var countLeft = board.LowerCount(plankId, 1);
                events.Add(new PlankCountChanged(tick, plankId, countLeft));
                if (countLeft == 0)
                {
                    board.RemoveElement(plankId);
                    events.Add(new PlankBroken(tick, plankId));
                }
            }
        }

        // D40: takes owed Ammo from the Color's Shooters, each losing as much as
        // is still owed, in this order: on the Conveyor from the one nearest its
        // lap end (highest Position, a member waiting past lap end first; ties by
        // lower id), then Pending ones by id; then Slots left to right; then the
        // Queue row by row from the front, left to right within a row (hidden and
        // Locked entries included; a Tube's shown Shooter, then those inside it
        // in order, D45). One ShooterAmmoChanged per changed Shooter.
        // Launched unlinked Shooters left at 0 are removed and spent groups
        // vanish (RemoveZeroed); Queue entries at 0 keep their cells until the
        // Queue settle rules let them vanish.
        private void DeductAmmo(ColorId color, int owed, int tick)
        {
            var shooters = state.Shooters;
            var launched = new List<ShooterInstance>();
            for (var i = 0; i < shooters.Count; i++)
            {
                if (shooters[i].Location == ShooterLocation.OnConveyor && shooters[i].Color == color && shooters[i].Ammo > 0)
                {
                    launched.Add(shooters[i]);
                }
            }

            launched.Sort(byLapProgress);
            for (var i = 0; i < shooters.Count; i++)
            {
                if (shooters[i].Location == ShooterLocation.Pending && shooters[i].Color == color && shooters[i].Ammo > 0)
                {
                    launched.Add(shooters[i]);
                }
            }

            for (var slot = 0; slot < state.SlotCount; slot++)
            {
                var parked = state.ParkedAt(slot);
                if (parked != null && parked.Color == color && parked.Ammo > 0)
                {
                    launched.Add(parked);
                }
            }

            // D25: then the temporary Slot row, left to right.
            for (var index = 0; index < state.TemporaryRowLength; index++)
            {
                var waiting = state.InTemporaryRowAt(index);
                if (waiting != null && waiting.Color == color && waiting.Ammo > 0)
                {
                    launched.Add(waiting);
                }
            }

            var zeroed = new List<ShooterInstance>();
            for (var i = 0; i < launched.Count && owed > 0; i++)
            {
                var shooter = launched[i];
                var taken = Math.Min(shooter.Ammo, owed);
                shooter.Ammo -= taken;
                owed -= taken;
                events.Add(new ShooterAmmoChanged(tick, shooter.Id, -1, shooter.Ammo));
                if (shooter.Ammo == 0)
                {
                    zeroed.Add(shooter);
                }
            }

            var queue = state.Queue;
            for (var row = 0; owed > 0; row++)
            {
                var hasRow = false;
                for (var column = 0; column < queue.ColumnCount && owed > 0; column++)
                {
                    var entry = queue.EntryAt(column, row);
                    if (entry == null)
                    {
                        continue;
                    }

                    hasRow = true;
                    if (!entry.IsHammer && entry.Shooter.Color == color && entry.Ammo > 0)
                    {
                        var taken = Math.Min(entry.Ammo, owed);
                        queue.SetAmmo(entry, entry.Ammo - taken);
                        owed -= taken;
                        events.Add(new ShooterAmmoChanged(tick, -1, entry.Id, entry.Ammo));
                    }

                    // D45: then the Shooters inside a Tube, in the order they come out.
                    for (var k = 0; k < entry.InsideCount && owed > 0; k++)
                    {
                        var inside = entry.InsideAmmo(k);
                        if (entry.InsideShooter(k).Color != color || inside == 0)
                        {
                            continue;
                        }

                        var taken = Math.Min(inside, owed);
                        queue.SetInsideAmmo(entry, k, inside - taken);
                        owed -= taken;
                        events.Add(new ShooterAmmoChanged(tick, -1, entry.Id, inside - taken, k + 1));
                    }
                }

                if (!hasRow)
                {
                    break;
                }
            }

            if (owed > 0)
            {
                throw new InvalidOperationException($"Super Shooter removed Cubes of {color} that its Shooters' Ammo does not cover ({owed} left): I1 was violated upstream.");
            }

            RemoveZeroed(zeroed, tick);
            if (!IsOver)
            {
                SettleQueue(tick);
            }
        }

        private static int CompareByLapProgress(ShooterInstance a, ShooterInstance b) =>
            a.Position != b.Position ? b.Position.CompareTo(a.Position) : a.Id.CompareTo(b.Id);

        // D35: a Key's Lock opens on its arrival tick; Keys arriving on the same
        // tick open in element id order.
        private void OpenArrivedLocks(int tick)
        {
            var keys = state.Keys;
            var isOpened = false;
            for (var i = 0; i < keys.Count; i++)
            {
                var key = keys[i];
                if (key.Phase != KeyPhase.Flying || key.ArrivalTick > tick)
                {
                    continue;
                }

                var entry = FindEntry(key.TargetEntryId);
                if (entry == null)
                {
                    throw new InvalidOperationException($"Key {key.ElementId} flies to queue entry {key.TargetEntryId}, which is no longer in the Queue.");
                }

                state.Queue.Unlock(entry);
                key.Phase = KeyPhase.Used;
                isOpened = true;
                events.Add(new LockOpened(tick, key.ElementId, entry.Id, entry.Shooter.Color, entry.Ammo));
            }

            // D40: an opened entry at 0 Ammo vanishes at the front.
            if (isOpened)
            {
                SettleQueue(tick);
            }
        }

        private QueueEntry FindEntry(int entryId)
        {
            var entries = state.Queue.Entries;
            for (var i = 0; i < entries.Count; i++)
            {
                if (entries[i].Id == entryId)
                {
                    return entries[i];
                }
            }

            return null;
        }

        // D30, D35: every Key whose row or column is clear to some edge leaves
        // the Board. Repeated until nothing more is released, so a Key behind
        // another Key goes in the same tick. Keys released together are ordered
        // left to right, then top first, then by element id, and join the
        // waiting list behind the Keys released earlier.
        private void ReleaseKeys(int tick)
        {
            var keys = state.Keys;
            var board = state.BoardView;
            releasedThisTick.Clear();
            bool isReleased;
            do
            {
                isReleased = false;
                for (var i = 0; i < keys.Count; i++)
                {
                    var key = keys[i];
                    if (key.Phase == KeyPhase.OnBoard && HasClearLine(board, key.Cell))
                    {
                        board.RemoveElement(key.ElementId);
                        key.Phase = KeyPhase.Waiting;
                        releasedThisTick.Add(key);
                        isReleased = true;
                    }
                }
            }
            while (isReleased);

            if (releasedThisTick.Count == 0)
            {
                return;
            }

            releasedThisTick.Sort(KeyReleaseOrder.Instance);
            for (var i = 0; i < releasedThisTick.Count; i++)
            {
                var key = releasedThisTick[i];
                key.IsWaitingAnnounced = false;
                state.WaitingKeyList.Add(key);
                events.Add(new KeyReleased(tick, key.ElementId, key.Cell));
            }
        }

        // D39: in the Key release pass, every hidden Surprise Cube with a line to
        // an edge that holds nothing is revealed for good, row by row from the
        // top, left to right. Skipped while the Board has not changed since the
        // last pass; the first tick always runs, so a Cube free at the start is
        // revealed on tick 0.
        private void RevealSurprises(int tick)
        {
            var board = state.BoardView;
            if (board.HiddenCount == 0 || board.ChangeCount == revealCheckedAt)
            {
                return;
            }

            revealCheckedAt = board.ChangeCount;
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    // A Cube under unbroken Ice stays hidden whatever its lines show (D46).
                    if (!board.IsHidden(x, y) || board.IsCovered(x, y))
                    {
                        continue;
                    }

                    var color = board[x, y];
                    var cell = new Coord(x, y);
                    if (color.HasValue && HasClearLine(board, cell))
                    {
                        board.Reveal(cell);
                        events.Add(new SurpriseRevealed(tick, cell, color.Value));
                    }
                }
            }
        }

        // True when one of the four straight lines from cell to a Board edge
        // holds no Cube and no element (D35).
        private static bool HasClearLine(BoardView board, Coord cell) => board.HasClearLine(cell);

        // D30, D35, D36: waiting Keys, in release order, each take the free
        // front-row Lock nearest by fraction; a Lock is free when no Key flies
        // to it. With no free Lock the Key keeps waiting (KeyWaiting once), or
        // is discarded when no Locked entry without a Key on its way is left.
        private void ServeKeys(int tick)
        {
            var waiting = state.WaitingKeyList;
            if (waiting.Count == 0)
            {
                return;
            }

            var queue = state.Queue;
            var index = 0;
            while (index < waiting.Count)
            {
                var key = waiting[index];
                freeLockColumns.Clear();
                var hasFree = false;
                for (var column = 0; column < queue.ColumnCount; column++)
                {
                    var front = queue.Front(column);
                    var isFree = front != null && front.IsLocked && !IsTargeted(front.Id);
                    freeLockColumns.Add(isFree);
                    hasFree |= isFree;
                }

                if (hasFree)
                {
                    var targetColumn = KeyPairing.NearestColumn(key.Cell.X, state.BoardView.Width, freeLockColumns);
                    var target = queue.Front(targetColumn);
                    key.Phase = KeyPhase.Flying;
                    key.TargetEntryId = target.Id;
                    key.ArrivalTick = tick + keyFlightTicks;
                    waiting.RemoveAt(index);
                    events.Add(new KeyFlying(tick, key.ElementId, target.Id, targetColumn, key.ArrivalTick));
                    continue;
                }

                if (UntargetedLockCount() == 0)
                {
                    key.Phase = KeyPhase.Discarded;
                    waiting.RemoveAt(index);
                    events.Add(new KeyDiscarded(tick, key.ElementId));
                    continue;
                }

                if (!key.IsWaitingAnnounced)
                {
                    key.IsWaitingAnnounced = true;
                    events.Add(new KeyWaiting(tick, key.ElementId));
                }

                index++;
            }
        }

        private bool IsTargeted(int entryId)
        {
            var keys = state.Keys;
            for (var i = 0; i < keys.Count; i++)
            {
                if (keys[i].Phase == KeyPhase.Flying && keys[i].TargetEntryId == entryId)
                {
                    return true;
                }
            }

            return false;
        }

        private int UntargetedLockCount()
        {
            var count = 0;
            var entries = state.Queue.Entries;
            for (var i = 0; i < entries.Count; i++)
            {
                if (entries[i].IsLocked && !IsTargeted(entries[i].Id))
                {
                    count++;
                }
            }

            return count;
        }

        // D40: launched Shooters that Super Shooter left at 0, in deduction
        // order. An unlinked one leaves at once and returns its Tray or Slot
        // (ShooterRemoved). A linked one stays with its group and keeps its Tray
        // or Slot, as a member that spent its Ammo by hitting does; a group whose
        // members are all at 0 is spent and vanishes (ShooterVanished), in group
        // order after the unlinked removals.
        private void RemoveZeroed(List<ShooterInstance> zeroed, int tick)
        {
            var spentGroups = new List<int>();
            var isSlotFreed = false;
            for (var i = 0; i < zeroed.Count; i++)
            {
                var shooter = zeroed[i];
                var group = state.Groups[shooter.GroupId];
                if (group.MemberCount > 1)
                {
                    if (!spentGroups.Contains(group.GroupId) && IsSpent(group))
                    {
                        spentGroups.Add(group.GroupId);
                    }

                    continue;
                }

                if (shooter.Location == ShooterLocation.Parked)
                {
                    state.SetSlot(shooter.SlotIndex, -1);
                    state.ParkedCount--;
                    shooter.SlotIndex = -1;
                    isSlotFreed = true;
                }
                else if (shooter.Location == ShooterLocation.InTemporaryRow)
                {
                    state.ClearTemporary(shooter.TemporaryIndex);
                    shooter.TemporaryIndex = -1;
                }
                else
                {
                    state.TraysInUse--;
                }

                shooter.Location = ShooterLocation.Gone;
                shooter.IsAtLapEnd = false;
                state.AliveCount--;
                events.Add(new ShooterRemoved(tick, shooter.Id, -1));
            }

            spentGroups.Sort();
            for (var i = 0; i < spentGroups.Count; i++)
            {
                var group = state.Groups[spentGroups[i]];

                // Any member: a group may be split between the normal Slots and the temporary row (D25).
                for (var k = 0; k < group.MemberCount; k++)
                {
                    isSlotFreed |= state.Shooters[group.MemberIds[k]].Location == ShooterLocation.Parked;
                }

                Vanish(group, tick);
            }

            if (isSlotFreed)
            {
                CompactSlots(tick);
            }

            CloseTemporaryRowIfEmpty(tick);
        }

        private InputRejectReason? TryLaunchFromSlot(int slot, int tick)
        {
            if (slot < 0 || slot >= state.SlotCount || state.SlotOccupant(slot) < 0)
            {
                return InputRejectReason.SlotEmpty;
            }

            return TryRelaunch(state.Shooters[state.SlotOccupant(slot)], tick);
        }

        // D25: a Shooter in the temporary Slot row relaunches like a parked one;
        // its whole group goes, also members in the normal Slots.
        private InputRejectReason? TryLaunchFromTemporarySlot(int index, int tick)
        {
            if (index < 0 || index >= state.TemporaryRowLength || state.TemporaryOccupant(index) < 0)
            {
                return InputRejectReason.TemporarySlotEmpty;
            }

            return TryRelaunch(state.Shooters[state.TemporaryOccupant(index)], tick);
        }

        // Relaunches the tapped Shooter's whole group from wherever its members
        // wait: normal Slots and the temporary Slot row (a group may be split
        // between them, D25). Normal Slots compact afterwards; the temporary row
        // keeps its cells and closes once empty.
        private InputRejectReason? TryRelaunch(ShooterInstance tapped, int tick)
        {
            if (tick - tapped.ParkedAtTick < state.ParkDelayTicks)
            {
                return InputRejectReason.SlotNotReady;
            }

            var group = state.Groups[tapped.GroupId];
            if (group.MemberCount > state.FreeTrays)
            {
                return InputRejectReason.NotEnoughTrays;
            }

            var fromSlots = 0;
            for (var k = 0; k < group.MemberCount; k++)
            {
                var member = state.Shooters[group.MemberIds[k]];
                int? fromSlot = null;
                int? fromTemporary = null;
                if (member.Location == ShooterLocation.InTemporaryRow)
                {
                    fromTemporary = member.TemporaryIndex;
                    state.ClearTemporary(member.TemporaryIndex);
                    member.TemporaryIndex = -1;
                }
                else
                {
                    fromSlot = member.SlotIndex;
                    state.SetSlot(member.SlotIndex, -1);
                    member.SlotIndex = -1;
                    fromSlots++;
                }

                member.Location = ShooterLocation.Pending;
                member.AheadId = k == 0 ? -1 : group.MemberIds[k - 1];
                events.Add(new ShooterLaunched(tick, member.Id, group.GroupId, member.Color, member.Ammo, fromSlot, fromTemporary));
            }

            state.ParkedCount -= fromSlots;
            state.TraysInUse += group.MemberCount;
            CompactSlots(tick);
            CloseTemporaryRowIfEmpty(tick);
            return null;
        }

        private void CloseTemporaryRowIfEmpty(int tick)
        {
            if (state.TemporaryRowLength > 0 && !state.IsTemporaryRowOpen)
            {
                state.CloseTemporaryRow();
                events.Add(new TemporaryRowClosed(tick));
            }
        }

        // D25: the continue. Leaves Lost for the phase the level was lost in,
        // then, after a slot overflow, moves the rightmost parked Shooters into
        // the temporary Slot row until the losing group fits with one normal Slot
        // to spare (at most every Slot) and parks that group; after a stall
        // ("Locked"), opens every front-row Lock no Key is flying to and has the
        // stall check run again at the end of the tick.
        private void ApplyContinue(int tick)
        {
            var reason = state.LossReason.Value;
            state.ContinuesUsed++;
            state.Phase = state.PhaseBeforeLoss;
            state.LossReason = null;
            state.TicksSinceLastHit = 0;
            destroyedThisTick = carriedDestroyed;
            hitThisTick = carriedHit;
            carriedDestroyed = 0;
            carriedHit = false;
            isStallCheckForced = reason == LossReason.Stall;
            events.Add(new ContinueApplied(tick, reason, state.ContinuesUsed));

            if (reason == LossReason.SlotOverflow)
            {
                ContinueAfterOverflow(tick);
            }
            else
            {
                ContinueAfterStall(tick);
            }
        }

        private void ContinueAfterOverflow(int tick)
        {
            var group = state.Groups[state.LosingGroupId];
            state.LosingGroupId = -1;
            var wanted = Math.Min(state.SlotCount, group.MemberCount + 1);
            var toMove = Math.Max(0, wanted - state.FreeSlots);
            var firstMoved = state.ParkedCount - toMove;
            for (var slot = firstMoved; slot < state.ParkedCount; slot++)
            {
                var shooter = state.Shooters[state.SlotOccupant(slot)];
                state.SetSlot(slot, -1);
                shooter.SlotIndex = -1;
                MoveToTemporaryRow(shooter, slot, tick);
            }

            state.ParkedCount -= toMove;

            // A group larger than the Slot count parks what fits and puts the rest
            // straight into the temporary row, so a continue always resolves its loss.
            var fitting = Math.Min(group.MemberCount, state.FreeSlots);
            ParkGroup(group, fitting, tick);
            for (var k = fitting; k < group.MemberCount; k++)
            {
                var member = state.Shooters[group.MemberIds[k]];
                state.TraysInUse--;
                member.IsAtLapEnd = false;
                member.ParkedAtTick = tick;
                MoveToTemporaryRow(member, -1, tick);
            }
        }

        // The row is closed exactly when it has no occupant, so it opens on the first move into it.
        private void MoveToTemporaryRow(ShooterInstance shooter, int fromSlot, int tick)
        {
            if (!state.IsTemporaryRowOpen)
            {
                events.Add(new TemporaryRowOpened(tick));
            }

            var index = state.AppendTemporary(shooter.Id);
            shooter.Location = ShooterLocation.InTemporaryRow;
            shooter.TemporaryIndex = index;
            events.Add(new ShooterMovedToTemporaryRow(tick, shooter.Id, fromSlot, index));
        }

        private void ContinueAfterStall(int tick)
        {
            var queue = state.Queue;
            var isOpened = false;
            for (var column = 0; column < queue.ColumnCount; column++)
            {
                var front = queue.Front(column);
                if (front == null || !front.IsLocked || IsTargeted(front.Id))
                {
                    continue;
                }

                queue.Unlock(front);
                isOpened = true;
                events.Add(new LockOpened(tick, -1, front.Id, front.Shooter.Color, front.Ammo));
            }

            // D40: an opened entry at 0 Ammo vanishes at the front.
            if (isOpened)
            {
                SettleQueue(tick);
            }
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

        // A leader enters at 0 on its launch tick. Every other member enters as
        // soon as the member ahead is TrayGapUnits along, exactly that far behind
        // it; all Shooters then move by the same speed, so the group rides as one
        // rigid unit at any speed (D20). Runs before movement.
        private void PromotePending(int tick)
        {
            var shooters = state.Shooters;
            var gap = state.Config.TrayGapUnits;
            for (var i = 0; i < shooters.Count; i++)
            {
                var shooter = shooters[i];
                if (shooter.Location != ShooterLocation.Pending)
                {
                    continue;
                }

                var position = 0;
                if (shooter.AheadId >= 0)
                {
                    var ahead = shooters[shooter.AheadId];
                    if (ahead.Location != ShooterLocation.OnConveyor || ahead.Position < gap)
                    {
                        continue;
                    }

                    position = ahead.Position - gap;
                }

                shooter.Location = ShooterLocation.OnConveyor;
                shooter.Position = position;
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
                else
                {
                    MoveInNormal(shooter, tick);
                    if (state.Phase == SimPhase.Lost)
                    {
                        return;
                    }
                }
            }
        }

        // Normal: a Shooter reaching lap end is marked arrived, stops firing and
        // keeps advancing past LapUnits at the shared speed, so the gap to the
        // members behind never changes. The group parks or loses on the tick its
        // last member arrives (MECHANICS 5.2, 7). A group whose last Ammo is spent
        // has already vanished in Fire, before it can reach lap end.
        private void MoveInNormal(ShooterInstance shooter, int tick)
        {
            var lap = state.Lap;
            var newPosition = shooter.Position + state.Speed;
            if (shooter.IsAtLapEnd)
            {
                shooter.Position = newPosition;
                return;
            }

            if (newPosition < lap.LapUnits)
            {
                FireThrough(shooter, lap.SegmentAt(newPosition), tick);
                shooter.Position = newPosition;
                return;
            }

            FireThrough(shooter, lap.Segments.Count - 1, tick);
            if (shooter.Location == ShooterLocation.Gone)
            {
                return;
            }

            shooter.Position = newPosition;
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

            if (state.FreeSlots < group.MemberCount)
            {
                state.PhaseBeforeLoss = state.Phase;
                state.LosingGroupId = group.GroupId;
                state.Phase = SimPhase.Lost;
                state.LossReason = LossReason.SlotOverflow;
                events.Add(new Lost(tick, LossReason.SlotOverflow));
                return;
            }

            ParkGroup(group, group.MemberCount, tick);
        }

        // Parks the first count members of a group that has reached lap end in
        // the leftmost free Slots, in member order; the caller has checked they fit.
        private void ParkGroup(ShooterGroup group, int count, int tick)
        {
            for (var k = 0; k < count; k++)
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
        // spacing until its group's last Ammo is spent, when Fire removes the
        // whole group (MECHANICS section 8).
        private void MoveInFinale(ShooterInstance shooter, int tick)
        {
            var lap = state.Lap;
            if (shooter.IsAtLapEnd)
            {
                // Was past lap end, waiting for its group, when Finale began: it
                // continues lapping from where it is, so the gap is unchanged. It
                // fires from there on: the segment it is in counts as entered now,
                // segments it fully passed while arrived are not fired at.
                shooter.IsAtLapEnd = false;
                shooter.Position -= lap.LapUnits;
                shooter.LastSegment = lap.SegmentAt(shooter.Position) - 1;
            }

            var newPosition = shooter.Position + state.Speed;
            while (newPosition >= lap.LapUnits)
            {
                FireThrough(shooter, lap.Segments.Count - 1, tick);
                if (shooter.Location == ShooterLocation.Gone)
                {
                    return;
                }

                newPosition -= lap.LapUnits;
                shooter.LastSegment = -1;
            }

            FireThrough(shooter, lap.SegmentAt(newPosition), tick);
            if (shooter.Location == ShooterLocation.Gone)
            {
                return;
            }

            shooter.Position = newPosition;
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
                else if (member.Location == ShooterLocation.Parked)
                {
                    // Only when Super Shooter left every member of a parked
                    // group at 0 (D40); the caller compacts the Slots.
                    state.SetSlot(member.SlotIndex, -1);
                    state.ParkedCount--;
                    member.SlotIndex = -1;
                }
                else if (member.Location == ShooterLocation.InTemporaryRow)
                {
                    // Same case, a member in the temporary row (D25); the caller closes an emptied row.
                    state.ClearTemporary(member.TemporaryIndex);
                    member.TemporaryIndex = -1;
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
                if (shooter.Location == ShooterLocation.Gone)
                {
                    return;
                }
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
            var cell = board.FirstOccupied(segment.Edge.Value, segment.Index);
            if (!cell.HasValue)
            {
                return;
            }

            var occupant = board.Occupant(cell.Value.X, cell.Value.Y);
            if (occupant.Kind == OccupantKind.Cube)
            {
                if (occupant.Color != shooter.Color)
                {
                    return;
                }

                // D39: the ray reached it, so its line is clear; a Cube whose line
                // cleared earlier this tick is revealed now, before it goes.
                if (board.IsHidden(cell.Value.X, cell.Value.Y))
                {
                    board.Reveal(cell.Value);
                    events.Add(new SurpriseRevealed(tick, cell.Value, occupant.Color));
                }

                board.Destroy(cell.Value);
                destroyedThisTick++;
                shooter.Ammo--;
                events.Add(new CubeDestroyed(tick, shooter.Id, cell.Value, shooter.Color, shooter.Ammo));
                RefillFromPipe(cell.Value, shooter.Color, tick);
            }
            else
            {
                // An element that accepts the Color takes one hit per Cell crossing,
                // so a 3-wide Hard Pixel takes three from one pass (MECHANICS 3.1).
                var elementId = occupant.ElementId;
                if (!ElementRules.Accepts(board.Elements[elementId], shooter.Color))
                {
                    return;
                }

                var hitsLeft = board.HitElement(elementId);
                shooter.Ammo--;
                events.Add(new ElementHit(tick, shooter.Id, elementId, cell.Value, hitsLeft, shooter.Ammo));
                if (hitsLeft == 0)
                {
                    board.RemoveElement(elementId);
                    events.Add(new ElementRemoved(tick, elementId));
                }
                else if (board.Elements[elementId].Type == ElementType.Door)
                {
                    RetractDoor(elementId, hitsLeft, tick);
                }
                else if (board.Elements[elementId].Type == ElementType.Snake)
                {
                    // D44: wherever the ray met the body, the head end pulls back one Cell; the freed Cell is
                    // empty for rays, exposure and Key release later in the tick.
                    var freed = board.RetractSnake(elementId);
                    events.Add(new SnakeRetracted(tick, elementId, freed, hitsLeft));
                }
            }

            hitThisTick = true;

            // A Shooter leaves the Conveyor the moment its Ammo reaches 0; a linked
            // group leaves when its last member with Ammo does, and until then a
            // 0-Ammo member rides on with it. Trays return this tick, so the
            // Finale check later in the tick already counts the vanish.
            var group = state.Groups[shooter.GroupId];
            if (shooter.Ammo == 0 && IsSpent(group))
            {
                Vanish(group, tick);
            }
        }

        // D38, D47: the nearest live Pipe whose current stage has the Color puts
        // the destroyed Cube back in the same Cell at once, before Key release,
        // the win check and every other check of the tick. When the stage is
        // empty the Pipe moves to its next stage in the same step, so a later
        // destruction this tick already sees it; after the last stage it leaves
        // and its Cells are empty for the Key release later in the tick. Only
        // Cubes are refilled. A Pipe catching up on earlier destroyed Cells
        // (D59) is not live: the Cube joins its Colour's list instead and is
        // refilled in order by RefillPending.
        private void RefillFromPipe(Coord cell, ColorId color, int tick)
        {
            var board = state.BoardView;
            var pipeId = board.NearestLivePipe(color, cell);
            if (pipeId < 0)
            {
                return;
            }

            var stageLeft = board.RefillCube(cell, color, pipeId);
            events.Add(new CubeRefilled(tick, cell, color, pipeId, stageLeft, board.ElementHitsLeft(pipeId)));
            if (stageLeft == 0)
            {
                AdvanceOrRemovePipe(pipeId, tick);
            }
        }

        // D59: every Pipe catching up on earlier destroyed Cells of its stage's
        // Colour refills one of them, the earliest destroyed, in element id
        // order, from the tick after its stage changed. Runs after the inputs and
        // before movement, so the Cube is on the Board for this tick's rays.
        // Events as for a refill in firing.
        private void RefillPending(int tick)
        {
            var board = state.BoardView;
            var elements = board.Elements;
            for (var i = 0; i < elements.Count; i++)
            {
                if (elements[i].Type != ElementType.Pipe || !board.IsCatchUpDue(i, tick))
                {
                    continue;
                }

                var cell = board.CatchUpRefill(i);
                if (!cell.HasValue)
                {
                    continue;
                }

                var stageLeft = board.PipeStageLeft(i);
                events.Add(new CubeRefilled(tick, cell.Value, board.PipeCurrentColor(i), i, stageLeft, board.ElementHitsLeft(i)));
                if (stageLeft == 0)
                {
                    AdvanceOrRemovePipe(i, tick);
                }
            }
        }

        // A Pipe whose current stage is used up moves to its next stage
        // (PipeStageChanged) or, after the last, leaves the Board (ElementRemoved).
        private void AdvanceOrRemovePipe(int pipeId, int tick)
        {
            var board = state.BoardView;
            if (board.AdvancePipeStage(pipeId, tick))
            {
                events.Add(new PipeStageChanged(tick, pipeId, board.PipeCurrentColor(pipeId), board.ElementHitsLeft(pipeId)));
            }
            else
            {
                board.RemoveElement(pipeId);
                events.Add(new ElementRemoved(tick, pipeId));
            }
        }

        // D31, D37: a Door's length follows its hits left; the Cells beyond the
        // new length are free from this tick on, so rays, exposure and Key
        // release later in the tick already see them empty.
        private void RetractDoor(int elementId, int hitsLeft, int tick)
        {
            var board = state.BoardView;
            var door = board.Elements[elementId];
            var newLength = ElementRules.DoorLength(door.Cells.Count, hitsLeft, door.HitCount);
            if (newLength < board.DoorLength(elementId))
            {
                board.RetractDoor(elementId, newLength);
                events.Add(new DoorRetracted(tick, elementId, newLength));
            }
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
            if (state.BoardView.IsClear)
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

            // D40: Queue entries at 0 Ammo that will never ride do not count; a
            // linked one whose group has Ammo will ride with it, so it does.
            var remaining = state.Queue.RemainingToRide + state.AliveCount;
            bool isTriggered;
            switch (state.Config.FinaleTrigger)
            {
                case FinaleTriggerRule.QueueEmpty:
                    isTriggered = state.Queue.RemainingToRide == 0;
                    break;
                case FinaleTriggerRule.RemainingAtMostTrays:
                    isTriggered = remaining <= state.TrayCount;
                    break;
                case FinaleTriggerRule.RemainingAtMostSlots:
                default:
                    isTriggered = remaining <= state.SlotCount;
                    break;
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
            if (!isStallCheckForced && (long)state.TicksSinceLastHit * state.Speed < stallCheckUnits)
            {
                return;
            }

            isStallCheckForced = false;
            state.TicksSinceLastHit = 0;
            state.StallChecks++;
            if (StallDetector.IsStalled(state))
            {
                state.PhaseBeforeLoss = state.Phase;
                state.Phase = SimPhase.Lost;
                state.LossReason = LossReason.Stall;
                events.Add(new Lost(tick, LossReason.Stall));
            }
        }
    }
}
