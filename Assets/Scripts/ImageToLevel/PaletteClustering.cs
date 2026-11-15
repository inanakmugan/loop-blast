using System;
using System.Collections.Generic;

namespace LoopBlast.ImageToLevel
{
    /// <summary>Why a k-means run stopped.</summary>
    public enum KMeansStop
    {
        /// <summary>An iteration changed no assignment.</summary>
        Converged,

        /// <summary>The iteration limit was reached.</summary>
        IterationLimit
    }

    /// <summary>Outcome of step 3: the palette clusters, largest first. Immutable.</summary>
    public sealed class ClusterResult
    {
        /// <summary>Colour count asked for.</summary>
        public int RequestedCount { get; }

        /// <summary>Points clustered (the sampled foreground pixels).</summary>
        public int PointCount { get; }

        /// <summary>Cluster centres in OKLab, largest cluster first.</summary>
        public IReadOnlyList<OkLabColor> Centroids { get; }

        /// <summary>Sampled points per cluster, same order.</summary>
        public IReadOnlyList<int> Sizes { get; }

        /// <summary>Sum of squared fixed-point distances of the points to their centres (the winning run).</summary>
        public long Error { get; }

        /// <summary>Lloyd iterations of the winning run.</summary>
        public int Iterations { get; }

        /// <summary>Why the winning run stopped.</summary>
        public KMeansStop Stop { get; }

        /// <summary>Restart (0-based) that won.</summary>
        public int WinningRestart { get; }

        /// <summary>Clusters found; below <see cref="RequestedCount"/> when the image has fewer distinct colours.</summary>
        public int Count => Centroids.Count;

        // The k-means centres a pixel is compared with, and the cluster each belongs to. Without merging these are the
        // centroids themselves; after Merge a cluster keeps all the centres of its parts, so a pixel still joins the
        // cluster whose original centre it is nearest to.
        private readonly OkLabColor[] members;
        private readonly int[] memberCluster;

        internal ClusterResult(int requested, int pointCount, List<OkLabColor> centroids, List<int> sizes, long error, int iterations, KMeansStop stop, int restart)
            : this(requested, pointCount, centroids, sizes, error, iterations, stop, restart, null, null)
        {
        }

        private ClusterResult(int requested, int pointCount, List<OkLabColor> centroids, List<int> sizes, long error, int iterations, KMeansStop stop, int restart,
            OkLabColor[] members, int[] memberCluster)
        {
            RequestedCount = requested;
            PointCount = pointCount;
            Centroids = centroids.AsReadOnly();
            Sizes = sizes.AsReadOnly();
            Error = error;
            Iterations = iterations;
            Stop = stop;
            WinningRestart = restart;
            if (members == null)
            {
                members = centroids.ToArray();
                memberCluster = new int[members.Length];
                for (var i = 0; i < memberCluster.Length; i++)
                {
                    memberCluster[i] = i;
                }
            }

            this.members = members;
            this.memberCluster = memberCluster;
        }

        /// <summary>k-means centres behind the clusters; above <see cref="Count"/> after a merge.</summary>
        public int MemberCount => members.Length;

        /// <summary>The cluster whose nearest original centre is nearest <paramref name="color"/> (the lower centre on a tie); -1 when there are no clusters.</summary>
        public int Nearest(OkLabColor color)
        {
            var best = -1;
            var bestDistance = long.MaxValue;
            for (var m = 0; m < members.Length; m++)
            {
                var d = color.DistanceSquared(members[m]);
                if (d < bestDistance)
                {
                    best = memberCluster[m];
                    bestDistance = d;
                }
            }

            return best;
        }

        /// <summary>
        /// The clusters with every set that shares a value in <paramref name="groupOf"/>
        /// (one entry per cluster) merged into one: sizes add, the centre is the
        /// size-weighted integer mean, and the merged cluster keeps the centres of
        /// its parts for <see cref="Nearest"/>. Largest first, then darker, then the
        /// lowest original index.
        /// </summary>
        public ClusterResult Merge(IReadOnlyList<int> groupOf)
        {
            if (groupOf == null)
            {
                throw new ArgumentNullException(nameof(groupOf));
            }

            if (groupOf.Count != Count)
            {
                throw new ArgumentException($"Need one group per cluster ({Count}), got {groupOf.Count}.", nameof(groupOf));
            }

            var groups = new List<int>();
            foreach (var g in groupOf)
            {
                if (!groups.Contains(g))
                {
                    groups.Add(g);
                }
            }

            var size = new long[groups.Count];
            var l = new long[groups.Count];
            var a = new long[groups.Count];
            var b = new long[groups.Count];
            var first = new int[groups.Count];
            for (var g = 0; g < first.Length; g++)
            {
                first[g] = int.MaxValue;
            }

            for (var c = 0; c < Count; c++)
            {
                var g = groups.IndexOf(groupOf[c]);
                long weight = Sizes[c];
                size[g] += weight;
                l[g] += weight * Centroids[c].L;
                a[g] += weight * Centroids[c].A;
                b[g] += weight * Centroids[c].B;
                first[g] = Math.Min(first[g], c);
            }

            var centre = new OkLabColor[groups.Count];
            for (var g = 0; g < centre.Length; g++)
            {
                centre[g] = size[g] == 0
                    ? Centroids[first[g]]
                    : new OkLabColor(
                        (int)DeterministicMath.DivideRounded(l[g], size[g]),
                        (int)DeterministicMath.DivideRounded(a[g], size[g]),
                        (int)DeterministicMath.DivideRounded(b[g], size[g]));
            }

            var order = new List<int>();
            for (var g = 0; g < groups.Count; g++)
            {
                order.Add(g);
            }

            order.Sort((x, y) =>
            {
                var bySize = size[y].CompareTo(size[x]);
                if (bySize != 0)
                {
                    return bySize;
                }

                var byL = centre[x].L.CompareTo(centre[y].L);
                return byL != 0 ? byL : first[x].CompareTo(first[y]);
            });

            var rank = new int[groups.Count];
            var centroids = new List<OkLabColor>();
            var sizes = new List<int>();
            for (var r = 0; r < order.Count; r++)
            {
                rank[order[r]] = r;
                centroids.Add(centre[order[r]]);
                sizes.Add((int)size[order[r]]);
            }

            var newCluster = new int[members.Length];
            for (var m = 0; m < members.Length; m++)
            {
                newCluster[m] = rank[groups.IndexOf(groupOf[memberCluster[m]])];
            }

            return new ClusterResult(RequestedCount, PointCount, centroids, sizes, Error, Iterations, Stop, WinningRestart, (OkLabColor[])members.Clone(), newCluster);
        }
    }

    /// <summary>
    /// Step 3: k-means in OKLab over the foreground pixels (subsampled with a
    /// fixed stride above the sample limit), k-means++ start with a fixed
    /// seed, integer centroids. Each restart uses the next seed; the lowest
    /// error wins (the earlier restart on a tie). Deterministic.
    /// </summary>
    public static class PaletteClustering
    {
        /// <summary>
        /// The foreground pixels' colours in scan order, every n-th pixel when
        /// there are more than <paramref name="sampleLimit"/> (n the smallest
        /// stride that fits the limit).
        /// </summary>
        public static List<OkLabColor> Sample(PixelColors colors, PixelForeground foreground, int sampleLimit)
        {
            if (colors == null || foreground == null)
            {
                throw new ArgumentNullException(colors == null ? nameof(colors) : nameof(foreground));
            }

            if (sampleLimit < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(sampleLimit), sampleLimit, "Must be positive.");
            }

            var stride = Math.Max(1, (foreground.ForegroundCount + sampleLimit - 1) / sampleLimit);
            var points = new List<OkLabColor>();
            var seen = 0;
            var total = colors.Width * colors.Height;
            for (var p = 0; p < total; p++)
            {
                if (!foreground.IsForeground(p))
                {
                    continue;
                }

                if (seen % stride == 0)
                {
                    points.Add(colors.Lab(colors.IndexAt(p)));
                }

                seen++;
            }

            return points;
        }

        /// <summary>Clusters <paramref name="points"/> into at most <paramref name="k"/> colours.</summary>
        public static ClusterResult Cluster(IReadOnlyList<OkLabColor> points, int k, ImageToLevelSettings settings)
        {
            if (points == null || settings == null)
            {
                throw new ArgumentNullException(points == null ? nameof(points) : nameof(settings));
            }

            if (k < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(k), k, "Must be positive.");
            }

            if (points.Count == 0)
            {
                return new ClusterResult(k, 0, new List<OkLabColor>(), new List<int>(), 0, 0, KMeansStop.Converged, 0);
            }

            Run best = null;
            var bestRestart = 0;
            for (var restart = 0; restart < settings.KMeansRestarts; restart++)
            {
                var run = RunOnce(points, k, settings.KMeansSeed + restart, settings.KMeansMaxIterations);
                if (best == null || run.Error < best.Error)
                {
                    best = run;
                    bestRestart = restart;
                }
            }

            // Largest cluster first, then darker, then the original index; a centre left with no point is dropped.
            var order = new List<int>();
            for (var c = 0; c < best.Centroids.Length; c++)
            {
                if (best.Sizes[c] > 0)
                {
                    order.Add(c);
                }
            }

            order.Sort((a, b) =>
            {
                var bySize = best.Sizes[b].CompareTo(best.Sizes[a]);
                if (bySize != 0)
                {
                    return bySize;
                }

                var byL = best.Centroids[a].L.CompareTo(best.Centroids[b].L);
                return byL != 0 ? byL : a.CompareTo(b);
            });

            var centroids = new List<OkLabColor>();
            var sizes = new List<int>();
            foreach (var c in order)
            {
                centroids.Add(best.Centroids[c]);
                sizes.Add(best.Sizes[c]);
            }

            return new ClusterResult(k, points.Count, centroids, sizes, best.Error, best.Iterations, best.Stop, bestRestart);
        }

        private sealed class Run
        {
            public OkLabColor[] Centroids;
            public int[] Sizes;
            public long Error;
            public int Iterations;
            public KMeansStop Stop;
        }

        private static Run RunOnce(IReadOnlyList<OkLabColor> points, int k, int seed, int maxIterations)
        {
            var centres = Start(points, k, new Random(seed));
            var assignment = new int[points.Count];
            for (var p = 0; p < assignment.Length; p++)
            {
                assignment[p] = -1;
            }

            var iterations = 0;
            var stop = KMeansStop.IterationLimit;
            while (iterations < maxIterations)
            {
                iterations++;
                var changed = false;
                for (var p = 0; p < points.Count; p++)
                {
                    var nearest = Nearest(points[p], centres);
                    if (nearest != assignment[p])
                    {
                        assignment[p] = nearest;
                        changed = true;
                    }
                }

                if (!changed)
                {
                    stop = KMeansStop.Converged;
                    break;
                }

                Update(points, assignment, centres);
            }

            var sizes = new int[centres.Count];
            long error = 0;
            for (var p = 0; p < points.Count; p++)
            {
                sizes[assignment[p]]++;
                error += points[p].DistanceSquared(centres[assignment[p]]);
            }

            return new Run { Centroids = centres.ToArray(), Sizes = sizes, Error = error, Iterations = iterations, Stop = stop };
        }

        // k-means++: the first centre uniformly, each next one with probability proportional to its squared distance to
        // the nearest centre so far; stops early when every point already sits on a centre (fewer distinct colours than k).
        private static List<OkLabColor> Start(IReadOnlyList<OkLabColor> points, int k, Random random)
        {
            var centres = new List<OkLabColor> { points[random.Next(points.Count)] };
            var nearest = new long[points.Count];
            for (var p = 0; p < points.Count; p++)
            {
                nearest[p] = points[p].DistanceSquared(centres[0]);
            }

            while (centres.Count < k)
            {
                long total = 0;
                foreach (var d in nearest)
                {
                    total += d;
                }

                if (total == 0)
                {
                    break;
                }

                var target = (long)Math.Floor(random.NextDouble() * total);
                long cumulative = 0;
                var pick = points.Count - 1;
                for (var p = 0; p < points.Count; p++)
                {
                    cumulative += nearest[p];
                    if (cumulative > target)
                    {
                        pick = p;
                        break;
                    }
                }

                var centre = points[pick];
                centres.Add(centre);
                for (var p = 0; p < points.Count; p++)
                {
                    nearest[p] = Math.Min(nearest[p], points[p].DistanceSquared(centre));
                }
            }

            return centres;
        }

        private static int Nearest(OkLabColor point, List<OkLabColor> centres)
        {
            var best = 0;
            var bestDistance = long.MaxValue;
            for (var c = 0; c < centres.Count; c++)
            {
                var d = point.DistanceSquared(centres[c]);
                if (d < bestDistance)
                {
                    best = c;
                    bestDistance = d;
                }
            }

            return best;
        }

        // Integer means; an empty cluster takes the point farthest from its own centre (the first on a tie), which then
        // moves to it on the next assignment.
        private static void Update(IReadOnlyList<OkLabColor> points, int[] assignment, List<OkLabColor> centres)
        {
            var count = new long[centres.Count];
            var l = new long[centres.Count];
            var a = new long[centres.Count];
            var b = new long[centres.Count];
            for (var p = 0; p < points.Count; p++)
            {
                var c = assignment[p];
                count[c]++;
                l[c] += points[p].L;
                a[c] += points[p].A;
                b[c] += points[p].B;
            }

            for (var c = 0; c < centres.Count; c++)
            {
                if (count[c] > 0)
                {
                    centres[c] = new OkLabColor(
                        (int)DeterministicMath.DivideRounded(l[c], count[c]),
                        (int)DeterministicMath.DivideRounded(a[c], count[c]),
                        (int)DeterministicMath.DivideRounded(b[c], count[c]));
                    continue;
                }

                var far = 0;
                var farDistance = -1L;
                for (var p = 0; p < points.Count; p++)
                {
                    var d = points[p].DistanceSquared(centres[assignment[p]]);
                    if (d > farDistance)
                    {
                        far = p;
                        farDistance = d;
                    }
                }

                centres[c] = points[far];
            }
        }
    }
}
