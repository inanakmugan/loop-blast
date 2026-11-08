using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using LoopBlast.Core;

[assembly: InternalsVisibleTo("LoopBlast.Tests")]

namespace LoopBlast.Simulation
{
    /// <summary>
    /// Exact stall detection (D15, MECHANICS 7.1). A state is stalled when no
    /// sequence of inputs can put a Shooter with Ammo whose Color is exposed
    /// onto the Conveyor. Lap position is irrelevant (a riding Shooter passes
    /// every edge), so this is a timeless breadth-first search over resources
    /// only: Queue advancement per column, for each live group Conveyor or
    /// Slot, and which Locks have opened (D36). A Locked entry cannot launch;
    /// a Key in flight counts as having opened its Lock; waiting Keys open the
    /// Locks that reach the front row by the simulation's pairing rule. Keys
    /// still on the Board are released only by hits, which need a launch the
    /// search already counts as progress, so they add no move. Queue entries
    /// that Super Shooter left at 0 Ammo (D40) vanish without a move: an
    /// unlinked one when it reaches the front unlocked, an all-0 link group
    /// when it becomes launchable. A linked 0 member never opens its column on
    /// its own; it launches with its group and holds a Tray like any member.
    /// A Shooter Tube (D41) is searched as its Shooters on consecutive rows of
    /// its column: one launch per Shooter, the cells behind it waiting for the
    /// last, Tube Shooters at 0 skipped like unlinked entries at 0 (D45).
    /// A Hammer (D56) at the front of its column leaves without a move; the
    /// Plank counts as broken in a search state once no Hammer is left in the
    /// Queue (those in flight count as landed), and from then on its Cubes join
    /// the exposed set and the Keys its break alone releases join the waiting Keys.
    /// A group waiting with members in the temporary Slot row of a continue
    /// (D25) needs normal Slots only for its other members; once relaunched it
    /// parks in normal Slots only, as the simulation does. In the Finale the
    /// exit is closed, so the search has no park move (M1). A Pipe still
    /// catching up on earlier destroyed Cells (D59) is progress. The search
    /// visits at most <see cref="MaxStallSearchStates"/> states and answers "not
    /// stalled" when it reaches that bound without a verdict (D63).
    /// </summary>
    public static class StallDetector
    {
        /// <summary>
        /// Most states one search visits. Reaching it without a verdict means
        /// "not stalled": ending a level wrongly is worse than letting a rare dead
        /// state run on (D63). Over 50 times the largest count measured on the
        /// shipped levels under every default policy and Lookahead (19, Module 29).
        /// </summary>
        public const int MaxStallSearchStates = 1000;

        /// <summary>
        /// True when the level in <paramref name="state"/> can no longer make
        /// progress. Pure: reads the state and never changes it. Always false for
        /// a level that is already Won or Lost.
        /// </summary>
        public static bool IsStalled(SimState state) => Search(state).IsStalled;

        // As IsStalled, with the search's size; tests and measurements read it.
        internal static StallSearchResult Search(SimState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (state.Phase == SimPhase.Won || state.Phase == SimPhase.Lost)
            {
                return new StallSearchResult(false, 0, false);
            }

            // D59: a Pipe still catching up will put a Cube back, which is progress.
            if (state.BoardView.HasPendingRefill)
            {
                return new StallSearchResult(false, 0, false);
            }

            return Search(Snapshot.From(state));
        }

        // The search itself, on a snapshot that tests can also build by hand.
        internal static bool IsStalled(Snapshot snapshot) => Search(snapshot).IsStalled;

        internal static StallSearchResult Search(Snapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            return new SearchRun(snapshot).Run();
        }

        /// <summary>What one search found: the verdict, the states it visited and whether it stopped at the bound.</summary>
        internal readonly struct StallSearchResult
        {
            public readonly bool IsStalled;
            public readonly int VisitedStates;
            public readonly bool IsBoundReached;

            public StallSearchResult(bool isStalled, int visitedStates, bool isBoundReached)
            {
                IsStalled = isStalled;
                VisitedStates = visitedStates;
                IsBoundReached = isBoundReached;
            }
        }

        /// <summary>One live off-Queue group as the search sees it.</summary>
        internal sealed class SnapshotGroup
        {
            public IReadOnlyList<(ColorId Color, int Ammo)> Members { get; }

            // Pending counts as on the Conveyor: it holds its Trays.
            public bool IsOnConveyor { get; }

            // D25: members of a waiting group that sit in the temporary Slot row
            // and so hold no normal Slot; 0 for a riding group. Once the group
            // relaunches it parks only in normal Slots.
            public int TemporaryMemberCount { get; }

            public SnapshotGroup(IReadOnlyList<(ColorId Color, int Ammo)> members, bool isOnConveyor, int temporaryMemberCount = 0)
            {
                if (temporaryMemberCount < 0 || temporaryMemberCount > members.Count || (isOnConveyor && temporaryMemberCount > 0))
                {
                    throw new ArgumentOutOfRangeException(nameof(temporaryMemberCount), temporaryMemberCount, "Only a waiting group has members in the temporary row, at most all of them.");
                }

                Members = members;
                IsOnConveyor = isOnConveyor;
                TemporaryMemberCount = temporaryMemberCount;
            }
        }

        /// <summary>The resource view of a level that the search runs on.</summary>
        internal sealed class Snapshot
        {
            public int TrayCount { get; }

            public int SlotCount { get; }

            public QueueLayout Queue { get; }

            public IReadOnlyList<int> FrontIndex { get; }

            public IReadOnlyList<SnapshotGroup> Groups { get; }

            public IReadOnlyList<ColorId> ExposedColors { get; }

            // Board column of every waiting Key, in release order (D35).
            public IReadOnlyList<int> WaitingKeyX { get; }

            public int BoardWidth { get; }

            // Queue cells (column, row) whose entry has 0 Ammo (D40). The layout
            // cannot hold 0, so those cells carry their starting Ammo.
            public IReadOnlyCollection<(int Column, int Row)> ZeroAmmoCells { get; }

            // D56: the exposed Colors once the Plank has broken; equal to
            // ExposedColors when there is no unbroken Plank.
            public IReadOnlyList<ColorId> ExposedColorsWhenPlankBroken { get; }

            // D56: Board column of every Key on the Board that the Plank's break
            // alone releases, in the simulation's release order; they join the
            // waiting Keys once the Plank is broken in a search state.
            public IReadOnlyList<int> PlankKeyX { get; }

            // M1: in the Finale the exit is closed, so no group can park.
            public bool IsFinale { get; }

            public Snapshot(
                int trayCount,
                int slotCount,
                QueueLayout queue,
                IReadOnlyList<int> frontIndex,
                IReadOnlyList<SnapshotGroup> groups,
                IReadOnlyList<ColorId> exposedColors)
                : this(trayCount, slotCount, queue, frontIndex, groups, exposedColors, Array.Empty<int>(), 1)
            {
            }

            public Snapshot(
                int trayCount,
                int slotCount,
                QueueLayout queue,
                IReadOnlyList<int> frontIndex,
                IReadOnlyList<SnapshotGroup> groups,
                IReadOnlyList<ColorId> exposedColors,
                IReadOnlyList<int> waitingKeyX,
                int boardWidth,
                IReadOnlyCollection<(int Column, int Row)> zeroAmmoCells = null,
                IReadOnlyList<ColorId> exposedColorsWhenPlankBroken = null,
                IReadOnlyList<int> plankKeyX = null,
                bool isFinale = false)
            {
                ZeroAmmoCells = zeroAmmoCells ?? Array.Empty<(int, int)>();
                ExposedColorsWhenPlankBroken = exposedColorsWhenPlankBroken ?? exposedColors;
                PlankKeyX = plankKeyX ?? Array.Empty<int>();
                IsFinale = isFinale;
                WaitingKeyX = waitingKeyX ?? throw new ArgumentNullException(nameof(waitingKeyX));
                BoardWidth = boardWidth;
                if (boardWidth < 1)
                {
                    throw new ArgumentOutOfRangeException(nameof(boardWidth), boardWidth, "Board width must be at least 1.");
                }

                TrayCount = trayCount;
                SlotCount = slotCount;
                Queue = queue ?? throw new ArgumentNullException(nameof(queue));
                FrontIndex = frontIndex ?? throw new ArgumentNullException(nameof(frontIndex));
                Groups = groups ?? throw new ArgumentNullException(nameof(groups));
                ExposedColors = exposedColors ?? throw new ArgumentNullException(nameof(exposedColors));
                if (frontIndex.Count != queue.ColumnCount)
                {
                    throw new ArgumentException($"FrontIndex has {frontIndex.Count} entries for {queue.ColumnCount} queue columns.", nameof(frontIndex));
                }

                // D25: Shooters in the temporary Slot row hold neither, but each is one more possible group.
                var temporary = 0;
                for (var g = 0; g < groups.Count; g++)
                {
                    temporary += groups[g].TemporaryMemberCount;
                }

                if (trayCount + slotCount + temporary > MaxGroups)
                {
                    throw new ArgumentException($"Trays + Slots + temporary Slot row is {trayCount + slotCount + temporary}; the stall search supports at most {MaxGroups}.", nameof(trayCount));
                }
            }

            public static Snapshot From(SimState state)
            {
                var groups = new List<SnapshotGroup>();
                for (var g = 0; g < state.Groups.Count; g++)
                {
                    var group = state.Groups[g];
                    var first = state.Shooters[group.MemberIds[0]];
                    if (first.Location == ShooterLocation.Gone)
                    {
                        continue;
                    }

                    var members = new (ColorId, int)[group.MemberCount];
                    var temporary = 0;
                    for (var k = 0; k < group.MemberCount; k++)
                    {
                        var member = state.Shooters[group.MemberIds[k]];
                        members[k] = (member.Color, member.Ammo);
                        if (member.Location == ShooterLocation.InTemporaryRow)
                        {
                            temporary++;
                        }
                    }

                    var isRiding = first.Location == ShooterLocation.Pending || first.Location == ShooterLocation.OnConveyor;
                    groups.Add(new SnapshotGroup(members, isRiding, temporary));
                }

                // Entries a Key flies to count as open; waiting Keys keep their order.
                var opening = new HashSet<int>();
                foreach (var key in state.Keys)
                {
                    if (key.Phase == KeyPhase.Flying)
                    {
                        opening.Add(key.TargetEntryId);
                    }
                }

                var waitingX = new int[state.WaitingKeys.Count];
                for (var i = 0; i < waitingX.Length; i++)
                {
                    waitingX[i] = state.WaitingKeys[i].Cell.X;
                }

                // The Queue as it is now (after any Hand pick, Shuffle or vanish),
                // with every front at row 0 and each Tube written out as one row
                // per Shooter (D41); the 0-Ammo cells are in those same rows.
                var zeroCells = new List<(int, int)>();
                var layout = state.Queue.ToLayout(opening, zeroCells);

                // D56: what the Board offers once the Plank breaks. Hammers in
                // flight count as landed: the search sees the Plank broken once no
                // Hammer is left in its Queue.
                var board = state.BoardView;
                var exposed = ExposureMap.Compute(board).ExposedColors;
                var exposedWhenBroken = exposed;
                var plankKeyX = Array.Empty<int>();
                var plankId = state.PlankId;
                if (plankId >= 0 && !board.IsElementRemoved(plankId))
                {
                    exposedWhenBroken = ExposureMap.Compute(board, plankId).ExposedColors;
                    var freed = new List<KeyInstance>();
                    foreach (var key in state.Keys)
                    {
                        if (key.Phase == KeyPhase.OnBoard && !board.HasClearLine(key.Cell) && board.HasClearLine(key.Cell, plankId))
                        {
                            freed.Add(key);
                        }
                    }

                    // The simulation's release order for Keys freed on one tick (D35).
                    freed.Sort(KeyReleaseOrder.Instance);
                    plankKeyX = new int[freed.Count];
                    for (var i = 0; i < freed.Count; i++)
                    {
                        plankKeyX[i] = freed[i].Cell.X;
                    }
                }

                return new Snapshot(
                    state.TrayCount,
                    state.SlotCount,
                    layout,
                    new int[state.Queue.ColumnCount],
                    groups,
                    exposed,
                    waitingX,
                    board.Width,
                    zeroCells,
                    exposedWhenBroken,
                    plankKeyX,
                    state.Phase == SimPhase.Finale);
            }
        }

        // Most groups a state can hold: one bit each in a 64-bit word.
        private const int MaxGroups = 64;

        // Queue columns per 64-bit word of advances: 32 bits each, so a column can
        // advance as far as any QueueLayout row index (Module 29, no MaxAdvance).
        private const int AdvanceBits = 32;
        private const int ColumnsPerWord = 64 / AdvanceBits;
        private const ulong AdvanceMask = (1UL << AdvanceBits) - 1;

        // One search run. A state is the advances of every Queue column (the
        // launches made during the search), one bit per live group in canonical
        // order (1 = Conveyor, 0 = Slot), the opened-Lock bits and the temporary
        // row bits. The canonical order is the snapshot's groups, then groups
        // launched during the search by (column, row) of their first member; the
        // advances fix that list, so the encoding is unique. Every live member
        // holds a Tray or a Slot, so at most TrayCount + SlotCount groups and
        // launches exist in any state. One bit per Locked cell of the snapshot
        // Queue (in Cells order) marks the Locks a waiting Key has opened. Keys
        // are used in release order, so the number of set bits tells which
        // waiting Keys are left; which Lock a Key opened depends on launch order,
        // not only on the advances, so the bits are part of the state.
        //
        // Entries at 0 Ammo (D40): after every launch and at the root, Settle
        // advances each column past an unlinked, unlocked (or Key-opened) front
        // cell at 0, and past every member of an all-0 link group that is
        // launchable, like the simulation's vanish, serving waiting Keys in
        // between. A group leaves the Queue only whole and only when launchable,
        // so columns never close up over a member left behind. A launched group
        // takes a Tray for every member, 0 members included, and a snapshot
        // group with a member at 0 holds its Trays or Slots like any other.
        //
        // Everything a state's expansion asks about a Queue cell (its group's
        // size, Ammo and progress, its Lock bit) is read from a table built once
        // per search, so expanding a state allocates nothing but new states.
        private sealed class SearchRun
        {
            private const int NoLockBit = -1;

            private readonly Snapshot snapshot;
            private readonly HashSet<ColorId> exposedBefore;
            private readonly HashSet<ColorId> exposedAfter;
            private readonly List<int> baseSizes = new List<int>();
            private readonly List<bool> baseProgressBefore = new List<bool>();
            private readonly List<bool> baseProgressAfter = new List<bool>();

            // D56: per column, the Hammer cells in rows FrontIndex..row-1 (index
            // row - FrontIndex), so a state's advances tell how many have left.
            private readonly int[][] hammersAhead;
            private readonly int hammerTotal;
            private readonly List<int> allKeyX = new List<int>();

            // The Plank state of the state being expanded.
            private bool isPlankBroken;
            private readonly List<bool> baseOnConveyor = new List<bool>();

            // D25: per snapshot group, its members in the temporary Slot row.
            private readonly List<int> baseTemporary = new List<int>();
            private readonly List<bool> freeLockColumns = new List<bool>();
            private readonly int columnCount;
            private readonly int wordCount;
            private readonly int[] frontRows;
            private readonly bool hasZeroCells;

            // Per column and layout row, what the search asks about that cell.
            private readonly CellInfo[][] cells;

            // The front group of an unlinked cell, reused: FrontGroup's caller
            // uses it before the next call.
            private readonly QueueCell[] single = new QueueCell[1];

            public SearchRun(Snapshot snapshot)
            {
                this.snapshot = snapshot;
                exposedBefore = new HashSet<ColorId>(snapshot.ExposedColors);
                exposedAfter = new HashSet<ColorId>(snapshot.ExposedColorsWhenPlankBroken);
                exposedAfter.UnionWith(exposedBefore);
                columnCount = snapshot.Queue.ColumnCount;
                wordCount = (columnCount + ColumnsPerWord - 1) / ColumnsPerWord;
                frontRows = new int[columnCount];
                hammersAhead = new int[columnCount][];
                for (var column = 0; column < columnCount; column++)
                {
                    var start = snapshot.FrontIndex[column];
                    var rows = Math.Max(0, snapshot.Queue.RowCount(column) - start);
                    hammersAhead[column] = new int[rows + 1];
                    for (var k = 0; k < rows; k++)
                    {
                        var isHammer = snapshot.Queue.Get(column, start + k).Value.IsHammer;
                        hammersAhead[column][k + 1] = hammersAhead[column][k] + (isHammer ? 1 : 0);
                    }

                    hammerTotal += hammersAhead[column][rows];
                }

                allKeyX.AddRange(snapshot.WaitingKeyX);
                allKeyX.AddRange(snapshot.PlankKeyX);
                var zeroCells = new HashSet<(int, int)>(snapshot.ZeroAmmoCells);
                hasZeroCells = zeroCells.Count > 0;
                cells = BuildCellTable(zeroCells);

                // Vanish move, applied up front: a group vanishes on the hit that
                // spends its last Ammo and never holds a Tray afterwards, so a
                // spent group (only possible in a hand-built snapshot) is dropped
                // before the search.
                for (var g = 0; g < snapshot.Groups.Count; g++)
                {
                    var group = snapshot.Groups[g];
                    if (group.IsOnConveyor && IsSpent(group))
                    {
                        continue;
                    }

                    baseSizes.Add(group.Members.Count);
                    baseOnConveyor.Add(group.IsOnConveyor);
                    baseTemporary.Add(group.TemporaryMemberCount);
                    var hasProgressBefore = false;
                    var hasProgressAfter = false;
                    for (var k = 0; k < group.Members.Count; k++)
                    {
                        if (group.Members[k].Ammo > 0)
                        {
                            hasProgressBefore |= exposedBefore.Contains(group.Members[k].Color);
                            hasProgressAfter |= exposedAfter.Contains(group.Members[k].Color);
                        }
                    }

                    baseProgressBefore.Add(hasProgressBefore);
                    baseProgressAfter.Add(hasProgressAfter);
                }
            }

            public StallSearchResult Run()
            {
                if (!AnyCandidate())
                {
                    return new StallSearchResult(true, 0, false);
                }

                var advances = new int[columnCount];
                var rootLocks = Settle(advances, 0UL);
                var rootGroups = 0UL;
                for (var g = 0; g < baseSizes.Count; g++)
                {
                    if (baseOnConveyor[g])
                    {
                        rootGroups |= 1UL << g;
                    }
                }

                // A riding group that can hit something is progress; with a Plank
                // this depends on the root's Hammers (D56), so it is checked after Settle.
                SetPlankState(advances);
                for (var g = 0; g < baseSizes.Count; g++)
                {
                    if (baseOnConveyor[g] && BaseProgress(g))
                    {
                        return new StallSearchResult(false, 1, false);
                    }
                }

                // D25: one bit per snapshot group that still waits where the
                // snapshot found it with members in the temporary row; cleared
                // when it relaunches, since nothing parks in that row again.
                var rootTemporary = 0UL;
                for (var g = 0; g < baseTemporary.Count; g++)
                {
                    if (baseTemporary[g] > 0)
                    {
                        rootTemporary |= 1UL << g;
                    }
                }

                var root = Encode(advances, rootGroups, rootLocks, rootTemporary);
                var visited = new HashSet<StateKey> { root };
                var frontier = new Queue<StateKey>();
                frontier.Enqueue(root);
                var groupList = new List<GroupRef>();
                var nextAdvances = new int[columnCount];
                var nextList = new List<GroupRef>();

                while (frontier.Count > 0)
                {
                    var state = frontier.Dequeue();
                    var groups = state.Groups;
                    var locks = state.Locks;
                    var temporary = state.Temporary;
                    Decode(state, advances);
                    SetPlankState(advances);
                    BuildGroupList(advances, groupList);

                    // D56: a group already riding becomes progress once the Plank
                    // breaks under it (a Hammer left during a launch's settle).
                    // Without a Plank every riding group was checked when it launched.
                    if (hammerTotal > 0)
                    {
                        for (var i = 0; i < groupList.Count; i++)
                        {
                            if (IsOnConveyor(groups, i) && groupList[i].HasProgress)
                            {
                                return new StallSearchResult(false, visited.Count, false);
                            }
                        }
                    }

                    var usedTrays = 0;
                    var usedSlots = 0;
                    for (var i = 0; i < groupList.Count; i++)
                    {
                        if (IsOnConveyor(groups, i))
                        {
                            usedTrays += groupList[i].Size;
                        }
                        else
                        {
                            usedSlots += groupList[i].Size - TemporaryMembers(temporary, i);
                        }
                    }

                    var freeTrays = snapshot.TrayCount - usedTrays;
                    var freeSlots = snapshot.SlotCount - usedSlots;

                    for (var i = 0; i < groupList.Count; i++)
                    {
                        var bit = 1UL << i;
                        if (IsOnConveyor(groups, i))
                        {
                            // M1: the exit is closed in the Finale; a riding group never parks.
                            if (!snapshot.IsFinale && groupList[i].Size <= freeSlots
                                && !Visit(state.WithGroups(groups & ~bit), visited, frontier))
                            {
                                return BoundReached(visited);
                            }
                        }
                        else if (groupList[i].Size <= freeTrays)
                        {
                            if (groupList[i].HasProgress)
                            {
                                return new StallSearchResult(false, visited.Count, false);
                            }

                            if (!Visit(state.WithGroups(groups | bit, ClearTemporary(temporary, i)), visited, frontier))
                            {
                                return BoundReached(visited);
                            }
                        }
                    }

                    for (var column = 0; column < columnCount; column++)
                    {
                        var members = FrontGroup(column, advances, locks);
                        if (members == null || members.Count > freeTrays)
                        {
                            continue;
                        }

                        if (Info(members[0]).Progress(isPlankBroken))
                        {
                            return new StallSearchResult(false, visited.Count, false);
                        }

                        Array.Copy(advances, nextAdvances, columnCount);
                        AdvancePast(members, nextAdvances);
                        var nextLocks = Settle(nextAdvances, locks);
                        BuildGroupList(nextAdvances, nextList);
                        var nextGroups = GroupsAfterLaunch(groups, nextList, members[0]);
                        if (!Visit(Encode(nextAdvances, nextGroups, nextLocks, temporary), visited, frontier))
                        {
                            return BoundReached(visited);
                        }
                    }
                }

                return new StallSearchResult(true, visited.Count, false);
            }

            private static StallSearchResult BoundReached(HashSet<StateKey> visited) => new StallSearchResult(false, visited.Count, true);

            // Per (column, row) of the snapshot layout: its group's size, first
            // member, whether the group has a Shooter with Ammo and whether it
            // can hit an exposed Color before and after the Plank breaks, whether
            // the cell is at 0 Ammo and its Lock bit.
            private CellInfo[][] BuildCellTable(HashSet<(int, int)> zeroCells)
            {
                var queue = snapshot.Queue;
                var table = new CellInfo[columnCount][];
                for (var column = 0; column < columnCount; column++)
                {
                    table[column] = new CellInfo[queue.RowCount(column)];
                }

                var lockCount = 0;
                var cellList = queue.Cells;
                for (var i = 0; i < cellList.Count; i++)
                {
                    var cell = cellList[i];
                    var lockBit = NoLockBit;
                    if (cell.Shooter.IsLocked)
                    {
                        if (lockCount == LevelValidator.MaxLockCount)
                        {
                            throw new ArgumentException($"The stall search supports at most {LevelValidator.MaxLockCount} Locked Shooters.", nameof(snapshot));
                        }

                        lockBit = lockCount++;
                    }

                    var isZero = zeroCells.Contains((cell.Column, cell.Row));
                    table[cell.Column][cell.Row] = new CellInfo(cell.LinkId ?? CellInfo.NoLink, 1, cell.Column, cell.Row, false, false, false, isZero, lockBit);
                }

                // Group properties, from the cells' zero flags set above.
                for (var i = 0; i < cellList.Count; i++)
                {
                    var cell = cellList[i];
                    var members = cell.LinkId.HasValue ? queue.Links[cell.LinkId.Value] : null;
                    var size = members?.Count ?? 1;
                    var first = members != null ? members[0] : cell;
                    var hasAmmo = false;
                    var before = false;
                    var after = false;
                    for (var k = 0; k < size; k++)
                    {
                        var member = members != null ? members[k] : cell;
                        if (member.IsHammer || table[member.Column][member.Row].IsZero)
                        {
                            continue;
                        }

                        hasAmmo = true;
                        before |= exposedBefore.Contains(member.Shooter.Color);
                        after |= exposedAfter.Contains(member.Shooter.Color);
                    }

                    var own = table[cell.Column][cell.Row];
                    table[cell.Column][cell.Row] = new CellInfo(own.LinkId, size, first.Column, first.Row, hasAmmo, before, after, own.IsZero, own.LockBit);
                }

                return table;
            }

            private CellInfo Info(QueueCell cell) => cells[cell.Column][cell.Row];

            // The simulation's serve step (D30, D35) on the search's Queue: each
            // waiting Key still unused, in release order, opens the free
            // front-row Lock nearest by fraction, until no Key or no free Lock is
            // left. Returns the new lock bits.
            private ulong ServeKeys(int[] advances, ulong locks)
            {
                // Keys the Plank's break releases join behind the waiting ones (D56).
                var waiting = IsPlankBroken(advances) ? (IReadOnlyList<int>)allKeyX : snapshot.WaitingKeyX;
                var used = BitCount(locks);
                while (used < waiting.Count)
                {
                    freeLockColumns.Clear();
                    var hasFree = false;
                    for (var column = 0; column < columnCount; column++)
                    {
                        var bitIndex = FrontLockBit(column, advances);
                        var isFree = bitIndex != NoLockBit && (locks & (1UL << bitIndex)) == 0;
                        freeLockColumns.Add(isFree);
                        hasFree |= isFree;
                    }

                    if (!hasFree)
                    {
                        break;
                    }

                    var target = KeyPairing.NearestColumn(waiting[used], snapshot.BoardWidth, freeLockColumns);
                    locks |= 1UL << FrontLockBit(target, advances);
                    used++;
                }

                return locks;
            }

            // Advances each member's column past that member, as a launch does.
            private void AdvancePast(IReadOnlyList<QueueCell> members, int[] advances)
            {
                for (var k = 0; k < members.Count; k++)
                {
                    var memberColumn = members[k].Column;
                    advances[memberColumn] = Math.Max(advances[memberColumn], members[k].Row + 1 - snapshot.FrontIndex[memberColumn]);
                }
            }

            // Serves waiting Keys, then lets 0-Ammo fronts vanish (SkipZeroFronts),
            // until neither changes anything (D40). Updates advances in place;
            // returns the new lock bits.
            private ulong Settle(int[] advances, ulong locks)
            {
                while (true)
                {
                    locks = ServeKeys(advances, locks);
                    if ((!hasZeroCells && hammerTotal == 0) || !SkipZeroFronts(advances, locks))
                    {
                        return locks;
                    }
                }
            }

            // Each column skips unlinked front cells at 0 that are unlocked or
            // opened; an all-0 link group whose front is here and which is
            // launchable is skipped whole. A linked 0 cell of a group with Ammo
            // left stops its column. True when any column advanced.
            private bool SkipZeroFronts(int[] advances, ulong locks)
            {
                var isSkipped = false;
                for (var column = 0; column < columnCount; column++)
                {
                    while (true)
                    {
                        var cell = snapshot.Queue.Get(column, snapshot.FrontIndex[column] + advances[column]);
                        if (!cell.HasValue)
                        {
                            break;
                        }

                        if (cell.Value.IsHammer)
                        {
                            // D56: a front Hammer leaves by itself and needs no move.
                            advances[column]++;
                            isSkipped = true;
                            continue;
                        }

                        var info = Info(cell.Value);
                        if (!info.IsZero)
                        {
                            break;
                        }

                        if (info.LinkId != CellInfo.NoLink)
                        {
                            // A 0 member of a group with Ammo left stops its column.
                            if (info.HasAmmo)
                            {
                                break;
                            }

                            SetFrontRows(advances);
                            var members = snapshot.Queue.Links[info.LinkId];
                            if (!QueueRules.IsGroupLaunchable(members, frontRows))
                            {
                                break;
                            }

                            AdvancePast(members, advances);
                            isSkipped = true;
                            continue;
                        }

                        if (info.LockBit != NoLockBit && (locks & (1UL << info.LockBit)) == 0)
                        {
                            break;
                        }

                        advances[column]++;
                        isSkipped = true;
                    }
                }

                return isSkipped;
            }

            // D56: the Plank is broken once every Hammer of the snapshot Queue has
            // left (those already in flight count as landed); true without a Plank.
            private bool IsPlankBroken(int[] advances)
            {
                if (hammerTotal == 0)
                {
                    return true;
                }

                var left = 0;
                for (var column = 0; column < columnCount; column++)
                {
                    var ahead = hammersAhead[column];
                    left += ahead[Math.Min(advances[column], ahead.Length - 1)];
                }

                return left == hammerTotal;
            }

            private void SetPlankState(int[] advances) => isPlankBroken = IsPlankBroken(advances);

            private bool BaseProgress(int g) => isPlankBroken ? baseProgressAfter[g] : baseProgressBefore[g];

            private void SetFrontRows(int[] advances)
            {
                for (var c = 0; c < columnCount; c++)
                {
                    frontRows[c] = snapshot.FrontIndex[c] + advances[c];
                }
            }

            // The Lock bit of column's front cell under advances, or NoLockBit when it is not Locked.
            private int FrontLockBit(int column, int[] advances)
            {
                var row = snapshot.FrontIndex[column] + advances[column];
                var column0 = cells[column];
                return row < column0.Length ? column0[row].LockBit : NoLockBit;
            }

            private static int BitCount(ulong value)
            {
                var count = 0;
                while (value != 0)
                {
                    value &= value - 1;
                    count++;
                }

                return count;
            }

            // Whether any Shooter could ever make progress; the Plank may break, so
            // the broken exposure (a superset) is used (D56).
            private bool AnyCandidate()
            {
                for (var g = 0; g < baseProgressAfter.Count; g++)
                {
                    if (baseProgressAfter[g])
                    {
                        return true;
                    }
                }

                var queue = snapshot.Queue;
                for (var column = 0; column < columnCount; column++)
                {
                    for (var row = snapshot.FrontIndex[column]; row < queue.RowCount(column); row++)
                    {
                        var cell = queue.Get(column, row).Value;
                        if (!cell.IsHammer && !cells[column][row].IsZero && exposedAfter.Contains(cell.Shooter.Color))
                        {
                            return true;
                        }
                    }
                }

                return false;
            }

            // The front group of column under the given advances, at its layout
            // rows, or null when the column is empty, its front is a Lock no Key
            // has opened, an unlinked 0 Settle could not skip or a member of an
            // all-0 link group, or the link rule (D20) is not met. A group with
            // Ammo left is a normal launch even when its front member is at 0.
            // An unlinked front comes back in a reused one-element list.
            private IReadOnlyList<QueueCell> FrontGroup(int column, int[] advances, ulong locks)
            {
                var cell = snapshot.Queue.Get(column, snapshot.FrontIndex[column] + advances[column]);
                if (!cell.HasValue)
                {
                    return null;
                }

                var info = Info(cell.Value);
                if (!info.HasAmmo)
                {
                    return null;
                }

                if (info.LockBit != NoLockBit && (locks & (1UL << info.LockBit)) == 0)
                {
                    return null;
                }

                if (info.LinkId == CellInfo.NoLink)
                {
                    // An unlinked cell at its column's front is always launchable (D20).
                    single[0] = cell.Value;
                    return single;
                }

                var members = snapshot.Queue.Links[info.LinkId];
                SetFrontRows(advances);
                return QueueRules.IsGroupLaunchable(members, frontRows) ? members : null;
            }

            // Snapshot groups first, then search-launched groups in (column, row)
            // order of their first member.
            private void BuildGroupList(int[] advances, List<GroupRef> list)
            {
                list.Clear();
                for (var g = 0; g < baseSizes.Count; g++)
                {
                    list.Add(new GroupRef(g, -1, -1, baseSizes[g], BaseProgress(g)));
                }

                for (var column = 0; column < columnCount; column++)
                {
                    var start = snapshot.FrontIndex[column];
                    var columnCells = cells[column];
                    for (var row = start; row < start + advances[column]; row++)
                    {
                        // A group with no Ammo (an unlinked 0 cell or an all-0
                        // link) vanished instead of launching (D40); a Hammer flew (D56).
                        var info = columnCells[row];
                        if (!info.HasAmmo || info.FirstColumn != column || info.FirstRow != row)
                        {
                            continue;
                        }

                        list.Add(new GroupRef(-1, column, row, info.Size, info.Progress(isPlankBroken)));
                    }
                }
            }

            // Re-lays the group bits for the list after a launch: the new group
            // is inserted on the Conveyor, every other group keeps its bit.
            private static ulong GroupsAfterLaunch(ulong oldGroups, List<GroupRef> nextList, QueueCell first)
            {
                var groups = 0UL;
                var oldIndex = 0;
                for (var i = 0; i < nextList.Count; i++)
                {
                    var entry = nextList[i];
                    bool isOnConveyor;
                    if (entry.BaseIndex < 0 && entry.Column == first.Column && entry.Row == first.Row)
                    {
                        isOnConveyor = true;
                    }
                    else
                    {
                        isOnConveyor = IsOnConveyor(oldGroups, oldIndex);
                        oldIndex++;
                    }

                    if (isOnConveyor)
                    {
                        groups |= 1UL << i;
                    }
                }

                return groups;
            }

            // Members of list group i in the temporary Slot row under these bits;
            // snapshot groups come first in the list, so i is also their index (D25).
            private int TemporaryMembers(ulong temporary, int i) =>
                i < baseTemporary.Count && ((temporary >> i) & 1UL) != 0 ? baseTemporary[i] : 0;

            private static ulong ClearTemporary(ulong temporary, int i) => i < MaxGroups ? temporary & ~(1UL << i) : temporary;

            private StateKey Encode(int[] advances, ulong groups, ulong locks, ulong temporary)
            {
                ulong a0 = 0, a1 = 0, a2 = 0;
                for (var c = 0; c < columnCount; c++)
                {
                    var value = (ulong)(uint)advances[c] << ((c % ColumnsPerWord) * AdvanceBits);
                    switch (c / ColumnsPerWord)
                    {
                        case 0:
                            a0 |= value;
                            break;
                        case 1:
                            a1 |= value;
                            break;
                        default:
                            a2 |= value;
                            break;
                    }
                }

                return new StateKey(a0, a1, a2, groups, locks, temporary);
            }

            private void Decode(StateKey key, int[] advances)
            {
                for (var c = 0; c < columnCount; c++)
                {
                    var word = c / ColumnsPerWord == 0 ? key.Advances0 : c / ColumnsPerWord == 1 ? key.Advances1 : key.Advances2;
                    advances[c] = (int)((word >> ((c % ColumnsPerWord) * AdvanceBits)) & AdvanceMask);
                }
            }

            private static bool IsOnConveyor(ulong groups, int groupIndex) => ((groups >> groupIndex) & 1UL) != 0;

            // Adds a new state; false once the search has visited MaxStallSearchStates (D63).
            private static bool Visit(StateKey key, HashSet<StateKey> visited, Queue<StateKey> frontier)
            {
                if (visited.Add(key))
                {
                    frontier.Enqueue(key);
                }

                return visited.Count < MaxStallSearchStates;
            }

            private static bool IsSpent(SnapshotGroup group)
            {
                for (var k = 0; k < group.Members.Count; k++)
                {
                    if (group.Members[k].Ammo > 0)
                    {
                        return false;
                    }
                }

                return true;
            }

            // Advances (two columns of 32 bits per word, QueueLayout.MaxColumnCount
            // columns in three words) and group bits, plus the opened-Lock bits and
            // the snapshot groups still waiting with members in the temporary Slot row (D25).
            private readonly struct StateKey : IEquatable<StateKey>
            {
                public readonly ulong Advances0;
                public readonly ulong Advances1;
                public readonly ulong Advances2;
                public readonly ulong Groups;
                public readonly ulong Locks;
                public readonly ulong Temporary;

                public StateKey(ulong advances0, ulong advances1, ulong advances2, ulong groups, ulong locks, ulong temporary)
                {
                    Advances0 = advances0;
                    Advances1 = advances1;
                    Advances2 = advances2;
                    Groups = groups;
                    Locks = locks;
                    Temporary = temporary;
                }

                public StateKey WithGroups(ulong groups) => new StateKey(Advances0, Advances1, Advances2, groups, Locks, Temporary);

                public StateKey WithGroups(ulong groups, ulong temporary) => new StateKey(Advances0, Advances1, Advances2, groups, Locks, temporary);

                public bool Equals(StateKey other) =>
                    Advances0 == other.Advances0 && Advances1 == other.Advances1 && Advances2 == other.Advances2
                    && Groups == other.Groups && Locks == other.Locks && Temporary == other.Temporary;

                public override bool Equals(object obj) => obj is StateKey other && Equals(other);

                public override int GetHashCode()
                {
                    unchecked
                    {
                        var hash = Advances0.GetHashCode();
                        hash = hash * 31 + Advances1.GetHashCode();
                        hash = hash * 31 + Advances2.GetHashCode();
                        hash = hash * 31 + Groups.GetHashCode();
                        hash = hash * 31 + Locks.GetHashCode();
                        return hash * 31 + Temporary.GetHashCode();
                    }
                }
            }

            private readonly struct GroupRef
            {
                public readonly int BaseIndex;
                public readonly int Column;
                public readonly int Row;
                public readonly int Size;
                public readonly bool HasProgress;

                public GroupRef(int baseIndex, int column, int row, int size, bool hasProgress)
                {
                    BaseIndex = baseIndex;
                    Column = column;
                    Row = row;
                    Size = size;
                    HasProgress = hasProgress;
                }
            }

            private readonly struct CellInfo
            {
                public const int NoLink = -1;

                public readonly int LinkId;
                public readonly int Size;
                public readonly int FirstColumn;
                public readonly int FirstRow;

                // Some member of the cell's group will ride with Ammo: not at 0, not a Hammer (D40, D56).
                public readonly bool HasAmmo;
                public readonly bool ProgressBefore;
                public readonly bool ProgressAfter;
                public readonly bool IsZero;
                public readonly int LockBit;

                public CellInfo(int linkId, int size, int firstColumn, int firstRow, bool hasAmmo, bool progressBefore, bool progressAfter, bool isZero, int lockBit)
                {
                    LinkId = linkId;
                    Size = size;
                    FirstColumn = firstColumn;
                    FirstRow = firstRow;
                    HasAmmo = hasAmmo;
                    ProgressBefore = progressBefore;
                    ProgressAfter = progressAfter;
                    IsZero = isZero;
                    LockBit = lockBit;
                }

                // Whether a member with Ammo can hit an exposed Color under the given Plank state.
                public bool Progress(bool isPlankBroken) => isPlankBroken ? ProgressAfter : ProgressBefore;
            }
        }
    }
}
