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
    /// search already counts as progress, so they add no move.
    /// </summary>
    public static class StallDetector
    {
        private const int AdvanceBits = 5;
        private const int AdvanceMask = (1 << AdvanceBits) - 1;
        private const int GroupBitsOffset = QueueLayout.MaxColumnCount * AdvanceBits;
        private const int MaxResources = 64 - GroupBitsOffset;
        private const int MaxAdvance = AdvanceMask;

        /// <summary>
        /// True when the level in <paramref name="state"/> can no longer make
        /// progress. Pure: reads the state and never changes it. Always false for
        /// a level that is already Won or Lost.
        /// </summary>
        public static bool IsStalled(SimState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (state.Phase == SimPhase.Won || state.Phase == SimPhase.Lost)
            {
                return false;
            }

            return IsStalled(Snapshot.From(state));
        }

        // The search itself, on a snapshot that tests can also build by hand.
        internal static bool IsStalled(Snapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            var search = new Search(snapshot);
            return search.Run();
        }

        /// <summary>One live off-Queue group as the search sees it.</summary>
        internal sealed class SnapshotGroup
        {
            public IReadOnlyList<(ColorId Color, int Ammo)> Members { get; }

            // Pending counts as on the Conveyor: it holds its Trays.
            public bool IsOnConveyor { get; }

            public SnapshotGroup(IReadOnlyList<(ColorId Color, int Ammo)> members, bool isOnConveyor)
            {
                Members = members;
                IsOnConveyor = isOnConveyor;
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
                int boardWidth)
            {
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

                if (trayCount + slotCount > MaxResources)
                {
                    throw new ArgumentException($"Trays + Slots is {trayCount + slotCount}; the stall search supports at most {MaxResources}.", nameof(trayCount));
                }
            }

            public static Snapshot From(SimState state)
            {
                var groups = new List<SnapshotGroup>();
                for (var g = 0; g < state.Groups.Count; g++)
                {
                    var group = state.Groups[g];
                    if (group.MemberCount == 0)
                    {
                        // Every member was removed by Super Shooter (D16).
                        continue;
                    }

                    var first = state.Shooters[group.MemberIds[0]];
                    if (first.Location == ShooterLocation.Gone)
                    {
                        continue;
                    }

                    var members = new (ColorId, int)[group.MemberCount];
                    for (var k = 0; k < group.MemberCount; k++)
                    {
                        var member = state.Shooters[group.MemberIds[k]];
                        members[k] = (member.Color, member.Ammo);
                    }

                    groups.Add(new SnapshotGroup(members, first.Location != ShooterLocation.Parked));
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

                // The Queue as it is now (after any Hand pick, Shuffle or removal),
                // with every front at row 0.
                return new Snapshot(
                    state.TrayCount,
                    state.SlotCount,
                    state.Queue.ToLayout(opening),
                    new int[state.Queue.ColumnCount],
                    groups,
                    ExposureMap.Compute(state.BoardView).ExposedColors,
                    waitingX,
                    state.BoardView.Width);
            }
        }

        // One search run. A state is a ulong: AdvanceBits per Queue column for the
        // launches made during the search, then one bit per live group in
        // canonical order (1 = Conveyor, 0 = Slot). The canonical order is the
        // snapshot's groups, then groups launched during the search by (column,
        // row) of their first member; the advance counts fix that list, so the
        // encoding is unique. Every live member holds a Tray or a Slot, so at
        // most TrayCount + SlotCount groups and launches exist in any state.
        // Alongside it, one bit per Locked cell of the snapshot Queue (in Cells
        // order) marks the Locks a waiting Key has opened. Keys are used in
        // release order, so the number of set bits tells which waiting Keys are
        // left; which Lock a Key opened depends on launch order, not only on the
        // advances, so the bits are part of the state.
        private sealed class Search
        {
            private const int MaxLocks = 64;

            private readonly Snapshot snapshot;
            private readonly HashSet<ColorId> exposed;
            private readonly List<int> baseSizes = new List<int>();
            private readonly List<bool> baseProgress = new List<bool>();
            private readonly List<bool> baseOnConveyor = new List<bool>();
            private readonly Dictionary<(int, int), int> lockBit = new Dictionary<(int, int), int>();
            private readonly List<bool> freeLockColumns = new List<bool>();
            private readonly int columnCount;
            private readonly int[] frontRows;

            public Search(Snapshot snapshot)
            {
                this.snapshot = snapshot;
                exposed = new HashSet<ColorId>(snapshot.ExposedColors);
                columnCount = snapshot.Queue.ColumnCount;
                frontRows = new int[columnCount];

                foreach (var cell in snapshot.Queue.Cells)
                {
                    if (cell.Shooter.IsLocked)
                    {
                        if (lockBit.Count == MaxLocks)
                        {
                            throw new ArgumentException($"The stall search supports at most {MaxLocks} Locked Shooters.", nameof(snapshot));
                        }

                        lockBit.Add((cell.Column, cell.Row), lockBit.Count);
                    }
                }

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
                    var hasProgress = false;
                    for (var k = 0; k < group.Members.Count; k++)
                    {
                        if (group.Members[k].Ammo > 0 && exposed.Contains(group.Members[k].Color))
                        {
                            hasProgress = true;
                        }
                    }

                    baseProgress.Add(hasProgress);
                }
            }

            public bool Run()
            {
                if (!AnyCandidate())
                {
                    return true;
                }

                var rootCore = 0UL;
                for (var g = 0; g < baseSizes.Count; g++)
                {
                    if (baseOnConveyor[g])
                    {
                        if (baseProgress[g])
                        {
                            return false;
                        }

                        rootCore |= 1UL << (GroupBitsOffset + g);
                    }
                }

                var advances = new int[columnCount];
                var root = new StateKey(rootCore, ServeKeys(advances, 0UL));
                var visited = new HashSet<StateKey> { root };
                var frontier = new Queue<StateKey>();
                frontier.Enqueue(root);
                var groupList = new List<GroupRef>();
                var nextAdvances = new int[columnCount];
                var nextList = new List<GroupRef>();

                while (frontier.Count > 0)
                {
                    var state = frontier.Dequeue();
                    var key = state.Core;
                    var locks = state.Locks;
                    Decode(key, advances);
                    BuildGroupList(advances, groupList);

                    var usedTrays = 0;
                    var usedSlots = 0;
                    for (var i = 0; i < groupList.Count; i++)
                    {
                        if (IsOnConveyor(key, i))
                        {
                            usedTrays += groupList[i].Size;
                        }
                        else
                        {
                            usedSlots += groupList[i].Size;
                        }
                    }

                    var freeTrays = snapshot.TrayCount - usedTrays;
                    var freeSlots = snapshot.SlotCount - usedSlots;

                    for (var i = 0; i < groupList.Count; i++)
                    {
                        var bit = 1UL << (GroupBitsOffset + i);
                        if (IsOnConveyor(key, i))
                        {
                            if (groupList[i].Size <= freeSlots)
                            {
                                Visit(new StateKey(key & ~bit, locks), visited, frontier);
                            }
                        }
                        else if (groupList[i].Size <= freeTrays)
                        {
                            if (groupList[i].HasProgress)
                            {
                                return false;
                            }

                            Visit(new StateKey(key | bit, locks), visited, frontier);
                        }
                    }

                    for (var column = 0; column < columnCount; column++)
                    {
                        var members = FrontGroup(column, advances, locks);
                        if (members == null || members.Count > freeTrays)
                        {
                            continue;
                        }

                        if (QueueGroupHasProgress(members))
                        {
                            return false;
                        }

                        Array.Copy(advances, nextAdvances, columnCount);
                        var isTooDeep = false;
                        for (var k = 0; k < members.Count; k++)
                        {
                            if (++nextAdvances[members[k].Column] > MaxAdvance)
                            {
                                isTooDeep = true;
                            }
                        }

                        if (isTooDeep)
                        {
                            continue;
                        }

                        BuildGroupList(nextAdvances, nextList);
                        var nextCore = EncodeAfterLaunch(key, groupList, nextAdvances, nextList, members[0]);
                        Visit(new StateKey(nextCore, ServeKeys(nextAdvances, locks)), visited, frontier);
                    }
                }

                return true;
            }

            // The simulation's serve step (D30, D35) on the search's Queue: each
            // waiting Key still unused, in release order, opens the free
            // front-row Lock nearest by fraction, until no Key or no free Lock is
            // left. Returns the new lock bits.
            private ulong ServeKeys(int[] advances, ulong locks)
            {
                var waiting = snapshot.WaitingKeyX;
                var used = BitCount(locks);
                while (used < waiting.Count)
                {
                    freeLockColumns.Clear();
                    var hasFree = false;
                    for (var column = 0; column < columnCount; column++)
                    {
                        var isFree = TryLockBit(column, advances, out var bitIndex) && (locks & (1UL << bitIndex)) == 0;
                        freeLockColumns.Add(isFree);
                        hasFree |= isFree;
                    }

                    if (!hasFree)
                    {
                        break;
                    }

                    var target = KeyPairing.NearestColumn(waiting[used], snapshot.BoardWidth, freeLockColumns);
                    TryLockBit(target, advances, out var targetBit);
                    locks |= 1UL << targetBit;
                    used++;
                }

                return locks;
            }

            // True when the front cell of column under advances is Locked in the
            // snapshot; bitIndex is its lock bit.
            private bool TryLockBit(int column, int[] advances, out int bitIndex)
            {
                var cell = snapshot.Queue.Get(column, snapshot.FrontIndex[column] + advances[column]);
                bitIndex = -1;
                return cell.HasValue && cell.Value.Shooter.IsLocked && lockBit.TryGetValue((cell.Value.Column, cell.Value.Row), out bitIndex);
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

            private bool AnyCandidate()
            {
                for (var g = 0; g < baseProgress.Count; g++)
                {
                    if (baseProgress[g])
                    {
                        return true;
                    }
                }

                var queue = snapshot.Queue;
                for (var column = 0; column < columnCount; column++)
                {
                    for (var row = snapshot.FrontIndex[column]; row < queue.RowCount(column); row++)
                    {
                        if (exposed.Contains(queue.Get(column, row).Value.Shooter.Color))
                        {
                            return true;
                        }
                    }
                }

                return false;
            }

            // The front group of column under the given advances, or null when the
            // column is empty, its front is a Lock no Key has opened, or the link
            // rule (D20) is not met.
            private IReadOnlyList<QueueCell> FrontGroup(int column, int[] advances, ulong locks)
            {
                var queue = snapshot.Queue;
                var cell = queue.Get(column, snapshot.FrontIndex[column] + advances[column]);
                if (!cell.HasValue)
                {
                    return null;
                }

                if (cell.Value.Shooter.IsLocked && (locks & (1UL << lockBit[(cell.Value.Column, cell.Value.Row)])) == 0)
                {
                    return null;
                }

                for (var c = 0; c < columnCount; c++)
                {
                    frontRows[c] = snapshot.FrontIndex[c] + advances[c];
                }

                var members = MembersOf(cell.Value);
                return QueueRules.IsGroupLaunchable(members, frontRows) ? members : null;
            }

            private IReadOnlyList<QueueCell> MembersOf(QueueCell cell) =>
                cell.LinkId.HasValue ? snapshot.Queue.Links[cell.LinkId.Value] : new[] { cell };

            private bool QueueGroupHasProgress(IReadOnlyList<QueueCell> members)
            {
                for (var k = 0; k < members.Count; k++)
                {
                    if (exposed.Contains(members[k].Shooter.Color))
                    {
                        return true;
                    }
                }

                return false;
            }

            // Snapshot groups first, then search-launched groups in (column, row)
            // order of their first member.
            private void BuildGroupList(int[] advances, List<GroupRef> list)
            {
                list.Clear();
                for (var g = 0; g < baseSizes.Count; g++)
                {
                    list.Add(new GroupRef(g, -1, -1, baseSizes[g], baseProgress[g]));
                }

                var queue = snapshot.Queue;
                for (var column = 0; column < columnCount; column++)
                {
                    var start = snapshot.FrontIndex[column];
                    for (var row = start; row < start + advances[column]; row++)
                    {
                        var cell = queue.Get(column, row).Value;
                        var members = MembersOf(cell);
                        if (members[0].Column != column || members[0].Row != row)
                        {
                            continue;
                        }

                        list.Add(new GroupRef(-1, column, row, members.Count, QueueGroupHasProgress(members)));
                    }
                }
            }

            // Re-lays the group bits for the list after a launch: the new group
            // is inserted on the Conveyor, every other group keeps its bit.
            private static ulong EncodeAfterLaunch(ulong oldKey, List<GroupRef> oldList, int[] nextAdvances, List<GroupRef> nextList, QueueCell first)
            {
                var key = 0UL;
                for (var c = 0; c < nextAdvances.Length; c++)
                {
                    key |= (ulong)nextAdvances[c] << (c * AdvanceBits);
                }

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
                        isOnConveyor = IsOnConveyor(oldKey, oldIndex);
                        oldIndex++;
                    }

                    if (isOnConveyor)
                    {
                        key |= 1UL << (GroupBitsOffset + i);
                    }
                }

                return key;
            }

            private void Decode(ulong key, int[] advances)
            {
                for (var c = 0; c < columnCount; c++)
                {
                    advances[c] = (int)((key >> (c * AdvanceBits)) & AdvanceMask);
                }
            }

            private static bool IsOnConveyor(ulong key, int groupIndex) => ((key >> (GroupBitsOffset + groupIndex)) & 1UL) != 0;

            private static void Visit(StateKey key, HashSet<StateKey> visited, Queue<StateKey> frontier)
            {
                if (visited.Add(key))
                {
                    frontier.Enqueue(key);
                }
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

            // Advances and group bits, plus the opened-Lock bits.
            private readonly struct StateKey : IEquatable<StateKey>
            {
                public readonly ulong Core;
                public readonly ulong Locks;

                public StateKey(ulong core, ulong locks)
                {
                    Core = core;
                    Locks = locks;
                }

                public bool Equals(StateKey other) => Core == other.Core && Locks == other.Locks;

                public override bool Equals(object obj) => obj is StateKey other && Equals(other);

                public override int GetHashCode() => unchecked(Core.GetHashCode() * 31 + Locks.GetHashCode());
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
        }
    }
}
