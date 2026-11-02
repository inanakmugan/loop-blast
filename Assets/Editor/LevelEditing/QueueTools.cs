using System;
using System.Collections.Generic;
using LoopBlast.Core;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// Queue operations for <see cref="DraftEditor.Apply"/>. Positions are
    /// (column, row) with row 0 the front. A bad position, Color or Ammo throws
    /// so the step rolls back. After every change link ids are renumbered
    /// 0..n-1 in (column, row) order of each group's first member, and a group
    /// left with one member is unlinked, so files stay stable and the draft
    /// never holds a link the Core model rejects for size.
    /// </summary>
    public static class QueueTools
    {
        /// <summary>
        /// Sets the number of columns within the <see cref="QueueLayout"/> limits.
        /// When shrinking, the removed columns' Shooters, column by column and
        /// front to back, are dealt round-robin onto the ends of the remaining
        /// columns starting at column 0; hidden flags and links are kept.
        /// </summary>
        public static void SetColumnCount(LevelDraft draft, int columnCount)
        {
            RequireDraft(draft);
            if (columnCount < QueueLayout.MinColumnCount || columnCount > QueueLayout.MaxColumnCount)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(columnCount), columnCount, $"Queue column count must be {QueueLayout.MinColumnCount}..{QueueLayout.MaxColumnCount}.");
            }

            var columns = draft.ColumnList;
            while (columns.Count < columnCount)
            {
                columns.Add(new List<DraftShooter>());
            }

            var moved = new List<DraftShooter>();
            while (columns.Count > columnCount)
            {
                moved.AddRange(columns[columnCount]);
                columns.RemoveAt(columnCount);
            }

            for (var i = 0; i < moved.Count; i++)
            {
                columns[i % columnCount].Add(moved[i]);
            }

            NormalizeLinks(draft);
        }

        /// <summary>
        /// True when one more column fits under <see cref="QueueLayout.MaxColumnCount"/>,
        /// i.e. when <see cref="SetColumnCount"/> with ColumnCount + 1 would succeed.
        /// </summary>
        public static bool CanAddColumn(LevelDraft draft)
        {
            RequireDraft(draft);
            return draft.ColumnCount < QueueLayout.MaxColumnCount;
        }

        /// <summary>Inserts an unlinked Shooter at (column, row), pushing that row and the ones behind it back; row may equal the column length.</summary>
        public static void Insert(LevelDraft draft, int column, int row, int color, int ammo, bool hidden = false)
        {
            RequireColumn(draft, column);
            RequireColor(draft, color);
            RequireAmmo(ammo);
            var shooters = draft.ColumnList[column];
            if (row < 0 || row > shooters.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(row), row, $"Column {column} accepts rows 0..{shooters.Count}.");
            }

            shooters.Insert(row, new DraftShooter(color, ammo, hidden));
            NormalizeLinks(draft);
        }

        /// <summary>True when the queue has more than <see cref="QueueLayout.MinColumnCount"/> columns, so one can be deleted.</summary>
        public static bool CanDeleteColumn(LevelDraft draft)
        {
            RequireDraft(draft);
            return draft.ColumnCount > QueueLayout.MinColumnCount;
        }

        /// <summary>
        /// Deletes <paramref name="column"/> with every Shooter in it; the columns
        /// to its right move one to the left. The Shooters are removed, not spread
        /// onto other columns, so the validator shows the Ammo they took away.
        /// Links follow the same rule as <see cref="Remove"/>: a group keeps its
        /// remaining members and dissolves when only one is left. Throws for a
        /// column outside the queue or when it is the last column.
        /// </summary>
        public static void DeleteColumn(LevelDraft draft, int column)
        {
            RequireColumn(draft, column);
            if (!CanDeleteColumn(draft))
            {
                throw new InvalidOperationException($"The queue needs at least {QueueLayout.MinColumnCount} column; the last column cannot be deleted.");
            }

            draft.ColumnList.RemoveAt(column);
            NormalizeLinks(draft);
        }

        /// <summary>Removes the Shooter at (column, row); the ones behind it move up.</summary>
        public static void Remove(LevelDraft draft, int column, int row)
        {
            RequireCell(draft, column, row);
            draft.ColumnList[column].RemoveAt(row);
            NormalizeLinks(draft);
        }

        /// <summary>
        /// Moves a Shooter, keeping its flags and link. <paramref name="toRow"/>
        /// is a row of the target column after the Shooter has left its place.
        /// </summary>
        public static void Move(LevelDraft draft, int fromColumn, int fromRow, int toColumn, int toRow)
        {
            RequireCell(draft, fromColumn, fromRow);
            RequireColumn(draft, toColumn);
            var shooter = draft.ColumnList[fromColumn][fromRow];
            draft.ColumnList[fromColumn].RemoveAt(fromRow);
            var target = draft.ColumnList[toColumn];
            if (toRow < 0 || toRow > target.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(toRow), toRow, $"Column {toColumn} accepts rows 0..{target.Count}.");
            }

            target.Insert(toRow, shooter);
            NormalizeLinks(draft);
        }

        /// <summary>Palette index a Hammer turned back into a Shooter gets (Module 25).</summary>
        public const int UnhammeredColor = 0;

        /// <summary>Ammo a Hammer turned back into a Shooter gets (Module 25): one Ammo unit.</summary>
        public const int UnhammeredAmmo = LevelValidator.AmmoUnit;

        /// <summary>
        /// Turns the cell at (column, row) into a Hammer (D56) or back into a
        /// Shooter. A Hammer has no Color or Ammo and is never Hidden, Locked or
        /// linked, so those are cleared in the same step (a link left with one
        /// member dissolves); a Tube cannot become a Hammer. Turning a Hammer back
        /// gives palette Color <see cref="UnhammeredColor"/> with
        /// <see cref="UnhammeredAmmo"/>. Returns a note naming what was cleared, or
        /// null. A no-op when the cell already is what was asked.
        /// </summary>
        public static string SetHammer(LevelDraft draft, int column, int row, bool isHammer)
        {
            RequireCell(draft, column, row);
            var shooter = draft.ColumnList[column][row];
            if (shooter.IsHammer == isHammer)
            {
                return null;
            }

            if (!isHammer)
            {
                RequireColor(draft, UnhammeredColor);
                draft.ColumnList[column][row] = new DraftShooter(UnhammeredColor, UnhammeredAmmo);
                return null;
            }

            RequireNotTube(draft, column, row, "Hammer");
            var cleared = new List<string>();
            if (shooter.Hidden)
            {
                cleared.Add("Hidden");
            }

            if (shooter.IsLocked)
            {
                cleared.Add("Locked");
            }

            if (shooter.LinkId.HasValue)
            {
                cleared.Add("link");
            }

            draft.ColumnList[column][row] = DraftShooter.Hammer();
            NormalizeLinks(draft);
            return cleared.Count == 0
                ? null
                : $"Hammer: {string.Join(" and ", cleared)} cleared (a Hammer cannot be hidden, locked or linked).";
        }

        /// <summary>Changes the Color of the Shooter at (column, row).</summary>
        public static void SetColor(LevelDraft draft, int column, int row, int color)
        {
            RequireCell(draft, column, row);
            RequireNotHammer(draft, column, row, "Color");
            RequireColor(draft, color);
            draft.ColumnList[column][row] = draft.ColumnList[column][row].WithColor(color);
        }

        /// <summary>
        /// Changes the Ammo of the Shooter at (column, row). Ammo must be above
        /// 0; a value that is not a multiple of 10 is allowed and left to the validator.
        /// </summary>
        public static void SetAmmo(LevelDraft draft, int column, int row, int ammo)
        {
            RequireCell(draft, column, row);
            RequireNotHammer(draft, column, row, "Ammo");
            RequireAmmo(ammo);
            draft.ColumnList[column][row] = draft.ColumnList[column][row].WithAmmo(ammo);
        }

        /// <summary>
        /// Marks the Shooter at (column, row) as a Surprise Shooter or not. A
        /// Locked Shooter cannot be hidden (D35), so hiding one clears Locked in
        /// the same step. Returns a note for the message line naming what was
        /// cleared, or null when nothing was.
        /// </summary>
        public static string SetHidden(LevelDraft draft, int column, int row, bool hidden)
        {
            RequireCell(draft, column, row);
            if (hidden)
            {
                RequireNotTube(draft, column, row, "Hidden");
                RequireNotHammer(draft, column, row, "Hidden");
            }

            var shooter = draft.ColumnList[column][row];
            string note = null;
            if (hidden && shooter.IsLocked)
            {
                shooter = shooter.WithLocked(false);
                note = "Hidden: Locked cleared (a locked Shooter cannot be hidden).";
            }

            draft.ColumnList[column][row] = shooter.WithHidden(hidden);
            return note;
        }

        /// <summary>
        /// Puts a Lock on the Shooter at (column, row) or takes it off. A Locked
        /// Shooter is neither Hidden nor Linked (D35), so locking clears Hidden
        /// and takes the Shooter out of its link (a pair left with one member
        /// dissolves) in the same step. Returns a note for the message line
        /// naming what was cleared, or null when nothing was.
        /// </summary>
        public static string SetLocked(LevelDraft draft, int column, int row, bool isLocked)
        {
            RequireCell(draft, column, row);
            if (isLocked)
            {
                RequireNotTube(draft, column, row, "Locked");
                RequireNotHammer(draft, column, row, "Locked");
            }

            var shooter = draft.ColumnList[column][row];
            string note = null;
            if (isLocked)
            {
                var wasHidden = shooter.Hidden;
                var wasLinked = shooter.LinkId.HasValue;
                shooter = shooter.WithHidden(false).WithLinkId(null);
                if (wasHidden && wasLinked)
                {
                    note = "Locked: Hidden and link cleared (a locked Shooter cannot be hidden or linked).";
                }
                else if (wasHidden)
                {
                    note = "Locked: Hidden cleared (a locked Shooter cannot be hidden).";
                }
                else if (wasLinked)
                {
                    note = "Locked: link cleared (a locked Shooter cannot be linked).";
                }
            }

            draft.ColumnList[column][row] = shooter.WithLocked(isLocked);
            NormalizeLinks(draft);
            return note;
        }

        /// <summary>
        /// Links the given cells as one new group. Members leave any group they
        /// were in. Needs at least two distinct existing cells. Whether the
        /// group can ever launch is the validator's and solver's call (D20). A
        /// Locked member loses its Lock in the same step (D35); returns a note
        /// for the message line when that happened, otherwise null.
        /// </summary>
        public static string Link(LevelDraft draft, IReadOnlyList<(int Column, int Row)> cells)
        {
            RequireDraft(draft);
            if (cells == null)
            {
                throw new ArgumentNullException(nameof(cells));
            }

            var distinct = new HashSet<(int, int)>();
            foreach (var cell in cells)
            {
                RequireCell(draft, cell.Column, cell.Row);
                RequireNotTube(draft, cell.Column, cell.Row, "Link");
                RequireNotHammer(draft, cell.Column, cell.Row, "Link");
                distinct.Add((cell.Column, cell.Row));
            }

            if (distinct.Count < 2)
            {
                throw new ArgumentException($"A link needs at least 2 distinct Shooters, got {distinct.Count}.", nameof(cells));
            }

            var freshId = 0;
            foreach (var column in draft.ColumnList)
            {
                foreach (var shooter in column)
                {
                    if (shooter.LinkId.HasValue)
                    {
                        freshId = Math.Max(freshId, shooter.LinkId.Value + 1);
                    }
                }
            }

            var unlocked = 0;
            foreach (var (column, row) in distinct)
            {
                var shooter = draft.ColumnList[column][row];
                if (shooter.IsLocked)
                {
                    shooter = shooter.WithLocked(false);
                    unlocked++;
                }

                draft.ColumnList[column][row] = shooter.WithLinkId(freshId);
            }

            NormalizeLinks(draft);
            if (unlocked == 0)
            {
                return null;
            }

            return unlocked == 1
                ? "Linked: Locked cleared on 1 Shooter (a locked Shooter cannot be linked)."
                : $"Linked: Locked cleared on {unlocked} Shooters (a locked Shooter cannot be linked).";
        }

        /// <summary>Dissolves the group of the Shooter at (column, row), every member included. No-op when it is unlinked.</summary>
        public static void Unlink(LevelDraft draft, int column, int row)
        {
            RequireCell(draft, column, row);
            var linkId = draft.ColumnList[column][row].LinkId;
            if (!linkId.HasValue)
            {
                return;
            }

            foreach (var shooters in draft.ColumnList)
            {
                for (var r = 0; r < shooters.Count; r++)
                {
                    if (shooters[r].LinkId == linkId)
                    {
                        shooters[r] = shooters[r].WithLinkId(null);
                    }
                }
            }

            NormalizeLinks(draft);
        }

        /// <summary>
        /// Turns the ordinary Shooter at (column, row) into a Tube with that
        /// Shooter as its only member (D45); the validator line shows
        /// TubeTooShort until a second is added. A Tube is never hidden, Locked
        /// or linked, so those are cleared in the same step (a pair left with one
        /// member dissolves). Returns a note naming what was cleared, or null.
        /// Throws when the cell already is a Tube.
        /// </summary>
        public static string MakeTube(LevelDraft draft, int column, int row)
        {
            RequireCell(draft, column, row);
            var shooter = draft.ColumnList[column][row];
            if (shooter.IsTube)
            {
                throw new InvalidOperationException($"Column {column}, row {row} is already a Tube.");
            }

            RequireNotHammer(draft, column, row, "Make Tube");

            var cleared = new List<string>();
            if (shooter.Hidden)
            {
                cleared.Add("Hidden");
            }

            if (shooter.IsLocked)
            {
                cleared.Add("Locked");
            }

            if (shooter.LinkId.HasValue)
            {
                cleared.Add("link");
            }

            draft.ColumnList[column][row] = shooter.WithHidden(false).WithLocked(false).WithLinkId(null)
                .WithTube(new[] { new DraftTubeMember(shooter.ColorIndex, shooter.Ammo) });
            NormalizeLinks(draft);
            return cleared.Count == 0
                ? null
                : $"Make Tube: {string.Join(" and ", cleared)} cleared (a Tube cannot be hidden, locked or linked).";
        }

        /// <summary>Appends a copy of the last member to the Tube at (column, row).</summary>
        public static void AddTubeMember(LevelDraft draft, int column, int row)
        {
            var members = TubeMembersAt(draft, column, row);
            members.Add(members[members.Count - 1]);
            SetTube(draft, column, row, members);
        }

        /// <summary>
        /// Removes member <paramref name="index"/> of the Tube at (column, row). A
        /// Tube left with one member turns back into an ordinary cell holding it
        /// (D45); removing the only member of a fresh Tube turns it back too.
        /// </summary>
        public static void RemoveTubeMember(LevelDraft draft, int column, int row, int index)
        {
            var members = TubeMembersAt(draft, column, row);
            RequireMember(members, index);
            if (members.Count == 1)
            {
                draft.ColumnList[column][row] = draft.ColumnList[column][row].WithTube(null);
                return;
            }

            members.RemoveAt(index);
            if (members.Count == 1)
            {
                draft.ColumnList[column][row] = new DraftShooter(members[0].ColorIndex, members[0].Ammo);
                return;
            }

            SetTube(draft, column, row, members);
        }

        /// <summary>
        /// Moves member <paramref name="index"/> of the Tube at (column, row) by
        /// <paramref name="delta"/> places (-1 up toward the shown slot, +1 down).
        /// Throws when it would leave the list.
        /// </summary>
        public static void MoveTubeMember(LevelDraft draft, int column, int row, int index, int delta)
        {
            var members = TubeMembersAt(draft, column, row);
            RequireMember(members, index);
            var target = index + delta;
            if (target < 0 || target >= members.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(delta), delta, $"Tube member {index} cannot move to {target}; the Tube has {members.Count}.");
            }

            var member = members[index];
            members.RemoveAt(index);
            members.Insert(target, member);
            SetTube(draft, column, row, members);
        }

        /// <summary>Changes the Color of member <paramref name="index"/> of the Tube at (column, row).</summary>
        public static void SetTubeMemberColor(LevelDraft draft, int column, int row, int index, int color)
        {
            var members = TubeMembersAt(draft, column, row);
            RequireMember(members, index);
            RequireColor(draft, color);
            members[index] = members[index].WithColor(color);
            SetTube(draft, column, row, members);
        }

        /// <summary>
        /// Changes the Ammo of member <paramref name="index"/> of the Tube at
        /// (column, row). Ammo must be above 0; other values are left to the validator.
        /// </summary>
        public static void SetTubeMemberAmmo(LevelDraft draft, int column, int row, int index, int ammo)
        {
            var members = TubeMembersAt(draft, column, row);
            RequireMember(members, index);
            RequireAmmo(ammo);
            members[index] = members[index].WithAmmo(ammo);
            SetTube(draft, column, row, members);
        }

        /// <summary>Removes every Shooter; the column count stays.</summary>
        public static void Clear(LevelDraft draft)
        {
            RequireDraft(draft);
            foreach (var shooters in draft.ColumnList)
            {
                shooters.Clear();
            }
        }

        /// <summary>
        /// Replaces the whole queue, for example with a <see cref="QueueGenerator"/>
        /// result. Throws for a column count outside the limits, a Color outside
        /// the palette or Ammo of 0 or less.
        /// </summary>
        public static void SetColumns(LevelDraft draft, IReadOnlyList<IReadOnlyList<DraftShooter>> columns)
        {
            RequireDraft(draft);
            if (columns == null)
            {
                throw new ArgumentNullException(nameof(columns));
            }

            if (columns.Count < QueueLayout.MinColumnCount || columns.Count > QueueLayout.MaxColumnCount)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(columns), columns.Count, $"Queue column count must be {QueueLayout.MinColumnCount}..{QueueLayout.MaxColumnCount}.");
            }

            var copy = new List<List<DraftShooter>>();
            foreach (var column in columns)
            {
                var shooters = new List<DraftShooter>();
                foreach (var shooter in column)
                {
                    // A Hammer has no Color or Ammo to check (D56).
                    if (!shooter.IsHammer)
                    {
                        RequireColor(draft, shooter.ColorIndex);
                        RequireAmmo(shooter.Ammo);
                    }

                    shooters.Add(shooter);
                }

                copy.Add(shooters);
            }

            draft.ColumnList.Clear();
            draft.ColumnList.AddRange(copy);
            NormalizeLinks(draft);
        }

        // Renumbers link ids 0..n-1 by each group's first member in (column, row)
        // order and unlinks groups with a single member.
        private static void NormalizeLinks(LevelDraft draft)
        {
            var memberCount = new Dictionary<int, int>();
            var newId = new Dictionary<int, int>();
            foreach (var shooters in draft.ColumnList)
            {
                foreach (var shooter in shooters)
                {
                    if (!shooter.LinkId.HasValue)
                    {
                        continue;
                    }

                    memberCount.TryGetValue(shooter.LinkId.Value, out var count);
                    memberCount[shooter.LinkId.Value] = count + 1;
                }
            }

            foreach (var shooters in draft.ColumnList)
            {
                for (var r = 0; r < shooters.Count; r++)
                {
                    var linkId = shooters[r].LinkId;
                    if (!linkId.HasValue)
                    {
                        continue;
                    }

                    if (memberCount[linkId.Value] < 2)
                    {
                        shooters[r] = shooters[r].WithLinkId(null);
                        continue;
                    }

                    if (!newId.TryGetValue(linkId.Value, out var id))
                    {
                        id = newId.Count;
                        newId.Add(linkId.Value, id);
                    }

                    shooters[r] = shooters[r].WithLinkId(id);
                }
            }
        }

        private static List<DraftTubeMember> TubeMembersAt(LevelDraft draft, int column, int row)
        {
            RequireCell(draft, column, row);
            var shooter = draft.ColumnList[column][row];
            if (!shooter.IsTube)
            {
                throw new InvalidOperationException($"Column {column}, row {row} is not a Tube.");
            }

            return new List<DraftTubeMember>(shooter.TubeMembers);
        }

        private static void SetTube(LevelDraft draft, int column, int row, IReadOnlyList<DraftTubeMember> members) =>
            draft.ColumnList[column][row] = draft.ColumnList[column][row].WithTube(members);

        private static void RequireMember(List<DraftTubeMember> members, int index)
        {
            if (index < 0 || index >= members.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, $"The Tube has members 0..{members.Count - 1}.");
            }
        }

        // D45: a Tube is never hidden, Locked or linked; the window disables those
        // actions on a Tube, and the tools refuse them so the draft never gets there.
        private static void RequireNotTube(LevelDraft draft, int column, int row, string action)
        {
            if (draft.ColumnList[column][row].IsTube)
            {
                throw new InvalidOperationException($"{action}: column {column}, row {row} is a Tube; a Tube cannot be hidden, locked or linked.");
            }
        }

        // D56: a Hammer has no Color or Ammo and is never hidden, Locked, linked or a Tube; the window disables
        // those actions on a Hammer, and the tools refuse them so the draft never gets there.
        private static void RequireNotHammer(LevelDraft draft, int column, int row, string action)
        {
            if (draft.ColumnList[column][row].IsHammer)
            {
                throw new InvalidOperationException(
                    $"{action}: column {column}, row {row} is a Hammer; a Hammer has no Color or Ammo and cannot be hidden, locked, linked or a Tube.");
            }
        }

        private static void RequireDraft(LevelDraft draft)
        {
            if (draft == null)
            {
                throw new ArgumentNullException(nameof(draft));
            }
        }

        private static void RequireColumn(LevelDraft draft, int column)
        {
            RequireDraft(draft);
            if (column < 0 || column >= draft.ColumnCount)
            {
                throw new ArgumentOutOfRangeException(nameof(column), column, $"Queue has columns 0..{draft.ColumnCount - 1}.");
            }
        }

        private static void RequireCell(LevelDraft draft, int column, int row)
        {
            RequireColumn(draft, column);
            var count = draft.ColumnList[column].Count;
            if (row < 0 || row >= count)
            {
                throw new ArgumentOutOfRangeException(nameof(row), row, $"Column {column} has no Shooter at row {row} (it has {count}).");
            }
        }

        private static void RequireColor(LevelDraft draft, int color)
        {
            if (color < 0 || color >= draft.Palette.Count)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(color), color, $"Color index {color} is not in the {draft.Palette.Count}-entry palette.");
            }
        }

        private static void RequireAmmo(int ammo)
        {
            if (ammo <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(ammo), ammo, "Shooter Ammo must be greater than 0.");
            }
        }
    }
}
