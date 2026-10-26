using System;
using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Solver;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>How <see cref="QueueGenerator"/> splits a Color's Hit Demand into Shooters.</summary>
    public enum QueueProfile
    {
        /// <summary>Shooters of 10 and 20.</summary>
        ManySmall,

        /// <summary>Shooters of 40 and 50, one smaller Shooter only to finish.</summary>
        FewLarge,

        /// <summary>Shooters of 10 to 50.</summary>
        Mixed
    }

    /// <summary>
    /// Builds a starting Queue from the board's Hit Demand so that I1 and I1a
    /// hold exactly. Deterministic: the same draft, arguments and seed give the
    /// same queue. Colors exposed earlier (smaller layer depth, then palette
    /// index) come earlier; their chunks are interleaved across Colors and
    /// dealt to columns round-robin. Hidden Shooters and links are picked by the
    /// seed afterwards; links are only same-row neighbours, which can always
    /// launch once their row reaches the front (D20).
    /// </summary>
    public static class QueueGenerator
    {
        /// <summary>Smallest Shooter of <see cref="QueueProfile.ManySmall"/>.</summary>
        public const int ManySmallMin = 10;

        /// <summary>Largest Shooter of <see cref="QueueProfile.ManySmall"/>.</summary>
        public const int ManySmallMax = 20;

        /// <summary>Smallest regular Shooter of <see cref="QueueProfile.FewLarge"/>; the last one may be smaller.</summary>
        public const int FewLargeMin = 40;

        /// <summary>Largest Shooter of <see cref="QueueProfile.FewLarge"/>.</summary>
        public const int FewLargeMax = 50;

        /// <summary>Smallest Shooter of <see cref="QueueProfile.Mixed"/>.</summary>
        public const int MixedMin = 10;

        /// <summary>Largest Shooter of <see cref="QueueProfile.Mixed"/>.</summary>
        public const int MixedMax = 50;

        /// <summary>Default share of non-front-row Shooters made hidden, in percent.</summary>
        public const int DefaultHiddenPercent = 0;

        /// <summary>Default number of linked pairs.</summary>
        public const int DefaultLinkCount = 0;

        /// <summary>Members of each generated link.</summary>
        public const int LinkPairSize = 2;

        private const int FullPercent = 100;

        /// <summary>
        /// Generates the queue. Fails with a message, never throws, when the board
        /// holds an index outside the palette or no Cubes, a Color's demand is not
        /// a multiple of <see cref="LevelValidator.AmmoUnit"/> (naming the Color and
        /// remainder; nothing is rounded), an argument is out of range, or fewer
        /// than <paramref name="linkCount"/> disjoint pairs exist.
        /// <paramref name="hiddenPercent"/> is a share of the Shooters outside
        /// the front row, rounded down.
        /// </summary>
        public static QueueGeneratorResult Generate(
            LevelDraft draft,
            int columnCount,
            QueueProfile profile,
            int seed,
            int hiddenPercent = DefaultHiddenPercent,
            int linkCount = DefaultLinkCount)
        {
            if (draft == null)
            {
                throw new ArgumentNullException(nameof(draft));
            }

            if (columnCount < QueueLayout.MinColumnCount || columnCount > QueueLayout.MaxColumnCount)
            {
                return QueueGeneratorResult.Failure($"Queue column count must be {QueueLayout.MinColumnCount}..{QueueLayout.MaxColumnCount}, got {columnCount}.");
            }

            if (hiddenPercent < 0 || hiddenPercent > FullPercent)
            {
                return QueueGeneratorResult.Failure($"Hidden percentage must be 0..{FullPercent}, got {hiddenPercent}.");
            }

            if (linkCount < 0)
            {
                return QueueGeneratorResult.Failure($"Link count must not be negative, got {linkCount}.");
            }

            var paletteCount = draft.Palette.Count;
            if (!TryBuildBoard(draft, out var board, out var boardError))
            {
                return QueueGeneratorResult.Failure(boardError);
            }

            var demand = HitDemand.PerColor(board, paletteCount);
            var remainderErrors = new List<string>();
            var totalDemand = 0;
            for (var c = 0; c < paletteCount; c++)
            {
                totalDemand += demand[c];
                var remainder = demand[c] % LevelValidator.AmmoUnit;
                if (remainder != 0)
                {
                    remainderErrors.Add($"'{draft.Palette[c].Name}' has Hit Demand {demand[c]}, remainder {remainder}");
                }
            }

            if (remainderErrors.Count > 0)
            {
                return QueueGeneratorResult.Failure(
                    $"Hit Demand must be a multiple of {LevelValidator.AmmoUnit} per color: {string.Join("; ", remainderErrors)}.");
            }

            if (totalDemand == 0)
            {
                return QueueGeneratorResult.Failure("The board has no Cubes, so there is no Hit Demand to split.");
            }

            var depth = StaticMetrics.LayerDepthPerColor(board, paletteCount);
            var order = new List<int>();
            for (var c = 0; c < paletteCount; c++)
            {
                if (demand[c] > 0)
                {
                    order.Add(c);
                }
            }

            order.Sort((a, b) =>
            {
                var byDepth = depth[a].CompareTo(depth[b]);
                return byDepth != 0 ? byDepth : a.CompareTo(b);
            });

            var random = new Random(seed);
            var chunks = new List<List<int>>();
            foreach (var color in order)
            {
                chunks.Add(Chunk(demand[color], profile, random));
            }

            var sequence = new List<(int Color, int Ammo)>();
            for (var round = 0; sequence.Count < CountAll(chunks); round++)
            {
                for (var i = 0; i < order.Count; i++)
                {
                    if (round < chunks[i].Count)
                    {
                        sequence.Add((order[i], chunks[i][round]));
                    }
                }
            }

            var hidden = PickHidden(sequence.Count, columnCount, hiddenPercent, random);
            var columns = new List<List<DraftShooter>>();
            for (var c = 0; c < columnCount; c++)
            {
                columns.Add(new List<DraftShooter>());
            }

            for (var i = 0; i < sequence.Count; i++)
            {
                columns[i % columnCount].Add(new DraftShooter(sequence[i].Color, sequence[i].Ammo, hidden[i]));
            }

            if (!TryLink(columns, linkCount, random, out var linkError))
            {
                return QueueGeneratorResult.Failure(linkError);
            }

            return QueueGeneratorResult.Success(columns);
        }

        private static bool TryBuildBoard(LevelDraft draft, out Board board, out string error)
        {
            var grid = new ColorId?[draft.Width, draft.Height];
            for (var y = 0; y < draft.Height; y++)
            {
                for (var x = 0; x < draft.Width; x++)
                {
                    var value = draft[x, y];
                    if (value == LevelDraft.EmptyCell)
                    {
                        continue;
                    }

                    if (value < 0 || value >= draft.Palette.Count)
                    {
                        board = null;
                        error = $"Board cell ({x}, {y}) uses color index {value}, which is not in the {draft.Palette.Count}-entry palette.";
                        return false;
                    }

                    grid[x, y] = new ColorId(value);
                }
            }

            board = new Board(grid);
            error = null;
            return true;
        }

        // Multiples of the ammo unit that sum exactly to demand.
        private static List<int> Chunk(int demand, QueueProfile profile, Random random)
        {
            int min;
            int max;
            switch (profile)
            {
                case QueueProfile.ManySmall:
                    min = ManySmallMin;
                    max = ManySmallMax;
                    break;
                case QueueProfile.FewLarge:
                    min = FewLargeMin;
                    max = FewLargeMax;
                    break;
                case QueueProfile.Mixed:
                    min = MixedMin;
                    max = MixedMax;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(profile), profile, "Unknown queue profile.");
            }

            var chunks = new List<int>();
            var remaining = demand;
            while (remaining >= min)
            {
                var largest = Math.Min(max, remaining);
                var choices = (largest - min) / LevelValidator.AmmoUnit + 1;
                var size = min + random.Next(choices) * LevelValidator.AmmoUnit;
                chunks.Add(size);
                remaining -= size;
            }

            // Only FewLarge can stop short of the demand; its last Shooter finishes it.
            if (remaining > 0)
            {
                chunks.Add(remaining);
            }

            return chunks;
        }

        private static int CountAll(List<List<int>> chunks)
        {
            var count = 0;
            foreach (var list in chunks)
            {
                count += list.Count;
            }

            return count;
        }

        // hidden[i] for sequence index i; the first columnCount indices are the front row.
        private static bool[] PickHidden(int shooterCount, int columnCount, int hiddenPercent, Random random)
        {
            var hidden = new bool[shooterCount];
            var candidates = new List<int>();
            for (var i = columnCount; i < shooterCount; i++)
            {
                candidates.Add(i);
            }

            var count = candidates.Count * hiddenPercent / FullPercent;
            for (var k = 0; k < count; k++)
            {
                var pick = k + random.Next(candidates.Count - k);
                (candidates[k], candidates[pick]) = (candidates[pick], candidates[k]);
                hidden[candidates[k]] = true;
            }

            return hidden;
        }

        private static bool TryLink(List<List<DraftShooter>> columns, int linkCount, Random random, out string error)
        {
            error = null;
            if (linkCount == 0)
            {
                return true;
            }

            var candidates = new List<(int Column, int Row)>();
            var rows = columns[0].Count;
            for (var r = 0; r < rows; r++)
            {
                for (var c = 0; c + 1 < columns.Count; c++)
                {
                    if (r < columns[c].Count && r < columns[c + 1].Count)
                    {
                        candidates.Add((c, r));
                    }
                }
            }

            for (var i = candidates.Count - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
            }

            var used = new HashSet<(int, int)>();
            var chosen = new List<(int Column, int Row)>();
            foreach (var pair in candidates)
            {
                if (chosen.Count == linkCount)
                {
                    break;
                }

                var right = (pair.Column + 1, pair.Row);
                if (used.Contains((pair.Column, pair.Row)) || used.Contains(right))
                {
                    continue;
                }

                used.Add((pair.Column, pair.Row));
                used.Add(right);
                chosen.Add(pair);
            }

            if (chosen.Count < linkCount)
            {
                error = $"Only {chosen.Count} disjoint pairs of same-row neighbours fit this queue; {linkCount} were requested.";
                return false;
            }

            // Ids follow each pair's first member in (column, row) order, as QueueTools numbers them.
            chosen.Sort((a, b) =>
            {
                var byColumn = a.Column.CompareTo(b.Column);
                return byColumn != 0 ? byColumn : a.Row.CompareTo(b.Row);
            });

            for (var id = 0; id < chosen.Count; id++)
            {
                var (column, row) = chosen[id];
                for (var member = 0; member < LinkPairSize; member++)
                {
                    columns[column + member][row] = columns[column + member][row].WithLinkId(id);
                }
            }

            return true;
        }
    }
}
