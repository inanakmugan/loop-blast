using System;
using System.Collections.Generic;
using System.Text;
using static System.FormattableString;

namespace LoopBlast.Core
{
    /// <summary>
    /// Checks the gameplay invariants of MECHANICS section 2 and the level format
    /// limits, so that broken levels are rejected at load time rather than
    /// discovered in play. Reports every violation it finds; never throws for a
    /// constructed <see cref="LevelData"/>. Errors come in a fixed order (rule
    /// order below, colors by id, queue cells by column then row, links by id).
    /// </summary>
    public static class LevelValidator
    {
        /// <summary>Summed queue Ammo of a Color differs from its Cube count (I1).</summary>
        public const string AmmoMismatch = "AmmoMismatch";

        /// <summary>A Color's Cube count is not a multiple of <see cref="AmmoUnit"/> (I1a).</summary>
        public const string CubeCountNotMultipleOf10 = "CubeCountNotMultipleOf10";

        /// <summary>A queue Shooter's Ammo is not a multiple of <see cref="AmmoUnit"/>.</summary>
        public const string AmmoNotMultipleOf10 = "AmmoNotMultipleOf10";

        /// <summary>A palette Color has no Cubes and no Shooters.</summary>
        public const string UnusedColor = "UnusedColor";

        /// <summary>The board has no Cubes.</summary>
        public const string EmptyBoard = "EmptyBoard";

        /// <summary>A link's members cannot be ordered so that each touches the next.</summary>
        public const string LinkNotChain = "LinkNotChain";

        /// <summary>
        /// A link member column outside the queue. Kept for completeness; it cannot
        /// be produced, because QueueLayout already rejects such cells.
        /// </summary>
        public const string LinkCrossesColumns = "LinkCrossesColumns";

        /// <summary>TrayCount outside <see cref="MinTrayCount"/>..<see cref="MaxTrayCount"/>.</summary>
        public const string TrayCountOutOfRange = "TrayCountOutOfRange";

        /// <summary>SlotCount outside <see cref="MinSlotCount"/>..<see cref="MaxSlotCount"/>.</summary>
        public const string SlotCountOutOfRange = "SlotCountOutOfRange";

        /// <summary>Queue Ammo and per-Color Cube counts come in multiples of this (MECHANICS 5, I1a).</summary>
        public const int AmmoUnit = 10;

        /// <summary>Format limit: fewest Trays a level may have.</summary>
        public const int MinTrayCount = 1;

        /// <summary>Format limit: most Trays a level may have.</summary>
        public const int MaxTrayCount = 10;

        /// <summary>Format limit: fewest Slots a level may have.</summary>
        public const int MinSlotCount = 1;

        /// <summary>Format limit: most Slots a level may have.</summary>
        public const int MaxSlotCount = 10;

        /// <summary>Returns every rule violation in <paramref name="level"/>; empty for a valid level.</summary>
        public static IReadOnlyList<ValidationError> Validate(LevelData level)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }

            var errors = new List<ValidationError>();
            var palette = level.Palette;
            var board = level.Board;
            var cells = level.Queue.Cells;

            if (board.TotalCubeCount == 0)
            {
                errors.Add(new ValidationError(EmptyBoard, Invariant($"Board {board.Width}x{board.Height} has no cubes.")));
            }

            var ammoByColor = new int[palette.Count];
            var shootersByColor = new int[palette.Count];
            for (var i = 0; i < cells.Count; i++)
            {
                var color = cells[i].Shooter.Color.Value;
                ammoByColor[color] += cells[i].Shooter.Ammo;
                shootersByColor[color]++;
            }

            for (var c = 0; c < palette.Count; c++)
            {
                var color = new ColorId(c);
                var cubes = board.CubeCount(color);
                if (ammoByColor[c] != cubes)
                {
                    var delta = ammoByColor[c] - cubes;
                    errors.Add(new ValidationError(AmmoMismatch,
                        Invariant($"{Describe(palette, color)} has {ammoByColor[c]} queue ammo but {cubes} cubes (delta {delta:+0;-0})."),
                        color: color));
                }
            }

            for (var c = 0; c < palette.Count; c++)
            {
                var color = new ColorId(c);
                var cubes = board.CubeCount(color);
                if (cubes % AmmoUnit != 0)
                {
                    errors.Add(new ValidationError(CubeCountNotMultipleOf10,
                        Invariant($"{Describe(palette, color)} has {cubes} cubes, remainder {cubes % AmmoUnit} when divided by {AmmoUnit}."),
                        color: color));
                }
            }

            for (var i = 0; i < cells.Count; i++)
            {
                var cell = cells[i];
                if (cell.Shooter.Ammo % AmmoUnit != 0)
                {
                    errors.Add(new ValidationError(AmmoNotMultipleOf10,
                        Invariant($"Queue cell (column {cell.Column}, row {cell.Row}) {Describe(palette, cell.Shooter.Color)} has ammo {cell.Shooter.Ammo}, not a multiple of {AmmoUnit}."),
                        color: cell.Shooter.Color, column: cell.Column, row: cell.Row));
                }
            }

            for (var c = 0; c < palette.Count; c++)
            {
                var color = new ColorId(c);
                if (board.CubeCount(color) == 0 && shootersByColor[c] == 0)
                {
                    errors.Add(new ValidationError(UnusedColor,
                        Invariant($"{Describe(palette, color)} has no cubes and no shooters."), color: color));
                }
            }

            var linkIds = new List<int>(level.Queue.Links.Keys);
            linkIds.Sort();
            for (var i = 0; i < linkIds.Count; i++)
            {
                var members = level.Queue.Links[linkIds[i]];
                if (!IsChain(members))
                {
                    errors.Add(new ValidationError(LinkNotChain,
                        Invariant($"Link {linkIds[i]} members {DescribeMembers(members)} cannot be ordered so that each touches the next."),
                        column: members[0].Column, row: members[0].Row, linkId: linkIds[i]));
                }
            }

            if (level.TrayCount < MinTrayCount || level.TrayCount > MaxTrayCount)
            {
                errors.Add(new ValidationError(TrayCountOutOfRange,
                    Invariant($"TrayCount is {level.TrayCount}, allowed {MinTrayCount}..{MaxTrayCount}.")));
            }

            if (level.SlotCount < MinSlotCount || level.SlotCount > MaxSlotCount)
            {
                errors.Add(new ValidationError(SlotCountOutOfRange,
                    Invariant($"SlotCount is {level.SlotCount}, allowed {MinSlotCount}..{MaxSlotCount}.")));
            }

            return errors.AsReadOnly();
        }

        // A chain exists when the members' adjacency graph (8-neighbour) has a
        // Hamiltonian path. Links have 2-3 members, so backtracking from every
        // start is trivially cheap.
        private static bool IsChain(IReadOnlyList<QueueCell> members)
        {
            var count = members.Count;
            var adjacent = new bool[count, count];
            for (var a = 0; a < count; a++)
            {
                for (var b = 0; b < count; b++)
                {
                    var dColumn = Math.Abs(members[a].Column - members[b].Column);
                    var dRow = Math.Abs(members[a].Row - members[b].Row);
                    adjacent[a, b] = Math.Max(dColumn, dRow) == 1;
                }
            }

            var visited = new bool[count];
            for (var start = 0; start < count; start++)
            {
                visited[start] = true;
                if (ExtendPath(start, 1, adjacent, visited))
                {
                    return true;
                }

                visited[start] = false;
            }

            return false;
        }

        private static bool ExtendPath(int current, int length, bool[,] adjacent, bool[] visited)
        {
            if (length == visited.Length)
            {
                return true;
            }

            for (var next = 0; next < visited.Length; next++)
            {
                if (visited[next] || !adjacent[current, next])
                {
                    continue;
                }

                visited[next] = true;
                if (ExtendPath(next, length + 1, adjacent, visited))
                {
                    return true;
                }

                visited[next] = false;
            }

            return false;
        }

        private static string Describe(Palette palette, ColorId color) => $"Color '{palette[color].Name}' ({color})";

        private static string DescribeMembers(IReadOnlyList<QueueCell> members)
        {
            var text = new StringBuilder();
            for (var i = 0; i < members.Count; i++)
            {
                if (i > 0)
                {
                    text.Append(", ");
                }

                text.Append(Invariant($"(column {members[i].Column}, row {members[i].Row})"));
            }

            return text.ToString();
        }
    }
}
