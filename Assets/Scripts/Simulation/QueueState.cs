using System;
using System.Collections.Generic;
using LoopBlast.Core;

namespace LoopBlast.Simulation
{
    /// <summary>
    /// The Queue during play: per column an ordered list of
    /// <see cref="QueueEntry"/>, front at index 0. Launching and Hand picks take
    /// entries out and the column closes up; Shuffle reorders them. Links refer
    /// to entries, so a link keeps its members wherever they are. Whether a
    /// front group can launch is <see cref="QueueRules.IsGroupLaunchable"/> on
    /// the entries' current positions (D20, MECHANICS 5.2). An entry is revealed
    /// once it has been the front of its column (5.1). After every change the
    /// Queue settles (D40): an unlinked, unlocked front entry with 0 Ammo
    /// vanishes, and a link group whose members are all at 0 vanishes whole
    /// once it is launchable. A linked entry at 0 never leaves its link on its
    /// own; a launch of its group drops it.
    /// </summary>
    public sealed class QueueState
    {
        private static readonly IReadOnlyList<QueueCell> NoCells = Array.AsReadOnly(new QueueCell[0]);

        private readonly List<QueueEntry>[] columns;
        private readonly IReadOnlyList<QueueEntry>[] readOnlyColumns;
        private readonly List<QueueEntry> entries = new List<QueueEntry>();
        private readonly Dictionary<int, List<QueueEntry>> links = new Dictionary<int, List<QueueEntry>>();
        private readonly int[] frontRows;
        private readonly IReadOnlyList<QueueCell>[] frontGroups;

        // R6: per-change scratch, cleared before each use; Queue changes never nest.
        private readonly bool[] isChangedScratch;
        private readonly bool[] isTakenScratch;
        private readonly int[] firstMovedRows;
        private readonly List<QueueEntry> settleGroup = new List<QueueEntry>();

        /// <summary>Number of columns.</summary>
        public int ColumnCount => columns.Length;

        /// <summary>Shooters still in the Queue, entries at 0 Ammo and every Shooter inside a Tube included; Hammers are not Shooters (D56).</summary>
        public int Remaining
        {
            get
            {
                var count = 0;
                for (var i = 0; i < entries.Count; i++)
                {
                    if (!entries[i].IsHammer)
                    {
                        count += 1 + entries[i].InsideCount;
                    }
                }

                return count;
            }
        }

        /// <summary>Hammers still in the Queue (D56); each will leave and land on the Plank.</summary>
        public int HammerCount
        {
            get
            {
                var count = 0;
                for (var i = 0; i < entries.Count; i++)
                {
                    if (entries[i].IsHammer)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>
        /// Shooters that will still ride (D40): entries with Ammo, those at 0
        /// in a link group that has Ammo left, which launch with it on a Tray of
        /// their own, and every Shooter inside a Tube with Ammo (D45). The
        /// Finale rule counts these; the other entries at 0 only wait to vanish,
        /// and Tube Shooters at 0 are skipped.
        /// </summary>
        public int RemainingToRide
        {
            get
            {
                var count = 0;
                for (var i = 0; i < entries.Count; i++)
                {
                    var entry = entries[i];
                    if (entry.IsHammer)
                    {
                        // Hammers are not Shooters and never ride (D56).
                        continue;
                    }

                    if (entry.Ammo > 0 || (entry.LinkId.HasValue && !IsAllZero(links[entry.LinkId.Value])))
                    {
                        count++;
                    }

                    for (var k = 0; k < entry.InsideCount; k++)
                    {
                        if (entry.InsideAmmo(k) > 0)
                        {
                            count++;
                        }
                    }
                }

                return count;
            }
        }

        /// <summary>Every entry still in the Queue, in Id order.</summary>
        public IReadOnlyList<QueueEntry> Entries { get; }

        /// <summary>
        /// Builds the play Queue from <paramref name="layout"/>. Entries at the
        /// front of their column start revealed; the simulation reports hidden
        /// ones in its initial events.
        /// </summary>
        public QueueState(QueueLayout layout)
        {
            if (layout == null)
            {
                throw new ArgumentNullException(nameof(layout));
            }

            columns = new List<QueueEntry>[layout.ColumnCount];
            readOnlyColumns = new IReadOnlyList<QueueEntry>[layout.ColumnCount];
            frontRows = new int[layout.ColumnCount];
            frontGroups = new IReadOnlyList<QueueCell>[layout.ColumnCount];
            isChangedScratch = new bool[layout.ColumnCount];
            isTakenScratch = new bool[layout.ColumnCount];
            firstMovedRows = new int[layout.ColumnCount];
            for (var column = 0; column < columns.Length; column++)
            {
                columns[column] = new List<QueueEntry>();
                readOnlyColumns[column] = columns[column].AsReadOnly();
            }

            // Cells are sorted by column, then row, so each column fills in order
            // and every link list is sorted the same way.
            for (var i = 0; i < layout.Cells.Count; i++)
            {
                var entry = new QueueEntry(i, layout.Cells[i]);
                entries.Add(entry);
                columns[entry.Column].Add(entry);
                if (entry.LinkId.HasValue)
                {
                    if (!links.TryGetValue(entry.LinkId.Value, out var members))
                    {
                        members = new List<QueueEntry>();
                        links.Add(entry.LinkId.Value, members);
                    }

                    members.Add(entry);
                }
            }

            for (var column = 0; column < columns.Length; column++)
            {
                if (columns[column].Count > 0)
                {
                    columns[column][0].IsRevealed = true;
                }
            }

            Entries = entries.AsReadOnly();
        }

        /// <summary>Entries in <paramref name="column"/>; throws for a column outside the Queue.</summary>
        public int RowCount(int column)
        {
            RequireColumn(column);
            return columns[column].Count;
        }

        /// <summary>The entries of <paramref name="column"/>, front first.</summary>
        public IReadOnlyList<QueueEntry> Column(int column)
        {
            RequireColumn(column);
            return readOnlyColumns[column];
        }

        /// <summary>The entry at (column, row), or null when there is none. Never throws.</summary>
        public QueueEntry EntryAt(int column, int row)
        {
            if (column < 0 || column >= columns.Length || row < 0 || row >= columns[column].Count)
            {
                return null;
            }

            return columns[column][row];
        }

        /// <summary>The selectable entry of <paramref name="column"/>, or null when the column is empty.</summary>
        public QueueEntry Front(int column)
        {
            RequireColumn(column);
            return columns[column].Count > 0 ? columns[column][0] : null;
        }

        /// <summary>
        /// <paramref name="entry"/> and its link members, sorted by column then
        /// row, or just the entry when it is unlinked. A copy: later Queue changes
        /// do not alter it.
        /// </summary>
        public IReadOnlyList<QueueEntry> GroupOf(QueueEntry entry)
        {
            if (entry == null)
            {
                throw new ArgumentNullException(nameof(entry));
            }

            return Array.AsReadOnly(entry.LinkId.HasValue ? links[entry.LinkId.Value].ToArray() : new[] { entry });
        }

        // As GroupOf, into the caller's reused list (R6): cleared, then filled.
        internal void FillGroup(QueueEntry entry, List<QueueEntry> into)
        {
            into.Clear();
            if (entry.LinkId.HasValue)
            {
                into.AddRange(links[entry.LinkId.Value]);
            }
            else
            {
                into.Add(entry);
            }
        }

        /// <summary>
        /// The front entry of <paramref name="column"/> together with its link
        /// members (sorted by column, then row) as cells at their current
        /// positions, or just the front cell when it is unlinked; empty when the
        /// column is empty. Cached until the Queue next changes.
        /// </summary>
        public IReadOnlyList<QueueCell> FrontGroup(int column)
        {
            RequireColumn(column);
            if (frontGroups[column] != null)
            {
                return frontGroups[column];
            }

            var front = columns[column].Count > 0 ? columns[column][0] : null;
            IReadOnlyList<QueueCell> group;
            if (front == null)
            {
                group = NoCells;
            }
            else if (front.LinkId.HasValue)
            {
                var members = links[front.LinkId.Value];
                var cells = new QueueCell[members.Count];
                for (var k = 0; k < cells.Length; k++)
                {
                    cells[k] = members[k].ToCell();
                }

                group = Array.AsReadOnly(cells);
            }
            else
            {
                group = Array.AsReadOnly(new[] { front.ToCell() });
            }

            frontGroups[column] = group;
            return group;
        }

        /// <summary>
        /// True when the column has a front Shooter that is not Locked and its
        /// group passes <see cref="QueueRules.IsGroupLaunchable"/> for the current
        /// positions. Policies and the view ask this, so a Locked front or a
        /// Hammer front (D56) is never offered.
        /// </summary>
        public bool IsFrontGroupLaunchable(int column)
        {
            var front = Front(column);
            return front != null && !front.IsLocked && !front.IsHammer && QueueRules.IsGroupLaunchable(FrontGroup(column), frontRows);
        }

        /// <summary>Entries Shuffle may move: every entry that is neither linked, Locked, a Tube nor a Hammer (D17, D36, D41, D56).</summary>
        public int MovableCount
        {
            get
            {
                var count = 0;
                for (var i = 0; i < entries.Count; i++)
                {
                    if (IsMovable(entries[i]))
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>Locked entries still in the Queue, wherever they are.</summary>
        public int LockedCount
        {
            get
            {
                var count = 0;
                for (var i = 0; i < entries.Count; i++)
                {
                    if (entries[i].IsLocked)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        // Takes the given entries out of the Queue and closes up their columns,
        // then settles (see Settle). Groups always leave whole. A Tube
        // with a Shooter with Ammo still inside stays in its cell and shows that
        // Shooter instead (D41, D45). Adds each affected column once, in
        // ascending order, to changedColumns; each entry that vanished while
        // settling to vanished, in removal order; each Tube that showed its next
        // Shooter to advanced (when given), in order; and each entry that is now
        // the unrevealed front of its column to revealed, in column order.
        internal void Remove(
            IReadOnlyList<QueueEntry> removed, List<int> changedColumns, List<QueueEntry> revealed, List<QueueEntry> vanished,
            List<QueueEntry> advanced = null)
        {
            var isChanged = isChangedScratch;
            Array.Clear(isChanged, 0, isChanged.Length);
            ClearFirstMovedRows();
            TakeOut(removed, isChanged, advanced, false);
            SettleFronts(isChanged, vanished, advanced);
            Finish(isChanged, changedColumns, revealed);
        }

        /// <summary>
        /// The first row of <paramref name="column"/> whose entries moved up in
        /// the last Remove, Settle or Shuffle that changed the column (R4): the
        /// topmost row taken out of it, so every entry now at that row or behind
        /// it closed up; the column's entry count when only its last entries
        /// left. Kept in a fixed array, valid until the next Queue change.
        /// </summary>
        internal int FirstMovedRow(int column)
        {
            RequireColumn(column);
            return firstMovedRows[column];
        }

        private void ClearFirstMovedRows()
        {
            for (var column = 0; column < firstMovedRows.Length; column++)
            {
                firstMovedRows[column] = int.MaxValue;
            }
        }

        // D40: while some column's front entry has 0 Ammo and no Lock, it
        // vanishes when it is unlinked. A linked entry at 0 keeps its cell and
        // its link: its group vanishes whole only when every member is at 0 and
        // the group is launchable (D20), and a group with Ammo left waits for a
        // launch, which drops its 0 members. Columns close up and the check
        // repeats. Hidden entries that vanish are never revealed. A Tube whose
        // shown Shooter vanishes shows its next one (D45). Reports like Remove;
        // adds nothing when no front can vanish.
        internal void Settle(List<int> changedColumns, List<QueueEntry> revealed, List<QueueEntry> vanished, List<QueueEntry> advanced = null)
        {
            var isChanged = isChangedScratch;
            Array.Clear(isChanged, 0, isChanged.Length);
            ClearFirstMovedRows();
            SettleFronts(isChanged, vanished, advanced);
            Finish(isChanged, changedColumns, revealed);
        }

        // Super Shooter's deduction (D40); the caller settles afterwards.
        internal void SetAmmo(QueueEntry entry, int ammo)
        {
            entry.Ammo = ammo;
            Invalidate();
        }

        // Super Shooter's deduction from a Shooter inside a Tube (D45); the caller settles afterwards.
        internal void SetInsideAmmo(QueueEntry entry, int index, int ammo)
        {
            entry.SetInsideAmmo(index, ammo);
            Invalidate();
        }

        private void SettleFronts(bool[] isChanged, List<QueueEntry> vanished, List<QueueEntry> advanced)
        {
            var group = settleGroup;
            var isFound = true;
            while (isFound)
            {
                isFound = false;
                for (var column = 0; column < columns.Length; column++)
                {
                    var front = columns[column].Count > 0 ? columns[column][0] : null;
                    // A Hammer has no Ammo but never vanishes: it leaves by flying (D56).
                    if (front == null || front.Ammo > 0 || front.IsLocked || front.IsHammer)
                    {
                        continue;
                    }

                    group.Clear();
                    if (front.LinkId.HasValue)
                    {
                        var members = links[front.LinkId.Value];
                        if (!IsAllZero(members) || !QueueRules.IsGroupLaunchable(FrontGroup(column), frontRows))
                        {
                            continue;
                        }

                        group.AddRange(members);
                    }
                    else
                    {
                        group.Add(front);
                    }

                    // L2: a Tube that shows its next Shooter stays in the Queue, so its
                    // entry gets only TubeAdvanced, never ShooterRemoved.
                    if (group.Count != 1 || !group[0].HasInsideWithAmmo)
                    {
                        vanished.AddRange(group);
                    }

                    TakeOut(group, isChanged, advanced, true);
                    isFound = true;
                }
            }
        }

        private static bool IsAllZero(List<QueueEntry> members)
        {
            for (var k = 0; k < members.Count; k++)
            {
                if (members[k].Ammo > 0)
                {
                    return false;
                }
            }

            return true;
        }

        // Removes entries and renumbers the changed columns. A Tube that still
        // holds a Shooter with Ammo shows it in the same cell instead and its
        // column does not change (D41). Groups leave whole (launch, or the
        // all-0 vanish), so a link is never left with one member. isVanish: the
        // entries leave at 0 Ammo (D40), so a Tube that advances records the
        // Shooter that vanished for its TubeAdvanced (R4). Each removed entry's
        // row lowers its column's first moved row.
        private void TakeOut(IReadOnlyList<QueueEntry> removed, bool[] isChanged, List<QueueEntry> advanced, bool isVanish)
        {
            var isTaken = isTakenScratch;
            Array.Clear(isTaken, 0, isTaken.Length);
            for (var i = 0; i < removed.Count; i++)
            {
                var entry = removed[i];
                var leavingColor = entry.Shooter.Color;
                if (entry.TryAdvanceTube())
                {
                    entry.SetTubeAdvance(isVanish ? leavingColor : (ColorId?)null);
                    advanced?.Add(entry);
                    continue;
                }

                if (!columns[entry.Column].Remove(entry))
                {
                    throw new InvalidOperationException($"Queue entry {entry.Id} is not in column {entry.Column}.");
                }

                if (entry.Row < firstMovedRows[entry.Column])
                {
                    firstMovedRows[entry.Column] = entry.Row;
                }

                entries.Remove(entry);
                isChanged[entry.Column] = true;
                isTaken[entry.Column] = true;
                if (entry.LinkId.HasValue)
                {
                    var members = links[entry.LinkId.Value];
                    members.Remove(entry);
                    if (members.Count == 0)
                    {
                        links.Remove(entry.LinkId.Value);
                    }
                }
            }

            for (var column = 0; column < columns.Length; column++)
            {
                if (isTaken[column])
                {
                    Renumber(column);
                }
            }

            Invalidate();
        }

        private void Finish(bool[] isChanged, List<int> changedColumns, List<QueueEntry> revealed)
        {
            for (var column = 0; column < columns.Length; column++)
            {
                if (isChanged[column])
                {
                    changedColumns.Add(column);
                    if (firstMovedRows[column] > columns[column].Count)
                    {
                        firstMovedRows[column] = columns[column].Count;
                    }
                }
            }

            RevealFronts(revealed);
            Invalidate();
        }

        // Shows a hidden entry's Color and Ammo (Hand pick).
        internal void Reveal(QueueEntry entry) => entry.IsRevealed = true;

        // A Key arrived: the entry is no longer Locked (D35). The caller settles,
        // since an opened entry at 0 Ammo vanishes (D40).
        internal void Unlock(QueueEntry entry)
        {
            entry.IsLocked = false;
            Invalidate();
        }

        // Permutes every movable entry across the movable positions with a
        // Fisher-Yates pass on rng, both taken in (column, row) order. An identity
        // result is replaced by a rotation by one, so an accepted Shuffle always
        // moves something. Column lengths, linked entries and Locked entries
        // never change (D36); neither do Tubes and their contents (D41). Entries
        // at 0 Ammo take part; one that lands in the front row vanishes as the
        // Queue settles (D40), reported like Remove.
        internal void Shuffle(
            Random rng, List<ShuffleMove> moves, List<int> changedColumns, List<QueueEntry> revealed, List<QueueEntry> vanished,
            List<QueueEntry> advanced = null)
        {
            var movable = new List<QueueEntry>();
            for (var column = 0; column < columns.Length; column++)
            {
                for (var row = 0; row < columns[column].Count; row++)
                {
                    if (IsMovable(columns[column][row]))
                    {
                        movable.Add(columns[column][row]);
                    }
                }
            }

            var count = movable.Count;
            var target = new int[count];
            for (var k = 0; k < count; k++)
            {
                target[k] = k;
            }

            for (var i = count - 1; i > 0; i--)
            {
                var j = rng.Next(i + 1);
                (target[i], target[j]) = (target[j], target[i]);
            }

            var isIdentity = true;
            for (var k = 0; k < count; k++)
            {
                if (target[k] != k)
                {
                    isIdentity = false;
                    break;
                }
            }

            if (isIdentity)
            {
                for (var k = 0; k < count; k++)
                {
                    target[k] = (k + 1) % count;
                }
            }

            var fromColumn = new int[count];
            var fromRow = new int[count];
            for (var k = 0; k < count; k++)
            {
                fromColumn[k] = movable[k].Column;
                fromRow[k] = movable[k].Row;
            }

            for (var k = 0; k < count; k++)
            {
                var entry = movable[k];
                var toColumn = fromColumn[target[k]];
                var toRow = fromRow[target[k]];
                entry.Column = toColumn;
                entry.Row = toRow;
                columns[toColumn][toRow] = entry;
                moves.Add(new ShuffleMove(entry.Id, fromColumn[k], fromRow[k], toColumn, toRow));
            }

            Invalidate();
            Settle(changedColumns, revealed, vanished, advanced);
        }

        // The current Queue as a layout with every front at row 0, for the stall
        // search (which works on an immutable layout and front indices). Entries
        // whose id is in openingEntryIds (a Key is flying to them) are written
        // unlocked: their Lock is as good as open (D36). A Tube is written as
        // one ordinary cell per Shooter, the shown one first, on consecutive
        // rows of its column, and the rows behind it move back: its Shooters
        // come out one launch at a time while the cells behind wait, which is
        // exactly how a column of ordinary cells advances (D41). When given,
        // zeroCells receives the (column, row) of every written cell at 0 Ammo,
        // in these expanded rows, so Tube Shooters at 0 are skipped like
        // unlinked entries at 0 (D45).
        internal QueueLayout ToLayout(ICollection<int> openingEntryIds = null, List<(int Column, int Row)> zeroCells = null)
        {
            var cells = new List<QueueCell>(entries.Count);
            for (var column = 0; column < columns.Length; column++)
            {
                var row = 0;
                foreach (var entry in columns[column])
                {
                    var cell = entry.ToCell();
                    var shooter = cell.Shooter;
                    if (shooter.IsLocked && openingEntryIds != null && openingEntryIds.Contains(entry.Id))
                    {
                        shooter = shooter.WithLocked(false);
                    }

                    cells.Add(new QueueCell(column, row, shooter, cell.LinkId));
                    if (entry.Ammo == 0 && !entry.IsHammer)
                    {
                        zeroCells?.Add((column, row));
                    }

                    row++;
                    for (var k = 0; k < entry.InsideCount; k++)
                    {
                        cells.Add(new QueueCell(column, row, entry.InsideShooter(k), null));
                        if (entry.InsideAmmo(k) == 0)
                        {
                            zeroCells?.Add((column, row));
                        }

                        row++;
                    }
                }
            }

            return new QueueLayout(columns.Length, cells);
        }

        // A Tube stays in its cell with its contents in order (D41); once its
        // last Shooter is out it is an ordinary entry and moves again. Hammers
        // keep their cells: they are the plan the player reads (D56).
        private static bool IsMovable(QueueEntry entry) => !entry.LinkId.HasValue && !entry.IsLocked && !entry.IsTube && !entry.IsHammer;

        private void Renumber(int column)
        {
            var list = columns[column];
            for (var row = 0; row < list.Count; row++)
            {
                list[row].Row = row;
            }
        }

        private void RevealFronts(List<QueueEntry> revealed)
        {
            for (var column = 0; column < columns.Length; column++)
            {
                if (columns[column].Count > 0 && !columns[column][0].IsRevealed)
                {
                    columns[column][0].IsRevealed = true;
                    revealed.Add(columns[column][0]);
                }
            }
        }

        private void Invalidate()
        {
            for (var column = 0; column < frontGroups.Length; column++)
            {
                frontGroups[column] = null;
            }
        }

        private void RequireColumn(int column)
        {
            if (column < 0 || column >= columns.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(column), column, $"Queue has columns 0..{columns.Length - 1}.");
            }
        }
    }
}
