using System;
using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Simulation;

namespace LoopBlast.Solver
{
    /// <summary>One tap the simulation would accept now.</summary>
    internal readonly struct Candidate
    {
        public readonly SimInput Input;
        public readonly bool IsParked;
        public readonly int MemberCount;

        // Highest exposed-cube count over the members' Colors; 0 means blind.
        public readonly int Score;

        public Candidate(SimInput input, bool isParked, int memberCount, int score)
        {
            Input = input;
            IsParked = isParked;
            MemberCount = memberCount;
            Score = score;
        }
    }

    /// <summary>
    /// The one place that lists what a policy may tap: relaunchable parked
    /// groups (one entry per group, at its lowest Slot, ascending) followed by
    /// launchable front groups that fit the free Trays (ascending column), and
    /// scores them by distinct exposed Cells (Cubes and element Cells). Buffers are reused between ticks;
    /// each policy owns one instance.
    /// </summary>
    internal sealed class PolicyCandidates
    {
        public static readonly IReadOnlyList<SimInput> NoInputs = Array.AsReadOnly(new SimInput[0]);


        private readonly List<Candidate> candidates = new List<Candidate>();
        private readonly HashSet<int> seenGroups = new HashSet<int>();
        private readonly HashSet<Coord> seenCells = new HashSet<Coord>();
        private readonly Dictionary<ColorId, int> exposedCubes = new Dictionary<ColorId, int>();

        public IReadOnlyList<Candidate> List => candidates;

        /// <summary>True while the simulation accepts taps.</summary>
        public static bool IsAccepting(SimState state) => state.Phase == SimPhase.Normal || state.Phase == SimPhase.Finale;

        /// <summary>
        /// Distinct Cells of <paramref name="color"/> that are first on some ray, as
        /// of the last <see cref="Collect"/> with scoring: Cubes, and Cells of
        /// elements that accept that Color (each element Cell counts once).
        /// </summary>
        public int ExposedCubes(ColorId color) => exposedCubes.TryGetValue(color, out var count) ? count : 0;

        /// <summary>Rebuilds the candidate list for <paramref name="state"/>; scores stay 0 unless <paramref name="isScored"/>.</summary>
        public void Collect(SimState state, bool isScored)
        {
            candidates.Clear();
            if (isScored)
            {
                CountExposedCubes(state.BoardView);
            }

            seenGroups.Clear();
            for (var slot = 0; slot < state.SlotCount; slot++)
            {
                if (!state.CanRelaunch(slot))
                {
                    continue;
                }

                var group = state.Groups[state.ParkedAt(slot).GroupId];
                if (!seenGroups.Add(group.GroupId))
                {
                    continue;
                }

                // L3: a member that has spent its Ammo cannot hit, so it adds no score, as in the Queue branch.
                var score = 0;
                if (isScored)
                {
                    for (var k = 0; k < group.MemberCount; k++)
                    {
                        var member = state.Shooters[group.MemberIds[k]];
                        if (member.Ammo > 0)
                        {
                            score = Math.Max(score, ExposedCubes(member.Color));
                        }
                    }
                }

                candidates.Add(new Candidate(SimInput.LaunchFromSlot(slot), true, group.MemberCount, score));
            }

            var queue = state.Queue;
            for (var column = 0; column < queue.ColumnCount; column++)
            {
                if (!queue.IsFrontGroupLaunchable(column))
                {
                    continue;
                }

                // Every member takes a Tray; one left at 0 by Super Shooter cannot hit, so it adds no score (D40).
                var members = queue.FrontGroup(column);
                if (members.Count > state.FreeTrays)
                {
                    continue;
                }

                var score = 0;
                for (var k = 0; k < members.Count && isScored; k++)
                {
                    if (queue.EntryAt(members[k].Column, members[k].Row).Ammo > 0)
                    {
                        score = Math.Max(score, ExposedCubes(members[k].Shooter.Color));
                    }
                }

                candidates.Add(new Candidate(SimInput.LaunchFromQueue(column), false, members.Count, score));
            }
        }

        /// <summary>Index of the highest-scoring candidate with a score above 0, or -1. Ties keep list order: parked first, then lower Slot or column.</summary>
        public int BestExposed()
        {
            var best = -1;
            for (var i = 0; i < candidates.Count; i++)
            {
                if (candidates[i].Score > 0 && (best < 0 || candidates[i].Score > candidates[best].Score))
                {
                    best = i;
                }
            }

            return best;
        }

        /// <summary>Index of the leftmost Queue candidate, or -1.</summary>
        public int LeftmostQueue()
        {
            for (var i = 0; i < candidates.Count; i++)
            {
                if (!candidates[i].IsParked)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>A one-tap decision.</summary>
        public static IReadOnlyList<SimInput> Tap(SimInput input) => new[] { input };

        private void CountExposedCubes(BoardView board)
        {
            exposedCubes.Clear();
            seenCells.Clear();
            var edges = Edges.All;
            for (var e = 0; e < edges.Count; e++)
            {
                var edge = edges[e];
                var count = RayGeometry.RayCount(edge, board.Width, board.Height);
                for (var index = 0; index < count; index++)
                {
                    var cell = board.FirstOccupied(edge, index);
                    if (!cell.HasValue || !seenCells.Add(cell.Value))
                    {
                        continue;
                    }

                    var color = ExposureMap.HittableColor(board, cell.Value);
                    if (!color.HasValue)
                    {
                        continue;
                    }

                    exposedCubes.TryGetValue(color.Value, out var cubes);
                    exposedCubes[color.Value] = cubes + 1;
                }
            }
        }
    }
}
